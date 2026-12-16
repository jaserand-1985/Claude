using UnityEngine;

namespace WackyTown.Game
{
    // Per-draw scaling for the opaque felt particles. Never change a particle's simulated
    // size or lifetime. Use the banked camera frame, with positive Z pointing forward.
    public readonly struct Windshield
    {
        readonly Matrix4x4 toSeat;
        readonly float tanX,tanY;

        public Windshield(Matrix4x4 worldToSeat,float verticalFov,float aspect)
        {
            toSeat=worldToSeat;
            tanY=Mathf.Tan(verticalFov*Mathf.Deg2Rad*.5f);
            tanX=tanY*aspect;
        }

        static float Ramp(float a,float b,float x) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));

        public float Factor(Vector3 world,float diameter)
        {
            Vector3 eye=toSeat.MultiplyPoint3x4(world);
            float radius=.5f*diameter;
            // The two mirrors share a narrower rear camera. Keep the trails
            // but limit close stars to about 7% of the reflected image height.
            if(eye.z<0)
            {
                float back=-eye.z-radius;
                if(back<=.25f) return 0;
                float size=Mathf.Min(1,.05f*back/Mathf.Max(.0001f,diameter));
                return Ramp(.25f,.85f,back)*Mathf.Lerp(size,1,Ramp(5,10,back));
            }
            float near=eye.z-radius;
            if(near<=1.5f) return 0;
            if(near>=24) return 1;

            // Test the closest edge of the whole particle against the clear area,
            // not just its centre. Keep the outer third available for peripheral cues.
            float far=eye.z+radius;
            float x=(Mathf.Abs(eye.x)-radius)/(far*tanX);
            float y=(Mathf.Abs(eye.y)-radius)/(far*tanY);
            float edge=Mathf.Max(Ramp(.64f,.92f,x),Ramp(.58f,.91f,y));
            float peripheral=Ramp(1.5f,4.5f,near)*edge;
            float distance=Ramp(10,22,near);
            // A nearby scrap can be huge in perspective. Limit its apparent size
            // to 3% of screen height, then blend back to full size further ahead.
            float cap=Mathf.Min(1,.06f*tanY*near/Mathf.Max(.0001f,diameter));
            cap=Mathf.Lerp(cap,1,Ramp(14,24,near));
            return Mathf.Max(peripheral,distance)*cap;
        }
    }
}
