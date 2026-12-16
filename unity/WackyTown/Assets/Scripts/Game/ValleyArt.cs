using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;
using WackyTown.Town;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    // Static scenery is sewn into a few batched meshes. Only the rotor turns.
    internal sealed partial class ValleyArt : IDisposable
    {
        readonly EastValley land;
        readonly TownBuilder town;
        readonly GameObject signs = new GameObject("East Valley signs");
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly System.Random rng = new System.Random(183);
        readonly Dictionary<string,PlushStyle> styles = new Dictionary<string,PlushStyle>();
        PlushBuilder b = new PlushBuilder();
        Mesh sails;
        Vector3 hub;
        const string Ivory="#fff1c9", Red="#dc4938", Teal="#147777", Timber="#945534", Dark="#473943", Gold="#ffbc31";
        const double Pi = Math.PI;
        float Rand(float lo,float hi) => lo+(hi-lo)*(float)rng.NextDouble();
        PlushStyle Cloth(string color)
        {
            if (!styles.TryGetValue(color,out var s))
            {
                s = PlushStyle.Make(color,FabKind.Felt,(color=="#555465" || color=="#525469" || color=="#5c5060")?PatKind.Highway:PatKind.None,null,SeamKind.None,1.25);
                styles.Add(color,s);
            }
            return s;
        }
        void Box(double x,double y,double z,double w,double h,double d,string color,double rot=0,double yaw=0)
        {
            b.Box(new BoxOpts { W=w,H=h,D=d, R=Math.Min(.2,Math.Min(w,Math.Min(h,d))*.22), Seg=6, Bottom=true,
                M=TRS(x,y,z,yaw,rot), Style=Cloth(color) });
        }
        void Ball(double x,double y,double z,double rx,double ry,double rz,string color,int n=9)
        {
            b.Sphere(new SphereOpts {R=1,Sx=rx,Sy=ry,Sz=rz,W=n,H=n/2+1,Style=Cloth(color),M=TRS(x,y,z)});
        }
        void Post(double x,double y,double z,double radius,double height,string color,int n=10)
        {
            b.Cyl(new CylOpts {R=radius,H=height,N=n,RR=Math.Min(.14,height*.18),Seg=4,Style=Cloth(color),M=TRS(x,y+height*.5,z)});
        }
        void Bake(string name)
        {
            meshes.Add(TownFrame.ToMesh(b,name));
            b = new PlushBuilder();
        }
        public ValleyArt(EastValley valley,TownBuilder builder,Material terrain)
        {
            land=valley; town=builder;
            Road();
            Entrance();
            Bake("Mill Road • pavement and gateway");
            Landscape();
            Bake("East Valley • fields and river");
            Meadow();
            Bake("Orchard and riverside");
            Canyon();
            shadeMap=shade.Bake(terrain);
            coastMap=coastShade.Bake(land.CoastMaterial);
            shade=null;
            Mill(511,-25);
        }

        void Patch(float x,float x1,float l,float r,float l1,float r1,float y,float y1,PlushStyle style)
        {
            b.Quad(new QuadOpts { Style=style, Panel=new double[]{ r-l,x1-x },
                Pts=new[] {new double[]{x,y,l}, new double[]{x,y,r},new double[]{x1,y1,r1},new double[]{x1,y1,l1}} });
        }
        void Strip(float x,float x1,float offset,float width,float height,string color)
        {
            float a=land.Center(x)+offset-width/2, b0=land.Center(x1)+offset-width/2;
            Patch(x,x1,a,a+width,b0,b0+width,land.Grade(x)+height,land.Grade(x1)+height,Cloth(color));
        }

        void Road()
        {
            const int end=CanyonRoute.Start;
            const string tar="#555465";
            for (int x=306;x<end;x++)
            {
                float n=Mathf.Min(end,x+1);
                Strip(x,n,0,12,.035f,tar);
                if (x%6<3) Strip(x,n,0,.17f,.055f,Ivory);
                for (int s=-1;s<=1;s+=2)
                {
                    Strip(x,n,s*5.43f,.15f,.055f,Ivory);
                    Strip(x,n,s*5.88f,.25f,.05f,x%4<2?Red:Ivory);
                    if(x>350) Strip(x,n,s*6.53f,1.04f,.03f,"#d2aa77");
                }
            }

            for (int side=-1;side<=1;side+=2)
            {
                for (int x=365;x<575;x+=5)
                {
                    float z=land.Center(x)+side*8.3f,y=land.Height(x,z);
                    shade.Stamp(x,z,.82,.82,.62);
                    Post(x,y-.12,z,.105,1.05,Dark,8);
                    Post(x,y+.55,z,.13,.36,Ivory,8);
                    Post(x,y+.65,z,.132,.105,Red,8);
                    town.AddCircle(x,z,.12,y+.92,"post");
                }
                for (int x=354;x<576;x+=4)
                {
                    if(x>=374 && x<410 || x>=478 && x<526 || x>=554) continue;
                    float z=land.Center(x)+side*(13+Mathf.Min(1,(x-354)*.06f)*3);
                    Fence(x,z,x+4,land.Center(x+4)+side*(13+Mathf.Min(1,(x+4-354)*.06f)*3));
                }
            }
            Board(458,land.Grade(458)+2.65f,land.Center(458)+10,5.6f,1.45f,"MILL  BEND",Teal);
            Post(458,land.Grade(458),land.Center(458)+10,.16,2.4,Timber);
            town.AddCircle(458,land.Center(458)+10,.2,land.Grade(458)+3.4,"post");
        }

        void Fence(float x,float z,float x1,float z1)
        {
            float y=land.Height(x,z),y1=land.Height(x1,z1);
            float len=Vector2.Distance(new Vector2(x,z),new Vector2(x1,z1));
            double yaw=-Math.Atan2(z1-z,x1-x);
            shade.Stamp(x,z,1.15,1.15,.58);
            for(int k=1;k<6;k++) shade.Stamp(Mathf.Lerp(x,x1,k/6f),Mathf.Lerp(z,z1,k/6f),1.25,1.25,.24);
            Box(x,y+.62,z,.32,1.68,.32,Timber);
            Box(x,y+1.46,z,.39,.2,.39,Ivory);
            for (int j=0;j<2;j++)
                b.Box(new BoxOpts { W=Math.Sqrt(len*len+(y1-y)*(y1-y))+.12,H=.18,D=.17,R=.03,Bottom=true,
                    M=TRS((x+x1)*.5,(y+y1)*.5+.52+j*.58,(z+z1)*.5,yaw,0,Math.Atan2(y1-y,len)),Style=Cloth("#ca874b") });
            town.AddBox(Math.Min(x,x1)-.1,Math.Min(z,z1)-.1,Math.Max(x,x1)+.1,Math.Max(z,z1)+.1,Math.Max(y,y1)+1.25,"fence");
        }

        void Board(float x,float y,float z,float w,float h,string title,string color)
        {
            Box(x,y,z,.48,h+.23,w+.26,Ivory);
            Box(x-.22,y,z,.27,h,w,color);
            Box(x+.22,y,z,.27,h,w,color);
            for (int i=-1;i<=1;i+=2)
            {
                var go = new GameObject(title);
                go.transform.SetParent(signs.transform,false);
                go.transform.SetPositionAndRotation(new Vector3(x+i*.38f,y,-z),Quaternion.Euler(0,-i*90,0));
                var text=go.AddComponent<TextMeshPro>();
                text.font=Resources.Load<TMP_FontAsset>("Fonts/LuckiestGuy SDF");
                text.alignment=TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta = new Vector2(w-.3f,h-.14f);
                text.enableAutoSizing = true; text.fontSizeMin=1; text.fontSizeMax=h*9;
                text.color=new Color(1,.967f,.8f);
                text.text = i>0 && title=="EAST  VALLEY" ? "WACKY  TOWN" :
                    i>0 && title=="SUNSET COVE" ? "RIBBON CANYON" : title;
            }
        }
        void Entrance()
        {
            for(int s=-1;s<=1;s+=2)
            {
                double z=s*8.7;
                Post(346,0,z,.68,8.8,Teal,16);
                for (int j=0;j<5;j++) Post(346,1+j*1.42,z,.71,.32,Ivory,16);
                Ball(346,9.3,z,.9,.91,.9,Gold);
                town.AddCircle(346,z,.75,10,"gate");
                for(int j=0;j<4;j++)
                {
                    float x=312+j*9;
                    Post(x,.18,s*7.8,.14,1.04,Teal,8);
                    Post(x,1.05,s*7.8,.16,.22,Gold,8);
                    town.AddCircle(x,s*7.8,.15,1.3,"post");
                }
            }
            Board(346,7.8f,0,17.9f,2.55f,"EAST  VALLEY",Teal);
            for (int i=-7;i<=7;i++) Ball(345.55,6.32,i*1.08,.135,.135,.135,i%2==0?Gold:Red,8);
        }

        void Landscape()
        {
            var water=PlushStyle.Make("#198aa6",FabKind.Satin,PatKind.Water,new double[]{0,0,0,.21},SeamKind.None);
            for(int x=344;x<680;x+=4)
            {
                float a=land.River(x), c=land.River(x+4);
                Patch(x,x+4,a-21,a+21,c-21,c+21,-1.51f,-1.51f,water);
            }
            b.Far=true;
            string[] canopy={"#217759","#449646","#98bd34","#faac29","#429e6f","#388653","#e57242"};
            for(int i=0;i<615;i++)
            {
                float x=Rand(355,807),z=Rand(-207,204),y=land.Height(x,z);
                float d=Mathf.Abs(z-land.Center(x));
                if (d<24 || x>686 || y<0 || Mathf.Abs(z-land.River(x))<21 ||
                    Math.Abs(x-513)<33 && z<0 && z>-69 || Math.Abs(x-586)<38 && Math.Abs(z-36)<26) continue;
                float h=Rand(4,11);
                shade.Stamp(x,z,h*.89,h*.84,.48);
                shade.Stamp(x,z,2.4,2.4,.68);
                int tree=b.VCount;
                Post(x,y-1.2,z,.46,h*.69+1,Timber,7);
                string c=canopy[rng.Next(canopy.Length)];
                if (i%3==0)
                {
                    for(int j=0;j<3;j++) Ball(x,y+h*(.46+j*.23),z,h*(.34-j*.057),h*.25,h*(.34-j*.057),j==1?"#308366":"#215f52",7);
                }
                else
                {
                    Ball(x,y+h*.79,z,h*.41,h*.48,h*.41,c,10);
                    Ball(x+h*.24,y+h*.63,z+h*.21,h*.27,h*.3,h*.26,c,8);
                    Ball(x-h*.19,y+h*.57,z-h*.21,h*.3,h*.26,h*.29,c,8);
                }
                b.Wind(tree,y,h,h*.052);
                if(x<645 && Math.Abs(z)<84) town.AddCircle(x,z,.5,y+h,"tree");
            }
            // Coarse distant color masses and low clusters of roadside daisies.
            string[] petals={Ivory,Gold,"#fc7a88","#c84832","#f8e1fd"};
            for(int i=0;i<110;i++)
            {
                float x=Rand(353,568),z=land.Center(x)+(i%2==0?1:-1)*Rand(9.5f,14);
                shade.Stamp(x,z,3,1.9,.47);
                string tint=petals[i%petals.Length];
                for(int j=0;j<5;j++)
                {
                    float px=x+Rand(-1.8f,1.8f),pz=z+Rand(-.9f,.9f),y=land.Height(px,pz);
                    Ball(px,y+.13,pz,.34,.24,.3,"#518634",6);
                    Ball(px,y+Rand(.28f,.48f),pz,.145,.16,.16,tint,6);
                }
            }
            for (int i=0;i<38;i++)
            {
                float x=Rand(364,622),z=land.River(x)-Rand(12,17),y=land.Height(x,z);
                if(y< -2.1) continue;
                for(int j=0;j<4;j++) Ball(x+Rand(-1,1),y+.3,z,.14,Rand(.56f,1.16f),.16,"#75a43b",6);
            }
            for(int i=0;i<25;i++)
            {
                float x=Rand(367,745), z=Rand(-129,140);
                if(Math.Abs(z-land.Center(x))<70 || Math.Abs(z-land.River(x))<30) continue;
                float y=land.Height(x,z);
                Post(x,y-.25,z,2.1,3.1,"#f4ad32");
                Post(x,y+1.8,z,2.17,.24,Timber);
            }
            b.Far=false;
            Barn(578,30);
            Barn(676,-76);
        }

        void Barn(float x,float z)
        {
            float y=land.Height(x,z);
            shade.Stamp(x,z,21,17,.72);
            shade.Stamp(x+4,z+13,8,8,.72);
            Box(x,y+2,z,18,11,15,Red);
            Box(x,y+7.7,z,18,2.2,10.9,Red);
            Box(x,y+9,z,18,1.9,6,Red);
            Box(x,y+10,z,18,1.55,2.2,Red);
            for(int s=-1;s<=1;s+=2)
            {
                Box(x,y+9,z+4*s,20,1.1,10,Dark,s*.5);
                Box(x-9.1,y+3.9,z+6.7*s,.45,8,.65,Ivory);
                Box(x-9.2,y+3,z+1.65*s,.32,6,3.1,Timber);
                Box(x-9.45,y+3,z+1.65*s,.22,.28,6.3,Ivory,s*1.08);
            }
            Box(x-9.35,y+6.4,z,.3,.45,7.5,Ivory);
            Post(x+4,y-3,z+13,3.4,16,"#e7c79a",16);
            Ball(x+4,y+13,z+13,3.5,2.1,3.5,Teal,14);
            town.AddBox(x-9,z-7.5,x+9,z+7.5,y+10,"barn");
        }

        void Mill(float x,float z)
        {
            float y=land.Height(x,z);
            Post(x,y-3,z,6.1,12,Red,24);
            Post(x,y+8,z,5.7,12,"#ffe6b3",24);
            Post(x,y+9,z,6.9,1.2,Timber,24);
            Post(x,y+19,z,6.1,1.2,Red,24);
            Ball(x,y+20,z,6.6,5,6.6,Teal,20);
            Ball(x,y+25,z,.92,1,.92,Gold);
            Box(x-6,y+2,z,.5,4.4,2.6,Teal);
            for(int i=0;i<14;i++)
            {
                double a=i*Pi/7;
                Post(x+6.6*Math.Cos(a),y+10,z+6.6*Math.Sin(a),.13,1.45,Ivory,6);
                if(i%2==0)
                {
                    Box(x+5.65*Math.Cos(a),y+14,z+5.65*Math.Sin(a),.36,2.4,1.8,Teal,0,-a);
                    Box(x+5.86*Math.Cos(a),y+14,z+5.86*Math.Sin(a),.22,1.8,1.3,Gold,0,-a);
                }
            }
            Post(x,y+11.38,z,6.82,.22,Ivory,24);
            town.AddCircle(x,z,6.4,y+22,"mill");
            Bake("East Valley • windmill");
            hub=new Vector3(x-7.6f,y+17,-z);
            for(int i=0;i<4;i++)
            {
                double a=i*Pi/2;
                double[] blade=TRS(0,0,0,0,a);
                void Slat(double y0,double z0,double h,double d,string c,double dx=0) =>
                    b.Box(new BoxOpts{W=.28,H=h,D=d,R=.075,Bottom=true,Seg=4,Style=Cloth(c),
                        M=Mul(blade,TRS(dx,y0,z0))});
                Slat(7.5,0,15,.46,Timber);
                Slat(9.8,1.54,10.5,2.83,Ivory);
                Slat(14.23,1.54,1.36,2.85,Red,-.1);
                Slat(9.8,2.98,10.6,.23,Timber,-.15);
                for(int j=0;j<5;j++) Slat(4.7+j*2.5,1.52,.12,3.1,Timber,-.16);
            }
            Ball(0,0,0,1.3,1.7,1.7,Red,14);
            Ball(-1,0,0,.66,1,1,Gold,12);
            sails=TownFrame.ToMesh(b,"Windmill • sails");
            b=null;
        }

        public void Draw(Material plush,float seconds,bool beaconOn)
        {
            if(!signs.activeSelf) signs.SetActive(true);
            var cam=Camera.main;
            float end=RenderSettings.fog ? RenderSettings.fogEndDistance+55 : float.PositiveInfinity;
            foreach(var m in meshes)
                if(cam==null || m.bounds.SqrDistance(cam.transform.position)<end*end)
                    Graphics.DrawMesh(m,Matrix4x4.identity,plush,0);
            DrawHarbor(plush,cam,seconds,beaconOn,end);
            Graphics.DrawMesh(sails,Matrix4x4.TRS(hub,Quaternion.AngleAxis(seconds*17,Vector3.right),Vector3.one),plush,0);
        }
        public void Hide() { if(signs.activeSelf) signs.SetActive(false); }
        public void Dispose()
        {
            foreach(var m in meshes) EastValley.Free(m);
            EastValley.Free(sails);
            ReleaseHarbor();
            EastValley.Free(signs);
            EastValley.Free(shadeMap);
            EastValley.Free(coastMap);
        }
    }
}
