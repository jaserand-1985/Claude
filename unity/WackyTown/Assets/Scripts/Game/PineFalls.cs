using System;
using WackyTown.Plush;
using static WackyTown.Town.WestRoute;

namespace WackyTown.Game
{
    internal sealed partial class WestArt
    {
        void Fir(double u,double y,double z,double h,bool snow)
        {
            int start=b.VCount;
            Post(u,y-h*.26,z,h*.054,h*.93,Wood);
            string col=h>14?"#164e49":h>9?"#246549":"#37774a";
            for(int j=0;j<3;j++)
            {
                double r=h*(.29-.062*j);
                Ball(u,y+h*(.39+.22*j),z,r,h*.24,r,j==1?"#27745b":col,9);
                if(snow) Ball(u,y+h*(.49+.22*j),z,r*.91,h*.18,r*.91,"#deeeeb",8);
            }
            b.Wind(start,y,h,h*.038);
            ao.Stamp(-u,z,h*.58,h*.58,.61);
        }

        void Forest()
        {
            b.Far=true;
            // Separate forest batches along the westing axis for camera frustum culling.
            for(int section=0;section<5;section++)
            {
                b.Far=true;
                for(int i=0;i<355;i++)
                {
                    double u=R(356,545)+section*190;
                    double z=i<226?R(-144,144):R(-328,328), d=Math.Abs(z-Center(u));
                    if(d<14 || u>1010 && Math.Abs(z)<104 || Tunnel(u) && d<23) continue;
                    if((Math.Abs(u-HighSpan)<33 || Math.Abs(u-LowSpan)<32) && d<85) continue;
                    double y=land.Height(u,z),h=R(6,19);
                    if(y>117 || y<-.5) continue;
                    if(i%6==0)
                    {
                        Ball(u,y,z,h*.32,h*.33,h*.38,i%12==0?Stone:"#655e68",7);
                        ao.Stamp(-u,z,h*.62,h*.55,.67);
                    }
                    else Fir(u,y,z,h,y>65);
                }
                Bake("Evergreen slope "+section);
            }
            b.Far=true;
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<170;i++)
                {
                    double u=R(365,1021);
                    if(Tunnel(u)||Bridge(u)||Math.Abs(u-HighSpan)<35||Math.Abs(u-LowSpan)<34) continue;
                    double z=Center(u)+s*R(13.5,32);
                    double y=land.Height(u,z);
                    Fir(u,y,z,R(5.3,13.2),y>68);
                }
                for(int i=0;i<194;i++)
                {
                    double u=R(358,1022),z=Center(u)+s*R(10.6,17.9);
                    if(Tunnel(u)||Bridge(u)) continue;
                    double y=land.Height(u,z);
                    double r=R(.69,2.2);
                    Ball(u,y,z,r,.79*r,r,i%3==0?"#98ac42":"#38824a",8);
                    Ball(u-.75,y+r*.45,z+.51,r*.58,r*.57,r*.49,"#4d9938",7);
                    ao.Stamp(-u,z,2*r,2*r,.49);
                }
            }
            for(int i=0;i<155;i++)
            {
                double u=R(1285,1347), z=R(-138,138);
                double y=land.Height(u,z);
                Fir(u,y,z,R(6,18),y>65);
            }
            b.Far=false;
        }

        void Village()
        {
            const string tar="#575668";
            const double y=4;
            for(int z=-60;z<=60;z+=60)
            {
                Flat(1049,1255,z-7,z+7,y+.052,Felt(tar));
                for(int u=1066;u<1240;u+=6)
                    if(Math.Abs(Math.IEEERemainder(u-1056,64))>11)
                        Flat(u,u+2.8,z-.1,z+.1,y+.076,Felt(Cream));
            }
            for(int u=FirstStreet;u<=LastStreet;u+=Block)
            {
                Flat(u-7,u+7,-67,67,y+.04,Felt(tar));
                for(int z=-49;z<51;z+=6)
                    if(Math.Abs(z)>10) Flat(u-.1,u+.1,z,z+2.6,y+.075,Felt(Cream));
                for(int z=-60;z<=60;z+=60)
                {
                    for(int i=-4;i<=4;i++)
                    {
                        if(u<LastStreet) Flat(u+7.4,u+9.4,z+i*1.37-.32,z+i*1.37+.32,y+.081,Felt(Cream));
                        if(z<60) Flat(u+i*1.37-.32,u+i*1.37+.32,z+7.4,z+9.4,y+.081,Felt(Cream));
                    }
                }
            }
            string[] paint={"#e68b44","#c34842","#67989c","#f2bf58","#a3748d","#4e8a69","#7694cc"};
            for(int i=0;i<3;i++)
            for(int side=-1;side<=1;side+=2)
            {
                int u=1088+64*i, z=30*side;
                Box(u,4.075,z,49.6,.23,45.7,"#d4b697");
                for(int s=-1;s<=1;s+=2)
                {
                    Box(u,4.52,z+s*20,7.8,.83,1.48,Wood);
                    for(int k=-4;k<=4;k++)
                    {
                        Ball(u+k*.82,5,z+s*20,.62,.58,.68,k%2==0?Pine:"#629c42");
                        Ball(u+k*.82,5.5,z+s*20,.32,.27,.32,k%2==0?Red:"#fff7b5");
                    }
                    town.AddBox(-u-3.9,z+s*20-.7,-u+3.9,z+s*20+.7,5.6,"planter");
                    double x=u+s*21.88;
                    Fir(x,4.17,z,7.8,false);
                    town.AddCircle(-x,z,.51,12,"tree");
                    for(int k=-1;k<=1;k+=2)
                    {
                        double q=z+k*10;
                        Box(x,4.74,q,1.55,.41,4.6,Wood);
                        Box(x-s*.69,5.34,q,.31,1.36,4.6,Brass);
                        for(int a=-1;a<=1;a+=2) Box(x,4.43,q+a*1.8,1.28,.59,.39,Ink);
                        town.AddBox(-x-.81,q-2.3,-x+.81,q+2.3,6,"bench");
                    }
                }
                for(int col=-1;col<=1;col+=2)
                for(int row=-1;row<=1;row+=2)
                {
                    int code=4*i+(side+1)*3+col+row*2+6;
                    if(i==1 && side>0 && col<0)
                    {
                        Fir(u-10,4,z+row*8,row<0?13:17,false);
                        town.AddCircle(-u+10,z+row*8,1,17,"tree");
                        continue;
                    }
                    Chalet(u+col*11.5,z+row*10,paint[code%paint.Length],code%3,row);
                }
                for(int a=-1;a<=1;a+=2)
                for(int k=-1;k<=1;k+=2)
                {
                    double x=u+a*22.4,q=z+k*19.7;
                    Post(x,4,q,.16,4.15,Ink);
                    Box(x,8.31,q,.78,1.05,.78,Yellow);
                    Box(x,8.96,q,1.16,.27,1.16,Red);
                    town.AddCircle(-x,q,.2,9,"lamp");
                    ao.Stamp(-x,q,1.7,1.7,.64);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<7;i++)
                {
                    int u=1060+i*31;
                    Chalet(u,83*s,paint[(i+2+s)%7],i%3,-s);
                    Fir(u+12,4,77*s,10+i%5,false);
                    town.AddCircle(-u-12,77*s,.72,16,"tree");
                }
                for(int i=-2;i<=2;i++)
                    if(i!=0) Fir(1268,4,i*22+s*5,12+2*i,false);
                for(int j=0;j<14;j++)
                {
                    int u=1040+j*17;
                    Box(u,5,97*s,17.36,2.5,2,Pine);
                }
                town.AddBox(-1281,s*97-1,-1032,s*97+1,7,"hedge");
                Box(1034,5,53*s,2,2.7,88,Pine);
                town.AddBox(-1035,s*53-44,-1033,s*53+44,7,"hedge");
            }
            Box(1280,5,0,2.3,2.8,196,Pine);
            town.AddBox(-1281,-98,-1279,98,7,"hedge");
            // The village green and fountain occupy the open half-block.
            Box(1142,4.22,30,18,.17,32,"#80b558");
            Post(1142,4.28,30,5.8,.96,Stone);
            Post(1142,5.21,30,5.16,.18,"#36bcd1");
            Post(1142,5.25,30,1.17,2.4,Cream);
            Post(1142,7.63,30,2.23,.36,Brass);
            Ball(1142,8.6,30,.91,1.42,.91,"#64cfe9");
            town.AddCircle(-1142,30,5.8,10,"fountain");
            ClockTower();
        }

        void Chalet(double u,double z,string color,int n,int face)
        {
            double h=8+2.65*n;
            Box(u,4+h*.5,z,17,h,14,color);
            town.AddBox(-u-8.5,z-7,-u+8.5,z+7,4+h,"chalet");
            ao.Stamp(-u,z,17,15,.67);
            Box(u,4.54,z,17.28,.77,14.29,Wood);
            Box(u,4+h,z,17.45,.44,14.46,Wood);
            Box(u,4+h+.65,z,16.7,1.6,10,color);
            Box(u,4+h+1.86,z,16.7,1.07,5.8,color);
            Box(u,4+h+2.6,z,16.7,.68,2.8,color);
            for(int s=-1;s<=1;s+=2)
            {
                Box(u,4+h+1.44,z+4*s,18.75,.91,9.72,n==1?Red:Ink,s*.42);
                Box(u,4+h+1.92,z+4*s,18.84,.24,9.7,n==1?"#eb7654":"#55758a",s*.42);
                for(int k=-1;k<=1;k+=2)
                    Box(u+s*8.36,4+h*.5,z+k*6.91,.41,h,.42,Wood);
                for(int j=0;j<=n;j++)
                for(int k=-1;k<=1;k+=2)
                {
                    double cy=7.04+j*3.21;
                    Box(u+s*8.59,cy,z+k*3.46,.36,2.54,2.8,Cream);
                    Box(u+s*8.8,cy,z+k*3.46,.14,2.18,2.44,j==0?Blue:Yellow);
                    Box(u+k*5.35,cy,z+s*7.12,3.56,2.69,.32,Cream);
                    Box(u+k*5.35,cy,z+s*7.31,3.19,2.31,.13,j==0?"#31556c":"#ffe097");
                    Box(u+k*5.35,cy,z+s*7.42,.18,2.31,.11,Wood);
                }
            }
            Box(u,6,z+face*7.27,3.6,4,.6,Wood);
            Box(u,6.14,z+face*7.62,2.99,3.57,.25,Blue);
            Box(u,6.85,z+face*7.81,2.39,1.53,.12,"#ffe097");
            for(int s=-1;s<=1;s+=2)
            {
                Box(u+s*8.84,6.88,z,.23,5.4,.42,Cream);
                for(int k=-1;k<=1;k+=2)
                {
                    Box(u+s*8.92,7.01,z+3.46*k,.15,2.31,.18,Cream);
                    Box(u+s*8.98,5.7,z+3.46*k,.73,.26,3.29,Wood);
                    Box(u+s*5.35,5.57,z+face*7.45,4.11,.73,.84,Wood);
                    for(int m=-1;m<=1;m++)
                        Ball(u+s*5.35+1.13*m,6.1,z+face*7.74,.74,.4,.42,m==0?Red:Pine,7);
                }
            }
            Box(u+4,4+h+3.9,z-2,1.67,4.2,1.69,Wood);
            Box(u+4,4+h+6,z-2,2,.39,2,Stone);
            for(int j=-5;j<=5;j++)
                Box(u+j*1.37,8.68,z+face*7.92,1.39,.35,2.06,j%2==0?Cream:n==1?Pine:Red,face*.21);
        }

        void ClockTower()
        {
            const int u=1267;
            Box(u,17,0,14,26,14,Red);
            Box(u,28,0,14.8,2,14.8,Cream);
            Box(u,33,0,12,9,12,Wood);
            for(int i=0;i<6;i++) Box(u,38+i*1.83,0,16-2.46*i,2.14,16-2.46*i,Pine);
            Ball(u,49,0,1.27,1.4,1.27,Yellow);
            for(int s=-1;s<=1;s+=2)
            {
                Box(u,33,4*s,13.56,8,.67,Cream);
                Box(u-7.14,18.44,6*s,.41,18,.84,Cream);
            }
            Box(u,33,0,12.8,6,6,Ink);
            Ball(u-6.71,33,0,.4,3.03,3.03,Brass);
            Box(u-7.13,33,0,.29,4.61,.3,Wood);
            Box(u-7.13,33,0,.29,.3,4.61,Wood);
            Ball(u-7.28,20,0,.52,5.5,5.5,Ink,26);
            Ball(u-7.65,20,0,.4,4.96,4.96,Cream,24);
            for(int i=0;i<12;i++)
                Box(u-8.06,20+4.15*Math.Cos(i*Pi/6),4.15*Math.Sin(i*Pi/6),.18,.8,.3,Wood,i*Pi/6);
            Box(u-8.21,21.52,.84,.25,3.74,.36,Ink,.51);
            Box(u-8.24,20.66,-1.12,.25,2.61,.43,Ink,-1.05);
            Ball(u-8.41,20,0,.36,.47,.47,Yellow);
            Board(u-7.83,11.26,0,12,2.59,"PINE FALLS",Pine);
            town.AddBox(-1274,-7,-1260,7,49,"clock tower");
            ao.Stamp(-u,0,19,19,.72);
        }
    }
}
