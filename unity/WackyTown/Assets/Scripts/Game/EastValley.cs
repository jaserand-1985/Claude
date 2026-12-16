using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;
using WackyTown.Town;

namespace WackyTown.Game
{
    // Spline authoring is in game coordinates (+Z south). Unity mirrors Z at the view boundary.
    public sealed partial class EastValley : IDisposable
    {
        public const int Size = 512, Start = 300;
        public const float Length = 300, EndRadius = 21;
        public static readonly Vector3 Origin = new Vector3(344, -8, -256);
        public TerrainData Data { get; private set; }
        public readonly float EndX;
        readonly Vector2[] section = new Vector2[560];
        readonly float[,] heights = new float[Size+1, Size+1];
        readonly TownLayout layout;
        Terrain terrain;
        TerrainLayer layer;
        Material material;
        ValleyArt art;

        public EastValley(TownLayout town)
        {
            layout = town;
            var spline = new Spline();
            // Explicit horizontal handles at the town seam and turnaround.
            void Knot(float x, float y, float z, float handle)
            {
                var tangent = new float3(handle, 0, 0);
                spline.Add(new BezierKnot(new float3(x,y,z), -tangent, tangent, quaternion.identity), TangentMode.Broken);
            }
            Knot(300,0,0,17);
            Knot(356,0,0,19);
            Knot(439,-.55f,15,30);
            Knot(554,4.8f,-9,40);
            Knot(610,4.8f,-9,18);
            float total = spline.GetLength();
            EndX = SplineUtility.EvaluatePosition(spline, Length / total).x;
            int next = 0;
            float3 prev = new float3(Start,0,0);
            // Sample once. The deck, painted lines, roadside objects and queries share this profile.
            for (int i=1; i<=1600; i++)
            {
                float3 v = SplineUtility.EvaluatePosition(spline,i/1600f);
                while (Start + next <= v.x && next < section.Length)
                {
                    float t = (Start + next - prev.x) / math.max(.00001f, v.x - prev.x);
                    section[next++] = new Vector2(math.lerp(prev.y,v.y,t),math.lerp(prev.z,v.z,t));
                }
                prev = v;
            }
            for (; next<section.Length; next++) section[next] = section[next-1];

            Data = new TerrainData { name = "East Valley • 512 m", heightmapResolution = Size+1 };
            Data.size = new Vector3(Size,64,Size);
            for (int i=0; i<=Size; ++i)
            {
                float x = Origin.x + i;
                Vector2 a = Section(x);
                float river = River(x);
                for (int j=0; j<=Size; ++j)
                {
                    float z = 256-j;
                    float h = Sculpt(x,z,a,river);
                    heights[j,i] = (h-Origin.y)/64;
                }
            }
            Data.SetHeights(0,0,heights);
            town.EastGround = Surface;
            town.EastRoad = Center;
            town.EastRiver = River;
            town.EastEnd = CanyonRoute.Last;
            MakeCoast();
        }

        public Vector2 Section(float x)
        {
            if(x>=CanyonRoute.Start) return new Vector2((float)CanyonRoute.Y(x),(float)CanyonRoute.Z(x));
            float s = Mathf.Clamp(x-Start,0,section.Length-1.01f);
            int i = (int)s;
            return Vector2.Lerp(section[i],section[i+1],s-i);
        }
        public float Center(float x) => Section(x).y;
        public float Grade(float x) => Section(x).x;
        public float Heading(float x) => Mathf.Atan2(1,(Center(x+1)-Center(x-1))*.5f);
        public static float Ease(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x-a)/(b-a));
            return t*t*(3-2*t);
        }
        public float River(float x) => 90-41*Ease(346,451,x)+17*Ease(457,557,x)+12*Mathf.Sin((x-565)*.039f)*Ease(565,657,x);

        static float Mound(float x, float z, float cx, float cz, float w, float d)
        {
            float a = (x-cx)/w, b = (z-cz)/d;
            float k = Mathf.Max(0,1-a*a-b*b);
            return k*k;
        }

        float Sculpt(float x, float z, Vector2 a, float river)
        {
            if (x>=610)
            {
                float blend=Ease(610,697,x);
                float ridge=CanyonHeight(x,z,a);
                if (blend>=1) return ridge;
                float baseY=Mathf.Lerp(a.x,14+7*Mathf.Sin(.03f*x+.014f*z),Ease(8,54,Mathf.Abs(z-a.y)));
                float y=Mathf.Lerp(baseY,-3.7f,1-Ease(12,28,Mathf.Abs(z-river)));
                return Mathf.Lerp(y,ridge,blend);
            }
            float d = Mathf.Abs(z-a.y);
            float valley = Mathf.Abs(z-river);
            float grading = Mathf.Min(d-7, Vector2.Distance(new Vector2(x,z), new Vector2(EndX,-9))-EndRadius-1);
            if (x > EndX) grading = Vector2.Distance(new Vector2(x,z), new Vector2(EndX,-9))-EndRadius-1;
            float seam = Ease(344,365,x);
            float relief = Ease(4,104,grading);
            float wave = Mathf.PerlinNoise(x*.013f+3, z*.013f+19);
            float land = 2 + 12*wave + 10*Mathf.Sin(x*.031f+z*.016f)*relief;
            land += 18*Mound(x,z,476,-57,87,52) + 13*Mound(x,z,554,115,110,82)
                  + 27*Mound(x,z,641,-95,110,90) + 32*Mound(x,z,729,3,108,73)
                  + 21*Mound(x,z,429,166,77,75) + 18*Mound(x,z,560,-173,105,91);
            land += 11*relief;
            float rise = Mathf.Lerp(a.x,land,Ease(0,68,grading));
            float bank = Mathf.Lerp(20,13,seam)+4*Mathf.Sin(x*.051f)*seam;
            float bankH = Mathf.Lerp(-3.7f,.45f,Ease(bank-2,bank+3,valley));
            float riverbed = Mathf.Lerp(bankH,rise,Ease(bank+1,bank+28,valley));
            // Preserve both shoulders where the river comes close to the camber.
            rise = Mathf.Lerp(rise,riverbed,Ease(1,11,grading));
            float join = valley<20 ? -3.7f : .25f*Ease(6,6.55f,d);
            float rim = Mathf.Min(856-x,256-Mathf.Abs(z));
            return Mathf.Lerp(-.05f, Mathf.Lerp(join,rise,seam),Ease(0,36,rim));
        }

        public float Height(float x, float z)
        {
            if (x < 344) return .25f * Ease(6,6.55f,Mathf.Abs(z));
            if(x>=CanyonRoute.Seam) return CoastHeight(x,z);
            float px = Mathf.Clamp(x-344,0,511.999f), pz = Mathf.Clamp(256-z,0,511.999f);
            int i=(int)px, j=(int)pz;
            return Origin.y+64*Mathf.Lerp(Mathf.Lerp(heights[j,i],heights[j,i+1],px-i),
                Mathf.Lerp(heights[j+1,i],heights[j+1,i+1],px-i),pz-j);
        }

        public TownGround Surface(double px, double pz)
        {
            float x=(float)px, z=(float)pz;
            if (x>=CanyonRoute.Start)
            {
                double level=CanyonRoute.Span(x) && Math.Abs(z-CanyonRoute.Z(x))<=CanyonRoute.Rail ?
                    CanyonRoute.Y(x) : Height(x,z);
                return new TownGround(level,CanyonRoute.Road(x,z)?"road":level<-1.1?"water":"grass");
            }
            float h=Height(x,z);
            bool road = (x<=EndX && Mathf.Abs(z-Center(x))<=6) ||
                        (x-EndX)*(x-EndX)+(z+9)*(z+9)<=EndRadius*EndRadius;
            return new TownGround(h, road ? "road" : h < -1.1f ? "water" : "grass");
        }

        public void Build(TownBuilder town)
        {
            layer = new TerrainLayer { name="Valley felt", diffuseTexture=Texture2D.whiteTexture };
            Data.terrainLayers = new[] { layer };
            var go = new GameObject("East Valley | Terrain");
            go.transform.position = Origin;
            terrain = go.AddComponent<Terrain>();
            terrain.terrainData = Data;
            terrain.drawInstanced = false;
            terrain.heightmapPixelError = 1;
            terrain.basemapDistance = 1200;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            material = new Material(Resources.Load<Shader>("ValleyLandscape"));
            terrain.materialTemplate = material;
            terrain.Flush();
            BuildCoast();
            art = new ValleyArt(this,town,material);
        }

        public void Draw(Material plush, bool visible, float seconds=0, bool beaconOn=false)
        {
            if (coast.enabled != visible) coast.enabled=visible;
            if (terrain.enabled != visible) terrain.enabled = visible;
            if (visible) art.Draw(plush,seconds,beaconOn); else art.Hide();
        }

        internal static void Free(UnityEngine.Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(asset);
            else UnityEngine.Object.DestroyImmediate(asset);
        }
        public void Dispose()
        {
            layout.EastGround = null;
            layout.EastRoad = layout.EastRiver = null;
            layout.EastEnd = 0;
            art?.Dispose();
            if (terrain != null) Free(terrain.gameObject);
            if(coast!=null) Free(coast.gameObject);
            Free(CoastData); Free(CoastMaterial);
            Free(Data); Free(material); Free(layer);
        }
    }
}
