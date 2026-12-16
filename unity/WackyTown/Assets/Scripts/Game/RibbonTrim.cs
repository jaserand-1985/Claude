using System;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Tracks;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    // Two reels lay gold edging alongside the first descent. No moving surface under the tires.
    internal sealed class RibbonTrim : IDisposable
    {
        const int First=114,Last=447;
        readonly Mesh spool,trim;
        readonly TrackPath path;
        readonly int[] counts=new int[Last-First+1];
        int shown;
        public RibbonTrim(TrackPath track)
        {
            path=track;
            var gold=PlushStyle.Make("#ffb72e",FabKind.Vinyl,PatKind.Lamp,new[]{.24,.72,0,0},SeamKind.None);
            var holly=PlushStyle.Make("#0e8d67",FabKind.Felt);
            var b=new PlushBuilder{Far=true};
            void Reel(double x,double r,double width,PlushStyle style)
            {
                b.Cyl(new CylOpts{R=r,H=width,RR=.09,N=24,Style=style,CapBottom=style,M=TRS(x,0,0,0,0,Math.PI/2)});
            }
            Reel(0,1.78,2.3,gold);
            foreach(int sign in new[]{-1,1})
            {
                Reel(sign*1.25,2.1,.28,holly);
                Reel(sign*1.45,.55,.32,gold);
                for(int j=0;j<6;j++)
                {
                    double a=Math.PI*j/3;
                    b.Sphere(new SphereOpts{R=.28,W=8,H=6,M=TRS(sign*1.39,1.41*Math.Sin(a),1.41*Math.Cos(a)),Style=gold});
                }
            }
            spool=TownFrame.ToMesh(b,"Ribbon Rush reels");
            b=new PlushBuilder{Far=true};
            double[] Point(int i,double off)
            {
                int k=3*i;
                return new[]{path.P[k]+off*path.B[k],path.P[k+1]+off*path.B[k+1],path.P[k+2]+off*path.B[k+2]};
            }
            for(int i=First;i<Last;i++)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    double u=side*12;
                    var a=Point(i,u-1.12);var c=Point(i,u+1.12);
                    var d=Point(i+1,u+1.12);var e=Point(i+1,u-1.12);
                    b.Quad(new QuadOpts{Pts=new[]{a,e,d,c},Panel=new[]{2.24,1.0},Style=gold});
                    b.Quad(new QuadOpts{Pts=new[]{a,c,d,e},Panel=new[]{2.24,1.0},Style=gold});
                }
                counts[i+1-First]=b.Idx.Count;
            }
            trim=TownFrame.ToMesh(b,"Ribbon Rush edging");
        }
        public void Draw(Material material,double progress)
        {
            int i=Math.Max(shown,Math.Min(Last,(int)progress+84));
            if(i<=First) return;
            if(shown!=i)
            {
                var desc=new SubMeshDescriptor(0,counts[i-First],MeshTopology.Triangles);
                desc.bounds=trim.bounds;
                desc.vertexCount=trim.vertexCount;
                trim.SetSubMesh(0,desc,MeshUpdateFlags.DontRecalculateBounds);
                shown=i;
            }
            Graphics.DrawMesh(trim,Matrix4x4.identity,material,0);
            var f=TrackBuilder.FrameAt(path,i);
            var p=TrackView.ToUnity(f.X,f.Y,f.Z);
            var up=TrackView.ToUnity(f.Nx,f.Ny,f.Nz);
            var axis=TrackView.ToUnity(f.Bx,f.By,f.Bz);
            var rot=Quaternion.LookRotation(TrackView.ToUnity(f.Tx,f.Ty,f.Tz),up)*Quaternion.AngleAxis(i*30,Vector3.right);
            for(int side=-1;side<=1;side+=2)
                Graphics.DrawMesh(spool,Matrix4x4.TRS(p+up*1.8f+axis*(12*side),rot,Vector3.one),material,0);
        }
        public void Dispose()
        {
            EastValley.Free(trim); EastValley.Free(spool);
        }
    }
}
