using System;
using UnityEngine;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Game
{
    internal sealed partial class HighArt
    {
        Mesh marketTree,wheel,carriage,sleigh;
        static readonly Vector3 TreeCenter=new Vector3(91,402,5158);
        static readonly Vector3 Hub=new Vector3(80,427,5236);
        const int Seats=12;
        const float Radius=19;
        Mesh MovingPart(string name)
        {
            var mesh=TownFrame.ToMesh(b,"Christmas | "+name);
            b=new PlushBuilder {Far=true};
            return mesh;
        }
        void BuildTree()
        {
            Fir(TreeCenter.x,TreeCenter.y,TreeCenter.z,53,true);
            marketTree=MovingPart("turning tree");
        }
        void MarketStreet()
        {
            foreach(var walk in MarketRoad.Walks)
            {
                double cx=(walk.x0+walk.x1)*.5,s=(walk.s0+walk.s1)*.5;
                Box(cx,402.06,s,walk.x1-walk.x0+1.2,.26,walk.s1-walk.s0+1.2,"#dca97f");
            }
            var path=MarketRoad.Line;
            double[] P(int i,double offset,double height)
            {
                var a=path[Math.Max(0,i-1)]; var c=path[Math.Min(path.Length-1,i+1)];
                double dx=c.x-a.x,ds=c.s-a.s;
                double scale=offset/Math.Sqrt(dx*dx+ds*ds);
                return new[]{path[i].x+ds*scale,MarketRoad.Level+height,-path[i].s+dx*scale};
            }
            const double w=MarketRoad.HalfWidth;
            for(int i=0;i<path.Length-1;i++)
            {
                void Band(double l,double r,double h,string shade)
                    =>Face(P(i,l,h),P(i,r,h),P(i+1,r,h),P(i+1,l,h),shade);
                var p=path[i];
                bool merge=p.s>5182 && p.s<5198 && p.x>141 && p.x<168;
                bool spur=i>path.Length-25;
                Band(-w,w,spur?.205:.18,"#665562");
                if(!merge && !spur)
                {
                    if(i%5<2) Band(-.108,.108,.218,Sun);
                    Band(-w+.2,-w+.37,.214,Cream);
                    Band(w-.37,w-.2,.214,Cream);
                }
                if(i%15==0 && p.s>5240 && p.s<5760)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        var q=P(i,side*7.5,0);
                        Box(q[0],404.7,-q[2],.46,5.5,.46,Berry);
                        for(int k=0;k<4;k++) Box(q[0],403+k*1.16,-q[2],.51,.55,.51,Cream);
                        Ball(q[0],408,-q[2],.85,bulbs[(i/15)%4],true);
                        town.AddCircle(q[0],q[2],.25,408,"post");
                    }
                }
            }
            // Keep directional signs clear of the driving lanes at both ends.
            double center=MarketRoad.Lane(5712);
            Board(center,409.4,5712,19,2.4,"SUMMIT CITY",Pine,"CHRISTMAS MARKET");
            for(int j=-1;j<=1;j+=2)
            {
                double u=center+j*9.0;
                Box(u,405.5,5712,.46,7,.46,Timber);
                town.AddCircle(u,-5712,.24,409,"post");
            }
            Board(148.5,408.7,5198,16,2.15,"SUMMIT CITY  >",Pine);
            for(int side=-1;side<=1;side+=2)
            {
                double px=148.5+7.4*side;
                Box(px,405.5,5198,.38,7,.38,Timber);
                town.AddCircle(px,-5198,.22,409,"post");
            }
            Bake("market lane");
        }
        void BuildFestival()
        {
            MarketStreet();
            // A fixed A-frame supports the two moving rims. Gondolas stay upright in world space.
            for(int side=-1;side<=1;side+=2)
                for(int leg=-1;leg<=1;leg+=2)
                    Beam(Hub.x+leg*6,414.5,Hub.z+side*5.5,1.7,28,1.8,leg*.448,Berry);
            Box(Hub.x,402.4,Hub.z,32,1,15,Timber);
            town.AddBox(Hub.x-16,-Hub.z-7.5,Hub.x+16,-Hub.z+7.5,406,"platform");
            Box(Hub.x,Hub.y,Hub.z,3,3,14,Sun);
            for(int i=-1;i<=1;i+=2) Ball(Hub.x,Hub.y,Hub.z+i*7,2,bulbs[1],true);
            Bake("wheel base");
            for(int i=0;i<Seats;i++)
            {
                double a=i*Math.PI*2/Seats,c=Math.Cos(a),s=Math.Sin(a);
                for(int side=-1;side<=1;side+=2)
                {
                    Beam(c*9.5,s*9.5,2*side,Radius,.4,.42,a,i%2==0?Sun:Mint);
                    double angle=a+Math.PI/Seats,dist=Radius*Math.Cos(Math.PI/Seats);
                    Beam(dist*Math.Cos(angle),dist*Math.Sin(angle),2*side,10,1,.72,angle+Math.PI*.5,Berry);
                    for(int j=0;j<4;j++)
                    {
                        double phase=a+j*Math.PI/24;
                        Ball(18.7*Math.Cos(phase),18.7*Math.Sin(phase),side*2.4,.43,bulbs[(i+j)%4],true);
                    }
                }
                Box(Radius*c,Radius*s,0,.52,.52,4.6,Sun);
            }
            wheel=MovingPart("peppermint wheel");
            Box(0,-2.6,0,4.8,1.55,3.6,Pine);
            Box(0,-.5,0,5,.55,3.8,Berry);
            Lit(0,-1.32,0,4.35,1.18,3.14);
            Box(0,-1.5,0,.27,3,3.34,Sun);
            carriage=MovingPart("lantern car");
            // Toy sleigh with runners, presents, two stitched reindeer and a glowing lead nose.
            for(int d=-1;d<=1;d+=2)
            {
                Box(0,-1,1.6*d,10,.42,.44,Sun);
                Beam(5,-.14,1.6*d,3,.42,.44,.68,Sun);
                Box(-.4,1,1.7*d,8,2.6,.45,Berry);
                Box(-.4,2.35,1.7*d,8,.37,.54,Cream);
                Lit(9,.7,1.12*d,14,.09,.09);
            }
            Box(-.5,.1,0,8,1,3.8,Berry);
            for(int i=0;i<3;i++)
            {
                Box(-3+2.5*i,2.1,0,2.25,3-i*.52,3,i%2==0?Mint:Sun);
                Box(-3+2.5*i,2.1,0,.41,3.1-i*.52,3.1,Cream);
            }
            for(int k=0;k<2;k++)
            {
                int x=10+7*k;
                Ball(x,1,0,1.8,"#bf7240");
                Ball(x+1.65,2.75,0,1.28,"#c99053");
                Ball(x+2.91,2.66,0,.49,bulbs[0],true);
                for(int d=-1;d<=1;d+=2)
                {
                    Ball(x+2.17,3,d*1.07,.21,Iron);
                    Beam(x+1,4.22,d*.67,.36,2.15,.34,.48,Timber);
                    Beam(x+.72,4.62,d*.67,1.65,.27,.3,.63,Timber);
                    for(int l=-1;l<=1;l+=2)
                        Beam(x+1.1*l,-.71,.75*d,.58,2.25,.52,l*.49,Timber);
                }
            }
            sleigh=MovingPart("midnight express");
        }
        void DrawFestival(Material material,float seconds)
        {
            void Draw(Mesh mesh,Vector3 p,Quaternion rot)
                =>Graphics.DrawMesh(mesh,Matrix4x4.TRS(p,rot,Vector3.one),material,0);
            var turn=Quaternion.Euler(0,seconds*9,0);
            Draw(marketTree,TreeCenter-turn*TreeCenter,turn);
            float phase=seconds*12;
            Draw(wheel,Hub,Quaternion.Euler(0,0,phase));
            for(int i=0;i<Seats;i++)
            {
                float a=(phase+i*360f/Seats)*Mathf.Deg2Rad;
                Draw(carriage,Hub+Radius*new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),Quaternion.identity);
            }
            float t=seconds*.205f;
            Draw(sleigh,new Vector3(92+91*Mathf.Sin(t),465+6*Mathf.Sin(t*2),5150+70*Mathf.Cos(t)),
                Quaternion.Euler(0,Mathf.Atan2(70*Mathf.Sin(t),91*Mathf.Cos(t))*Mathf.Rad2Deg,0));
        }
        void ReleaseFestival()
        {
            EastValley.Free(wheel); EastValley.Free(carriage);
            EastValley.Free(sleigh); EastValley.Free(marketTree);
        }
    }
}
