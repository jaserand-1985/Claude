using System;
using System.Collections.Generic;

namespace WackyTown.Town
{
    // Ordered in the direction of travel from Summit. Coordinates are east and north.
    public static class MarketRoad
    {
        public const double Level=402, HalfWidth=5.3;
        // Narrow walks between the chalet fronts, roadway and the tree court.
        public static readonly (double x0,double x1,double s0,double s1)[] Walks={
            (42,81,5182.1,5183.5),(101,137,5182.1,5183.5),
            (42,81,5132.5,5133.9),(101,137,5132.5,5133.9),
            (43,86,5196.5,5197.9),(96,136,5196.5,5197.9),
            (43,86,5118.1,5119.5),(96,136,5118.1,5119.5),
            (60.5,62.5,5140,5176),(118.5,120.5,5140,5176)
        };
        public static readonly (double x,double s)[] Line=Build();

        static (double,double)[] Build()
        {
            var path=new List<(double,double)>();
            void Arc(double x,double s,double r,int from,int to)
            {
                int n=(int)Math.Ceiling(r*Math.PI/4);
                for(int i=0;i<=n;i++)
                {
                    double a=(from+(to-from)*(double)i/n)*Math.PI/180;
                    path.Add((x+r*Math.Cos(a),s+r*Math.Sin(a)));
                }
            }
            void Straight(double x,double s)
            {
                var (u,v)=path[path.Count-1];
                int n=(int)Math.Ceiling(Math.Sqrt((x-u)*(x-u)+(s-v)*(s-v))/2);
                for(int i=1;i<n;i++) path.Add((u+(x-u)*i/n,v+(s-v)*i/n));
            }
            Arc(104,5796,22,180,90);
            Straight(189,5818);
            Arc(189,5775,43,90,0);
            for(int s=5773;s>5234;s-=2) path.Add((Lane(s),s));
            Arc(188,5234,44,0,-90);
            Straight(42.5,5190);
            Arc(42.5,5180,10,90,180);
            Straight(32.5,5136);
            Arc(42.5,5136,10,180,270);
            Straight(138.5,5126);
            Arc(138.5,5136,10,-90,0);
            Straight(148.5,5180);
            Arc(158.5,5180,10,180,90);
            Straight(188,5190);
            path.Add((188,5190));
            return path.ToArray();
        }

        public static double Lane(double s)
        {
            double t=Math.Max(0,Math.Min(1,(s-5234)/541));
            double wave=Math.Sin(Math.PI*t);
            return 232+45*wave*wave*Math.Sin(2*Math.PI*t);
        }

        public static bool Near(double x,double s,double r=HalfWidth)
        {
            if(s<5126-r || s>5818+r || x<32-r || x>270+r) return false;
            if(s>5260 && s<5750 && Math.Abs(x-Lane(s))>r*1.25) return false;
            for(int i=1;i<Line.Length;i++)
            {
                var a=Line[i-1]; var b=Line[i];
                double u=x-a.x,v=s-a.s;
                if(Math.Abs(u)>r+4 || Math.Abs(v)>r+4) continue;
                double dx=b.x-a.x,ds=b.s-a.s;
                double t=Math.Max(0,Math.Min(1,(u*dx+v*ds)/(dx*dx+ds*ds)));
                u-=dx*t; v-=ds*t;
                if(u*u+v*v<=r*r) return true;
            }
            return false;
        }
    }
}
