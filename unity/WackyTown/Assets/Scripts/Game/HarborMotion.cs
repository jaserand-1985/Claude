using UnityEngine;
using WackyTown.Plush;

namespace WackyTown.Game
{
    // All boat poses are in Unity world space. Sails face local +X.
    public static class HarborMotion
    {
        public const int Sailing=25, Count=30;
        public static float Height(float x,float z,float t) =>
            .19f*Mathf.Sin(.217f*x+.117f*z-t*1.34f)+.105f*Mathf.Sin(-.098f*x+.31f*z-t*1.67f);

        public static Vector3 Beam(float t)
        {
            float a=t*Mathf.PI/6;
            return new Vector3(Mathf.Cos(a),-.195f,Mathf.Sin(a)).normalized;
        }

        public static Matrix4x4 Pose(int index,float t)
        {
            float x,z,yaw;
            bool tied=index>=Sailing;
            if(tied)
            {
                x=1610+31*(index-Sailing)+.41f*Mathf.Sin(t*.51f+index);
                z=-117+.78f*Mathf.Cos(t*.42f+index);
                yaw=90+6*Mathf.Sin(index+t*.29f);
            }
            else
            {
                // Closed, separated lanes leave the piers and headland clear.
                int lane=index<10?0:index<16?1:2;
                int first=lane==0?0:lane==1?10:16;
                int n=lane==0?10:lane==1?6:9;
                float speed=lane==0?.044f:lane==1?-.052f:.061f;
                float a=2*Mathf.PI*(index-first+.31f)/n+t*speed;
                float rx=lane==0?64:lane==1?33:119;
                float rz=lane==0?169:lane==1?132:43;
                x=(lane==2?1666:1896)+rx*Mathf.Cos(a);
                z=(lane==2?-191:0)+rz*Mathf.Sin(a);
                yaw=Mathf.Atan2(-rz*Mathf.Cos(a)*speed,-rx*Mathf.Sin(a)*speed)*Mathf.Rad2Deg;
            }
            var turn=Quaternion.Euler(0,yaw,0);
            Vector3 bow=turn*Vector3.right*4;
            float pitch=7.1f*(Height(x+bow.x,z+bow.z,t)-Height(x-bow.x,z-bow.z,t));
            float roll=(tied?2.5f:4.5f)*Mathf.Sin(t*1.34f+index*4.1f)+1.3f*Mathf.Sin(t*.53f);
            float size=tied?.83f:.76f+.09f*(index%5);
            return Matrix4x4.TRS(new Vector3(x,-1.5f+Height(x,z,t),z),
                turn*Quaternion.Euler(roll,0,pitch),Vector3.one*size);
        }
    }

    internal sealed partial class ValleyArt
    {
        readonly Mesh[] boats=new Mesh[6];
        Material beamMaterial;
        Mesh beamMesh;

        void WaterGrid(int x0,int x1,int z0,int z1,int step,PlushStyle water)
        {
            int stride=(x1-x0)/step+1;
            double[] up={0,1,0};
            for(int z=z0;z<=z1;z+=step)
            for(int x=x0;x<=x1;x+=step)
            {
                int v=b.AddVertex(new double[]{x,-1.5,z},up,x,z,0,0,water);
                if(x==x0 || z==z0) continue;
                b.Idx.Add(v-stride-1); b.Idx.Add(v-1); b.Idx.Add(v);
                b.Idx.Add(v-stride-1); b.Idx.Add(v); b.Idx.Add(v-stride);
            }
        }

        void Harbor()
        {
            var ocean=PlushStyle.Make("#138faa",FabKind.Satin,PatKind.Water,new double[]{0,0,0,1},SeamKind.None);
            // Shared edge at x=1790. Four-metre grid instead of two enormous triangles.
            WaterGrid(1790,2430,-502,650,4,ocean);
            WaterGrid(1442,1790,86,650,4,ocean);
            Bake("Sunset Cove | tidal swell");
            for(int i=0;i<boats.Length;i++)
            {
                BoatModel(i%3==0?Coral:i%3==1?Sea:Gold,i<3);
                boats[i]=TownFrame.ToMesh(b,"Cove sailboat "+i);
                b=new PlushBuilder();
            }
            beamMesh=BeaconCone();
            beamMaterial=new Material(Resources.Load<Shader>("HarborBeam"));
        }

        void BoatModel(string stripe,bool underway)
        {
            Ball(0,.18,0,7.6,1.53,2.49,stripe,20);
            Box(0,1.12,0,11.5,.69,3.86,Ivory);
            Box(-2.46,1.77,0,3.8,1.19,2.84,Timber);
            Box(-2.46,2.4,0,4.18,.29,3.12,Ivory);
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<3;i++) Ball(-3.76+i*1.29,1.83,side*1.45,.33,.32,.09,Dark);
            Post(0,1,0,.145,16.8,Timber);
            Beam(-5.4,3.19,0,0,3.19,0,.17,Timber);
            // Curved, double-sided panels with a coloured hem.
            for(int s=-1;s<=1;s+=2)
            {
                double high=s<0?13.9:10.65;
                double[] Point(double v,double u) => new[]{s*(.22+(1-.98*v)*6.18*u),
                    3.26+v*high,.96*System.Math.Sin(Pi*u)*(1-v)};
                for(int j=0;j<10;j++)
                for(int k=0;k<6;k++)
                {
                    double a=j*.1,c=a+.1,l=k/6.0,r=(k+1)/6.0;
                    var p=new[]{Point(a,l),Point(c,l),Point(c,r),Point(a,r)};
                    var dye=Cloth((s>0)^(j==1 || j==7)?stripe:Ivory);
                    b.Quad(new QuadOpts {Pts=p,Style=dye,Panel=new double[]{1,1.35}});
                    System.Array.Reverse(p);
                    b.Quad(new QuadOpts {Pts=p,Style=dye,Panel=new double[]{1,1.35}});
                }
            }
            Box(-1.01,17.11,0,2,.88,.12,stripe);
            if(!underway) return;
            for(int s=-1;s<=1;s+=2)
                for(int k=0;k<14;k++)
                {
                    double a=.18+.13*System.Math.Cos(2.33*k);
                    Ball(5-k*1.12,.01,s*(2.02+.20*k),.84,a+.09,.24+a,k%3==0?Ivory:"#7ee1df",7);
                }
        }

        void DrawHarbor(Material plush,Camera cam,float t,bool night,float end)
        {
            if(cam==null) return;
            Vector3 eye=cam.transform.position;
            if(eye.x<1440-end) return;
            float reach=Mathf.Min(510,end);
            for(int i=0;i<HarborMotion.Count;i++)
            {
                var pose=HarborMotion.Pose(i,t);
                Vector3 at=pose.GetColumn(3);
                if((eye-at).sqrMagnitude>reach*reach) continue;
                Graphics.DrawMesh(boats[i%3+(i<HarborMotion.Sailing?0:3)],pose,plush,0);
            }
            if(night)
            {
                var at=new Vector3(1800,35,0);
                Graphics.DrawMesh(beamMesh,Matrix4x4.TRS(at,Quaternion.LookRotation(HarborMotion.Beam(t)),Vector3.one),
                    beamMaterial,0,null,0,null,UnityEngine.Rendering.ShadowCastingMode.Off,false);
            }
        }

        void ReleaseHarbor()
        {
            foreach(var m in boats) EastValley.Free(m);
            EastValley.Free(beamMesh);
            EastValley.Free(beamMaterial);
        }
    }
}
