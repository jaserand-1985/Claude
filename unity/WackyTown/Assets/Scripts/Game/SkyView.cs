using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // The sky of the game: render.js's sky dome, its fog and its time of day, and the stunt parks' own skies (skyOf in stunthemes.js).
    // The dome is a sphere of 1000 m that sits on the camera, drawn with WackyTown/Sky (Sky.shader). Its colours and the fog's are set here
    // from the game's hex values, through UiKit.Hex as the rest of the port reads them, and the fog's distances come from the graphics tier
    // (tiers.js). The time of day also sets the scene's sun (RenderSettings.sun) and its ambient, from render.js's sun and hemisphere
    // light (ApplyLights). Not ported yet: the exposure and the image-based lighting.
    public sealed class SkyView
    {
        public const string ShaderName = "WackyTown/Sky"; // found by name, so the build keeps it through GameBuildSetup
        const float Radius = 1000f;      // SphereGeometry(1000, 32, 16) in render.js
        const int Across = 32, Down = 16;

        GameObject root;
        Camera skyCamera;
        Material material;
        SkyLook timeOfDay;
        SkyTint activeTint;
        string tier;                     // "high", "medium" or "low"

        // The sky of a level: the dome goes under the camera, and the sky and the fog start at the given time of day and graphics setting.
        public SkyView(Transform parent, string qualitySetting, string timeOfDayName)
        {
            tier = TierOf(qualitySetting);

            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("SkyView: the shader " + ShaderName + " is missing from the project, so the sky is not drawn.");
            }
            else
            {
                material = new Material(shader);
                root = new GameObject("Sky");
                root.transform.SetParent(parent, false);
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                root.AddComponent<MeshFilter>().sharedMesh = DomeMesh();
                MeshRenderer renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                // URP draws its skybox after opaque geometry. It would overwrite this depth-free dome.
                Camera cam = parent.GetComponent<Camera>();
                if (cam != null && cam.clearFlags == CameraClearFlags.Skybox)
                {
                    skyCamera = cam;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                }
            }
            SetTimeOfDay(timeOfDayName);
        }

        public void Release()
        {
            if (skyCamera != null && skyCamera.clearFlags == CameraClearFlags.SolidColor)
                skyCamera.clearFlags = CameraClearFlags.Skybox;
            if (root != null)
            {
                ReleaseObject(root.GetComponent<MeshFilter>().sharedMesh);
                ReleaseObject(root);
            }
            if (material != null) ReleaseObject(material);
        }

        static void ReleaseObject(UnityEngine.Object obj)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        // setTimeOfDay in render.js: the sky and the fog take the time of day's colours. The fog's distances stay as they are.
        bool cycling;
        float darkness;
        public bool LighthouseNight => activeTint==null && darkness>.7f;
        sealed class Palette
        {
            public Color Top,Mid,Hor,Ground,Sun,Fog,Upper,Lower;
            public Vector4 SkyLight,GroundLight,Direction;
            public float Night,Power;
            public Palette(SkyLook s)
            {
                Top=UiKit.Hex(s.Top); Mid=UiKit.Hex(s.Mid); Hor=UiKit.Hex(s.Hor);
                Ground=UiKit.Hex(s.Ground); Sun=UiKit.Hex(s.Sun); Fog=UiKit.Hex(s.Fog);
                Upper=UiKit.Hex(s.HemiSky)*s.HemiI; Lower=UiKit.Hex(s.HemiGround)*s.HemiI;
                Night=s.Night; Power=s.SunI/Mathf.PI; Direction=SunDirection(s);
                FabricLight(s,Night,out SkyLight,out GroundLight);
            }
        }
        readonly Palette noon=new Palette(SkyLook.Of("day")), dusk=new Palette(SkyLook.Of("sunset")),
            midnight=new Palette(SkyLook.Of("night"));

        public void Weather(float seconds,float storm,float snow)
        {
            if(material==null) return;
            material.SetFloat("_Storm",storm);
            if(activeTint!=null) return;
            float t=DriveWeather.Day(seconds);
            Palette a,b;
            float k;
            if(!cycling){a=b=timeOfDay.Name=="night"?midnight:timeOfDay.Name=="sunset"?dusk:noon;k=0;}
            else if(t<.39f){a=noon;b=dusk;k=Mathf.InverseLerp(.22f,.39f,t);}
            else if(t<.52f){a=dusk;b=midnight;k=Mathf.InverseLerp(.39f,.52f,t);}
            else if(t<.83f){a=midnight;b=dusk;k=Mathf.InverseLerp(.71f,.83f,t);}
            else {a=dusk;b=noon;k=Mathf.InverseLerp(.83f,1,t);}
            k=Mathf.SmoothStep(0,1,k);
            darkness=Mathf.Lerp(a.Night,b.Night,k);
            Color Mix(Color x,Color y)=>Color.Lerp(x,y,k);
            var haze=Color.Lerp(new Color(.29f,.35f,.44f),new Color(.64f,.71f,.79f),snow);
            haze*=Mathf.Lerp(1,.31f,darkness);
            float dim=1-.58f*storm;
            RenderSettings.fogColor=Color.Lerp(Mix(a.Fog,b.Fog),haze,storm);
            RenderSettings.fogStartDistance=Mathf.Lerp(RenderSettings.fogStartDistance,24,storm);
            RenderSettings.fogEndDistance=Mathf.Lerp(RenderSettings.fogEndDistance,Mathf.Lerp(350,240,snow),storm);
            material.SetColor("_Top",Color.Lerp(Mix(a.Top,b.Top),haze*.46f,storm));
            material.SetColor("_Mid",Color.Lerp(Mix(a.Mid,b.Mid),haze*.82f,storm));
            material.SetColor("_Hor",RenderSettings.fogColor);
            material.SetColor("_Ground",Mix(a.Ground,b.Ground)*dim);
            material.SetColor("_SunCol",Mix(a.Sun,b.Sun)*(1-storm));
            Vector4 dir=Vector4.Lerp(a.Direction,b.Direction,k).normalized;
            material.SetVector("_SunDir",dir);
            material.SetFloat("_Night",darkness);
            material.SetFloat("_Clouds",Mathf.Lerp(.97f,.59f,darkness)+storm*.45f);
            var sun=RenderSettings.sun;
            if(sun!=null)
            {
                sun.transform.rotation=Quaternion.LookRotation(new Vector3(-dir.x,-dir.y,dir.z));
                sun.color=Mix(a.Sun,b.Sun);
                sun.intensity=Mathf.Lerp(a.Power,b.Power,k)*(1-.83f*storm);
            }
            RenderSettings.ambientSkyColor=Mix(a.Upper,b.Upper)*dim;
            RenderSettings.ambientGroundColor=Mix(a.Lower,b.Lower)*dim;
            RenderSettings.ambientEquatorColor=(RenderSettings.ambientSkyColor+RenderSettings.ambientGroundColor)*.5f;
            var skyLight=Vector4.Lerp(a.SkyLight,b.SkyLight,k)*dim;
            var groundLight=Vector4.Lerp(a.GroundLight,b.GroundLight,k)*dim;
            skyLight.w=1;
            groundLight.w=Mathf.Max(darkness,storm*.68f);
            Shader.SetGlobalVector("_WackySkyLight",skyLight);
            Shader.SetGlobalVector("_WackyGroundLight",groundLight);
        }

        public void SetTimeOfDay(string name)
        {
            cycling=name=="cycle";
            timeOfDay = SkyLook.Of(name);
            darkness=timeOfDay.Night;
            SetTint(activeTint);
            ApplyLights(timeOfDay);
        }

        // setTimeOfDay's lights in render.js: the sun takes the time of day's direction, colour and strength, and the hemisphere light's
        // colours become the scene's ambient (for the URP-lit road and town; the fabric shader gets its own linear hemisphere below). The sun is the
        // scene's (RenderSettings.sun, which the Game scene sets); with none, the lights are left as they are. three.js's lit materials
        // divide a light's strength by pi where Unity's do not, so the sun's intensity is sunI / pi. The ambient's strength is a first
        // guess (the hemisphere's colours times its intensity, standing in for the image-based lighting too), to be judged by eye.
        public static void ApplyLights(SkyLook s)
        {
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                Vector3 toSun = TrackView.ToUnity(s.SunX, s.SunY, s.SunZ).normalized;
                sun.transform.rotation = Quaternion.LookRotation(-toSun);
                sun.color = UiKit.Hex(s.Sun);
                sun.intensity = s.SunI / Mathf.PI;
            }
            Color sky = UiKit.Hex(s.HemiSky) * s.HemiI;
            Color ground = UiKit.Hex(s.HemiGround) * s.HemiI;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.5f);
            RenderSettings.ambientGroundColor = ground;
        }

        // setSkyTint in render.js: a themed stunt park's sky over the time of day's, where the time of day is day. Null gives the time of
        // day's sky back. The fog then takes the park's distances, which the tier has for the park.
        public void SetTint(SkyTint tint)
        {
            activeTint = tint;
            if(tint!=null) ApplyLights(timeOfDay);
            SkyLook s = timeOfDay;
            bool park = tint != null && s.Name == "day";
            string top = park && tint.Top != null ? tint.Top : s.Top;
            string mid = park && tint.Mid != null ? tint.Mid : s.Mid;
            string hor = park && tint.Hor != null ? tint.Hor : s.Hor;
            string ground = park && tint.Ground != null ? tint.Ground : s.Ground;
            string fog = park && tint.Fog != null ? tint.Fog : s.Fog;
            float night = park && tint.Night.HasValue ? tint.Night.Value : s.Night;
            float clouds = park ? tint.Clouds ?? 0f : (night>.8f ? .59f : .97f);
            if(material!=null) material.SetFloat("_SimpleClouds",tier=="low" ? 1 : 0);
            Paint(top, mid, hor, ground, night, clouds, fog);
            // The space park has its own night strength even at noon.
            FabricLight(s, night, out Vector4 upper, out Vector4 lower);
            Shader.SetGlobalVector("_WackySkyLight", upper);
            Shader.SetGlobalVector("_WackyGroundLight", lower);
            float[] distances = FogOf(tier, park);
            baseStart=distances[0]; baseEnd=distances[1];
            RenderSettings.fogStartDistance = distances[0];
            RenderSettings.fogEndDistance = distances[1];
        }

        float baseStart,baseEnd,originalFar;
        public void MountainVisibility(Camera camera,bool active)
        {
            if(camera==null) return;
            if(originalFar==0) originalFar=camera.farClipPlane;
            float t=active?Mathf.SmoothStep(0,1,Mathf.InverseLerp(340,1200,camera.transform.position.z)):0;
            float range=tier=="low"?1550:tier=="medium"?2900:4900;
            camera.farClipPlane=Mathf.Lerp(originalFar,range,t);
            RenderSettings.fogStartDistance=Mathf.Lerp(baseStart,range*.19f,t);
            RenderSettings.fogEndDistance=Mathf.Lerp(baseEnd,range,t);
        }

        // Linear irradiance for dyed cloth. A neutral fill keeps dark paint readable at night.
        // Upper.w enables the hemisphere for this scene. Lower.w drives the existing window and clock masks.
        public static void FabricLight(SkyLook look, float night, out Vector4 upper, out Vector4 lower)
        {
            float n = Mathf.Clamp01(night);
            float fill = Mathf.Lerp(0.105f, 0.058f, n);
            Color bounce = new Color(fill, fill, fill);
            float gain = look.HemiI * Mathf.Lerp(0.82f, 0.50f, Mathf.Max(0f, n - look.Night));
            Color sky = UiKit.Hex(look.HemiSky).linear * gain + bounce;
            Color ground = UiKit.Hex(look.HemiGround).linear * (gain * 0.82f) + bounce;
            upper = new Vector4(sky.r, sky.g, sky.b, 1f);
            lower = new Vector4(ground.r, ground.g, ground.b, n);
        }

        // Keep the active park's clouds and visibility distance when the quality changes.
        public void SetQuality(string setting)
        {
            tier = TierOf(setting);
            if (timeOfDay != null) SetTint(activeTint);
        }

        // The sky's colours and clouds and night, and the fog's colour. The sun is the time of day's, as render.js sets it.
        void Paint(string top, string mid, string hor, string ground, float night, float clouds, string fog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = UiKit.Hex(fog);
            if (material == null) return;
            material.SetColor("_Top", UiKit.Hex(top));
            material.SetColor("_Mid", UiKit.Hex(mid));
            material.SetColor("_Hor", UiKit.Hex(hor));
            material.SetColor("_Ground", UiKit.Hex(ground));
            material.SetColor("_SunCol", UiKit.Hex(timeOfDay.Sun));
            material.SetVector("_SunDir", SunDirection(timeOfDay));
            material.SetFloat("_Night", night);
            material.SetFloat("_Clouds", clouds);
        }

        // The sun's direction, normalised, as render.js's sunDir is.
        static Vector4 SunDirection(SkyLook s)
        {
            Vector3 d = new Vector3(s.SunX, s.SunY, s.SunZ).normalized;
            return new Vector4(d.x, d.y, d.z, 0f);
        }

        // The fog's [near, far] in metres for a tier (tiers.js): a stunt park's own where the tier has one, and the low tier has none.
        static float[] FogOf(string tier, bool park)
        {
            if (tier == "high") return park ? new float[] { 230f, 980f } : new float[] { 150f, 640f };
            if (tier == "low") return new float[] { 110f, 430f };
            return park ? new float[] { 200f, 760f } : new float[] { 130f, 540f };
        }

        // The graphics setting as a tier. 'auto' is read as High, the tier of a computer: tiers.js picks by the GPU, which this port does
        // not ask yet.
        static string TierOf(string setting)
        {
            return setting == "low" || setting == "medium" ? setting : "high";
        }

        // The dome's sphere, laid out as three.js's SphereGeometry is (without the triangles that meet at a pole). Only the directions
        // of its vertices are used.
        static Mesh DomeMesh()
        {
            var vertices = new Vector3[(Across + 1) * (Down + 1)];
            for (int iy = 0; iy <= Down; iy++)
            {
                double v = (double)iy / Down * Math.PI;
                for (int ix = 0; ix <= Across; ix++)
                {
                    double u = (double)ix / Across * Math.PI * 2;
                    vertices[iy * (Across + 1) + ix] = new Vector3(
                        (float)(-Radius * Math.Cos(u) * Math.Sin(v)),
                        (float)(Radius * Math.Cos(v)),
                        (float)(Radius * Math.Sin(u) * Math.Sin(v)));
                }
            }
            var triangles = new List<int>();
            for (int iy = 0; iy < Down; iy++)
            {
                for (int ix = 0; ix < Across; ix++)
                {
                    int a = iy * (Across + 1) + ix;
                    int b = a + Across + 1;
                    if (iy != 0)
                    {
                        triangles.Add(a);
                        triangles.Add(b);
                        triangles.Add(a + 1);
                    }
                    if (iy != Down - 1)
                    {
                        triangles.Add(b);
                        triangles.Add(b + 1);
                        triangles.Add(a + 1);
                    }
                }
            }
            var mesh = new Mesh();
            mesh.name = "Sky dome";
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // The sky of one time of day (TIME_OF_DAY in render.js): the colours of its gradient, its sun, its fog and its night, and the sun's direction.
    public sealed class SkyLook
    {
        public string Name;                       // "day", "sunset" or "night"
        public string Top, Mid, Hor, Ground, Sun, Fog;   // hex colours, as render.js writes them
        public float Night;
        public float SunX, SunY, SunZ;            // the sun's direction before it is normalised, in the game's frame
        public float SunI;                        // the sun's intensity in three.js
        public string HemiSky, HemiGround;        // the hemisphere light's colours
        public float HemiI;                       // and its intensity

        // TIME_OF_DAY[name]: any name the game does not know gives the day's, as render.js does
        public static SkyLook Of(string name)
        {
            switch (name)
            {
                case "sunset":
                    return new SkyLook
                    {
                        Name = "sunset", Top = "#4f6fc0", Mid = "#d99aa8", Hor = "#ffc68a", Ground = "#a08a70", Sun = "#ffc27a",
                        Fog = "#e8c0a8", Night = 0.35f, SunX = 0.8f, SunY = 0.22f, SunZ = -0.35f,
                        SunI = 2.6f, HemiSky = "#f0c8c0", HemiGround = "#806850", HemiI = 0.6f
                    };
                case "night":
                    return new SkyLook
                    {
                        Name = "night", Top = "#0a1430", Mid = "#1c2c5c", Hor = "#3a4a7a", Ground = "#1a2230", Sun = "#a8c0ff",
                        Fog = "#22305a", Night = 1f, SunX = -0.4f, SunY = 0.75f, SunZ = 0.3f,
                        SunI = 0.55f, HemiSky = "#5a70b0", HemiGround = "#202838", HemiI = 0.55f
                    };
                default:
                    return new SkyLook
                    {
                        Name = "day", Top = "#3f8fe0", Mid = "#86bdf0", Hor = "#f4e6d0", Ground = "#b9c9a0", Sun = "#fff1dc",
                        Fog = "#cfe2ee", Night = 0f, SunX = 0.55f, SunY = 0.62f, SunZ = 0.42f,
                        SunI = 3.1f, HemiSky = "#cde4ff", HemiGround = "#a89a78", HemiI = 0.7f
                    };
            }
        }
    }

    // A stunt park's own sky (THEME_LOOK[theme].sky in stunthemes.js): the colours it changes, each null where the time of day's stays, and
    // its clouds and night where it has them.
    public sealed class SkyTint
    {
        public string Top, Mid, Hor, Ground, Fog;
        public float? Clouds, Night;

        // skyOf(theme): the theme's sky, or null for a theme with none (the quilted mat's parks have no sky of their own)
        public static SkyTint Of(string theme)
        {
            switch (theme)
            {
                case "town": return new SkyTint { Clouds = 1f };
                case "forest": return new SkyTint { Top = "#4f94c9", Mid = "#a9d6e6", Hor = "#e9f6dc", Fog = "#d6eed2", Clouds = 1f };
                case "desert": return new SkyTint { Top = "#3f86d0", Mid = "#94c9ec", Hor = "#f8dca2", Fog = "#f1d9a8", Clouds = 1f };
                case "city": return new SkyTint { Top = "#2f3b5c", Mid = "#6b7b98", Hor = "#b7c0d0", Fog = "#a2adbf", Clouds = 0.6f };
                case "space":
                    return new SkyTint { Top = "#3150b0", Mid = "#5a6fd0", Hor = "#b49ae8", Ground = "#2a2f62", Fog = "#8a86d6", Night = 0.85f };
                case "snow": return new SkyTint { Top = "#7db2e4", Mid = "#c2e0f6", Hor = "#f3f9ff", Fog = "#e4f1fb", Clouds = 1f };
                case "beach": return new SkyTint { Top = "#2a8ee0", Mid = "#7ccfff", Hor = "#fff1d0", Fog = "#dcf2ff", Clouds = 1f };
                case "stadium": return new SkyTint { Clouds = 1f };
                case "canyon": return new SkyTint { Top = "#3c7fd6", Mid = "#f0a06c", Hor = "#ffd8a6", Fog = "#f0c49c", Clouds = 1f };
                default: return null;
            }
        }
    }
}
