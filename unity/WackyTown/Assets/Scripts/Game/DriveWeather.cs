using UnityEngine;
using WackyTown.Town;

namespace WackyTown.Game
{
    public static class DriveWeather
    {
        // 12 minutes of active play per day. Weather has its own clock.
        public static float Day(float seconds)=>Mathf.Repeat(seconds,720)/720;
        public static float Storm(float seconds)
        {
            float t=Mathf.Repeat(seconds,293);
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(65,105,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(172,214,t)));
        }
        public static float Snow(float height)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(198,290,height));
        public static bool InTunnel(float x,float north)
        {
            if(north>=344 && Mathf.Abs(x)<=344)
                return HighRoute.Tunnel(north)&&System.Math.Abs(x-HighRoute.X(north))<10;
            if(x< -344) return WestRoute.Tunnel(-x)&&System.Math.Abs(north+WestRoute.Center(-x))<10;
            return x>=612 && CanyonRoute.Bore(x)&&System.Math.Abs(north+CanyonRoute.Z(x))<10;
        }
        public static float Grip(float water,float height)=>Mathf.Lerp(1,Mathf.Lerp(.79f,.58f,Snow(height)),Mathf.Clamp01(water));
    }

    internal sealed class WeatherParticles : System.IDisposable
    {
        readonly ParticleSystem rain,snow;
        readonly Material material;
        Vector3 last;
        bool hidden=true;
        public WeatherParticles()
        {
            material=new Material(Resources.Load<Shader>("WeatherFlakes"));
            rain=Make("Rain",false);
            snow=Make("Snow",true);
        }
        ParticleSystem Make(string name,bool flakes)
        {
            var go=new GameObject(name);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=flakes?2100:3200;
            main.startLifetime=flakes?3.6f:.79f;
            main.startSpeed=0;
            main.startSize3D=true;
            main.startSizeX=flakes?new ParticleSystem.MinMaxCurve(.043f,.115f):new ParticleSystem.MinMaxCurve(.019f,.032f);
            main.startSizeY=flakes?new ParticleSystem.MinMaxCurve(.046f,.11f):new ParticleSystem.MinMaxCurve(.36f,.67f);
            main.startSizeZ=.04f;
            main.startColor=flakes?new Color(.93f,.97f,1,.92f):new Color(.7f,.83f,1,.52f);
            var emission=ps.emission;
            emission.enabled=true;
            emission.rateOverTime=0;
            var shape=ps.shape;
            shape.enabled=true;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(36,15,39);
            var velocity=ps.velocityOverLifetime;
            velocity.enabled=true;
            velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=flakes?1.1f:4f;
            velocity.y=flakes?-3.1f:-23f;
            velocity.z=flakes?.15f:1;
            if(flakes)
            {
                var noise=ps.noise;
                noise.enabled=true;
                noise.quality=ParticleSystemNoiseQuality.Low;
                noise.strength=.72f;
                noise.frequency=.37f;
                noise.scrollSpeed=.44f;
            }
            var r=ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=material;
            r.renderMode=ParticleSystemRenderMode.Billboard;
            r.maxParticleSize=flakes?.014f:.065f;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            return ps;
        }
        public void Frame(Camera cam,float strength,float ice,bool paused,bool low)
        {
            Vector3 p=cam.transform.position;
            if(strength<.015f)
            {
                if(!hidden){rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);snow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
                hidden=true;
                return;
            }
            Vector3 ahead=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
            Vector3 center=p+ahead*13+Vector3.up*5;
            if((last-p).sqrMagnitude>45*45){rain.Clear();snow.Clear();}
            last=p;
            hidden=false;
            float rate=strength*(low?.42f:1);
            Set(rain,center,(1-ice)*rate*3900,paused);
            Set(snow,center,ice*rate*570,paused);
        }
        static void Set(ParticleSystem ps,Vector3 center,float rate,bool paused)
        {
            ps.transform.position=center;
            var e=ps.emission;
            e.rateOverTime=rate;
            if(paused){if(ps.isPlaying) ps.Pause();return;}
            if(rate>.01f && !ps.isPlaying) ps.Play();
            else if(rate<=.01f && ps.isPlaying) ps.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        }
        public void Dispose()
        {
            if(rain!=null) EastValley.Free(rain.gameObject);
            if(snow!=null) EastValley.Free(snow.gameObject);
            EastValley.Free(material);
        }
    }
}
