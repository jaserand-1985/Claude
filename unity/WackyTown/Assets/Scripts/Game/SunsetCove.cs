using System;
using WackyTown.Plush;
using static WackyTown.Town.CanyonRoute;

namespace WackyTown.Game
{
    internal sealed partial class ValleyArt
    {
        void Palm(double x,double z,double h)
        {
            const double y=3;
            int palm=b.VCount;
            Post(x,y,z,.42,h,Timber);
            for(int k=0;k<6;k++) Post(x,y+h*(k+.5)/6,z,.47,.16,"#da9657");
            for(int i=0;i<8;i++)
            {
                double a=i*Pi/4+x,c=Math.Cos(a),s=Math.Sin(a);
                double r=h*.45;
                string green=i%2==0?Jade:"#79a739";
                Beam(x,y+h,z,x+c*r*.52,y+h+1,z+s*r*.52,.81,green);
                Beam(x+c*r*.52,y+h+1,z+s*r*.52,x+c*r,y+h-.6,z+s*r,.68,green);
            }
            Ball(x,y+h-.35,z+.43,.56,.68,.53,Copper);
            b.Wind(palm,y,h,h*.074);
            coastShade.Stamp(x,z,h*.75,h*.75,.65);
            town.AddCircle(x,z,.42,y+h,"palm");
        }

        void House(int x,int z,int s,int style)
        {
            string[] walls={"#fff1c5","#ffa371","#f9ce59","#ffb7a1","#9bdacd","#ffefca"};
            string[] trims={Sea,Coral,"#2976a0","#c55051","#2d8073",Copper};
            string trim=trims[style%6];
            int floors=1+style%3;
            double top=3+4*floors,front=z-s*9;
            Box(x,(top+3)*.5,z,19,top-3,18,walls[style%6]);
            town.AddBox(x-9.5,z-9,x+9.5,z+9,top+1,"shop");
            coastShade.Stamp(x,z,21,21,.78);
            Box(x,top+.28,z,19.7,.6,18.7,trim);
            Box(x,top+.88,z,18.8,.74,17.8,Ivory);
            for(int f=0;f<floors;f++)
            for(int i=-1;i<=1;i++)
            {
                double y=5+f*4;
                Box(x+i*5.6,y,front-s*.09,3.55,2.68,.25,trim);
                Box(x+i*5.6,y,front-s*.22,2.95,2.24,.18,Dark);
                Box(x+i*5.6,y,front-s*.31,.18,2.23,.13,Ivory);
                Box(x+i*5.6,y-1.32,front-s*.29,3.8,.26,.56,Ivory);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(x+side*9.56,y,z+i*5,.21,2.54,2.9,trim);
                    Box(x+side*9.69,y,z+i*5,.16,2.13,2.4,"#345970");
                    Box(x+side*9.81,y,z+i*5,.17,2.18,.18,Ivory);
                }
            }
            for(int i=-7;i<=7;i++)
            {
                string stripe=i%2==0?Ivory:trim;
                Box(x+i*1.21,6.83,front-s*1.1,1.22,.28,2.43,stripe,-s*.23);
                Box(x+i*1.21,6.35,front-s*2.22,1.22,.57,.24,stripe);
            }
            if(style%3==1) Ball(x,top+1,z,5,4,5,trim,17);
            if(style%3==2)
            {
                Box(x,top+1,z,10,2.3,9,trim);
                Box(x,top+2.31,z,10.5,.34,9.5,Ivory);
                for(int k=-1;k<=1;k++)
                    Box(x+k*3,top+1,z-s*4.57,1.45,1.58,.15,Dark);
            }
            if(floors>1)
            {
                Box(x,7.35,front-s*.94,16,.24,1.94,trim);
                Box(x,8.54,front-s*1.88,16,.21,.22,Ivory);
                for(int k=-7;k<=7;k++)
                    Box(x+k*1.06,7.95,front-s*1.88,.13,1.13,.15,trim);
            }
            double door=front-s*.44;
            Box(x,4.7,door,2.67,3.44,.29,trim);
            Ball(x+.84,4.6,door-s*.17,.15,.15,.15,Amber);
            for(int k=-1;k<=1;k+=2)
            {
                Box(x+k*5.5,3.53,front-s*.81,4.1,.72,1.26,Copper);
                for(int j=-2;j<=2;j++)
                {
                    double a=x+k*5.5+j*.78;
                    Ball(a,3.99,front-s*.81,.55,.46,.57,Jade,7);
                    Ball(a,4.36,front-s*.81,.23,.22,.24,j%2==0?Coral:Gold,6);
                }
            }
        }

        void Cove()
        {
            Harbor();
            for(int i=0;i<24;i++)
            {
                double x=Rand(2030,2200), z=Rand(-255,415);
                Ball(x,-6,z,Rand(26,70),Rand(12,58),Rand(32,80),i%2==0?Jade:"#69a255",15);
            }
            for(int i=0;i<6;i++)
            {
                int x=1595+i*31;
                for(int s=-1;s<=1;s+=2)
                {
                    Post(x+s*3,-5,88,.45,8.4,Timber);
                    Post(x+s*3,-5,125,.45,8.4,Timber);
                }
                Box(x,2.65,106,7,.6,40,"#b87346");
            }
            for(int i=0;i<5;i++)
            {
                double x=1610+i*31;
                Post(x,3,76,.14,3.2,Timber);
                Ball(x,6.14,76,3.8,1.13,3.8,i%2==0?Coral:Sea,13);
                Ball(x,6.87,76,2.45,.56,2.45,Ivory,13);
                Ball(x,7.3,76,.34,.28,.34,Gold);
                Box(x,3.62,76,3,.35,1.76,Timber);
                Box(x,3.34,77.56,3,.32,.55,Timber);
                Box(x,3.34,74.44,3,.32,.55,Timber);
                town.AddBox(x-1.55,74.1,x+1.55,77.9,4,"table");
            }
            Bake("Sunset Cove | marina");
            for(int s=-1;s<=1;s+=2)
            {
                Post(1556,Y(1556)-.5,Z(1556)+s*9,.68,11,Sea);
                Ball(1556,Y(1556)+10.42,Z(1556)+s*9,.86,1,.86,Amber);
            }
            Board(1556,(float)Y(1556)+8.72f,(float)Z(1556),19,3,"SUNSET COVE",Coral);
            Board(630,(float)Y(630)+8,(float)Z(630),18,2.6f,"RIBBON CANYON",Sea);
            for(int s=-1;s<=1;s+=2) Post(630,Y(630)-.5,Z(630)+s*9,.54,9.9,Copper);
            for(int z=-64;z<=64;z+=64)
            {
                Patch(1577,1783,z-7,z+7,z-7,z+7,3.055f,3.055f,Cloth("#5c5060"));
                for(int x=1594;x<1770;x+=6)
                    if(Math.Abs(Math.IEEERemainder(x-First,64))>10)
                        Box(x,3.073,z,3,.02,.18,Ivory);
            }
            for(int x=First;x<=Last;x+=64)
            {
                Patch(x-7,x+7,-71,71,-71,71,3.04f,3.04f,Cloth("#5c5060"));
                for(int z=-64;z<=64;z+=64)
                for(int i=-4;i<=4;i++)
                {
                    if(x<Last) Box(x+8.4,3.083,z+1.4*i,2.2,.02,.63,Ivory);
                    if(z<64) Box(x+1.4*i,3.083,z+8.4,.63,.02,2.2,Ivory);
                }
            }
            Bake("Sunset Cove | boulevard");
            for(int x=First+32;x<Last;x+=64)
            {
                foreach(int z in new[]{-32,32})
                {
                    Box(x,3.061,z,49.6,.21,49.6,"#ffd998");
                    foreach(int s in new[]{-1,1})
                    {
                        Palm(x+21*s,z,8);
                        Palm(x,z+20*s,10);
                        for(int j=-1;j<=1;j+=2)
                        {
                            int style=(x-First)/32+j+2*s+(z>0?10:7);
                            House(x+j*11,z+s*10,-s,style);
                        }
                    }
                }
                Bake("Sunset Cove | arcade "+x);
            }
            for(int i=-4;i<=4;i++)
            {
                if(i!=0) Palm(1787,i*18,9+(i%2)*2);
                Palm(1680+i*23,79,8+(i%3));
                Box(1680+i*23,3.53,84,23,.84,.62,Sea);
            }
            town.AddBox(1576,83.5,1784,84.5,4,"seawall");
            town.AddBox(1790,-78,1791,84,4,"seawall");
            Box(1790,3.51,3,.8,.94,162,Ivory);
            const int beacon=1800;
            Post(beacon,-3,0,9.5,6,Timber,20);
            for(int i=0;i<7;i++) Post(beacon,3+i*4,0,7-.46*i,4.1,i%2==0?Ivory:Coral,24);
            Post(beacon,31,0,5.6,1.48,Sea,20);
            Post(beacon,32.45,0,3.48,5.4,Amber,20);
            for(int i=0;i<8;i++)
                Post(beacon+3.54*Math.Cos(i*Pi/4),32,3.54*Math.Sin(i*Pi/4),.21,6,Dark);
            Ball(beacon,38,0,5.7,3,5.7,Coral,21);
            Post(beacon,40,0,.31,4,Gold);
            Ball(beacon,44,0,.68,.68,.68,Amber);
            Board(1792,9,0,10.3f,2.4f,"SUNSET PIER",Sea);
            Bake("Sunset Pier | lighthouse");
        }
    }
}
