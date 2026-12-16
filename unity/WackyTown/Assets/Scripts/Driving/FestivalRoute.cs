using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // A distance coordinate along Skyline Pass and the market branch. It remains
    // monotone even after the road doubles back south alongside the highway.
    public static class FestivalRoute
    {
        static readonly GroundPoint[] points;
        static readonly double[] distance;
        public static readonly double Summit,Market,Plaza;
        static readonly double[] gates;

        static FestivalRoute()
        {
            var road=new List<GroundPoint>();
            for(int s=4046;s<5796;s++) road.Add(new GroundPoint(HighRoute.X(s),-s));
            int market=0;
            foreach(var p in MarketRoad.Line)
            {
                road.Add(new GroundPoint(p.x,-p.s));
                if(p.s==5190 && p.x<=103 && market==0) market=road.Count-1;
                if(p.s==5190 && p.x<50) break;
            }
            points=road.ToArray();
            distance=new double[points.Length];
            for(int i=1;i<points.Length;i++)
                distance[i]=distance[i-1]+Mathx.Hypot2(points[i].X-points[i-1].X,points[i].Z-points[i-1].Z);
            Summit=distance[4100-4046]; Market=distance[market]; Plaza=distance[5796-4046];
            var list=new List<double>{Summit};
            foreach(int s in new[]{4190,4290,4410,4515,4620,4720,4852,5012,5170,5270,5380,5480,5580,5680,5760})
                list.Add(distance[s-4046]);
            // Gates either side of both turns keep the player on the paved route.
            foreach(double d in new[]{48,103,182,283,401,516,628,701,777})
                list.Add(Plaza+d);
            list.Add(Market);
            gates=list.ToArray();
        }

        public static GroundPoint At(double u)
        {
            int i=Array.BinarySearch(distance,u);
            if(i>=0) return points[i];
            i=Math.Max(0,Math.Min(points.Length-2,~i-1));
            double t=(u-distance[i])/(distance[i+1]-distance[i]);
            var a=points[i];var b=points[i+1];
            return new GroundPoint(a.X+t*(b.X-a.X),a.Z+t*(b.Z-a.Z));
        }
        public static double Heading(double u)
        {
            var a=At(u-1);var b=At(u+1);
            return Math.Atan2(b.X-a.X,b.Z-a.Z);
        }
        public static GroundPoint Offset(double u,double lane)
        {
            double h=Heading(u);
            var p=At(u);
            return new GroundPoint(p.X-Math.Cos(h)*lane,p.Z+Math.Sin(h)*lane);
        }

        public static TownCourse Course(bool outbound)
        {
            int dir=outbound?1:-1;
            var steps=(double[])gates.Clone();
            if(!outbound) Array.Reverse(steps);
            var start=At(steps[0]);
            double Grid(double v)=>(TownLayout.HALF+v)/TownLayout.P;
            var cp=new double[steps.Length-1][];
            for(int i=0;i<cp.Length;i++)
            {
                var p=At(steps[i+1]);
                cp[i]=new[]{Grid(p.X),Grid(p.Z)};
            }
            return new TownCourse{
                Id=outbound?"north-star-express":"summit-sleigh-run",
                Name=outbound?"North Star Express":"Summit Sleigh Run",
                Blurb=outbound?"From Summit City, cross the high bridge and turn right for the Christmas market."
                    :"Race from the market past the railway and through North Star Tunnel to Summit City.",
                Tier=3,Clock=outbound?155:160,PassDirection=dir,FestivalGates=steps,
                StartI=Grid(start.X),StartJ=Grid(start.Z),StartH=Heading(steps[0])+(outbound?0:Math.PI),
                Checkpoints=cp
            };
        }

        // Restrict the projection to the current leg. A parallel road must not skip a gate.
        public static double Position(TownRacer racer,TownCourse course)
        {
            var v=course.FestivalGates;
            double a=v[racer.Cp],b=v[racer.Cp+1];
            double x=racer.Car.Pos.X,z=racer.Car.Pos.Z;
            int k=Array.BinarySearch(distance,Math.Min(a,b)-20);
            int first=Math.Max(0,k<0?~k-1:k);
            double best=double.MaxValue,result=a;
            for(int i=first;i+1<points.Length && distance[i]<Math.Max(a,b)+23;i++)
            {
                var p=points[i]; var q=points[i+1];
                double u=x-p.X,w=z-p.Z,dx=q.X-p.X,dz=q.Z-p.Z;
                double t=Mathx.Clamp((u*dx+w*dz)/(dx*dx+dz*dz),0,1);
                double d=(u-t*dx)*(u-t*dx)+(w-t*dz)*(w-t*dz);
                if(d<best){best=d;result=distance[i]+t*(distance[i+1]-distance[i]);}
            }
            return result;
        }

        public static void Recover(TownRacer r,TownCourse course,List<TownRacer> racers)
        {
            double u=course.FestivalGates[r.Cp];
            for(int i=0;i<6;i++)
            {
                var p=Offset(u,r.Lane);
                if(i==5 || !racers.Exists(o=>o!=r && Mathx.Hypot2(o.Car.Pos.X-p.X,o.Car.Pos.Z-p.Z)<5))
                {
                    r.Car.Place(p.X,p.Z,Heading(u)+(course.PassDirection<0?Math.PI:0));
                    break;
                }
                u-=course.PassDirection*7;
            }
            r.Stalled=0;
        }

        public static void Steer(TownRacer r,TownCourse course,double dt,List<TownRacer> racers)
        {
            var car=r.Car;
            int dir=course.PassDirection;
            double u=Position(r,course);
            double speed=32*car.TopMul;
            // Brake before the plaza hairpins, regardless of the direction of travel.
            for(int i=0;i<=84;i+=12)
            {
                double look=u+i*dir;
                double turn=Math.Abs(Mathx.WrapAngle(Heading(look+dir*12)-Heading(look)));
                double limit=Math.Min(34,Math.Sqrt(12*8.3/Math.Max(.02,turn)));
                speed=Math.Min(speed,Math.Sqrt(limit*limit+2*7*i));
            }
            double lead=Mathx.Clamp(car.Speed*.52,7,16);
            var aim=Offset(u+dir*lead,r.Lane);
            double error=Mathx.WrapAngle(Math.Atan2(aim.X-car.Pos.X,aim.Z-car.Pos.Z)-car.Heading);
            if(Math.Abs(error)>.6) speed=Math.Min(speed,10);
            car.Steer=Mathx.Clamp(3*error,-1,1);
            car.Throttle=Mathx.Clamp((speed-car.Speed)*.38,0,1);
            car.Brake=Mathx.Clamp((car.Speed-speed-1)*.18,0,.85);
            bool stuck=car.Speed<1.5 || Math.Abs(error)>1.6 || (u-course.FestivalGates[r.Cp+1])*dir>11;
            r.Stalled=stuck?r.Stalled+dt:0;
            if(r.Stalled>2.5 && car.WreckT<=0) Recover(r,course,racers);
        }
    }
}
