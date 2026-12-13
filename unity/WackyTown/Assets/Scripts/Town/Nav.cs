using System;
using System.Collections.Generic;
using WackyTown.Driving;

namespace WackyTown.Town
{
    // A point on a route: where it is, and the junction it is at (N is null for the target, and for the points a route rounds).
    public struct NavPoint
    {
        public double X, Z;
        public TownNode N;
    }

    // The road distances from every junction to one point. D is a Float32Array in nav.js, so its values are single precision.
    // Anchors are the junctions that bound the point.
    public sealed class NavField
    {
        public float[] D;
        public double X, Z;
        public HashSet<TownNode> Anchors;
    }

    // Getting around the town: road distances over the junction graph, routes and lines of sight (nav.js's Nav). Nothing here
    // touches Unity.
    public sealed class Nav
    {
        readonly TownLayout town;
        readonly TownBuilder builder;
        readonly List<TownSolid> found = new List<TownSolid>();

        // every junction, in the order the game makes them; each junction's Idx is its place in this list
        public readonly List<TownNode> Junctions;

        public Nav(TownLayout town, TownBuilder builder)
        {
            this.town = town;
            this.builder = builder;
            Junctions = new List<TownNode>(town.Nodes);
            for (int i = 0; i < Junctions.Count; i++) Junctions[i].Idx = i;
        }

        public TownLayout Town { get { return town; } }

        // The junctions that bound a position: one inside a junction, two along a road, else the block corners.
        public List<TownNode> Anchors(double x, double z)
        {
            var result = new List<TownNode>();
            if (!Mathx.IsFinite(x + z)) return result; // nowhere (a bad number): no junctions, rather than a crash
            double fx = x / TownLayout.P + TownLayout.N / 2.0, fz = z / TownLayout.P + TownLayout.N / 2.0;
            int ri = TownLayout.JsRound(fx), rj = TownLayout.JsRound(fz);
            bool onX = Math.Abs(z - TownLayout.LX(rj)) < TownLayout.HR + 1.5;
            bool onZ = Math.Abs(x - TownLayout.LX(ri)) < TownLayout.HR + 1.5;
            if (onX && onZ)
            {
                TownNode n = town.NodeAt(ri, rj);
                if (n != null) { result.Add(n); return result; }
            }
            if (onX)
            {
                int i0 = (int)Math.Floor(fx);
                TownSegment s = town.SegBetween(i0, rj, i0 + 1, rj);
                if (s != null) { result.Add(s.A); result.Add(s.B); return result; }
            }
            if (onZ)
            {
                int j0 = (int)Math.Floor(fz);
                TownSegment s = town.SegBetween(ri, j0, ri, j0 + 1);
                if (s != null) { result.Add(s.A); result.Add(s.B); return result; }
            }
            int bi = (int)Math.Floor(fx), bj = (int)Math.Floor(fz);
            int[] ci = { bi, bi + 1, bi, bi + 1 };
            int[] cj = { bj, bj, bj + 1, bj + 1 };
            for (int k = 0; k < 4; k++)
            {
                TownNode n = town.NodeAt(ci[k], cj[k]);
                if (n != null) result.Add(n);
            }
            if (result.Count == 0)
            {
                TownNode n = town.NearestNode(x, z);
                if (n != null) result.Add(n);
            }
            return result;
        }

        // both points on the same straight stretch of road?
        public bool SameRoad(double x0, double z0, double x1, double z1)
        {
            double fx0 = x0 / TownLayout.P + TownLayout.N / 2.0, fz0 = z0 / TownLayout.P + TownLayout.N / 2.0;
            int ri = TownLayout.JsRound(fx0), rj = TownLayout.JsRound(fz0);
            if (Math.Abs(x0 - TownLayout.LX(ri)) < TownLayout.HR && Math.Abs(x1 - TownLayout.LX(ri)) < TownLayout.HR)
            {
                double za = Math.Min(z0, z1), zb = Math.Max(z0, z1);
                for (double z = za; z < zb; z += 10) if (!town.RoadAlongZ(ri, z)) return false;
                return true;
            }
            if (Math.Abs(z0 - TownLayout.LX(rj)) < TownLayout.HR && Math.Abs(z1 - TownLayout.LX(rj)) < TownLayout.HR)
            {
                double xa = Math.Min(x0, x1), xb = Math.Max(x0, x1);
                for (double x = xa; x < xb; x += 10) if (!town.RoadAlongX(rj, x)) return false;
                return true;
            }
            return false;
        }

        // Road distances from every junction to (x, z): Dijkstra over the junction graph, which is tiny. A tie goes to the
        // lower index, as it does in nav.js.
        public NavField Field(double x, double z)
        {
            int n = Junctions.Count;
            var D = new float[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++) D[i] = 1e9f;
            List<TownNode> anchors = Anchors(x, z);
            foreach (TownNode a in anchors) D[a.Idx] = (float)Math.Min(D[a.Idx], Mathx.Hypot2(a.X - x, a.Z - z));
            for (int it = 0; it < n; it++)
            {
                int bi = -1;
                double bd = 1e9;
                for (int i = 0; i < n; i++)
                {
                    if (!done[i] && D[i] < bd) { bd = D[i]; bi = i; }
                }
                if (bi < 0) break;
                done[bi] = true;
                TownNode a = Junctions[bi];
                foreach (TownSegment s in a.Segs)
                {
                    TownNode b = s.A == a ? s.B : s.A;
                    double nd = bd + s.Len;
                    if (nd < D[b.Idx]) D[b.Idx] = (float)nd;
                }
            }
            return new NavField { D = D, X = x, Z = z, Anchors = new HashSet<TownNode>(anchors) };
        }

        // the road distance from (x, z) to the field's target
        public double Dist(NavField F, double x, double z)
        {
            double best = 1e9;
            foreach (TownNode a in Anchors(x, z)) best = Math.Min(best, Mathx.Hypot2(a.X - x, a.Z - z) + F.D[a.Idx]);
            double direct = Mathx.Hypot2(F.X - x, F.Z - z);
            if (direct < best && (direct < 14 || SameRoad(x, z, F.X, F.Z))) best = direct;
            return best;
        }

        // Waypoints from (x, z) to the field's target along the roads. out is cleared and filled, and returned.
        public List<NavPoint> Route(NavField F, double x, double z, double fx, double fz, List<NavPoint> outPoints)
        {
            outPoints.Clear();
            TownNode best = null;
            double bv = 1e9;
            foreach (TownNode a in Anchors(x, z))
            {
                double dx = a.X - x, dz = a.Z - z, d = Mathx.Hypot2(dx, dz);
                double v = d + F.D[a.Idx];
                if (d > 4 && dx * fx + dz * fz < 0) v += 30; // behind us: only when clearly better
                if (v < bv) { bv = v; best = a; }
            }
            double direct = Mathx.Hypot2(F.X - x, F.Z - z);
            if (best == null || (direct <= bv + 2 && (direct < 14 || SameRoad(x, z, F.X, F.Z))))
            {
                outPoints.Add(new NavPoint { X = F.X, Z = F.Z });
                return outPoints;
            }
            TownNode n = best;
            outPoints.Add(new NavPoint { X = n.X, Z = n.Z, N = n });
            for (int guard = 0; !F.Anchors.Contains(n) && guard < 200; guard++)
            {
                TownNode next = null;
                double nv = 1e9;
                foreach (TownSegment s in n.Segs)
                {
                    TownNode b = s.A == n ? s.B : s.A;
                    double v = s.Len + F.D[b.Idx];
                    if (v < nv) { nv = v; next = b; }
                }
                if (next == null) break;
                n = next;
                outPoints.Add(new NavPoint { X = n.X, Z = n.Z, N = n });
            }
            outPoints.Add(new NavPoint { X = F.X, Z = F.Z });
            return outPoints;
        }

        // Is there nothing tall between two points? A box that stands above height y blocks the line, unless it is a rail.
        public bool Los(double x0, double z0, double x1, double z1, double y = 1.5)
        {
            double d = Mathx.Hypot2(x1 - x0, z1 - z0);
            if (double.IsNaN(d)) return true;
            int n = (int)Math.Ceiling(d / 4);
            for (int k = 1; k < n; k++)
            {
                double t = k / (double)n;
                double x = x0 + (x1 - x0) * t, z = z0 + (z1 - z0) * t;
                found.Clear();
                builder.Solid.Query(x, z, x, z, found);
                foreach (TownSolid o in found)
                {
                    if (!o.Circle && o.Top > y && o.Kind != "rail" && x > o.MinX && x < o.MaxX && z > o.MinZ && z < o.MaxZ) return false;
                }
            }
            return true;
        }
    }
}
