using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Town;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // Geometry is generated once from the same layout and course samples as the art.
    // Only the deck participates in suspension queries. Rails and town solids block the chassis.
    internal sealed class RideSurface
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> indices = new List<int>();

        public Mesh Bake(string name)
        {
            if (indices.Count == 0) return null;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0;
            indices.Add(i); indices.Add(i + (flip ? 2 : 1)); indices.Add(i + (flip ? 1 : 2));
            indices.Add(i); indices.Add(i + (flip ? 3 : 2)); indices.Add(i + (flip ? 2 : 3));
        }

        public static Vector3 World(double x, double y, double z) => new Vector3((float)x, (float)y, -(float)z);

        static List<double> Axis(TownLayout layout, bool x)
        {
            var samples = new SortedSet<double>();
            for (int i = -(int)TownLayout.EDGE; i <= TownLayout.EDGE; i += 4) samples.Add(i);
            if (x && layout.WestGround != null) samples.Add(-TownLayout.HALF-TownLayout.HR);
            if (x && layout.EastGround != null) samples.Add(TownLayout.HALF + TownLayout.HR);
            for (int i = 0; i <= TownLayout.N; ++i)
                for (int side = -1; side <= 1; side += 2)
                {
                    samples.Add(TownLayout.LX(i) + side * (TownLayout.HR - .01));
                    samples.Add(TownLayout.LX(i) + side * (TownLayout.HR + .55));
                }
            if (!x) { samples.Add(TownLayout.RiverZ0); samples.Add(TownLayout.RiverZ1); }
            foreach (var f in layout.Features)
            {
                double lo = x ? f.MinX : f.MinZ, hi = x ? f.MaxX : f.MaxZ;
                if (f.Type == "bridge" && x) continue;
                for (double j = lo; j <= hi; j += 1) samples.Add(j);
                if (f.Type == "ramp") { samples.Add(lo - .15); samples.Add(hi + .15); }
            }
            return new List<double>(samples);
        }

        public void Town(TownLayout layout)
        {
            var xs = Axis(layout, true);
            var zs = Axis(layout, false);
            int w = xs.Count;
            foreach (var z in zs)
                foreach (var x in xs)
                    vertices.Add(World(x, layout.GroundAt(x, z).H, z));
            for (int j = 1; j < zs.Count; ++j)
                for (int i = 1; i < w; ++i)
                {
                    if (layout.GroundAt((xs[i-1]+xs[i])*.5, (zs[j-1]+zs[j])*.5).Type == "water") continue;
                    int k = j * w + i;
                    indices.Add(k-w-1); indices.Add(k-w); indices.Add(k);
                    indices.Add(k-w-1); indices.Add(k); indices.Add(k-1);
                }
        }

        public void CanyonCrossings(RideSurface sides)
        {
            Vector3 P(int x,double z,double h) => World(x,CanyonRoute.Y(x)+h,CanyonRoute.Z(x)+z);
            const double w=CanyonRoute.Rail;
            for(int x=CanyonRoute.Start;x<1568;x+=2)
            {
                int v=x+2;
                if(CanyonRoute.Span(x+1))
                    Quad(P(x,-w,0),P(x,w,0),P(v,w,0),P(v,-w,0),Vector3.up);
                if(!CanyonRoute.Protected(x+1)) continue;
                bool tunnel=CanyonRoute.Bore(x+1);
                for(int s=-1;s<=1;s+=2)
                {
                    double z=w*s,h=tunnel?6:1.12;
                    sides.Quad(P(x,z,-.5),P(v,z,-.5),P(v,z,h),P(x,z,h),Vector3.forward*s);
                    if(tunnel) sides.Quad(P(x,z,6),P(v,z,6),P(v,0,12),P(x,0,12),Vector3.down);
                }
            }
        }

        public void WestCrossings(RideSurface sides)
        {
            Vector3 P(int u,double z,double y) =>
                World(-u,WestRoute.Grade(u)+y,WestRoute.Center(u)+z);
            const double w=WestRoute.Rail;
            for(int u=350;u<1038;u+=2)
            {
                int v=u+2;
                if(WestRoute.Bridge(u+1))
                    Quad(P(u,-w,0),P(u,w,0),P(v,w,0),P(v,-w,0),Vector3.up);
                if(!WestRoute.Protected(u+1)) continue;
                bool bore=WestRoute.Tunnel(u+1);
                foreach(int s in new[]{-1,1})
                {
                    double z=s*w;
                    float h=bore?6:1.16f;
                    sides.Quad(P(u,z,-.48),P(v,z,-.48),P(v,z,h),P(u,z,h),Vector3.forward*s);
                    if(bore)
                        sides.Quad(P(u,z,6),P(v,z,6),P(v,0,12),P(u,0,12),Vector3.down);
                }
            }
        }

        public void Highland(RideSurface walls)
        {
            Vector3 P(int s,double x,double h)=>World(HighRoute.X(s)+x,HighRoute.Y(s)+h,-s);
            const double w=HighRoute.Rail;
            for(int s=HighRoute.Start;s<HighRoute.Finish;s+=2)
            {
                int v=s+2;
                if(!HighRoute.Guard(s+1)) continue;
                if(HighRoute.Bridge(s+1)) Quad(P(s,-w,0),P(s,w,0),P(v,w,0),P(v,-w,0),Vector3.up);
                bool bore=HighRoute.Tunnel(s+1);
                for(int i=-1;i<=1;i+=2)
                {
                    double x=i*w,h=bore?6:1.15;
                    Vector3 inward=Vector3.left*i;
                    walls.Quad(P(s,x,-.4),P(v,x,-.4),P(v,x,h),P(s,x,h),inward);
                    if(!bore) continue;
                    walls.Quad(P(s,x,6),P(v,x,6),P(v,5*i,10),P(s,5*i,10),Vector3.down);
                    walls.Quad(P(s,5*i,10),P(v,5*i,10),P(v,0,11),P(s,0,11),Vector3.down);
                }
            }
        }

        public void Buildings(TownBuilder builder)
        {
            foreach (var s in builder.Solids)
            {
                int count = s.Circle ? 12 : 4;
                Vector3 center = s.Circle ? World(s.X, s.Top, s.Z) :
                    World((s.MinX+s.MaxX)*.5, s.Top, (s.MinZ+s.MaxZ)*.5);
                Vector3 Edge(int i)
                {
                    if (!s.Circle) return World(i == 0 || i == 3 ? s.MinX : s.MaxX, s.Top, i < 2 ? s.MinZ : s.MaxZ);
                    double a = i * 2 * Math.PI / count;
                    return World(s.X + Math.Cos(a)*s.R, s.Top, s.Z + Math.Sin(a)*s.R);
                }
                for (int i = 0; i < count; ++i)
                {
                    Vector3 a = Edge(i), b = Edge((i+1)%count);
                    Vector3 down = Vector3.down * (float)Math.Min(112,s.Top + 2);
                    Quad(a, b, b + down, a + down, a + b - center * 2);
                    int k = vertices.Count;
                    vertices.Add(center); vertices.Add(a); vertices.Add(b);
                    indices.Add(k); indices.Add(k+1); indices.Add(k+2);
                }
            }
        }

        static Vector3 Sample(float[] v, int i) => World(v[3*i], v[3*i+1], v[3*i+2]);

        public void Course(TrackPath path)
        {
            Vector3 Edge(int i, int side) => World(path.P[3*i], path.P[3*i+1], path.P[3*i+2])
                + Sample(path.B, i) * (side * path.Hw[i]);
            for (int i = 0; i < path.Count - 1; ++i)
            {
                if ((path.Flags[i] & path.Flags[i+1] & TrackFlags.Surf) == 0) continue;
                Vector3 n0 = Sample(path.N, i), n1 = Sample(path.N, i+1);
                Quad(Edge(i, -1), Edge(i, 1), Edge(i+1, 1), Edge(i+1, -1), n0);
                // Side rails use the continuous road frame in NativeRide, avoiding triangle-edge snags.
            }
        }
    }
}
