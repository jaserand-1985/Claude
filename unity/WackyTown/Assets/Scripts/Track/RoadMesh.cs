using System;
using System.Collections.Generic;

namespace WackyTown.Tracks
{
    // The road as geometry, ported from buildRoad in stuntpark.js: the slab with its shoulders, sides and underside,
    // the rail cushions where the road is railed, and the piping where it is open. Speed pads, gap warnings, the reel
    // pillars, the finish cushion and the textures are not ported yet.
    //
    // Everything is in the three.js coordinates: right-handed, metres, z along the game world. The Unity view mirrors
    // z when it draws this (see TrackView.cs). Triangles are oriented to face their vertex normals, so the caller does
    // not have to get the winding right.
    public sealed class RoadMesh
    {
        public const double Shoulder = 0.75; // SH: the shoulder each side of the road, where the rails sit
        public const double Thickness = 1.1; // TH: thickness of the road slab

        public readonly List<double> Positions = new List<double>(); // x, y, z per vertex
        public readonly List<double> Normals = new List<double>();   // x, y, z per vertex, unit length
        public readonly List<int> Triangles = new List<int>();       // three vertex indices per triangle

        public int VertexCount => Positions.Count / 3;
        public int TriangleCount => Triangles.Count / 3;

        readonly TrackPath tr;

        struct Vtx
        {
            public double X, Y, Z, Nx, Ny, Nz;
            public Vtx(double x, double y, double z, double nx, double ny, double nz)
            {
                X = x; Y = y; Z = z; Nx = nx; Ny = ny; Nz = nz;
            }
        }

        RoadMesh(TrackPath tr) { this.tr = tr; }

        public static RoadMesh Build(TrackPath tr)
        {
            var m = new RoadMesh(tr);
            int n = tr.Count;
            for (int i = 0; i < n;)
            {
                if ((tr.Flags[i] & TrackFlags.Surf) == 0) { i++; continue; }
                int j = i;
                while (j + 1 < n && (tr.Flags[j + 1] & TrackFlags.Surf) != 0) j++;
                if (j == i) { i++; continue; }
                m.Slab(i, j);
                m.Edges(i, j);
                i = j;
            }
            m.OrientTriangles();
            return m;
        }

        // A point at sideways offset d (left is +) and height h above the centre line of sample k, with a normal
        // that has b along the left and u up.
        Vtx Pt(int k, double d, double h, double b, double u)
        {
            int o = k * 3;
            return new Vtx(
                tr.P[o] + tr.B[o] * d + tr.N[o] * h,
                tr.P[o + 1] + tr.B[o + 1] * d + tr.N[o + 1] * h,
                tr.P[o + 2] + tr.B[o + 2] * d + tr.N[o + 2] * h,
                tr.B[o] * b + tr.N[o] * u,
                tr.B[o + 1] * b + tr.N[o + 1] * u,
                tr.B[o + 2] * b + tr.N[o + 2] * u);
        }

        void AddVertex(Vtx v)
        {
            Positions.Add(v.X); Positions.Add(v.Y); Positions.Add(v.Z);
            Normals.Add(v.Nx); Normals.Add(v.Ny); Normals.Add(v.Nz);
        }

        // A strip along samples i..j: profile(k) gives the points across it, in order; the strip joins consecutive
        // points and consecutive samples.
        void Sweep(int i, int j, Func<int, Vtx[]> profile)
        {
            int start = VertexCount, cnt = 0, rows = 0;
            for (int k = i; k <= j; k++)
            {
                Vtx[] pts = profile(k);
                cnt = pts.Length;
                foreach (Vtx p in pts) AddVertex(p);
                rows++;
            }
            for (int r = 0; r < rows - 1; r++)
                for (int q = 0; q < cnt - 1; q++)
                {
                    int v0 = start + r * cnt + q, v1 = v0 + 1, v2 = v0 + cnt + 1, v3 = v0 + cnt;
                    Triangles.Add(v0); Triangles.Add(v1); Triangles.Add(v2);
                    Triangles.Add(v0); Triangles.Add(v2); Triangles.Add(v3);
                }
        }

        // The slab: the road, a cream shoulder each side, blue sides and a quilted underside.
        void Slab(int i, int j)
        {
            Sweep(i, j, k =>
            {
                double hw = tr.Hw[k];
                return new[] { Pt(k, hw, 0, 0, 1), Pt(k, -hw, 0, 0, 1) };
            });
            Sweep(i, j, k =>
            {
                double hw = tr.Hw[k];
                return new[] { Pt(k, hw + Shoulder, 0, 0, 1), Pt(k, hw, 0, 0, 1) };
            });
            Sweep(i, j, k =>
            {
                double hw = tr.Hw[k];
                return new[] { Pt(k, -hw, 0, 0, 1), Pt(k, -hw - Shoulder, 0, 0, 1) };
            });
            Sweep(i, j, k =>
            {
                double w = tr.Hw[k] + Shoulder;
                return new[] { Pt(k, -w, 0, -1, 0), Pt(k, -w, -Thickness, -1, 0) };
            });
            Sweep(i, j, k =>
            {
                double w = tr.Hw[k] + Shoulder;
                return new[] { Pt(k, w, -Thickness, 1, 0), Pt(k, w, 0, 1, 0) };
            });
            Sweep(i, j, k =>
            {
                double w = tr.Hw[k] + Shoulder;
                return new[] { Pt(k, -w, -Thickness, 0, -1), Pt(k, w, -Thickness, 0, -1) };
            });
        }

        // The edges: cushion rails where the road is railed, knitted piping where it is open. Runs of equal flags are
        // handled the way buildRoad does, so a run shares its end sample with the next one.
        void Edges(int i, int j)
        {
            for (int a = i; a < j;)
            {
                bool railed = (tr.Flags[a] & TrackFlags.Rail) != 0;
                int e = a;
                while (e < j && ((tr.Flags[e + 1] & TrackFlags.Rail) != 0) == railed) e++;
                if (e > a)
                {
                    foreach (int sd in new[] { -1, 1 })
                    {
                        if (railed) Ring(a, e, sd, 0.4, 0.3, 0.5, 8);
                        else Ring(a, e, sd, Shoulder, 0.18, 0.18, 6);
                    }
                }
                a = e == a ? a + 1 : e;
            }
        }

        // A padded tube along one edge (sd: -1 right, +1 left), centred `outward` past the edge and rx across, ry tall.
        void Ring(int i, int j, int sd, double outward, double rx, double ry, int segs)
        {
            Sweep(i, j, k =>
            {
                double hw = tr.Hw[k];
                var pts = new Vtx[segs + 1];
                for (int q = 0; q <= segs; q++)
                {
                    double a = (q / (double)segs) * Math.PI * 2 + Math.PI; // the seam underneath
                    double sx = -Math.Sin(a), cy = Math.Cos(a);
                    double len = Math.Sqrt((sx / rx) * (sx / rx) + (cy / ry) * (cy / ry));
                    pts[q] = Pt(k, sd * (hw + outward) + sx * rx, ry + 0.02 + cy * ry, sx / rx / len, cy / ry / len);
                }
                return pts;
            });
        }

        // Flip any triangle whose winding disagrees with its vertex normals. The result is the same whichever order
        // the strips were joined in.
        void OrientTriangles()
        {
            for (int t = 0; t < Triangles.Count; t += 3)
            {
                int a = Triangles[t], b = Triangles[t + 1], c = Triangles[t + 2];
                double e1x = Positions[b * 3] - Positions[a * 3], e1y = Positions[b * 3 + 1] - Positions[a * 3 + 1], e1z = Positions[b * 3 + 2] - Positions[a * 3 + 2];
                double e2x = Positions[c * 3] - Positions[a * 3], e2y = Positions[c * 3 + 1] - Positions[a * 3 + 1], e2z = Positions[c * 3 + 2] - Positions[a * 3 + 2];
                double cx = e1y * e2z - e1z * e2y, cy = e1z * e2x - e1x * e2z, cz = e1x * e2y - e1y * e2x;
                double nx = Normals[a * 3] + Normals[b * 3] + Normals[c * 3];
                double ny = Normals[a * 3 + 1] + Normals[b * 3 + 1] + Normals[c * 3 + 1];
                double nz = Normals[a * 3 + 2] + Normals[b * 3 + 2] + Normals[c * 3 + 2];
                if (cx * nx + cy * ny + cz * nz < 0)
                {
                    Triangles[t + 1] = c;
                    Triangles[t + 2] = b;
                }
            }
        }
    }
}
