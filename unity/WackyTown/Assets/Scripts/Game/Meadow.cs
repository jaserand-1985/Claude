using System;
using UnityEngine;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    internal sealed partial class ValleyArt
    {
        SceneryShade shade = new SceneryShade(344,-256,512);
        Texture2D shadeMap;

        void Meadow()
        {
            shade.Stamp(511,-25,16,16,.74);
            b.Far=true;
            // Put tree groups beyond the fences. Keep the hill at the mill open for sight lines.
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<32;k++)
                {
                    float x=Rand(353,625),z=land.Center(x)+side*Rand(23,60);
                    if (Mathf.Abs(x-511)<32 && side<0 || x>540 && side>0) continue;
                    if (x>565 && Mathf.Abs(z+9)<32) continue;
                    for(int i=0;i<5;i++)
                    {
                        float px=x+Rand(-7,7), pz=z+Rand(-5,5);
                        if(Mathf.Abs(pz-land.Center(px))<19 || Mathf.Abs(pz-land.River(px))<24) continue;
                        float h=Rand(3.2f,10.8f), y=land.Height(px,pz);
                        shade.Stamp(px,pz,.71*h,.71*h,.58);
                        int first=b.VCount;
                        Post(px,y-.9,pz,h*.054,h*.67+1,Timber,7);
                        string c=i%2==0?"#195f50":"#34844b";
                        for(int j=0;j<3;j++)
                        {
                            float r=h*(.32f-j*.058f);
                            Ball(px,y+h*(.43+.215*j),pz,r,h*.235,r,c,9);
                        }
                        if(i%3==0) Ball(px,y+h*.94,pz,h*.105,h*.15,h*.105,"#85b13d",7);
                        b.Wind(first,y,h,h*.049);
                    }
                }

                for(int i=0;i<100;i++)
                {
                    float x=Rand(354,571),z=land.Center(x)+side*Rand(8.9f,15.1f);
                    float s=Rand(.45f,1.15f);
                    shade.Stamp(x,z,2.3*s,1.35*s,.47);
                    for(int j=0;j<4;j++)
                    {
                        float a=x+Rand(-1,1)*s, q=z+Rand(-.37f,.37f), y=land.Height(a,q);
                        float h=Rand(.32f,.93f)*s;
                        string color=j==1?"#aaca3d":j==2?"#508f33":"#287a44";
                        Ball(a,y+h*.33,q,h*.9,h*.77,h*.86,color,8);
                    }
                    if(i%4==0) Daisy(x,z,s);
                }

                // Wild grass at the foot of the panels, with intermittent clusters of daisies.
                for(int i=0;i<620;i++)
                {
                    float x=Rand(353,573),z=land.Center(x)+side*Rand(7.25f,16f);
                    float y=land.Height(x,z);
                    int tuft=b.VCount;
                    shade.Stamp(x,z,.56,.48,.32);
                    for(int k=-1;k<=1;k++)
                    {
                        double a=k*.43;
                        float h=Rand(.14f,.54f);
                        b.Sphere(new SphereOpts { R=1,Sx=.075,Sy=h*.63,Sz=.112,W=5,H=3,
                            Style=Cloth(k==0?"#abbe3e":"#538936"), M=TRS(x-k*.09,y+.37*h,z,k,a*.34,a) });
                    }
                    b.Wind(tuft,y,.46,.145);
                    if(i%23==0) Daisy(x,z,.53f);
                }

                // Two-colour fabric pennants slung along the fence, leaving long quiet stretches.
                for(int j=0;j<3;j++)
                {
                    int start=354+j*88;
                    for(int k=0;k<=4;k++)
                    {
                        float x=start+4*k,z=land.Center(x)+side*(13+Mathf.Min(1,(x-354)*.06f)*3);
                        float y=land.Height(x,z)+2.7f;
                        Post(x,y-1.32,z,.084,1.44,Timber,7);
                        Ball(x,y+.14,z,.17,.17,.17,Gold);
                        if(k==4) break;
                        float q=land.Center(x+4)+side*(13+Mathf.Min(1,(x+4-354)*.06f)*3);
                        for(int m=0;m<6;m++)
                        {
                            float t=(m+.5f)/6;
                            float a=x+4*t, zz=Mathf.Lerp(z,q,t);
                            float yy=Mathf.Lerp(y,land.Height(x+4,q)+2.7f,t)-1.33f*t*(1-t);
                            Box(a,yy,zz,.74,.065,.075,Ivory,0,-Math.Atan2(q-z,4));
                            Box(a,yy-.24,zz,.48,.51,.063,m%3==0?Red:m%3==1?Gold:Teal,0,-Math.Atan2(q-z,4));
                        }
                    }
                }
            }

            RiverBanks();
            b.Far=false;
        }

        void Daisy(double x,double z,double s)
        {
            double y=land.Height((float)x,(float)z);
            int stem=b.VCount;
            Post(x,y,z,.04,s,"#387333",5);
            for (int i=0;i<6;i++)
            {
                double a=i*Pi/3;
                Ball(x,y+s+s*.28*Math.Cos(a),z+s*.28*Math.Sin(a),.088*s,.18*s,.18*s,Ivory,6);
            }
            Ball(x-.08*s,y+s,z,.14*s,.21*s,.21*s,Gold,7);
            b.Wind(stem,y,s,.27*s);
        }

        void RiverBanks()
        {
            // Find the waterline in the same height field as the ground collider.
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<390;j++)
            {
                float x=Rand(350,710),z=land.River(x);
                float lo=0,hi=27;
                for(int i=0;i<8;i++)
                {
                    float t=(lo+hi)*.5f;
                    if(land.Height(x,z+side*t)<-1.51f) lo=t; else hi=t;
                }
                z+=side*lo;
                if(j%4==0)
                {
                    double s=Rand(.31f,1.15f);
                    Ball(x,-1.55,z,1.45*s,.77*s,s,j%8==0?"#878798":"#af9a81",8);
                    shade.Stamp(x,z,2*s,2*s,.6);
                }
                else if(j%4==1)
                {
                    for(int i=-2;i<=2;i++)
                    {
                        int reed=b.VCount;
                        float h=Rand(.81f,2.18f);
                        Post(x+.24*i,-1.97,z-.23*side,.078,h,"#65923c",6);
                        if(i%2==0) Ball(x+.24*i,-1.97+h,z-.23*side,.112,.275,.11,Timber,6);
                        b.Wind(reed,-1.97,h,.27*h);
                    }
                }
                else
                {
                    Ball(x,-1.512,z-side*.42, Rand(.32f,1.38f),.039,.135,"#c9f7de",7);
                    if(j%5==0) Ball(x+.54,-1.51,z-side*1.3,.52,.062,.49,"#54883c",8);
                }
            }
        }
    }
}
