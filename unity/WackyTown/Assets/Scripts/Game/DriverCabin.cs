using System;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    // Camera-local decimetres. Build only the selected model and reuse its meshes until the car changes.
    internal sealed partial class DriverCabin : IDisposable
    {
        readonly Material material = PlushCar.CreateMaterial();
        readonly Mesh wheel, dash, needle;
        public readonly string Type;
        readonly PlushStyle ink=Vinyl("#11182b"), gold=Vinyl("#ffb23c"), ivory=Vinyl("#fff0ca"),
            red=Vinyl("#ea3c41"), rim, panel, stripe, welt, top, dial;
        readonly PlushStyle lamp=Glow("#fff2c3"), hot=Glow("#ff513c");
        static PlushStyle Glow(string c) => PlushStyle.Make(c,FabKind.Satin,PatKind.Lamp,
            new[]{.48,.74,0,0},SeamKind.None);
        static PlushStyle Cloth(string c,int fabric=FabKind.Twill,double scale=1.2) =>
            PlushStyle.Make(c,fabric,seam:SeamKind.None,scale:scale);
        static PlushStyle Vinyl(string color) => PlushStyle.Make(color, FabKind.Vinyl, seam: SeamKind.None);
        PlushBuilder b = new PlushBuilder();
        void Bar(double x,double y,double z,double w,double h,double d,PlushStyle s,double angle=0)
        {
            b.Box(new BoxOpts { W=w,H=h,D=d,R=Math.Min(.32,Math.Min(w,Math.Min(h,d))*.4),
                Seg=5,Bottom=true,M=TRS(x,y,z,0,0,angle),Style=s });
        }
        void Ring(double x,double y,double z,double r,double thickness,PlushStyle s)
        {
            b.Geometry(PlushBuilder.Torus(r,thickness,12,72),s,TRS(x,y,z),1);
        }
        void Button(double x,double y,double z,double r,PlushStyle s)
        {
            b.Sphere(new SphereOpts { R=r,Sz=.3,W=32,H=16,M=TRS(x,y,z),Style=s });
        }
        Mesh Bake(string name)
        {
            Mesh mesh = TownFrame.ToMesh(b,name);
            b = new PlushBuilder();
            return mesh;
        }

        public DriverCabin(string type,string colour)
        {
            Type=type;
            material.SetFloat("_CabinFill",1);
            string body,accent,thread;
            switch(type)
            {
                case "zippy": body="#373347";accent="#d93547";thread="#ffb035";break;
                case "sundae": body="#805078";accent="#eb82ad";thread="#88eadc";break;
                case "hotdog": body="#88422e";accent="#e06f25";thread="#ffcb36";break;
                default: body="#23455e";accent="#199f9a";thread="#95e2ca";break;
            }
            rim=Cloth(type=="sundae"?"#784763":type=="hotdog"?"#603628":"#212740",FabKind.Cord,1.1);
            top=Cloth(body,FabKind.Weave,1.65);
            stripe=Cloth(accent,FabKind.Knit,1.6);
            welt=Vinyl(thread);
            dial=Glow(thread);
            panel=PlushStyle.Make(body,FabKind.Twill,type=="sundae"?PatKind.Dots:PatKind.Quilt,
                new[]{type=="sundae"?.39:type=="zippy"?.58:1.1,.063,0,0},SeamKind.Stitched,1.7);
            SteeringWheel();
            wheel=Bake("Wheel | "+type);
            Dashboard();
            dash=Bake("Dashboard | "+type);
            var paint=Cloth(string.IsNullOrEmpty(colour)?CarModels.DefaultColour(type):colour,FabKind.Twill,1.22);
            Windscreen(paint);
            Bonnet(paint);
            surround=Bake("Windscreen | "+type);
            mirrors=new RearMirrors(type);
            Bar(.34,0,0,.93,.085,.055,red);
            needle=Bake("Driver | needle");
            b=null;
        }

        void SteeringWheel()
        {
            Ring(0,0,0,1.91,.244,rim);
            Ring(0,0,.168,1.758,.044,welt);
            Ring(0,0,.16,2.07,.028,stripe);
            for(int i=0;i<76;i++)
            {
                double a=i*Math.PI/38;
                double c=Math.Cos(a),s=Math.Sin(a);
                if(Math.Abs(c)>.88)
                    Bar(1.91*c,1.91*s,0,.47,.205,.495,stripe,a);
                Bar(1.90*c,1.90*s,.248,.091,.027,.024,ivory,a+.43);
            }
            Bar(0,1.91,0,.28,.51,.53,welt);
            if(Type=="zippy")
                for(int i=-1;i<=1;i+=2) Bar(i*.24,1.895,0,.106,.49,.51,red,-i*.12);
            for(int i=0;i<3;i++)
            {
                double a=i==2?-Math.PI/2:i==0?.16:Math.PI-.16;
                double x=Math.Cos(a),y=Math.Sin(a);
                Bar(.99*x,.99*y,0,1.73,.48,.32,top,a);
                Bar(1.2*x,1.2*y,.18,.93,.245,.077,stripe,a);
                for(int j=0;j<3;j++) Button(x*(1.04+j*.19),y*(1.04+j*.19),.242,.065,j==2?lamp:ink);
            }
            Button(0,0,.15,.795,rim);
            Ring(0,0,.31,.638,.082,welt);
            Button(0,0,.39,.588,stripe);
            // Raised appliques on the horn pad. They turn with the wheel.
            switch(Type)
            {
                case "zippy":
                    Bar(-.08,.18,.605,.47,.14,.052,gold,.96);
                    Bar(0,0,.612,.395,.12,.055,gold);
                    Bar(.065,-.18,.61,.51,.14,.055,gold,.99);
                    break;
                case "sundae":
                    for(int j=0;j<5;j++) Bar(0,-.32+j*.064,.58,.08+j*.056,.075,.056,gold);
                    Button(0,.123,.605,.237,ivory); Button(.05,.342,.68,.086,red);
                    break;
                case "hotdog":
                    Bar(0,0,.593,.84,.44,.18,gold,.31);
                    Bar(0,0,.706,.92,.234,.17,red,.31);
                    for(int k=-2;k<=2;k++) Bar(.115*k,.036*k,.815,.18,.052,.035,ivory,k%2==0?.95:-.44);
                    break;
                default:
                    Ring(0,0,.613,.343,.061,ivory);
                    for(int i=-1;i<=1;i+=2)
                    for(int j=-1;j<=1;j+=2) Button(.123*i,.123*j,.61,.079,ink);
                    break;
            }
        }

        void Dashboard()
        {
            Bar(0,-6.57,-11.54,42,5.6,3.69,panel);
            Bar(0,-3.91,-10.63,40,.46,2.16,top);
            Bar(0,-4.18,-9.44,40,.21,.33,stripe);
            Bar(0,-4.35,-9.5,40,.066,.24,welt);
            Bar(0,-3.96,-13.96,27,.81,1.46,stripe);
            // Contrast stitching and fabric piping along the windshield ledge.
            for(int j=-46;j<=46;j++)
                Bar(j*.236,-3.91,-9.527,.129,.026,.052,ivory);
            for(int s=-1;s<=1;s+=2)
            {
                double x=4.08*s;
                Bar(s*8.02,-5.53,-9.41,5.2,.125,.33,welt);
                if(s>0) Switchgear();
                else if(Type=="sundae" || Type=="jumper")
                {
                    Button(s*7.31,-4.51,-9.45,.79,rim);
                    Ring(s*7.31,-4.51,-9.22,.74,.092,Type=="sundae"?ivory:welt);
                    for(int j=-2;j<=2;j++)
                        Bar(s*7.31,-4.51+j*.19,-9.17,1.22-.14*Math.Abs(j),.084,.12,top);
                }
                else
                {
                    Bar(s*7.36,-4.52,-9.42,2.65,1.24,.32,welt);
                    Bar(s*7.36,-4.52,-9.25,2.49,1.11,.24,ink);
                    for(int j=-4;j<=4;j++) Bar(s*7.36+j*.239,-4.52,-9.08,.115,.91,.18,top,s*.22);
                }
                // Each car gets its own fascia and gauge housing.
                if(Type=="zippy")
                {
                    Bar(x,-4.18,-9.32,2.97,2.57,.81,rim,-s*.125);
                    for(int j=0;j<4;j++) Bar(s*(5.65+.19*j),-3.66,-9.23,.11,.56,.18,j%2==0?red:ivory,s*.39);
                }
                else if(Type=="sundae")
                {
                    for(int j=-3;j<=3;j++) Button(x+.36*j,-3.48+.16*Math.Cos(j*.77),-9.26,.46,ivory);
                    Button(x,-3,-9.29,.22,red);
                }
                else if(Type=="hotdog")
                {
                    Bar(x,-4.26,-9.33,3.11,2.58,.72,stripe);
                    for(int j=-4;j<=4;j++) Bar(x+j*.298,-3.075,-8.93,.34,.093,.13,welt,j%2==0?.36:-.36);
                }
                else Button(x,-4.2,-9.24,1.47,stripe);
                Button(x,-4.12,-9.08,1.245,ink);
                Ring(x,-4.12,-8.83,1.174,.089,welt);
                Ring(x,-4.12,-8.73,1.051,.028,stripe);
                for(int j=0;j<=24;j++)
                {
                    double a=(210-10*j)*Math.PI/180;
                    Bar(x+.893*Math.Cos(a),-4.12+.893*Math.Sin(a),-8.635,
                        j%4==0?.227:.109,j%4==0?.082:.041,.042,
                        (s<0?j>20:j<4)?hot:j%4==0?lamp:dial,a);
                }
                if(s<0)
                {
                    for(int k=-1;k<=1;k++)
                        Bar(x+k*.18,-4.56,-8.63,.086,.216,.064,dial,-.45);
                }
                else
                {
                    Bar(x,-4.555,-8.65,.52,.246,.06,dial);
                    Bar(x+.287,-4.555,-8.65,.054,.11,.06,dial);
                    for(int j=-1;j<=1;j++) Bar(x+j*.135,-4.555,-8.6,.054,.14,.06,ink);
                }
                Button(x,-4.12,-8.43,.156,welt);
            }
        }

        public void Draw(Camera cam, double steer, double speed, double meter, SwitchPanel panelState)
        {
            DrawnFrame=Time.frameCount;
            var frame=Matrix4x4.TRS(cam.transform.position,cam.transform.rotation,Vector3.one*.1f);
            // Keep the glass and pillars on the screen edges, even at 4:3 and ultrawide.
            float width=cam.aspect*9f/16f;
            var outer=frame*Matrix4x4.Scale(new Vector3(width,1,1));
            Graphics.DrawMesh(surround,outer,material,0,cam,0,null,ShadowCastingMode.Off,false);
            mirrors.Draw(cam,outer);
            // Keep round instruments round on wider screens.
            frame*=Matrix4x4.Scale(new Vector3(Mathf.Min(1,width),1,1));
            void DrawPart(Mesh mesh, Vector3 offset, Quaternion rotation)
            {
                Graphics.DrawMesh(mesh,frame*Matrix4x4.TRS(offset,rotation,Vector3.one),material,0,
                    cam,0,null,ShadowCastingMode.Off,false);
            }
            DrawPart(dash,Vector3.zero,Quaternion.identity);
            for(int i=0;i<3;i++)
            {
                float d=panelState?.Travel(i)??0;
                var pivot=new Vector3(7.74f+(i-1)*.96f,-4.51f,8.84f);
                var turn=Type=="jumper"?Quaternion.Euler(0,0,d*72):
                    Type=="hotdog"?Quaternion.Euler((i==1?-1:1)*d*65,0,0):
                    Type=="zippy"?Quaternion.Euler(d*24,0,0):Quaternion.identity;
                var offset=pivot-turn*pivot+Vector3.forward*(Type=="sundae"?.116f:.036f)*d;
                DrawPart(caps[i],offset,turn);
            }
            DrawPart(wheel,new Vector3(0,Type=="hotdog"?-3.59f:-3.075f,7.2f),Quaternion.Euler(12,0,0) *
                Quaternion.AngleAxis((float)steer*Mathf.Rad2Deg*3.8f,Vector3.forward));
            DrawPart(needle,new Vector3(-4.08f,-4.12f,8.52f),Quaternion.Euler(0,0,
                210-240*Mathf.Clamp01(Mathf.Abs((float)speed)/65)));
            DrawPart(needle,new Vector3(4.08f,-4.12f,8.52f),Quaternion.Euler(0,0,210-240*Mathf.Clamp01((float)meter)));
        }
        public void Dispose()
        {
            foreach(var cap in caps) EastValley.Free(cap);
            mirrors.Dispose(); EastValley.Free(surround);
            EastValley.Free(material); EastValley.Free(wheel); EastValley.Free(dash); EastValley.Free(needle);
        }
    }
}
