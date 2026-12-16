using System;
using UnityEngine;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;
using static WackyTown.Town.CanyonRoute;

namespace WackyTown.Game
{
    internal sealed partial class ValleyArt
    {
        const string Coral="#ed563f", Sea="#127e88", Copper="#b85436", Amber="#ffc556", Jade="#298166";
        readonly SceneryShade coastShade=new SceneryShade(856,-512,1024);
        Texture2D coastMap;
        readonly PlushStyle lagoon=PlushStyle.Make("#129cab",FabKind.Satin,PatKind.Water,new double[]{0,0,0,.47},SeamKind.None);

        void Beam(double x,double y,double z,double xx,double yy,double zz,double size,string color)
        {
            double dx=xx-x,dy=yy-y,dz=zz-z;
            double run=Math.Sqrt(dx*dx+dz*dz);
            b.Box(new BoxOpts{W=Math.Sqrt(run*run+dy*dy)+size*.29,H=size,D=size,Seg=4,
                R=size*.15,Bottom=true,Style=Cloth(color),
                M=TRS((x+xx)*.5,(y+yy)*.5,(z+zz)*.5,-Math.Atan2(dz,dx),0,Math.Atan2(dy,run))});
        }

        void Canyon()
        {
            styles[Amber]=PlushStyle.Make(Amber,FabKind.Vinyl,PatKind.Lamp,new[]{.08,1.55,0,0},SeamKind.None);
            for(int x=Start;x<First-7;x++)
            {
                bool bore=Bore(x+.5),span=Span(x+.5);
                float half=6+EastValley.Ease(Start,640,x);
                Strip(x,x+1,0,half*2,.045f,bore?"#413752":span?"#525469":"#5c5060");
                if(x%7<4) Strip(x,x+1,0,.19f,.068f,Gold);
                for(int s=-1;s<=1;s+=2)
                {
                    Strip(x,x+1,s*(half-.42f),.16f,.066f,Ivory);
                    Strip(x,x+1,s*(half-.12f),.23f,.06f,x%6<3?Coral:Ivory);
                    Strip(x,x+1,s*(half+.62f),1.25f,.036f,span?Sea:"#e9ac6b");
                    if(x%2!=0 || bore || x>=1568 || !Protected(x+1)) continue;
                    double y=Y(x),z=Z(x)+s*Rail;
                    if(x%4==0)
                    {
                        Box(x,y+.46,z,.32,1.55,.32,span?Sea:Copper);
                        Box(x,y+1.26,z,.36,.21,.36,x%12==0?Amber:Ivory);
                    }
                    Beam(x,y+.89,z,x+2,Y(x+2)+.89,Z(x+2)+s*Rail,.36,span?Ivory:Gold);
                    if(span) Beam(x,y+.31,z,x+2,Y(x+2)+.31,Z(x+2)+s*Rail,.24,Coral);
                }
                if(x==856 || x==1200) Bake("Ribbon Canyon | road "+x);
            }
            Bake("Ribbon Canyon | coast highway");
            Portal(754,816,"HONEYCOMB");
            Portal(1166,1224,"SUNSTONE");
            Bake("Sandstone vaults");
            Bridge(Sky,56,true);
            Bridge(Arch,48,false);
            Bake("Sunrise span and arch");
            for(int section=0;section<4;section++)
            {
                b.Far=true;
                for(int i=0;i<100;i++)
                {
                    int x=667+section*216+rng.Next(216);
                    double z=Z(x)+(i%2==0?1:-1)*Rand(51,244);
                    if(Math.Abs(x-Sky)<83 || Math.Abs(x-Arch)<75 || x>1420 && z>0 || x>1480 && z>-118) continue;
                    double y=land.Height(x,(float)z),r=Rand(6,19);
                    if(y<0) continue;
                    // Tall outcrops run down to the valley floor even on a steep slope.
                    double bottom=Math.Min(y-6,Math.Max(-5,Y(x)-20));
                    Mesa(x,bottom,z,r,y-bottom+Rand(12,45));
                }
                for(int i=0;i<100;i++)
                {
                    int x=645+section*220+rng.Next(220);
                    if(Span(x) || Bore(x) || x>1460) continue;
                    double z=Z(x)+(i%2==0?1:-1)*Rand(11,34), y=land.Height(x,(float)z);
                    if(y<0 || Math.Abs(z-Z(x))<12) continue;
                    (x<856?shade:coastShade).Stamp(x,z,4,3,.58);
                    if(i%5==0)
                    {
                        double h=Rand(3,6);
                        Post(x,y-.42,z,.48,h,Jade);
                        Ball(x,y+h-.38,z,.49,.58,.49,Jade);
                        for(int s=-1;s<=1;s+=2)
                        {
                            double a=y+h*(s<0?.35:.53);
                            Box(x+s*.57,a,z,1.25,.68,.7,Jade);
                            Post(x+s*1.14,a-.23,z,.35,h*.34,Jade);
                            Ball(x+s*1.14,a+h*.34-.26,z,.38,.4,.38,Coral);
                        }
                    }
                    else
                    {
                        double r=Rand(.5f,2.1f);
                        Ball(x,y,z,r,r*.92,r*.91,i%3==0?"#85a449":i%2==0?"#dc8152":"#ac5848",8);
                    }
                }
                Bake("Painted mesas "+section);
            }
            Cove();
        }

        void Mesa(double x,double y,double z,double r,double height)
        {
            // Eroded beds share a continuous outline. Vary the grain without changing the scenery seed.
            const int steps=24;
            double[] levels={0,.24,.32,.38,.46,.50,.54,.68,.76,.84,.93,.98,1,1.01};
            double[] radii={1.14,1,.94,.83,.80,.84,.82,.74,.68,.70,.68,.6,.43,0};
            string[] beds={"#9d4c3c","#b85b40","#d17749","#be5737","#d97b48","#f5a55c",
                "#ca6640","#b65a40","#c36542","#d47447","#ee9558","#f5af69","#ef9855"};
            for(int k=0;k<beds.Length;k++)
            {
                double slope=(radii[k]-radii[k+1])*r/(height*(levels[k+1]-levels[k]));
                for(int i=0;i<=steps;i++)
                {
                    double a=2*Math.PI*i/steps, c=Math.Cos(a),s=Math.Sin(a);
                    double grain=.09*Math.Sin(3*a+x)+.05*Math.Cos(5*a+z)+.026*Math.Sin(7*a+y);
                    double len=Math.Sqrt(c*c+s*s*1.44+slope*slope);
                    int v=0;
                    for(int j=k;j<=k+1;j++)
                    {
                        double d=r*radii[j]*(1+grain);
                        double h=levels[j]+.018*radii[j]*Math.Sin(2*a+x+levels[j]);
                        v=b.AddVertex(new[]{x+c*d+.08*r*levels[j],y+height*h,z+.83*s*d},
                            new[]{c/len,slope/len,1.2*s/len},r*a,height*h,6.28*r,height,Cloth(beds[k]));
                    }
                    if(i==0) continue;
                    b.Idx.Add(v-3);b.Idx.Add(v-2);b.Idx.Add(v-1);
                    if(k+1<beds.Length){b.Idx.Add(v-1);b.Idx.Add(v-2);b.Idx.Add(v);}
                }
            }
        }

        void Portal(int start,int end,string title)
        {
            double z=Z(start);
            for(int x=start;x<end;x+=2)
            {
                double y=Y(x+1);
                bool ring=(x-start)%8==0;
                for(int s=-1;s<=1;s+=2)
                {
                    Box(x+1,y+1.9,z+s*8.98,2.16,6.1,1.52,ring?Copper:"#653447");
                    Box(x+1,y+1.02,z+s*8.12,2.17,.29,.21,ring?Ivory:Gold);
                    if(ring) Box(x+1,y+3.7,z+s*7.9,.94,1.48,.42,Amber);
                }
                for(int k=-7;k<=7;k++)
                {
                    double a=k*Pi/15;
                    Box(x+1,y+4.35+8.8*Math.Cos(a),z+8.8*Math.Sin(a),2.28,ring?2.18:1.84,2.17,
                        ring?"#de7749":"#663952",a);
                }
                if(ring) Box(x+1,y+11.83,z,1.24,.32,3.7,Amber);
            }
            double roof=Math.Max(Y(start),Y(end))+15;
            for(int x=start;x<end;x+=2)
            {
                double bottom=Y(x+1)+13;
                Box(x+1,(roof+bottom)*.5,z,2.26,roof-bottom+.36,38,Copper);
            }
            Mesa((start+end)*.5,roof-.26,z,33,43);
            foreach(int x in new[]{start,end})
            {
                double y=Y(x);
                foreach(int s in new[]{-1,1})
                {
                    Box(x,y+6,z+s*14,6,15,11.7,Copper);
                    for(int j=0;j<4;j++) Box(x,y+.69+j*1.28,z+s*9.65,6.5,1.26,3,j%2==0?Gold:Ivory);
                }
                for(int k=-7;k<=7;k++)
                {
                    double a=k*Pi/15;
                    Box(x,y+4.35+9.52*Math.Cos(a),z+9.52*Math.Sin(a),6.4,3.37,2.53,k%2==0?Ivory:"#ee9954",a);
                }
                Box(x,y+16,z,6,5,38,"#a54132");
                Board(x==start?x-3.45f:x+3.45f,(float)y+15.5f,(float)z,16,2.65f,title,Sea);
                for(int j=-2;j<=2;j++) Mesa(x,Y(x)+18,z+j*9,8,17+Math.Cos(j)*9);
            }
        }

        void Bridge(int x,int r,bool suspension)
        {
            double y=Y(x), z=Z(x);
            Box(x,y-.96,z,2*r,1.86,17.5,Sea);
            for(int s=-1;s<=1;s+=2)
            {
                double side=z+s*8.94;
                Box(x,y-.56,side,2*r,1.15,.79,Ivory);
                if(suspension)
                {
                    foreach(int p in new[]{x-36,x+36})
                    {
                        Box(p,y+6,side,2.6,47,2.18,Coral);
                        Box(p,y+29.7,side,2.95,.88,2.65,Ivory);
                        Ball(p,y+30.7,side,.8,1,.8,Amber);
                        Box(p,(y-17)*.5-4,side,3.4,y-9,3.3,Copper);
                        if(s==1)
                        {
                            Box(p,y+24,z,2.5,2.6,18,Coral);
                            Box(p,y+26,z,2.6,.73,18,Ivory);
                        }
                    }
                    double Cable(int k) => y+(Math.Abs(k)<=36?7+21*k*k/1296.0:28-(Math.Abs(k)-36)*1.28);
                    for(int k=-r;k<r;k+=4)
                    {
                        Beam(x+k,Cable(k),side,x+k+4,Cable(k+4),side,.62,Coral);
                        Post(x+k,y,side,.115,Cable(k)-y,Gold,6);
                    }
                }
                else
                {
                    double Arc(int k) => y-4-27*k*k/(r*r);
                    for(int k=-r;k<r;k+=4)
                    {
                        Beam(x+k,Arc(k),side,x+k+4,Arc(k+4),side,2.5,Coral);
                        Box(x+k,(y+Arc(k))*.5,side,.68,y-Arc(k),.78,Gold);
                    }
                }
            }
            WaterGrid(x-r-32,x+r+32,-256,256,4,lagoon);
        }
    }
}
