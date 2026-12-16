using System;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Tracks
{
    // Unity-only courses live outside the generated Three.js track file.
    public static class RibbonRush
    {
        public const string Id="ribbonrush";
        public static TrackData Create()
        {
            PieceData Run(float length,float slope=0,bool boost=false,float width=8.5f) =>
                new PieceData{len=length,hasPitch=true,pitch=slope,pad=boost,hasHw=true,hw=width};
            PieceData Bend(float degrees,float radius,float bank,float slope=0) =>
                new PieceData{t="T",ang=degrees,r=radius,bank=bank,hasPitch=true,pitch=slope};
            PieceData Check()=>new PieceData{t="CP"};
            return new TrackData{
                id=Id,name="Ribbon Rush",theme="snow",at=new float[]{-270,72,11460},hw=8.5f,rails=true,
                pieces=new[]{
                    Run(165),Bend(72,135,22,-9),Run(98),Check(),
                    Bend(-146,84,36),Run(112,0,true),
                    new PieceData{t="L",r=15,shift=18},Run(76),Check(),
                    Run(82),Run(32,6),new PieceData{t="G",len=20,v=38,hasHw=true,hw=11},
                    Run(136,0,false,11),Check(),Run(55),
                    Bend(156,86,34),Run(100),new PieceData{t="FIN"},Run(190)
                }};
        }

        public static void Decorate(StuntLandmarks landmarks,TrackPath path)
        {
            var b=landmarks.Builder;
            PlushStyle Dye(string c)=>PlushStyle.Make(c,FabKind.Felt,PatKind.None,null,SeamKind.Stitched);
            var red=Dye("#cc1744");var jade=Dye("#00876c");var cream=Dye("#fff1db");
            var gold=PlushStyle.Make("#ffce58",FabKind.Vinyl,PatKind.Lamp,new[]{.22,1.8,0,0},SeamKind.None);
            void Box(double[] m,double w,double h,double d,PlushStyle style)=>
                b.Box(new BoxOpts{W=w,H=h,D=d,R=.15,Seg=4,Style=style,M=m,Bottom=true});
            // Freestanding bows frame the starting descent and landing. The road and collision stay untouched.
            void Bow(int i)
            {
                double yaw=path.Yaw[i];
                double[] At(double u,double y,double tilt=0)=>TRS(path.P[i*3]+u*Math.Cos(yaw),
                    path.P[i*3+1]+y,path.P[i*3+2]-u*Math.Sin(yaw),yaw,0,tilt);
                foreach(int side in new[]{-1,1})
                {
                    Box(At(14*side,6),2,17,2,red);
                    for(int k=0;k<6;k++) Box(At(14*side,2.5*k),2.13,1,2.13,cream);
                    for(int k=0;k<22;k++)
                    {
                        double a=k*Math.PI/11;
                        Box(At(side*(5+4.6*Math.Cos(a)),18+2.7*Math.Sin(a)+1.6*Math.Cos(a),
                            Math.Atan2(2.7*Math.Cos(a)-1.6*Math.Sin(a),-side*4.6*Math.Sin(a))),1.75,1.34,2.55,red);
                    }
                    Box(At(side*4,14.3,-side*.37),9,1.56,2.6,red);
                }
                Box(At(0,14.6),31,2,2.4,jade);
                Box(At(0,17),4,4,3.1,gold);
                for(int j=-7;j<=7;j++) Box(At(2*j,13.42),.62,.68,2.5,gold);
            }
            Bow(96); Bow((int)path.Gaps[0].S+102); Bow((int)path.Finish-46);
            // Keep the gift stacks a safe distance from every section, including the loop exit.
            for(int i=55;i<path.Finish;i+=65)
            {
                foreach(int side in new[]{-1,1})
                {
                    double x=path.P[3*i]+side*30*Math.Cos(path.Yaw[i]);
                    double z=path.P[3*i+2]-side*30*Math.Sin(path.Yaw[i]);
                    bool clear=true;
                    for(int j=0;j<path.Count;j+=3)
                    {
                        double dx=path.P[3*j]-x,dz=path.P[3*j+2]-z;
                        if(dx*dx+dz*dz<25*25){clear=false;break;}
                    }
                    if(!clear) continue;
                    double y=path.P[3*i+1]-((i/65+side+3)%3)*5;
                    double tilt=side*.6;
                    Box(TRS(x+side*1.5,y+2.3,z,0,0,tilt),4.7,1.2,2.4,gold);
                    Box(TRS(x-side*1.5,y+2.3,z,0,0,-tilt),4.7,1.2,2.4,gold);
                    Box(TRS(x,y/2-4,z),12,y+8,12,side>0?red:jade);
                    Box(TRS(x,y,z),14,2.1,14,side<0?red:jade);
                    Box(TRS(x,y/2,z),2,y+2.4,14.2,gold);
                    Box(TRS(x,y/2,z),14.2,y+2.4,2,gold);
                    landmarks.Footprints.Add(new[]{x,z,10.0});
                }
            }
        }
    }
}
