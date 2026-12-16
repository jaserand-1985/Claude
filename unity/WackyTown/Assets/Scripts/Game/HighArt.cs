using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WackyTown.Town;
using WackyTown.Plush;
using static WackyTown.Town.HighRoute;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    internal sealed partial class HighArt : IDisposable
    {
        const string Cream="#fff1c9",Sun="#ffc14b",Red="#be4432",Iron="#284356",Green="#13726e",RoadInk="#545364";
        readonly GameObject signs=new GameObject("Skyline Pass signs");
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Dictionary<string,PlushStyle> colors=new Dictionary<string,PlushStyle>();
        readonly TownBuilder town;
        readonly HighPass pass;
        PlushBuilder b=new PlushBuilder {Far=true};
        PlushStyle Felt(string color)
        {
            if(!colors.TryGetValue(color,out var style))
            {
                style=PlushStyle.Make(color,FabKind.Felt,(color==RoadInk || color=="#665969")?PatKind.Highway:PatKind.None,seam:SeamKind.None);
                colors.Add(color,style);
            }
            return style;
        }
        void Box(double x,double y,double s,double w,double h,double d,string color)
        {
            b.Box(new BoxOpts{W=w,H=h,D=d,R=Math.Min(.45,Math.Min(w,Math.Min(h,d))*.15),
                Seg=4,Bottom=true,M=TRS(x,y,-s),Style=Felt(color)});
        }
        void Face(double[] a,double[] c,double[] d,double[] e,string color,bool both=false)
        {
            b.Quad(new QuadOpts{Pts=new[]{a,c,d,e},Panel=new[]{2.0,2.0},Style=Felt(color)});
            if(both) b.Quad(new QuadOpts{Pts=new[]{e,d,c,a},Panel=new[]{2.0,2.0},Style=Felt(color)});
        }
        void Flat(double x,double y,double s,double w,double d,string color)
        {
            double[] P(int i,int j)=>new[]{x+i*w*.5,y,-s-j*d*.5};
            Face(P(-1,-1),P(1,-1),P(1,1),P(-1,1),color);
        }
        void Bake(string name)
        {
            meshes.Add(TownFrame.ToMesh(b,"Skyline | "+name));
            b=new PlushBuilder {Far=true};
        }
        void Board(double x,double y,double s,double w,double h,string title,string color,string reverse=null)
        {
            Box(x,y,s,w+.26,h+.27,.37,Cream);
            for(int side=-1;side<=1;side+=2)
            {
                Box(x,y,s+.19*side,w,h,.15,color);
                var go=new GameObject(title);
                go.transform.SetParent(signs.transform,false);
                go.transform.SetPositionAndRotation(new Vector3((float)x,(float)y,(float)s+side*.3f),Quaternion.Euler(0,side>0?180:0,0));
                var text=go.AddComponent<TextMeshPro>();
                text.font=Resources.Load<TMP_FontAsset>("Fonts/LuckiestGuy SDF");
                text.alignment=TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta=new Vector2((float)w-.23f,(float)h-.1f);
                text.enableAutoSizing=true;
                text.fontSizeMin=1;
                text.fontSizeMax=(float)h*9;
                text.color=new Color(1,.966f,.83f);
                text.text=side>0 && reverse!=null?reverse:title;
            }
        }

        void ElevationMarker(int s)
        {
            // Leave the entire shoulder clear. Both faces give the same local elevation.
            double x=X(s)+13.75;
            double ground=pass.Height(x,s),y=Math.Max(ground,Y(s))+3.15;
            for(int i=-1;i<=1;i+=2)
            {
                double post=x+i*2.7;
                double foot=pass.Height(post,s)-.25;
                Box(post,(y+foot)*.5,s,.25,y-foot,.25,Iron);
                town.AddCircle(post,-s,.145,y,"post");
            }
            Board(x,y,s,8,1.95,ElevationLabel(s),Iron);
            Box(x,y+1.23,s,8.25,.22,.43,Sun);
        }

        void Gate(int s,string title,string reverse)
        {
            double x=X(s),y=Y(s);
            foreach(int side in new[]{-1,1})
            {
                Box(x+side*9,y+4,s,.56,8,.56,Iron);
                town.AddCircle(x+side*9,-s,.3,y+8,"post");
            }
            Board(x,y+7.6,s,18.5,2.6,title,Green,reverse);
        }
        public HighArt(HighPass land,TownBuilder builder)
        {
            town=builder;
            pass=land;
            Gate(NoelStart+4,"CHRISTMAS TOWN   1 MI","SUMMIT CITY");
            Gate(330,"SKYLINE PASS","WACKY TOWN");
            Gate(987,"JUNIPER RIDGE   "+ElevationLabel(987),"WACKY TOWN   "+ElevationLabel(987));
            Gate(1248,"SUMMIT CITY  "+MilesToSummit(1248).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" MI","JUNIPER RIDGE");
            Gate(3968,"SUMMIT CITY   "+ElevationLabel(3968),"JUNIPER RIDGE   "+ElevationLabel(3968));
            Gate(3480,"VALLEY LOOKOUT   "+ElevationLabel(3480),"JUNIPER RIDGE   "+ElevationLabel(3480));
            foreach(int s in new[]{503,720,1364,1745,2126,2317,2507,2888,3174,3269,3657,4400,4670,5280,5580})
                ElevationMarker(s);
            Flat(-12,422.06,3524,214,20,"#ad7954");
            Flat(-145,422.07,3522,54,64,"#d4a36d");
            // End the beam and collision box at the last post outside the highway shoulder.
            const int railStart=-170,firstPost=-168,spacing=6,railNorth=3490;
            int lastPost=firstPost+spacing*(int)Math.Floor((X(railNorth)-Rail-.2-firstPost)/spacing);
            for(int i=firstPost;i<=lastPost;i+=spacing)
            {
                Box(i,422.56,railNorth,.36,1.15,.36,Iron);
                Box(i,423.2,railNorth,.4,.28,.4,Sun);
            }
            Box((railStart+lastPost)*.5,422.62,railNorth,lastPost-railStart,.31,.26,Iron);
            town.AddBox(railStart,-railNorth-.14,lastPost,-railNorth+.14,422.78,"rail");
            for(int i=-112;i<87;i+=8) Flat(i,422.10,3524,4,.16,Cream);
            for(int i=-162;i<=-124;i+=6) Flat(i,422.10,3498,.16,10,Cream);
            Board(70,425,3534,14,2.8,"<  LOOKOUT",Green);
            Box(70,423,3534,.4,2,.4,Iron);
            Bake("wayfinding");
            for(int s=306;s<Finish;s+=2)
            {
                bool span=Bridge(s+1),bore=Tunnel(s+1);
                double[] P(int k,double x,double h)=>new[]{X(k)+x,Y(k)+h,-(double)k};
                void Band(double a,double h,double a1,double h1,string color,bool both=false)=>
                    Face(P(s,a,h),P(s,a1,h1),P(s+2,a1,h1),P(s+2,a,h),color,both);
                double half=s<344?6:7;
                Band(-half,.075,half,.075,bore?"#353546":span?"#665969":RoadInk);
                bool junction=false;
                foreach(int city in Cities) if(Math.Abs(s+1-city)<116 && Math.Abs(s+1-city-Math.Round((s+1-city)/54.0)*54)<7) junction=true;
                if(!junction && s%8<4) Band(-.11,.102,.11,.102,Sun);
                for(int i=-1;i<=1;i+=2)
                {
                    if(!junction && !(i<0 && s>=3514 && s<3534))
                    {
                        double a=i*(half-.4);
                        Band(a-.095,.098,a+.095,.098,Cream);
                        if(s>=344) Band(i<0?-8.5:7,.059,i<0?-7:8.5,.059,span?Red:"#bd976b");
                    }
                    double w=i*Rail;
                    if(bore)
                    {
                        if(i<0) Band(-16,11.05,16,11.05,"#8b7a74",true);
                        Band(i*15,11,i*25,42,"#83767a",true);
                        Band(w,0,w,6,"#625766",true);
                        Band(w,6,i*5,10,"#524957",true);
                        Band(i*5,10,0,11,"#383849",true);
                        Band(i*7,7.65,i*6.65,7.97,Sun,true);
                        if(s%8==0)
                        {
                            Box(X(s)+w,Y(s)+3,s,.6,6.4,.6,Iron);
                            Box(X(s)+i*8.12,Y(s)+4.5,s,.22,.55,1.4,Cream);
                        }
                    }
                    else if(Guard(s+1))
                    {
                        Band(w,.45,w,1.14,span?Red:Sun,true);
                        Band(w-.18,1.15,w+.18,1.15,Cream);
                        if(s%6==0) Box(X(s)+w,Y(s)+.58,s,.38,1.45,.38,Iron);
                    }
                    if(span) Band(w,-2,w,.05,Iron,true);
                }
                if(s%200==0 || s==Finish-2) Bake("road "+s);
            }
            foreach(int c in Bridges) Viaduct(c);
            foreach(int c in Tunnels) Portal(c);
            foreach(int c in Cities) City(c);
            Forest();
            Christmas();
        }
        void Portal(int c)
        {
            double x=X(c),y=Y(c);
            // The rock mantle above the cut leaves the road on terrain throughout the bore.
            for(int k=0;k<5;k++)
            {
                double a=(k-2)*13;
                b.Sphere(new SphereOpts{R=1,Sx=27,Sy=29+6*Math.Cos(k*3),Sz=34,W=12,H=10,
                    M=TRS(x+a,y+48+6*Math.Cos(k*3),-c+5*Math.Sin(k*2)),Style=Felt(k%2==0?"#796d72":"#83787b")});
            }
            Box(x,y+20,c,34,17,72,"#827677");
            for(int i=-1;i<=1;i+=2)
            {
                int s=c+i*38;

                for(int j=-1;j<=1;j+=2)
                {
                    Box(x+j*13,Y(s)+5,s,9,17,5,"#958880");
                    Box(x+j*9,Y(s)+3,s,.9,7,6,Cream);
                    for(int k=0;k<5;k++) Box(x+j*(8.5-.72*k),Y(s)+6+k,s,1.46,1.24,6,Cream);
                }
                Box(x,Y(s)+10.8,s,11,1.25,6,Cream);
                Board(x,Y(s)+13,s+i*2.65,14,2.1,c==612?"BADGER BORE":c==1530?"QUARTZ TUNNEL":c==2670?"EAGLE ROCK":c==NoelTunnel?"NORTH STAR":"CLOUD GATE",Iron);
            }
            Bake("tunnel "+c);
        }
        void Viaduct(int c)
        {
            double x=X(c);
            for(int k=-1;k<=1;k+=2)
            {
                int s=c+k*(Half(c)-24);
                double y=Y(s);
                for(int i=-1;i<=1;i+=2)
                {
                    Box(x+i*9.4,y*.5+14,s,2.6,y+28,4,Red);
                    Box(x+i*9.4,y+29,s,3,3,4.4,Cream);
                }
                Box(x,y+24,s,20,3,4,Red);
                Box(x,y-5,s,18,5,4,Iron);
                Box(x,y*.77,s,17,4,3,Red);
            }
            int r=Half(c)-24;
            for(int i=-1;i<=1;i+=2)
            {
                double[] Cable(int k,double h)=>new[]{x+i*8.2,Y(c+k)+5+22*k*k/(double)(r*r)+h,-(double)(c+k)};
                for(int k=-r;k<r;k+=4)
                {
                    Face(Cable(k,0),Cable(k,1),Cable(k+4,1),Cable(k+4,0),Sun,true);
                    double h=Cable(k,0)[1]-Y(c+k);
                    Box(x+i*8.2,Y(c+k)+h*.5,c+k,.22,h,.22,Red);
                }
            }
            Bake("viaduct "+c);
        }
        void City(int c)
        {
            bool peak=c==Summit;
            double x=X(c),y=Y(c);
            string[] palette=peak?new[]{"#668fab","#477086","#705e85","#3b7380"}:new[]{"#ba604b","#d2914c","#387e75","#c98472"};
            var rng=new System.Random(c);
            for(int i=-2;i<=2;i++)
            {
                if(i!=0) Flat(x+i*54,y+.055,c,14,230,RoadInk);
                Flat(x,y+.085,c+i*54,230,14,RoadInk);
                for(int j=-2;j<=2;j++)
                    for(int k=-4;k<=4;k+=2) Flat(x+54*j+k,y+.115,c+54*i+8,.95,2.2,Cream);
            }
            for(int i=-2;i<2;i++)
            {
                for(int j=-2;j<2;j++)
                {
                    double u=x+54*i+27,v=c+54*j+27;
                    Box(u,y+.1,v,39,.22,39,"#e3c699");
                    double h=peak?rng.Next(16,60):rng.Next(8,21);
                    Box(u,y+h*.5,v,29,h,28,palette[rng.Next(4)]);
                    Box(u,y+h,v,31,1.8,30,peak?Cream:Red);
                    Box(u,y+h+2,v,18,3,17,peak?Iron:"#975046");
                    town.AddBox(u-14.5,-v-14,u+14.5,-v+14,y+h+3.5,"building");
                    for(int k=-1;k<=1;k+=2)
                    {
                        for(int f=6;f<h-1;f+=5)
                        {
                            string glass=(f+i+j)%3==0?"#ffcb66":"#92d5d4";
                            Box(u,y+f,v+k*14,24,2.4,.32,glass);
                            Box(u+k*14.5,y+f,v,.32,2.4,22,glass);
                        }
                        for(int m=-10;m<=10;m+=5)
                        {
                            Box(u+m,y+h*.5,v+k*14.28,.63,h,.35,peak?Iron:Cream);
                            Box(u+k*14.78,y+h*.5,v+m,.35,h,.63,peak?Iron:Cream);
                        }
                        Box(u,y+2,v+14*k,6,4,.5,Iron);
                        Box(u,y+4,v+15*k,11,.6,3,Sun);
                        Box(u+k*16,y+2.9,v+16,.22,5.8,.22,Iron);
                        Box(u+k*16,y+5.9,v+16,.87,1.1,.87,Sun);
                    }
                }
                Bake("district "+c+" "+i);
            }
        }
        void Forest()
        {
            var rng=new System.Random(7014);
            for(int i=0;i<2400;i++)
            {
                if(i>0 && i%120==0) Bake("woodland "+i);
                int s=370+(i/120)*198+rng.Next(198);
                double x=rng.Next(-335,336);
                if(Math.Abs(x-X(s))<18 || Math.Abs(s-Juniper)<130 || Math.Abs(s-Summit)<130 ||
                    Math.Abs(s-Vista)<62 || Bridge(s)) continue;
                double y=pass.Height(x,s),h=5+rng.NextDouble()*11;
                if(y>490) continue;
                Box(x,y+h*.22,s,.68,h*.62,.68,"#704535");
                for(int k=0;k<2;k++)
                {
                    double w=h*(.25-k*.07);
                    b.Sphere(new SphereOpts{R=1,Sx=w,Sy=.34*h,Sz=w,W=6,H=4,M=TRS(x,y+h*(.49+.24*k),-s),
                        Style=Felt(k==0?"#19574b":y>395?"#e8f0ea":i%5==0?"#81a846":"#367760")});
                }
                town.AddCircle(x,-s,.32,y+h*.6,"tree");
            }
            Bake("tree line");
        }
        public void Draw(Material plush,bool visible,float seconds,float north)
        {
            if(signs.activeSelf!=visible) signs.SetActive(visible);
            if(visible) foreach(var mesh in meshes)
                if(mesh.bounds.min.z<north+4900 && mesh.bounds.max.z>north-4900)
                    Graphics.DrawMesh(mesh,Matrix4x4.identity,plush,0);
            if(visible && Math.Abs(north-NoelBridge)<1400)
            {
                DrawExpress(plush,seconds,north);
                DrawFestival(plush,seconds);
            }
        }
        public void Dispose()
        {
            foreach(var mesh in meshes) EastValley.Free(mesh);
            EastValley.Free(express);
            ReleaseFestival();
            EastValley.Free(signs);
        }
    }
}
