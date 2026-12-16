using UnityEngine;

namespace WackyTown.Game
{
    // Bake soft contact shadows once in the ground plane, including objects beyond the sun shadow cascades.
    public sealed class SceneryShade
    {
        const int Size=1024;
        readonly byte[] pixels = new byte[Size*Size];
        readonly float scale, originX, originZ;

        public SceneryShade(float x,float z,float width)
        {
            originX=x;
            originZ=z;
            scale=Size/width;
            System.Array.Fill(pixels,(byte)255);
        }

        public void Stamp(double x,double z,double rx,double rz,double amount)
        {
            float u=((float)x-originX)*scale-.5f, v=((float)z-originZ)*scale-.5f;
            float a=Mathf.Max(1.3f,(float)rx*scale), c=Mathf.Max(1.3f,(float)rz*scale);
            int top=Mathf.Min(Size-1,(int)(v+c)), right=Mathf.Min(Size-1,(int)(u+a));
            for(int j=Mathf.Max(0,(int)(v-c));j<=top;j++)
            {
                float dy=(j-v)/c;
                for(int i=Mathf.Max(0,(int)(u-a));i<=right;i++)
                {
                    float dx=(i-u)/a;
                    float f=1-dx*dx-dy*dy;
                    if(f<=0) continue;
                    int k=j*Size+i;
                    int occlusion=(int)(255*amount*f*f);
                    pixels[k]=(byte)Mathf.Min(pixels[k],Mathf.Max(66,255-occlusion));
                }
            }
        }

        public Texture2D Bake(Material mat)
        {
            var t = new Texture2D(Size,Size,TextureFormat.R8,true,true) {
                name="Scenery contact shadows", wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear };
            t.SetPixelData(pixels,0);
            t.Apply(true,true);
            mat.SetTexture("_SceneryShade",t);
            mat.SetVector("_ShadeFrame", new Vector4(originX,originZ,scale/Size,1));
            return t;
        }
    }
}
