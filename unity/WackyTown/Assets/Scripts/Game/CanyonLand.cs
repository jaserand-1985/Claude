using UnityEngine;
using WackyTown.Town;
using static WackyTown.Town.CanyonRoute;

namespace WackyTown.Game
{
    public sealed partial class EastValley
    {
        public static readonly Vector3 CoastOrigin=new Vector3(Seam,-8,-512);
        public TerrainData CoastData {get; private set;}
        internal Material CoastMaterial {get; private set;}
        readonly float[,] coastGrid=new float[1025,1025];
        Terrain coast;

        // Both tiles sample this function at x=856, including the road shoulders.
        static float CanyonHeight(float x,float z,Vector2 road)
        {
            float d=Mathf.Abs(z-road.y), q=Mathf.Abs(z);
            float n=Mathf.PerlinNoise(x*.013f+11,z*.016f+31);
            float w=Mathf.PerlinNoise(x*.037f+21,z*.034f+9);
            float upland=road.x+6+54*n+10*w+23*Mathf.Sin(.021f*x+.016f*z);
            float terrace=Mathf.Floor(upland/13);
            float mesa=terrace*13+13*Ease(.17f,.74f,upland/13-terrace);
            float hill=Mathf.Lerp(road.x,Mathf.Lerp(upland,mesa,.24f),Ease(10,39+48*w,d));
            float ridge=Mathf.Min(Mathf.Abs(x-785),Mathf.Abs(x-1195));
            hill+=Ease(8,20,d)*(1-Ease(29,54,ridge))*(1-Ease(42,94,d))*54;
            float cut=x<1140?Sky:Arch, width=cut==Sky?56:48;
            float gap=Mathf.Abs(x-cut+Mathf.Sin(z*.025f)*Ease(13,70,d)*24);
            hill=Mathf.Lerp(hill,-4,(1-Ease(width-18,width-3,gap))*(1-Ease(205,315,d)));
            // The outer headland subsides to a sandy shelf with a flat town grid.
            float bay=Ease(1380,1570,x)*Ease(12,66,z-road.y);
            hill=Mathf.Lerp(hill,2.7f,bay);
            hill=Mathf.Lerp(hill,road.x,Ease(1480,1576,x)*(1-Ease(89,164,q)));
            float sea=Mathf.Max(Ease(1789,1822,x),Ease(85,122,z)*Ease(1435,1525,x));
            hill=Mathf.Lerp(hill,-4,sea);
            return Mathf.Clamp(hill,-5,166);
        }

        void MakeCoast()
        {
            CoastData=new TerrainData{name="Sunset Cove and Ribbon Canyon",heightmapResolution=1025};
            CoastData.size=new Vector3(1024,184,1024);
            for(int i=0;i<=1024;i++)
            {
                float x=Seam+i;
                var road=Section(x);
                for(int j=0;j<=1024;j++)
                    coastGrid[j,i]=(CanyonHeight(x,512-j,road)+8)/184;
            }
            CoastData.SetHeights(0,0,coastGrid);
        }

        float CoastHeight(float x,float z)
        {
            float i=Mathf.Clamp(x-Seam,0,1023.999f),j=Mathf.Clamp(512-z,0,1023.999f);
            int a=(int)i,b=(int)j;
            return -8+184*Mathf.Lerp(Mathf.Lerp(coastGrid[b,a],coastGrid[b,a+1],i-a),
                Mathf.Lerp(coastGrid[b+1,a],coastGrid[b+1,a+1],i-a),j-b);
        }

        void BuildCoast()
        {
            CoastData.terrainLayers=new[]{layer};
            var go=new GameObject("Ribbon Canyon | Sunset Cove");
            go.transform.position=CoastOrigin;
            coast=go.AddComponent<Terrain>();
            coast.terrainData=CoastData;
            coast.heightmapPixelError=1;
            coast.drawInstanced=false;
            coast.basemapDistance=2100;
            coast.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            CoastMaterial=new Material(material);
            coast.materialTemplate=CoastMaterial;
            coast.Flush();
        }
    }
}
