using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WackyTown.Game
{
    // The two panes share a rear view. Overlap shows a car directly behind in both.
    public static class MirrorView
    {
        public static float SampleX(bool left,float across) => (left?1f:.56f)-.56f*across;
        public static int Height(string tier) => tier=="high"?192:tier=="medium"?144:96;
        public static int Rate(string tier) => tier=="high"?30:tier=="medium"?20:12;
        public static Quaternion Facing(Quaternion seat) => seat*Quaternion.Euler(0,180,0)*Quaternion.Euler(8,0,0);
    }

    internal sealed class RearMirrors : IDisposable
    {
        public const float X=7.49f,Y=-.964f;
        readonly Camera rear;
        readonly Material glass;
        readonly Mesh panes;
        RenderTexture target;
        double nextUpdate;
        string tier;

        public RearMirrors(string type)
        {
            var go=new GameObject("Side mirrors | "+type);
            rear=go.AddComponent<Camera>();
            rear.enabled=false;
            rear.clearFlags=CameraClearFlags.SolidColor;
            rear.fieldOfView=39;
            rear.nearClipPlane=.28f;
            rear.allowHDR=false;
            rear.allowMSAA=false;
            rear.allowDynamicResolution=false;
            var extra=go.AddComponent<UniversalAdditionalCameraData>();
            extra.renderPostProcessing=false;
            extra.renderShadows=false;
            extra.requiresColorOption=CameraOverrideOption.Off;
            extra.requiresDepthOption=CameraOverrideOption.Off;

            glass=new Material(Resources.Load<Shader>("RearGlass"));
            glass.SetFloat("_Round",type=="jumper"?.41f:type=="sundae"?.33f:type=="hotdog"?.22f:.13f);
            panes=MakePanes();
            Resize(ScenicGraphics.ActiveTier??ScenicGraphics.Tier);
        }

        void Resize(string quality)
        {
            tier=quality;
            int h=MirrorView.Height(tier);
            var old=target;
            target=new RenderTexture(h*7/2,h,24,RenderTextureFormat.ARGB32) {
                name="Rear panorama",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
                useMipMap=false,antiAliasing=1 };
            target.Create();
            rear.targetTexture=target;
            rear.aspect=3.5f;
            glass.mainTexture=target;
            nextUpdate=0;
            EastValley.Free(old);
        }

        static Mesh MakePanes()
        {
            var pos=new Vector3[8];
            var uv=new Vector2[8];
            var sample=new Vector2[8];
            for(int i=0;i<8;i++)
            {
                bool left=i<4;
                float u=i%2,v=(i/2)%2;
                pos[i]=new Vector3((left?-X:X)+(u-.5f)*2.22f,Y+(v-.5f)*1.048f,8.28f);
                uv[i]=new Vector2(u,v);
                sample[i]=new Vector2(MirrorView.SampleX(left,u),v);
            }
            return new Mesh {name="Side mirror glass",vertices=pos,uv=uv,uv2=sample,
                triangles=new[]{0,2,1,1,2,3,4,6,5,5,6,7}};
        }

        public void Draw(Camera seat,Matrix4x4 frame)
        {
            if(ScenicGraphics.ActiveTier!=null && tier!=ScenicGraphics.ActiveTier) Resize(ScenicGraphics.ActiveTier);
            double now=Time.unscaledTimeAsDouble;
            if(!target.IsCreated()) { target.Create(); nextUpdate=0; }
            bool refresh=now>=nextUpdate;
            if(refresh)
            {
                rear.transform.SetPositionAndRotation(seat.transform.position,MirrorView.Facing(seat.transform.rotation));
                rear.depth=seat.depth-5;
                rear.backgroundColor=seat.backgroundColor;
                rear.farClipPlane=seat.farClipPlane;
                rear.cullingMask=seat.cullingMask;
                nextUpdate=now+1.0/MirrorView.Rate(tier);
            }
            if(rear.enabled!=refresh) rear.enabled=refresh;
            Graphics.DrawMesh(panes,frame,glass,0,seat,0,null,ShadowCastingMode.Off,false);
        }

        public void Dispose()
        {
            rear.enabled=false;
            rear.targetTexture=null;
            EastValley.Free(rear.gameObject);
            EastValley.Free(glass);
            EastValley.Free(target);
            EastValley.Free(panes);
        }
    }
}
