using System;
using UnityEngine;
using WackyTown.Plush;
using WackyTown.Town;
using static WackyTown.Town.HighRoute;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    internal sealed partial class HighArt
    {
        const string Snow="#fffaf0", Pine="#12534c", Berry="#b32135", Mint="#20ac94", Timber="#693742";
        static readonly string[] bulbs={"#ff6849","#ffdb72","#58ffca","#ffa4ca"};
        readonly PlushStyle glass=PlushStyle.Make("#ffcf74",FabKind.Felt,PatKind.Lamp,new[]{.48,2.6,0,0},SeamKind.None);
        Mesh express;
        float trainEpoch;
        bool nearTunnel;

        void Beam(double x,double y,double s,double w,double h,double d,double angle,string color)
        {
            b.Box(new BoxOpts{W=w,H=h,D=d,R=.04,Seg=3,Bottom=true,M=TRS(x,y,-s,0,0,angle),Style=Felt(color)});
        }
        void Lit(double x,double y,double s,double w,double h,double d)
        {
            b.Box(new BoxOpts{W=w,H=h,D=d,R=.035,Seg=3,Bottom=true,M=TRS(x,y,-s),Style=glass});
        }
        void Ball(double x,double y,double s,double r,string color,bool bright=false)
        {
            var style=Felt(color);
            if(bright && !colors.TryGetValue("light"+color,out style))
            {
                style=PlushStyle.Make(color,FabKind.Felt,PatKind.Lamp,new[]{.55,3.2,0,0},SeamKind.None);
                colors["light"+color]=style;
            }
            b.Sphere(new SphereOpts{R=r,W=8,H=6,M=TRS(x,y,-s),Style=style});
        }
        void Skirt(double x,double y,double s,double r,double h,string color)
        {
            const int n=9;
            double[] P(int k,double w,double up)
            {
                double a=2*Math.PI*k/n;
                return new[]{x+w*Math.Cos(a),y+up,-s+w*Math.Sin(a)};
            }
            for(int i=0;i<n;i++) Face(P(i,r,0),P(i,r*.05,h),P(i+1,r*.05,h),P(i+1,r,0),color);
        }
        void Fir(double x,double y,double s,double h,bool decorated=false)
        {
            Box(x,y+.06*h,s,h*.065,h*.48,h*.065,Timber);
            for(int i=0;i<3;i++)
            {
                double level=y+h*(.19+i*.2),r=h*(.27-i*.05);
                Skirt(x,level,s,r,h*.41,i==0?Pine:"#207360");
                Skirt(x,level+h*.091,s,r*.84,h*.34,Snow);
                if(!decorated) continue;
                for(int k=0;k<20;k++)
                {
                    double a=k*Math.PI/10;
                    Ball(x+r*.965*Math.Cos(a),level+h*(.03+.018*Math.Sin(4*a)),s+r*.965*Math.Sin(a),
                        h*.021,bulbs[(k+i)%4],true);
                }
            }
            if(decorated)
            {
                double top=y+1.07*h;
                for(int i=0;i<5;i++)
                {
                    double a=i*Math.PI*.4;
                    Beam(x+.05*h*Math.Sin(a),top+.05*h*Math.Cos(a),s,.031*h,.135*h,.032*h,-a,Sun);
                }
                Ball(x,top,s,.052*h,bulbs[1],true);
            }
            town.AddCircle(x,-s,h*.033,y+h*.54,"tree");
        }
        void Lodge(double x,double s,string paint,int floors)
        {
            double y=pass.Height(x,s),h=5*floors+1;
            Box(x,y+h*.5-1,s,16,h+2,13,paint);
            town.AddBox(x-8,-s-6.5,x+8,-s+6.5,y+h,"building");
            Box(x,y+.35,s,16.5,1,13.6,Timber);
            for(int side=-1;side<=1;side+=2)
            {
                if(side<0) for(int j=0;j<4;j++) Box(x,y+h+j*1.23,s,15.6-j*4,1.3,13,paint);
                Beam(x+side*4.6,y+h+2.1,s,11.3,.75,16,-side*.555,Timber);
                Beam(x+side*4.6,y+h+2.73,s,11.3,.94,16.2,-side*.555,Snow);
                Box(x+side*7.7,y+h*.5,s,.62,h,13.55,Cream);
                for(int f=0;f<floors;f++)
                {
                    double z=s+6.54*side,wy=y+3.1+5*f;
                    for(int k=-1;k<=1;k++)
                    {
                        if(k!=0 || f!=0)
                        {
                            Lit(x+5*k,wy,z,2.4,2.46,.2);
                            Box(x+5*k,wy,z+.14*side,.16,2.6,.12,Timber);
                            Box(x+5*k,wy,z+.14*side,2.6,.16,.12,Timber);
                        }
                        Lit(x+side*8.03,wy,s+4*k,.18,2.6,2);
                    }
                    Box(x,y+5*f+.98,s,16.2,.35,13.3,Cream);
                }
                Box(x,y+1.92,s+6.57*side,2.7,3.84,.38,Pine);
                Lit(x,y+3,s+6.8*side,1.5,.94,.14);
                for(int k=-4;k<=4;k++) Ball(x+2*k,y+h+4.9-1.24*Math.Abs(k),s+7.99*side,.29,bulbs[(k+4)%4],true);
            }
            Box(x+4,y+h+4,s+2,2,6,2,Berry);
            Box(x+4,y+h+7,s+2,2.45,.65,2.45,Snow);
        }
        void Christmas()
        {
            var rng=new System.Random(1225);
            for(int j=0;j<10;j++)
            {
                for(int i=0;i<82;i++)
                {
                    int s=4240+160*j+rng.Next(160);
                    double x=i<36?X(s)+(i%2==0?1:-1)*rng.Next(19,62):rng.Next(-320,320);
                    if(MarketRoad.Near(x,s,15) || Math.Abs(x-X(s))<17 || (s>4820 && s<5260) || (s>5730 && Math.Abs(x-82)<64)
                        || Math.Abs(s-NoelTunnel)<47 || Math.Abs(s-4400)<5 || Math.Abs(s-4670)<5 ||
                        Math.Abs(s-5280)<5 || Math.Abs(s-5580)<5) continue;
                    double y=pass.Height(x,s);
                    Fir(x,y,s,rng.Next(8,21));
                }
                Bake("snow firs "+j);
            }
            // A lake, a market square and a clock tower, visible from the bridge.
            Flat(64,387.18,4980,328,150,"#93d9ea");
            for(int i=0;i<140;i++)
            {
                double u=rng.Next(2)==0?rng.Next(-38,2):rng.Next(211,264);
                double s=rng.Next(5080,5260);
                if(!MarketRoad.Near(u,s,13)) Fir(u,pass.Height(u,s),s,rng.Next(9,26));
            }
            for(int i=0;i<56;i++)
            {
                double u=rng.Next(-30,231),s=rng.Next(5050,5087);
                Fir(u,pass.Height(u,s),s,rng.Next(5,14));
            }
            Bake("lakeside pines");
            Flat(102,402.12,5126,212,8,"#b39684");
            Flat(102,402.12,5190,212,8,"#b39684");
            for(int i=0;i<6;i++)
            {
                if(i==2) continue;
                double u=32.5+i*29;
                Flat(u,402.08,5158,7,116,"#af9388");
                for(int j=0;j<8;j++)
                {
                    double s=5104+j*15;
                    if(MarketRoad.Near(u-6.4,s,6)) continue;
                    Box(u-6.4,405,s,.34,6,.34,Iron);
                    Ball(u-6.4,408.1,s,.88,bulbs[1],true);
                    town.AddCircle(u-6.4,-s,.18,408,"post");
                }
            }
            Flat(90,402.15,5158,53,52,"#b98a66");
            for(int row=0;row<4;row++)
            {
                for(int col=0;col<7;col++)
                {
                    if((row==1||row==2) && (col==2||col==3)) continue;
                    Lodge(18+col*29,5110+row*32,new[]{Berry,Pine,"#366794","#c47437"}[(row*3+col)%4],1+rng.Next(2));
                }
                Bake("market "+row);
            }
            BuildTree();
            for(int k=0;k<12;k++)
            {
                double a=k*Math.PI/6;
                Fir(91+24*Math.Cos(a),402,5158+24*Math.Sin(a),11);
            }
            for(int k=0;k<48;k++)
            {
                double a=k*Math.PI/24;
                Ball(91+21*Math.Cos(a),406.5+1.5*Math.Cos(12*a),5158+21*Math.Sin(a),.67,bulbs[k%4],true);
            }
            Box(180,423,5157,14,44,14,Berry);
            town.AddBox(173,-5164,187,-5150,445,"tower");
            Lit(180,440,5157,14.3,5,14.3);
            Box(180,445,5157,17,1.6,17,Snow);
            Skirt(180,446,5157,12,21,Pine);
            Ball(180,468,5157,2,Sun,true);
            Bake("village evergreen");
            for(int i=-1;i<=1;i+=2)
            {
                for(int k=-120;k<=120;k+=4)
                {
                    double y=Y(NoelBridge)+5+22*k*k/14400.0;
                    Ball(X(NoelBridge)+8.2*i,y+.28,NoelBridge+k,.45,bulbs[(k+120)/4%4],true);
                }
                for(int k=-132;k<=132;k+=12)
                    Lit(X(NoelBridge)+8.5*i,Y(NoelBridge)+1.27,NoelBridge+k,.52,.28,.55);
            }
            Bake("festoon lights");
            // Keep the last section open for a U-turn on pavement.
            Flat(82,402.06,5808,64,64,RoadInk);
            for(int i=-1;i<=1;i+=2)
            {
                Lodge(82+43*i,5800,i<0?Berry:Pine,2);
                Fir(82+24*i,402,5829,24,true);
                for(int j=0;j<6;j++) if(i<0 || j<3 || j==5) Box(82+i*31.7,402.3,5781+j*10,.65,.76,9,i<0?Berry:Cream);
            }
            Gate(5768,"CHRISTMAS TOWN","SUMMIT CITY");
            Board(82,406,5844,19,2.4,"MARKET  /  TURN RIGHT",Pine);

            for(int i=-1;i<=1;i+=2)
            {
                Box(82+i*8,403.5,5844,.48,4,.48,Timber);
                town.AddCircle(82+i*8,-5844,.25,405.5,"post");
                for(int j=0;j<5;j++)
                {
                    double u=82+i*(17+j*2),s=5836+j%2*2;
                    Box(u,403.1,s,2,2.2,2,j%2==0?Berry:Mint);
                    Box(u,403.1,s,.35,2.28,2.08,Sun);
                    Box(u,403.1,s,2.08,2.28,.35,Sun);
                    town.AddBox(u-1,-s-1,u+1,-s+1,404.2,"gift");
                }
                for(int j=0;j<=14;j++)
                    Fir(82+i*(20+4*j),pass.Height(82+i*(20+4*j),5856+j%3*3),5856+j%3*3,12+j%5*3);
            }
            Bake("Christmas landing");
            Railway();
            BuildFestival();
        }
        void Railway()
        {
            const int s=NoelBridge;
            Box(0,414,s,632,2.4,7,Timber);
            Box(0,415.28,s,632,.28,7.2,Snow);
            for(int side=-1;side<=1;side+=2)
                Box(0,415.55,s+1.8*side,632,.36,.36,Iron);
            for(int x=-300;x<=300;x+=20)
            {
                Box(x,401,s,3.6,26,5.6,Timber);
                Box(x,411,s,9,2.8,6,Timber);
                Lit(x,415.8,s-3,.42,.9,.42);
                Lit(x,415.8,s+3,.42,.9,.42);
            }
            Bake("rail trestle");
            // Local space, moving east on the trestle. A locomotive and five mail cars.
            for(int k=0;k<6;k++)
            {
                int x=-16*k;
                Box(x,1.9,0,16,.92,5,Iron);
                Box(x,4,0,15,4.4,5.2,k==0?Berry:k%2==1?"#cf2636":Pine);
                for(int i=-1;i<=1;i+=2)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        Lit(x+j*4.4,5,i*2.61,3,1.76,.18);
                        Box(x+j*5,1.06,i*2.39,2.6,2,.64,Iron);
                    }
                    Box(x,2.72,2.63*i,15,.47,.21,Sun);
                }
                Box(x,6.55,0,15.35,.85,5.7,Snow);
            }
            Box(4,8.1,0,2.4,4.8,2.4,Iron);
            Box(4,10.4,0,3.6,1.1,3.6,Sun);
            Lit(7.7,4.6,0,.4,1.8,2);
            express=TownFrame.ToMesh(b,"North Star Express");
            b=new PlushBuilder {Far=true};
        }
        void DrawExpress(Material plush,float seconds,float north)
        {
            // Cue a crossing on approach. The town scenery clock stops on pause.
            bool close=north>=NoelTunnel-12 && north<=NoelBridge+220;
            if(close && !nearTunnel) trainEpoch=seconds;
            nearTunnel=close;
            float x=Mathf.Repeat((seconds-trainEpoch)*19+226,744)-328;
            Graphics.DrawMesh(express,Matrix4x4.Translate(new Vector3(x,415.72f,NoelBridge)),plush,0);
        }
    }
}
