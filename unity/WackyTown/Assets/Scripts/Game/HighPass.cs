using System;
using UnityEngine;
using WackyTown.Town;
using static WackyTown.Town.HighRoute;

namespace WackyTown.Game
{
    public sealed class HighPass : IDisposable
    {
        const int N=1024, TileCount=(End-Start)/2048;
        readonly TownLayout layout;
        public readonly TerrainData[] Tiles=new TerrainData[TileCount];
        readonly Terrain[] land=new Terrain[TileCount];
        TerrainLayer layer;
        Material surface;
        HighArt art;
        public static Vector3 Origin(int i)=>new Vector3(-344,0,Start+2048*i);
        static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        public HighPass(TownLayout town)
        {
            layout=town;
            var grid=new float[N+1,N+1];
            for(int tile=0;tile<TileCount;tile++)
            {
                var data=Tiles[tile]=new TerrainData {name="Skyline Pass "+tile,heightmapResolution=N+1};
                data.size=new Vector3(688,768,2048);
                for(int j=0;j<=N;j++)
                {
                    int s=Start+tile*2048+2*j;
                    float center=(float)X(s),grade=(float)Y(s),bore=0,cut=0;
                    foreach(int c in Tunnels) bore=Mathf.Max(bore,1-Ease(22,100,Math.Abs(s-c)));
                    foreach(int c in Bridges) cut=Mathf.Max(cut,1-Ease(16,Half(c)-2,Math.Abs(s-c)));
                    float townFlat=1-Ease(120,200,Math.Min(Math.Abs(s-Juniper),Math.Abs(s-Summit)));
                    float widen=townFlat;
                    for(int i=0;i<=N;i++)
                    {
                        float x=-344+i*(688f/N),d=Math.Abs(x-center);
                        float n=Mathf.PerlinNoise(12+x*.007f,s*.006f)+.28f*Mathf.PerlinNoise(52+x*.027f,s*.021f);
                        float t=Ease(11,86,d),ridge=Ease(150,348,Math.Abs(x));
                        float wall=Ease(11,65,d)*ridge*(68+169*n)+bore*Ease(9,32,d)*(70+58*n);
                        float valley=(x<center?.53f:.28f)*Mathf.Min(grade,240)*Ease(18,144,d);
                        float h=grade+(t*(42*n-14)-valley+wall)*Ease(0,52,s-Start);
                        h=Mathf.Lerp(h,grade,widen*(1-Ease(120,180,d)));
                        h=Mathf.Lerp(h,Mathf.Max(2,grade*.29f+5*n),cut*(1-Ease(60,190,d)));
                        // A glacial valley opens down the left of the ascent. Keep grade at the wheel paths.
                        float floor=Ease(1230,1690,s)*(1-Ease(3390,3490,s))*
                            (1-Ease(-160,-68,x))*Ease(-304,-188,x)*Ease(11,64,d);
                        h=Mathf.Lerp(h,46+46*n+18*Mathf.Sin(s*.008f),floor);
                        float spur=Ease(3474,3488,s)*(1-Ease(3556,3592,s))*Ease(-222,-174,x)*(1-Ease(104,150,x));
                        h=Mathf.Lerp(h,422,spur);
                        // Beyond Summit, keep the road bed clear and open the east side of the bridge onto the village.
                        if(s>=NoelStart)
                        {
                            float basin=Ease(4830,4930,s)*(1-Ease(5230,5420,s))*
                                Ease(-285,-185,x)*(1-Ease(215,333,x));
                            float shore=Mathf.Sqrt(Mathf.Pow((x-64)/147,2)+Mathf.Pow((s-4980)/67,2));
                            float shelf=402-15*(1-Ease(5030,5100,s))+
                                Ease(1,1.28f,shore)*(1-Ease(5040,5095,s))*(1+3*n);
                            float clear=Ease(12,82,d);
                            h=Mathf.Lerp(h,shelf,basin*Mathf.Max(clear,cut));
                            h=Mathf.Lerp(h,grade,(1-clear)*(1-cut));
                            if(s>=5700)
                            {
                                float square=Ease(5700,5770,s)*(1-Ease(Finish,Finish+55,s));
                                h=Mathf.Lerp(h,grade,square*(1-Ease(52,104,d)));
                                h+=Ease(Finish+12,End,s)*(57+145*n);
                            }
                            // The village has its own level shelf. Blend the outer slopes, never the wheel paths.
                            if(s>=5070 && s<=5870 && x>=-45)
                            {
                                float village=Ease(5070,5100,s)*(1-Ease(5265,5335,s))*Ease(-45,0,x)*(1-Ease(250,330,x));
                                float bend=Ease(5130,5180,s)*(1-Ease(5832,5870,s))*
                                    (1-Ease(16,69,Math.Abs(x-(float)MarketRoad.Lane(s))));
                                float junction=Ease(5735,5794,s)*(1-Ease(5832,5870,s))*
                                    Ease(84,104,x)*(1-Ease(249,303,x));
                                h=Mathf.Lerp(h,(float)MarketRoad.Level,Math.Max(village,Math.Max(bend,junction)));
                            }
                        }
                        grid[j,i]=Mathf.Clamp(h,0,760)/768;
                    }
                }
                data.SetHeights(0,0,grid);
            }
            layout.HighGround=Surface;
        }
        public float Height(double x,double s)
        {
            int i=Math.Max(0,Math.Min(TileCount-1,(int)((s-Start)/2048)));
            return Tiles[i].GetInterpolatedHeight(Mathf.Clamp01(((float)x+344)/688),Mathf.Clamp01(((float)s-Origin(i).z)/2048));
        }
        TownGround Surface(double x,double z)
        {
            double s=-z;
            double h=s<Start?0:Bridge(s)&&Math.Abs(x-X(s))<=Rail?Y(s):Height(x,s);
            return new TownGround(h,Road(x,s)?"road":"grass");
        }
        public void Build(TownBuilder builder)
        {
            layer=new TerrainLayer{name="Highland",diffuseTexture=Texture2D.whiteTexture};
            surface=new Material(Resources.Load<Shader>("ValleyLandscape"));
            surface.SetFloat("_Alpine",2);
            for(int i=0;i<TileCount;i++)
            {
                Tiles[i].terrainLayers=new[]{layer};
                var go=new GameObject(Tiles[i].name);
                go.transform.position=Origin(i);
                var terrain=land[i]=go.AddComponent<Terrain>();
                terrain.terrainData=Tiles[i];
                terrain.drawInstanced=false;
                terrain.heightmapPixelError=1;
                terrain.basemapDistance=4800;
                terrain.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                terrain.materialTemplate=surface;
                terrain.Flush();
            }
            for(int i=0;i<TileCount;i++)
                land[i].SetNeighbors(null,i+1<TileCount?land[i+1]:null,null,i>0?land[i-1]:null);
            art=new HighArt(this,builder);
        }
        public void Draw(Material plush,bool visible,float seconds=0,float north=0)
        {
            foreach(var t in land) if(t.enabled!=visible) t.enabled=visible;
            art.Draw(plush,visible,seconds,north);
        }
        public void Dispose()
        {
            layout.HighGround=null;
            art?.Dispose();
            foreach(var t in land) if(t!=null) EastValley.Free(t.gameObject);
            foreach(var tile in Tiles) EastValley.Free(tile);
            EastValley.Free(surface);
            EastValley.Free(layer);
        }
    }
}
