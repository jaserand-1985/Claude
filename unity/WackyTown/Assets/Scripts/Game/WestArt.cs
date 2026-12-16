using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WackyTown.Town;
using WackyTown.Plush;
using static WackyTown.Town.WestRoute;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    internal sealed partial class WestArt : IDisposable
    {
        // All geometry uses positive westing u; only these mesh helpers convert to game coordinates.
        readonly WestPass land;
        readonly TownBuilder town;
        readonly GameObject signs=new GameObject("Pine Falls signs");
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly System.Random random=new System.Random(4215);
        readonly Dictionary<string,PlushStyle> colors=new Dictionary<string,PlushStyle>();
        readonly PlushStyle water=PlushStyle.Make("#219db8",FabKind.Satin,PatKind.Water,null,SeamKind.None);
        PlushBuilder b=new PlushBuilder();
        SceneryShade ao=new SceneryShade(-1368,-512,1024);
        Texture2D contact;
        const string Cream="#fff0c9",Red="#c63e36",Pine="#145747",Wood="#8c5033",Ink="#302d42",
            Yellow="#ffbf3e",Stone="#796f7a",Brass="#d79a50",Blue="#236781";
        const double Pi=Math.PI;
        double R(double a,double c)=>a+(c-a)*random.NextDouble();
        PlushStyle Felt(string color)
        {
            if(!colors.TryGetValue(color,out var style))
            {
                style=PlushStyle.Make(color,FabKind.Felt,(color=="#505062" || color=="#705855")?PatKind.Highway:PatKind.None,seam:SeamKind.None);
                colors.Add(color,style);
            }
            return style;
        }
        void Box(double u,double y,double z,double w,double h,double d,string color,double roll=0,double yaw=0,double rise=0)
        {
            b.Box(new BoxOpts { W=w,H=h,D=d, R=Math.Min(.22,Math.Min(w,Math.Min(h,d))*.21),
                Seg=5,Bottom=true,M=TRS(-u,y,z,yaw,roll,rise),Style=Felt(color) });
        }
        void Ball(double u,double y,double z,double w,double h,double d,string color,int n=9)
        {
            b.Sphere(new SphereOpts { R=1,Sx=w,Sy=h,Sz=d,W=n,H=n/2+2,M=TRS(-u,y,z),Style=Felt(color) });
        }
        void Post(double u,double y,double z,double r,double h,string color)
        {
            b.Cyl(new CylOpts {R=r,H=h,N=9,Seg=6,RR=Math.Min(.15,r*.2),Style=Felt(color),M=TRS(-u,y+h*.5,z)});
        }
        void Face(double[] a,double[] c,double[] d,double[] e,PlushStyle style,double w,double h,bool both=false)
        {
            b.Quad(new QuadOpts {Pts=new[]{a,c,d,e},Panel=new[]{w,h},Style=style});
            if(both) b.Quad(new QuadOpts {Pts=new[]{e,d,c,a},Panel=new[]{w,h},Style=style});
        }
        void Flat(double u,double v,double l,double r,double y,PlushStyle style)
        {
            Face(new[]{-u,y,l},new[]{-v,y,l},new[]{-v,y,r},new[]{-u,y,r},style,v-u,r-l);
        }
        void Bake(string name)
        {
            meshes.Add(TownFrame.ToMesh(b,"West | "+name));
            b=new PlushBuilder();
        }

        public WestArt(WestPass pass,TownBuilder builder,Material terrain)
        {
            land=pass;
            town=builder;
            colors[Yellow]=PlushStyle.Make("#ffc049",FabKind.Vinyl,PatKind.Lamp,new[]{.12,1.65,0,0},SeamKind.None);
            colors["#ffe097"]=PlushStyle.Make("#ffe097",FabKind.Vinyl,PatKind.Lamp,new[]{.06,1.25,0,0},SeamKind.None);
            Highway();
            Bake("Alpine highway");
            Bore(450,510,"SUMMIT TUNNEL");
            Bore(786,844,"CEDAR TUNNEL");
            Bake("Stone tunnels");
            Trestle(HighSpan,-1);
            Trestle(LowSpan,1);
            Bake("Waterfalls and trestles");
            Village();
            Bake("Pine Falls");
            Forest();
            Bake("Mountain forest");
            contact=ao.Bake(terrain);
            ao=null;
            b=null;
        }

        void Board(double u,double y,double z,double w,double h,string title,string color,string reverse=null)
        {
            Box(u,y,z,.37,h+.27,w+.26,Cream);
            for(int s=-1;s<=1;s+=2)
            {
                Box(u-.19*s,y,z,.15,h,w,color);
                var go=new GameObject(title);
                go.transform.SetParent(signs.transform,false);
                go.transform.SetPositionAndRotation(new Vector3((float)-u+s*.3f,(float)y,(float)-z),Quaternion.Euler(0,-90*s,0));
                var text=go.AddComponent<TextMeshPro>();
                text.font=Resources.Load<TMP_FontAsset>("Fonts/LuckiestGuy SDF");
                text.alignment=TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta=new Vector2((float)w-.23f,(float)h-.1f);
                text.enableAutoSizing=true;
                text.fontSizeMin=1;
                text.fontSizeMax=(float)h*9;
                text.color=new Color(1,.966f,.83f);
                text.text=s<0 && reverse!=null?reverse:title;
            }
        }
        void Gate(int u,string label,string back)
        {
            double y=Grade(u),z=Center(u);
            for(int s=-1;s<=1;s+=2)
            {
                double a=z+s*9.1;
                Post(u,y-.25,a,.6,10,Wood);
                for(int j=0;j<4;j++) Post(u,y+j*1.95,a,.68,.35,Brass);
                Ball(u,y+9.9,a,.76,.8,.76,Yellow);
                town.AddCircle(-u,a,.6,y+10,"gate");
            }
            Board(u,y+8.4,z,18.4,2.72,label,Pine,back);
            Box(u,y+10,z,1.25,.43,19,Red);
        }
        void Highway()
        {
            Gate(346,"WEST PASS","WACKY TOWN");
            Gate(1032,"PINE FALLS","WEST PASS");
            for(int u=306;u<1049;u++)
            {
                double y=Grade(u),h=Grade(u+1),z=Center(u),q=Center(u+1);
                void Stripe(double offset,double width,double lift,string color)
                {
                    double a=offset-width/2;
                    Face(new[]{-u,y+lift,z+a},new[]{-u-1,h+lift,q+a},new[]{-u-1,h+lift,q+a+width},
                        new[]{-u,y+lift,z+a+width},Felt(color),1,width);
                }
                bool tunnel=Tunnel(u+.5),bridge=Bridge(u+.5);
                double half=6+Ease(344,364,u);
                Stripe(0,half*2,.04,tunnel?"#343449":bridge?"#705855":"#505062");
                if(u%6<4) Stripe(0,.175,.064,Yellow);
                for(int s=-1;s<=1;s+=2)
                {
                    Stripe(s*(half-.39),.16,.063,Cream);
                    Stripe(s*(half-.1),.18,.058,u%6<3?Red:Cream);
                    if(u>=350) Stripe(s*(half+.6),1.22,.037,bridge?Wood:"#c6a474");
                }
                if(u<350 || u>=1038 || !Protected(u+1) || tunnel || u%2!=0) continue;
                double grade=Grade(u+2)-y,dz=Center(u+2)-z;
                double len=Math.Sqrt(4+grade*grade+dz*dz);
                for(int s=-1;s<=1;s+=2)
                {
                    double side=z+s*Rail;
                    if(u%4==0)
                    {
                        Box(u,y+.57,side,.29,1.57,.29,bridge?Red:Wood);
                        Box(u,y+1.25,side,.34,.25,.34,bridge?Cream:Yellow);
                        ao.Stamp(-u,side,1.45,1.45,.64);
                    }
                    for(int j=0;j<2;j++)
                        Box(u+1,y+grade*.5+.41+.58*j,side+dz*.5,len+.14,.28,.24,bridge?Red:j==1?"#e7ba75":Wood,
                            0,Math.Atan2(dz,2),-Math.Asin(grade/len));
                }
                if(u%28==0)
                {
                    int s=u%56==0?1:-1;
                    double side=z+s*8.78;
                    Post(u,y,side,.15,4.28,Ink);
                    Box(u,y+4.44,side,.65,.92,.65,Yellow);
                    Box(u,y+4.99,side,.92,.22,.92,Red);
                }
            }
        }

        void Bore(int from,int to,string label)
        {
            double z=Center(from);
            for(int u=from;u<to;u+=2)
            {
                double y=Grade(u+1);
                bool rib=(u-from)%10==0;
                for(int s=-1;s<=1;s+=2)
                {
                    Box(u+1,y+1.93,z+s*8.9,2.16,5.4,1.46,rib?Stone:"#4c4351");
                    Box(u+1,y+1.06,z+s*8.14,2.15,.24,.19,rib?Red:Cream);
                    if(rib)
                    {
                        Box(u+1,y+3.75,z+s*8,1.18,1.76,.4,Ink);
                        Box(u+1,y+3.75,z+s*7.75,.74,1.34,.25,Yellow);
                    }
                }
                for(int j=-7;j<=7;j++)
                {
                    double a=j*Pi/15;
                    Box(u+1,y+4+8.65*Math.Cos(a),z+8.65*Math.Sin(a),2.27,rib?2.19:1.71,1.99,
                        rib?"#837780":"#514958",a);
                }
                if(rib) Box(u+1,y+11.4,z,1.54,.29,3,Yellow);
                if((u-from)%6==0)
                    Ball(u+2,y+20,z,5,6.8,27,"#726c76",13);
            }
            double middle=(from+to)*.5;
            Ball(middle,Grade(middle)+34,z,32,19,39,"#6b6572",17);
            for(int j=-3;j<=3;j++)
            {
                double u=middle+j*7;
                Ball(u,Grade(u)+35,z+j*1.3,9,13+9*Math.Cos(j*.7),26,j%2==0?Stone:"#645d70",10);
                Fir(u,Grade(u)+42,z+j*1.3,16+5*Math.Cos(j),true);
            }
            foreach(int u in new[]{from,to})
            {
                double y=Grade(u);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(u,y+5,z+s*13,4,12,9,Stone);
                    Box(u,y+6,z+s*19,4,18,6,"#555268");
                    for(int j=0;j<4;j++) Box(u,y+.78+j*1.35,z+s*9.56,4.7,1.28,2.9,j%2==0?Cream:Brass);
                }
                for(int j=-7;j<=7;j++)
                {
                    double a=j*Pi/15;
                    Box(u,y+4+9.6*Math.Cos(a),z+9.6*Math.Sin(a),4.7,3.3,2.45,j%2==0?"#c3ada0":"#aca0a1",a);
                }
                Box(u,y+15,z,4.4,3.6,39,Stone);
                Board(u==from?u-2.55:u+2.55,y+14.25,z,16.8,2.56,label,Blue);
            }
        }

        void Trestle(int u,int side)
        {
            double y=Grade(u), z=Center(u);
            Box(u,y-.84,z,62,1.58,16.6,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                double q=z+s*8.7;
                for(int j=-3;j<=3;j++)
                {
                    int x=u+9*j;
                    Box(x,y+2.2,q,.67,7.6,.71,Red);
                    Box(x,y+6.13,q,.78,.44,.83,Yellow);
                    if(j<3) Box(x+4.5,y+2.9,q,10.55,.48,.48,Red,0,0,j%2==0?.54:-.54);
                    if(j%2==0)
                    {
                        Box(x,(y-3)*.5,z+s*6.6,3.1,y+2,3.1,Stone);
                        Box(x,y-2.9,z+s*6.6,4.2,2.3,4.2,Brass);
                    }
                }
                Box(u,y+5.87,q,55,.54,.69,Red);
                Box(u,y-1.36,q,62,1.12,.72,Red);
            }
            // Cascade faces the pass. The curtain and the river both use the satin water shader.
            Flat(u-28,u+28,z-88,z+88,-1.5,water);
            double crest=y+28, wall=z+side*39;
            Box(u,crest*.5-2,wall+side*7,38,crest+4,14,Stone);
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<7;i++)
            {
                double x=u+s*(12+R(0,7));
                Ball(x,crest*i/7,wall,6,10,6,i%2==0?Stone:"#57556c");
            }
            // Rock shelves divide the falling water into several ribbons.
            for(int k=0;k<22;k++)
            {
                int s=k%2==0?1:-1;
                double x=u+s*R(11.9,21), level=R(1,crest);
                Ball(x,level,wall-side*R(1,4),R(3,6),R(2,6),4.5,k%3==0?"#584d5d":"#79777a",11);
                if(k%3==0) Ball(x,level+3,wall-side*3,3.75,1.45,4,"#427746",9);
            }
            for(int k=-2;k<=2;k++)
            {
                double x=u+k*8;
                Ball(x,crest-1,wall+side*6,7,2.5,6.4,Pine);
                Fir(x,crest,wall+side*7,10+5*Math.Cos(k*4.7),y>20);
            }
            for(int j=-6;j<=6;j++)
            {
                double x=-u+j*1.58,q=wall-side*R(.7,2.8);
                double lip=crest+R(-.3,.37), extension=R(4,8), bend=R(-.63,.63);
                double[] Flow(double t,int s)
                {
                    double w=(.91+t*.38)*s;
                    return new[]{x+w+bend*t,lip-(lip+1.5)*t*t,q-side*extension*t};
                }
                for(int n=0;n<10;n++)
                {
                    double a=n*.1,c=(n+1)*.1;
                    Face(Flow(a,-1),Flow(a,1),Flow(c,1),Flow(c,-1),water,1.85,crest*.1,true);
                }
                Ball(-x,lip,wall-side*.4,1.95,.62,2.48,"#d7f6f0");
                if(Math.Abs(j)==6)
                {
                    double t=j>0?.65:.84;
                    double h=lip-(lip+1.5)*t*t;
                    double shelf=-x-Math.Sign(j)*3;
                    Ball(shelf,h,wall-side*3.25,5.35,3.2,5.5,"#514e64",12);
                    Ball(shelf,h+2.3,wall-side*3.55,4.9,1.2,4.88,"#456743",11);
                    Ball(shelf+Math.Sign(j)*3.95,h+2,wall-side*5.1,1.64,.47,1.87,"#dcf5f1");
                }
                for(int k=0;k<6;k++)
                    Ball(-x+R(-2,2),R(-1.34,.62),q-side*R(5,12),R(1,2.9),R(.65,2.5),R(1.4,3.1),
                        k%2==0?"#a1dae0":"#eaf8eb",10);
            }
            for(int j=0;j<19;j++)
                Ball(u+R(-15,15),-1.45,z+side*R(9,29),R(.4,3),.09,.18,"#b6f4f3",7);
        }

        public void Draw(Material plush,bool visible)
        {
            if(signs.activeSelf!=visible) signs.SetActive(visible);
            if(!visible) return;
            foreach(var mesh in meshes) Graphics.DrawMesh(mesh,Matrix4x4.identity,plush,0);
        }
        public void Dispose()
        {
            foreach(var mesh in meshes) EastValley.Free(mesh);
            EastValley.Free(signs);
            EastValley.Free(contact);
        }
    }
}
