using System;
using System.Collections.Generic;
using WackyTown.Plush;
using WackyTown.Tracks;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    // Visual only. Coordinates are in the track's P/B/N/T frame; no changes to the driving surface.
    public sealed class CourseGarden
    {
        readonly TrackPath road;
        readonly string theme;
        readonly double centerX,centerZ;
        readonly StuntPalette colors;
        readonly List<StuntPlace.Tunnel> tunnels;
        readonly List<double[]> occupied;
        readonly Random random;
        readonly Dictionary<string,PlushStyle> fabrics=new Dictionary<string,PlushStyle>();
        public readonly SceneryShade Shade;
        public readonly PlushBuilder Mesh=new PlushBuilder { Far=true };
        public int Clusters { get; private set; }
        public int Markers { get; private set; }
        public int Pools { get; private set; }
        const string Milk="#fff1cf", Gold="#ffc049", Ink="#202c46", Green="#267253";
        const double Pi=Math.PI;
        readonly PlushStyle water=PlushStyle.Make("#1a96ae",FabKind.Satin,PatKind.Water,null,SeamKind.None);

        public CourseGarden(TrackPath path,TrackData data,ParkData park,List<double[]> landmarks)
        {
            road=path;
            theme=data.theme;
            centerX=park.x; centerZ=park.z;
            colors=StuntPalette.For(data.id);
            tunnels=StuntPlace.TunnelRuns(road,data);
            occupied=new List<double[]>(landmarks);
            random=new Random((int)StuntPlace.SeedOf(data.id));
            Shade=new SceneryShade((float)park.x-1500,(float)park.z-1500,3000);
            foreach(var item in occupied) Shade.Stamp(item[0],item[1],item[2]+7,item[2]+7,.55);
            for(int i=0;i<road.Count;i+=5)
            {
                int k=i*3;
                if ((road.Flags[i]&TrackFlags.Surf)==0) continue;
                double height=road.P[k+1], radius=road.Hw[i]+9+Math.Abs(height)*.22;
                Shade.Stamp(road.P[k],road.P[k+2],radius,radius,.49/(1+Math.Abs(height)*.022));
            }
            for(int i=22;i<road.Count-8;i+=16) Trackside(i);
            for(int i=32;i<road.Count;i+=42)
            {
                int side=(i/42)%2==0?1:-1;
                Grow(i,side,false);
                if(i<230 || random.NextDouble()<.57) Grow(i,-side,false);
                if(i%3==2) Grow(i,-side,true);
            }
        }

        PlushStyle Paint(string color)
        {
            if(!fabrics.TryGetValue(color,out var style))
            {
                style=PlushStyle.Make(color,FabKind.Felt,seam:SeamKind.None);
                fabrics.Add(color,style);
            }
            return style;
        }

        void Ball(double x,double y,double z,double w,double h,double d,string color,double turn=0,double tilt=0)
        {
            Mesh.Sphere(new SphereOpts { R=1,Sx=w,Sy=h,Sz=d,W=10,H=7,Style=Paint(color),M=TRS(x,y,z,turn,0,tilt) });
        }
        void Stem(double x,double y,double z,double r,double h,string color)
        {
            Mesh.Cyl(new CylOpts {R=r,H=h,N=7,RR=.15,Seg=10,M=TRS(x,y+h*.5,z),Style=Paint(color)});
        }

        bool Free(double x,double z,double radius)
        {
            // Check every metre, including other decks, jump paths and returning hairpins.
            for(int i=0;i<road.Count;i++)
            {
                double dx=road.P[3*i]-x, dz=road.P[3*i+2]-z;
                double r=road.Hw[i]+radius+6;
                if(dx*dx+dz*dz<r*r) return false;
            }
            foreach(var t in occupied)
            {
                double dx=x-t[0],dz=z-t[1],r=t[2]+radius+2;
                if(dx*dx+dz*dz<r*r) return false;
            }
            return true;
        }

        void Grow(int i,int side,bool distant)
        {
            int k=i*3;
            double bx=road.B[k],bz=road.B[k+2],norm=Math.Sqrt(bx*bx+bz*bz);
            if(norm<.7) return;
            double d=(distant?104:42)+random.NextDouble()*(distant?55:26);
            double x=road.P[k]+side*d*bx/norm,z=road.P[k+2]+side*d*bz/norm;
            if(Math.Abs(x-centerX)>1450 || Math.Abs(z-centerZ)>1450) return;
            double r=(distant?28:16)+random.NextDouble()*8;
            if(!Free(x,z,r)) return;
            occupied.Add(new[]{x,z,r});
            ++Clusters;
            Shade.Stamp(x,z,r*1.64,r*1.64,.61);
            bool snow=theme=="snow", dry=theme=="desert"||theme=="canyon";
            bool lagoon=theme=="beach" && Clusters%3!=0 || (string.IsNullOrEmpty(theme) && Clusters%6==0);
            double height=(distant?22:12)+random.NextDouble()*9;
            string baseColor=snow?"#c3e8ee":dry?"#c77244":theme=="space"?"#74619e":theme=="beach" || lagoon?"#f7cf88":theme=="forest"?"#397d48":Clusters%3==0?"#589b45":"#78b747";
            if(lagoon)
            {
                // Shallow satin pool with a rolled sandy rim, clear of the racing surface.
                ++Pools;
                double ratio=.55+.075*(Clusters%6);
                Ball(x,-.2,z,r,1.36,r*ratio,baseColor);
                Mesh.Sphere(new SphereOpts {R=1,Sx=r*.86,Sy=.42,Sz=r*.86*ratio,W=24,H=8,
                    M=TRS(x,1.04,z),Style=water});
                double turn=Clusters*2.4;
                double xp=x+r*.44*Math.Cos(turn),zp=z+r*ratio*.44*Math.Sin(turn);
                Mesh.Sphere(new SphereOpts {R=1,Sx=r*.51,Sy=.66,Sz=r*.51*ratio,W=16,H=8,
                    M=TRS(xp,.77,zp),Style=water});
                for(int j=0;j<1+Clusters%4;j++)
                {
                    double a=turn+1.33*j;
                    Palm(x+.85*r*Math.Cos(a),z+.87*r*ratio*Math.Sin(a),12+5*(j%2)+Clusters%9);
                }
                for(int j=0;j<6;j++)
                {
                    double a=turn+.37*j;
                    Ball(x+.84*r*Math.Cos(a),1,z+.84*r*ratio*Math.Sin(a),2.55,1+j%3,1.9,j%2==0?"#b69985":"#6fba5a");
                }
                return;
            }

            if(theme=="beach")
            {
                Ball(x,-1,z,r,4,r,baseColor);
                Palm(x,z,21+Clusters%11);
                Palm(x+r*.6,z-2,12+Clusters%8);
                for(int j=-2;j<=2;j++)
                    Ball(x+j*2,3,z+j*1.7,3.4,3-j*.44,2,j%2==0?"#82ad3f":Green);
                return;
            }
            Ball(x,-.35,z,r,height,r,baseColor);
            for(int j=-1;j<=1;j++)
            {
                if(j==-1 && Clusters%3==1) continue;
                double phase=.71*Clusters;
                double a=j*.44*Math.Cos(phase), c=j*.44*Math.Sin(phase);
                double px=x+a*r,pz=z+c*r;
                double y=height*Math.Sqrt(1-a*a-c*c)-1.8;
                double h=(j==0?15:9)*(distant?1.24:1)+random.NextDouble()*7+Clusters%6;
                int plant=Mesh.VCount;
                if(theme=="space")
                {
                    Ball(px,y+h*.21,pz,h*.22,h*.4,h*.23,j==0?"#87cde3":"#c38ccd",0,-.25*j);
                    Ball(px,y+h*.61,pz,1.7,1.7,1.7,Gold);
                }
                else if(dry)
                {
                    Stem(px,y,pz,1.25,h*.75,"#46834c");
                    Ball(px,y+h*.74,pz,1.26,1.46,1.26,"#46834c");
                    for(int s=-1;s<=1;s+=2)
                    {
                        Ball(px+1.5*s,y+h*.32,pz,2.35,.88,1,Green,0,s*.32);
                        Ball(px+3.1*s,y+h*.45,pz,1,h*.18,1,Green);
                    }
                }
                else
                {
                    Stem(px,y,pz,.77,h*.68,"#81472e");
                    string crown=j==0?"#195950":j==-1?"#35965f":"#67a734";
                    if(snow || theme=="forest" || j==0)
                    {
                        for(int m=0;m<3;m++)
                        {
                            double w=h*(.30-.056*m),cy=y+h*(.41+m*.23);
                            Ball(px,cy,pz,w,h*.24,w,crown);
                            if(snow) Ball(px,cy+h*.09,pz,w*.98,h*.19,w*.98,"#f2faff");
                        }
                    }
                    else
                    {
                        Ball(px,y+h*.71,pz,h*.35,h*.435,h*.35,Clusters%4==1?"#ef992d":crown);
                        Ball(px+2.3,y+h*.58,pz+2.4,h*.22,h*.3,h*.22,crown);
                    }
                }
                if(theme!="space") Mesh.Wind(plant,y,h,h*(dry?.014:.037));
            }
        }

        void Palm(double x,double z,double h)
        {
            int palm=Mesh.VCount;
            Stem(x,0,z,.71,h,"#945837");
            for(int j=0;j<7;j++)
            {
                double a=j*2*Pi/7+x;
                Ball(x+3.7*Math.Cos(a),h+.23*(j%3),z-3.7*Math.Sin(a),5.44,1.2,2.35,j%2==0?Green:"#60b448",a,.36-.21*(j%3));
                if(j%2==0) Ball(x+1.04*Math.Cos(a),h-1.32,z-1.04*Math.Sin(a),.94,.95,.95,"#984c28");
            }
            Ball(x,h-.62,z,.95,1,.95,"#64322a");
            Mesh.Wind(palm,0,h,h*.052);
        }

        void Trackside(int i)
        {
            int k=i*3;
            if((road.Flags[i] & (TrackFlags.Gap|TrackFlags.Loop|TrackFlags.Surf|TrackFlags.Rail)) != (TrackFlags.Surf|TrackFlags.Rail)
                || road.N[k+1]<.68 || Math.Abs(road.T[k+1])>.4) return;
            foreach(var t in tunnels) if(i>=t.I0-6 && i<=t.I1+6) return;
            double[] frame={road.B[k],road.B[k+1],road.B[k+2],0, road.N[k],road.N[k+1],road.N[k+2],0,
                road.T[k],road.T[k+1],road.T[k+2],0,road.P[k],road.P[k+1],road.P[k+2],1};
            for(int side=-1;side<=1;side+=2)
            {
                bool bend=Math.Abs(road.Kg[i])>.003 && road.Kg[i]*side<0;
                bool flag=i<120 || (i/16)%4==0;
                if(!flag && !bend) continue;
                double offset=side*(road.Hw[i]+1.42);
                double px=road.P[k]+offset*road.B[k],pz=road.P[k+2]+offset*road.B[k+2];
                bool blocked=false;
                for(int n=0;n<road.Count;n+=2)
                {
                    if(Math.Abs(n-i)<18) continue;
                    double dx=px-road.P[3*n],dz=pz-road.P[3*n+2], min=road.Hw[n]+5;
                    if(dx*dx+dz*dz<min*min && Math.Abs(road.P[3*n+1]-road.P[k+1])<12) {blocked=true;break;}
                }
                if(blocked) continue;
                Markers++;
                void Bar(double x,double y,double z,double w,double h,double depth,string color,double roll=0)
                {
                    Mesh.Box(new BoxOpts {W=w,H=h,D=depth,R=.095,Seg=6,Bottom=true,Style=Paint(color),
                        M=Mul(frame,TRS(offset+x*side,y,z,0,0,roll*side))});
                }
                Bar(-.38,.03,0,1.24,.36,.54,Ink);
                Bar(0,bend?1.18:2.8,0,.18,bend?2.6:5.96,.2,Milk);
                if(bend)
                {
                    Bar(.88,2.51,0,2.33,2.15,.26,Ink);
                    Bar(.87,2.51,-.155,2.12,1.95,.12,Gold);
                    Bar(.83,2.9,-.27,1.11,.35,.11,Ink,.72);
                    Bar(.83,2.12,-.27,1.11,.35,.11,Ink,-.72);
                }
                else
                {
                    Bar(0,5.86,0,.39,.38,.39,Gold);
                    Bar(.9,4.34,0,1.82,2.34,.16,colors.Thread[(i/16)%colors.Thread.Length]);
                    Bar(.92,3.48,-.03,1.81,.21,.21,Milk);
                    for(int m=0;m<4;m++)
                        Bar(.51+.79*(m%2),4.21+.57*(m/2),-.115,.68,.53,.11,(m==0||m==3)?Milk:Ink);
                }
            }
        }
    }
}
