using System;
using UnityEngine;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    internal sealed partial class DriverCabin
    {
        readonly Mesh surround;
        readonly RearMirrors mirrors;
        public int DrawnFrame {get; private set;}

        void Windscreen(PlushStyle paint)
        {
            double slope=Type=="zippy"?.345:Type=="sundae"?.148:Type=="hotdog"?.202:.265;
            var seal=Cloth("#172037",FabKind.Cord);
            for(int s=-1;s<=1;s+=2)
            {
                double x=s*10.75, a=s*slope;
                // Inset piping, padded A-pillar and a stitched inner edge.
                Bar(x,1.35,-10.5,1.53,13,.61,seal,a);
                Bar(x,1.35,-10.19,1.26,13,.39,top,a);
                Bar(x+s*.28,1.35,-9.98,.38,13,.19,stripe,a);
                Bar(x-s*.52,1.35,-9.96,.074,13,.095,welt,a);
                for(int i=-11;i<=15;i++)
                    Bar(x-s*.34-i*.34*Math.Sin(a),1.35+i*.34*Math.Cos(a),-9.95,.039,.164,.052,ivory,a);
                Bar(s*10.82,5.98,-10.04,5.22,.88,.48,top,s*.43);
                Bar(s*10.77,5.68,-9.89,5,.093,.119,welt,s*.43);
                // Stalks, shells and a rubber gasket just behind the glass.
                double mx=s*RearMirrors.X, my=RearMirrors.Y;
                Bar(s*8.91,-1.683,-8.88,1.87,.4,.48,seal,-s*.49);
                Bar(s*8.864,-1.65,-8.62,1.48,.108,.17,welt,-s*.49);
                double rimWidth=Type=="sundae"?.42:Type=="zippy"?.21:.31;
                Bar(mx*1.036,my*1.036,-8.88,2.66+rimWidth,1.34+rimWidth,.83,paint);
                Bar(mx*1.013,my*1.013,-8.59,2.54,1.32,.53,seal);
                Bar(mx,my-.693,-8.46,1.29,.073,.13,Type=="zippy"?red:welt);
                if(Type=="sundae")
                    for(int k=-2;k<=2;k++) Button(mx+k*.45,my+.676,-8.59,.244,ivory);
                if(Type=="hotdog")
                    Bar(mx,my+.71,-8.61,2.02,.143,.16,gold);
                if(Type=="jumper")
                    Button(mx+s*1.23,my,-8.49,.125,welt);
            }
            Bar(0,6.76,-10,22,1.56,.57,rim);
            Bar(0,5.994,-9.92,22,.091,.16,stripe);
        }

        void Dome(double x,double y,double z,double rx,double ry,double rz,PlushStyle style,int n=32)
        {
            b.Sphere(new SphereOpts {R=1,Sx=rx,Sy=ry,Sz=rz,W=n,H=n/2,M=TRS(x,y,z),Style=style});
        }

        // A round cord follows the curved top, so the mustard stays on the sausage.
        void Cord(Vector3 from,Vector3 to,double radius,PlushStyle style)
        {
            Vector3 d=to-from, m=(from+to)*.5f;
            b.Geometry(PlushBuilder.Cylinder(radius,radius,d.magnitude,10,1,true),style,
                TRS(m.x,m.y,m.z,Math.Atan2(d.x,d.z),Math.Acos(Math.Max(-1,Math.Min(1,d.y/d.magnitude)))),1);
            Dome(to.x,to.y,to.z,radius,radius,radius,style,12);
        }

        void Bonnet(PlushStyle paint)
        {
            int start=b.Pos.Count;
            // Separate silhouettes, each with a seal at the base of the glass.
            switch(Type)
            {
                case "hotdog": DogNose(paint); break;
                case "sundae": IceCreamNose(paint); break;
                case "zippy": RaceNose(paint); break;
                default: JumperNose(paint); break;
            }
            // Ellipsoids have a hidden back half. Stop it behind the cowl, clear of the gauges.
            for(int i=start+2;i<b.Pos.Count;i+=3) b.Pos[i]=Math.Min(-14.36,b.Pos[i]);
            Bar(0,-4.31,-13.93,32,1.54,.25,top);
            Bar(0,-3.54,-13.76,32,.153,.16,ink);
            Bar(0,-3.59,-13.63,32,.057,.093,welt);
        }

        static double DogSurface(double x,double depth) =>
            -5.22+3.47*Math.Sqrt(1-x*x/(5.25*5.25)-Math.Pow((depth-20.4)/8.12,2));

        void DogNose(PlushStyle paint)
        {
            var bun=Cloth("#e39246",FabKind.Fleece);
            var toast=Cloth("#ffd48a",FabKind.Fleece);
            var sauce=Cloth("#ffcc16",FabKind.Knit);
            var sausage=Cloth("#c13e28",FabKind.Fleece);
            for(int s=-1;s<=1;s+=2)
            {
                Dome(7.37*s,-5.84,-18.44,5.87,2.98,8.48,bun,48);
                Dome(5.53*s,-5.21,-18.45,3.19,2.22,8.07,toast,48);
                Dome(10.48*s,-5.38,-17.82,3.99,1.94,6.52,paint);
                for(int i=0;i<13;i++)
                {
                    double u=.45*Math.Cos(i*2.41)+.035*s,v=-.429+.052*i+.036*Math.Sin(i*1.67);
                    double y=-5.84+2.98*Math.Sqrt(1-u*u-v*v);
                    Dome((7.37+5.87*u)*s,y,-18.44-8.48*v,.163,.082,.304,ivory,12);
                }
            }
            Dome(0,-5.22,-20.4,5.25,3.47,8.12,sausage,56);
            Vector3 last=Vector3.zero;
            for(int i=0;i<=56;i++)
            {
                double u=i/56.0;
                double x=1.88*Math.Sin(u*3.16*Math.PI-.34);
                // Intersect each sight line with the near side of the dome so the
                // spacing of the mustard stays readable from the seat.
                double lo=14.4,hi=21.4,slope=.193-.096*u;
                for(int j=0;j<12;j++)
                {
                    double mid=(lo+hi)*.5;
                    if(DogSurface(x,mid)+mid*slope>0) hi=mid; else lo=mid;
                }
                double z=(lo+hi)*.5,y=DogSurface(x,z)+.067;
                Vector3 point=new Vector3((float)x,(float)y,(float)-z);
                if(i>0) Cord(last,point,.133,sauce);
                else Dome(x,y,-z,.133,.133,.133,sauce,12);
                last=point;
            }
        }

        void RaceNose(PlushStyle paint)
        {
            // A low, flat wedge with two tall outboard wheel arches and a centre scoop.
            Bar(0,-4.44,-17.25,20.2,1.15,9.74,paint);
            for(int s=-1;s<=1;s+=2)
            {
                Dome(9.42*s,-4.68,-16.13,4.09,1.63,7.86,paint,40);
                Bar(s*3.82,-3.836,-17.74,1.55,.124,8.34,ivory);
                Bar(s*4.95,-3.816,-17.74,.28,.121,8.34,gold);
                for(int k=0;k<3;k++)
                {
                    double z=16.37+1.17*k;
                    double h=-4.68+1.63*Math.Sqrt(1-Math.Pow((z-16.13)/7.86,2));
                    Bar(s*9.42,h-.104,-z,2.8,.33,.69,rim);
                    Bar(s*9.42,h+.074,-z-.15,2.64,.125,.27,top);
                }
            }
            Bar(0,-3.676,-19,5.17,.789,3.46,paint);
            Bar(0,-3.56,-17.262,4.12,.38,.134,ink);
        }

        void JumperNose(PlushStyle paint)
        {
            // Two round spring housings sit proud of the short central dome.
            Dome(0,-5.48,-14.88,12.84,2.14,6.93,paint,48);
            for(int s=-1;s<=1;s+=2)
            {
                double x=s*8.42;
                Dome(x,-4.64,-15.27,4.22,2.22,5.37,paint,44);
                Dome(x,-3.75,-16.29,2.68,1.24,3.29,stripe);
                b.Geometry(PlushBuilder.Torus(1.29,.143,10,40),welt,TRS(x,-2.541,-16.55,0,Math.PI/2,0),1);
                for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                    Dome(x+i*.419,-2.546,-16.55+j*.47,.196,.096,.228,ink,12);
                for(int i=0;i<10;i++)
                {
                    double u=i*.066;
                    Dome(s*4.63,-5.48+2.14*Math.Sqrt(1-.13-u*u),-14.88-6.93*u,.082,.054,.154,ivory,10);
                }
            }
        }

        void IceCreamNose(PlushStyle paint)
        {
            var mint=Cloth("#85e2c4",FabKind.Fleece);
            var cream=Cloth("#ffeed0",FabKind.Fleece);
            var berry=Cloth("#fb84ac",FabKind.Fleece);
            Bar(0,-4.23,-15.68,26,1.36,5.56,paint);
            for(int i=-3;i<=3;i++)
            {
                double x=i*3.58,y=-3.89+.19*Math.Cos(i*2.9);
                Dome(x,y,-16.21,2.46,1.22,3.62,i%2==0?cream:i<0?mint:berry,36);
                for(int k=-1;k<=1;k++)
                {
                    double dx=k*1.07,dz=.63*Math.Sin(i*3.41+k*1.29)+.36;
                    double h=y+1.22*Math.Sqrt(1-dx*dx/6.052-dz*dz/13.10);
                    Bar(x+dx,h,-16.21-dz,.47,.186,.25,k==0?red:k==1?welt:gold,k*.23);
                }
            }
            Dome(0,-2.405,-17.67,.761,.735,.768,red);
            Cord(new Vector3(.02f,-1.78f,-17.69f),new Vector3(.45f,-1.23f,-17.91f),.086,rim);
            Dome(.69,-1.42,-17.84,.44,.146,.19,mint);
        }

        readonly Mesh[] caps=new Mesh[3];
        void Switchgear()
        {
            double mid=7.74;
            Bar(mid,-4.369,-9.31,3.49,1.49,.44,welt);
            Bar(mid,-4.38,-9.145,3.31,1.322,.27,rim);
            for(int i=0;i<3;i++)
            {
                double x=mid+(i-1)*.96;
                var body=b;
                b=new PlushBuilder();
                var cap=i==0?red:i==1?stripe:welt;
                var light=i==0?hot:i==1?lamp:dial;
                if(Type=="sundae" || Type=="jumper")
                {
                    Ring(x,-4.517,-9,.345,.051,Type=="sundae"?ivory:welt);
                    Button(x,-4.517,-8.932,.315,cap);
                    if(Type=="jumper")
                        Bar(x,-4.517,-8.816,.075,.311,.062,lamp,.7-i*.67);
                    else
                        Button(x-.067,-4.425,-8.823,.086,lamp);
                }
                else
                {
                    Bar(x,-4.49,-9,.726,.789,.19,ink);
                    if(Type=="zippy")
                    {
                        Bar(x,-4.51,-8.85,.543,.644,.19,cap);
                        Bar(x,-4.405,-8.738,.341,.092,.067,light);
                        Bar(x,-4.681,-8.736,.414,.088,.066,top);
                    }
                    else
                    {
                        double dir=i==1?-1:1;
                        Button(x,-4.55,-8.845,.238,welt);
                        Bar(x,-4.55+dir*.13,-8.692,.138,.4,.163,ivory);
                        Bar(x,-4.55+dir*.317,-8.586,.449,.233,.205,cap);
                    }
                }
                caps[i]=TownFrame.ToMesh(b,"Switch "+i+" | "+Type);
                b=body;
                Bar(x,-4.022,-8.985,.334,.064,.092,light);
            }
        }
    }
}
