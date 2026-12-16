using System;
using UnityEngine;
using WackyTown.Town;
using static WackyTown.Town.WestRoute;

namespace WackyTown.Game
{
    public sealed class WestPass : IDisposable
    {
        public static readonly Vector3 Origin=new Vector3(-1368,-8,-512);
        const int Size=1024;
        readonly TownLayout layout;
        public TerrainData Data { get; private set; }
        readonly float[,] grid=new float[Size+1,Size+1];
        Terrain terrain;
        Material surface;
        TerrainLayer layer;
        WestArt art;

        public WestPass(TownLayout town)
        {
            layout=town;
            Data=new TerrainData {name="West Pass | Pine Falls",heightmapResolution=Size+1};
            Data.size=new Vector3(Size,184,Size);
            for(int i=0;i<=Size;i++)
            {
                int u=1368-i;
                float road=(float)Grade(u),z0=(float)Center(u);
                float west=Smooth(344,392,u);
                float village=Smooth(978,1042,u)*(1-Smooth(1278,1348,u));
                int gorge=u<800?HighSpan:LowSpan;
                float gap=Mathf.Abs(u-gorge);
                for(int j=0;j<=Size;j++)
                {
                    float z=512-j,d=Mathf.Abs(z-z0);
                    float n=Mathf.PerlinNoise(.011f*u+17,.014f*z+10);
                    float rock=Mathf.PerlinNoise(u*.044f+24,z*.047f+36);
                    float hill=18+98*n+13*rock+17*Mathf.Sin(u*.037f+z*.021f);
                    float h=road+Smooth(9,118,d)*hill;
                    float notch=Smooth(8,32,d)*(1-Smooth(32,97,d));
                    h+=notch*(7+18*n+6*rock);
                    float ridge=Mathf.Min(Mathf.Abs(u-480),Mathf.Abs(u-815));
                    h+=Smooth(8,24,d)*(1-Smooth(30,51,ridge))*(1-Smooth(44,94,d))*42;
                    h=Mathf.Lerp(h,road,village*(1-Smooth(99,176,Mathf.Abs(z))));
                    h+=Smooth(1280,1355,u)*41;
                    h=Mathf.Lerp(Mathf.Abs(z-90)<20?-3f:road+.25f*Smooth(6,7,d),h,west);
                    // A real void under each trestle. Only its private deck collider supports wheels.
                    if(gap<30)
                    {
                        float fallSide=gorge==HighSpan?-1:1;
                        float bank=1-Smooth(39,46,fallSide*(z-z0));
                        float channel=(1-Smooth(18,29,gap))*bank*(1-Smooth(74,138,d));
                        h=Mathf.Lerp(h,-3.6f,channel);
                    }
                    h=Mathf.Lerp(-.05f,h,Smooth(0,58,Mathf.Min(1368-u,512-Mathf.Abs(z))));
                    grid[j,i]=Mathf.Clamp01((h-Origin.y)/184);
                }
            }
            Data.SetHeights(0,0,grid);
            town.WestGround=Surface;
        }

        static float Smooth(float a,float b,float x)
        {
            float f=Mathf.Clamp01((x-a)/(b-a));
            return f*f*(3-2*f);
        }

        public float Height(double u,double z)
        {
            if(u<344) return .25f*Smooth(6,7,(float)Math.Abs(z));
            float i=Mathf.Clamp(1368-(float)u,0,1023.999f), j=Mathf.Clamp(512-(float)z,0,1023.999f);
            int x=(int)i,y=(int)j;
            return Origin.y+184*Mathf.Lerp(Mathf.Lerp(grid[y,x],grid[y,x+1],i-x),
                Mathf.Lerp(grid[y+1,x],grid[y+1,x+1],i-x),j-y);
        }

        TownGround Surface(double x,double z)
        {
            double u=-x;
            bool onSpan=Bridge(u) && Math.Abs(z-Center(u))<=Rail;
            double h=onSpan?Grade(u):Height(u,z);
            return new TownGround(h,Street(u,z)?"road":h < -1.1?"water":"grass");
        }

        public void Build(TownBuilder builder)
        {
            layer=new TerrainLayer {name="Alpine wool",diffuseTexture=Texture2D.whiteTexture};
            Data.terrainLayers=new[]{layer};
            var go=new GameObject("West Pass | Alpine terrain");
            go.transform.position=Origin;
            terrain=go.AddComponent<Terrain>();
            terrain.terrainData=Data;
            terrain.drawInstanced=false;
            terrain.heightmapPixelError=1;
            terrain.basemapDistance=2100;
            terrain.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            surface=new Material(Resources.Load<Shader>("ValleyLandscape"));
            surface.SetFloat("_Alpine",1);
            terrain.materialTemplate=surface;
            terrain.Flush();
            art=new WestArt(this,builder,surface);
        }

        public void Draw(Material plush,bool visible)
        {
            if(terrain.enabled!=visible) terrain.enabled=visible;
            art.Draw(plush,visible);
        }

        public void Dispose()
        {
            layout.WestGround=null;
            art?.Dispose();
            if(terrain!=null) EastValley.Free(terrain.gameObject);
            EastValley.Free(surface);
            EastValley.Free(layer);
            EastValley.Free(Data);
        }
    }
}
