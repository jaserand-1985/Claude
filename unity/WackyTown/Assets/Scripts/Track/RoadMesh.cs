using System;
using System.Collections.Generic;
using WackyTown.Plush;

namespace WackyTown.Tracks
{
    // The road as geometry, ported from buildRoad in stuntpark.js: the slab with its shoulders, sides and underside,
    // the rail cushions where the road is railed, and the piping where it is open. The speed pads and the gap warnings
    // are flat chevrons, from Chevrons(). The reel pillars and the finish cushion are in RoadDecor.cs.
    //
    // Each vertex carries the colour of its part (Colours), as the three.js materials do: the road itself, the cream
    // shoulders and underside, and the track's own side, rail and piping colours from StuntPalette. It also carries the
    // panel data the plush fabric shader reads (St, Pan, Fab, Pat), set the way buildRoad's sweeps and styles set them. The
    // chevrons have no colour or fabric of their own, and TrackView gives them flat colours.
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
        public readonly List<double> Colours = new List<double>();   // r, g, b per vertex, linear (zeros for the chevrons)
        public readonly List<double> St = new List<double>();        // s, t per vertex: the panel coordinates (m)
        public readonly List<double> Pan = new List<double>();       // the panel's width and height per vertex (m)
        public readonly List<double> Fab = new List<double>();       // fabric, pattern, scale times 16 (rounded) and seam
        public readonly List<double> Pat = new List<double>();       // the pattern's four parameters
        public readonly List<int> Triangles = new List<int>();       // three vertex indices per triangle

        public int VertexCount => Positions.Count / 3;
        public int TriangleCount => Triangles.Count / 3;
        public int SkippedChevrons; // chevrons with no sample to sit on (the game would give NaN there); none on the stunt tracks

        readonly TrackPath tr;
        readonly Part chevron;     // the speed pads and the gap warnings: flat colours, vinyl
        Part road, shoulder, side, under, rail, pipe;
        Part part;                 // the part whose vertices are being added now

        // A part of the road: its colour, and the fabric, pattern, seam and scale that buildRoad's style gives it.
        sealed class Part
        {
            public readonly double[] Colour;
            public readonly int Fabric, Pattern, Seam;
            public readonly double Scale;
            public readonly double[] Pp;

            public Part(double[] colour, int fabric, int pattern, int seam, double scale = 1, double[] pp = null)
            {
                Colour = colour;
                Fabric = fabric;
                Pattern = pattern;
                Seam = seam;
                Scale = scale;
                Pp = pp ?? new double[] { 0, 0, 0, 0 };
            }
        }

        struct Vtx
        {
            public double X, Y, Z, Nx, Ny, Nz;
            public double T;  // the t of the panel coordinates at this point
            public double Ph; // the panel's height at this point, or NaN when the sweep's own height applies

            public Vtx(double x, double y, double z, double nx, double ny, double nz)
            {
                X = x; Y = y; Z = z; Nx = nx; Ny = ny; Nz = nz;
                T = 0;
                Ph = double.NaN;
            }

            // the same point with its t, and its panel height (NaN for the sweep's own height)
            public Vtx At(double t, double ph = double.NaN)
            {
                return new Vtx(X, Y, Z, Nx, Ny, Nz) { T = t, Ph = ph };
            }
        }

        // pal is null for the chevrons, which are painted by TrackView.
        RoadMesh(TrackPath tr, StuntPalette pal)
        {
            this.tr = tr;
            chevron = new Part(new double[3], FabKind.Vinyl, PatKind.None, SeamKind.None);
            part = chevron;
            if (pal == null) return;

            // the styles of buildRoad in stuntpark.js, with the palette's colours
            double[] colRoad = PlushMath.LinearFromHex("#5e5b66");      // road
            double[] colShoulder = PlushMath.LinearFromHex("#fff3dc");  // shoulder and under
            double[] colSide = PlushMath.LinearFromHex(pal.Side);
            double[] colRail = PlushMath.LinearFromHex(pal.Rail);
            double[] colPipe = PlushMath.LinearFromHex(pal.Pipe);
            double[] rail2 = PlushMath.LinearFromHex(pal.Rail2);
            road = new Part(colRoad, FabKind.Cord, PatKind.Road, SeamKind.None, 1.4, new double[] { 0, 0, 1, 0 });
            shoulder = new Part(colShoulder, FabKind.Felt, PatKind.None, SeamKind.Stitched);
            side = new Part(colSide, FabKind.Felt, PatKind.None, SeamKind.Stitched);
            under = new Part(colShoulder, FabKind.Fleece, PatKind.Quilt, SeamKind.Stitched, 1, new double[] { 2.2, 0, 0, 0 });
            rail = new Part(colRail, FabKind.Fleece, PatKind.Stripes, SeamKind.Stitched, 1, new double[] { 1.4, rail2[0], rail2[1], rail2[2] });
            pipe = new Part(colPipe, FabKind.Knit, PatKind.None, SeamKind.None);
        }

        public static RoadMesh Build(TrackPath tr, StuntPalette pal)
        {
            var m = new RoadMesh(tr, pal);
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

        // The speed pads (pads true) or the gap warnings (pads false) as flat chevrons on the road, from the chevron loops in
        // buildRoad. A pad run gets chevrons 1.5, 5 and 8.5 m past its first sample. A gap gets them 26, 17 and 8 m before
        // its first sample, up the kicker. Each chevron is 20 triangles, in the order the game builds them.
        public static RoadMesh Chevrons(TrackPath tr, bool pads)
        {
            var m = new RoadMesh(tr, null);
            int n = tr.Count;
            if (pads)
            {
                for (int i = 0; i < n; i++)
                {
                    if ((tr.Flags[i] & TrackFlags.Pad) == 0) continue;
                    if (i > 0 && (tr.Flags[i - 1] & TrackFlags.Pad) != 0) continue;
                    foreach (double o in new double[] { 1.5, 5, 8.5 }) m.AddChevron(i + o);
                }
            }
            else
            {
                for (int i = 1; i < n; i++)
                {
                    if ((tr.Flags[i] & TrackFlags.Gap) == 0) continue;
                    if ((tr.Flags[i - 1] & TrackFlags.Gap) != 0) continue;
                    foreach (double o in new double[] { 26, 17, 8 }) m.AddChevron(i - o);
                }
            }
            m.OrientTriangles();
            return m;
        }

        // One chevron, flat on the road at the sample nearest s. frameMatrix(tr, s, 0, 0.04) in stuntpark.js places it: the
        // outline of chevronGeo, extruded 0.06 m up from a base 0.04 m above the centre line. The top and bottom use the
        // outline's fixed triangulation (two convex halves split at the notch), and each side is a quad of two triangles.
        void AddChevron(double s)
        {
            int k = (int)Math.Floor(s + 0.5); // Math.round in JS: halves go up
            if (k > tr.Count - 1) k = tr.Count - 1;
            if (k < 0)
            {
                SkippedChevrons++;
                return;
            }

            double[] sx = { -4.2, 0, 4.2, 4.2, 0, -4.2 };
            double[] sy = { -0.9, 1.3, -0.9, 0.4, 2.6, 0.4 };
            const double depth = 0.06;
            int[] caps = { 1, 2, 3, 1, 3, 4, 4, 5, 0, 0, 1, 4 };
            for (int t = 0; t < caps.Length; t += 3)
            {
                int a = caps[t], b = caps[t + 1], c = caps[t + 2];
                Tri(FramePoint(k, sx[a], depth, sy[a], 0, 1, 0), FramePoint(k, sx[b], depth, sy[b], 0, 1, 0), FramePoint(k, sx[c], depth, sy[c], 0, 1, 0));
                Tri(FramePoint(k, sx[a], 0, sy[a], 0, -1, 0), FramePoint(k, sx[b], 0, sy[b], 0, -1, 0), FramePoint(k, sx[c], 0, sy[c], 0, -1, 0));
            }
            for (int e = 0; e < 6; e++)
            {
                int f = (e + 1) % 6;
                double dx = sx[f] - sx[e], dy = sy[f] - sy[e];
                double len = Math.Sqrt(dx * dx + dy * dy);
                double nx = dy / len, nz = -dx / len; // the outline runs counter-clockwise, so this points out
                Vtx top0 = FramePoint(k, sx[e], depth, sy[e], nx, 0, nz);
                Vtx top1 = FramePoint(k, sx[f], depth, sy[f], nx, 0, nz);
                Vtx bot0 = FramePoint(k, sx[e], 0, sy[e], nx, 0, nz);
                Vtx bot1 = FramePoint(k, sx[f], 0, sy[f], nx, 0, nz);
                Tri(top0, top1, bot1);
                Tri(top0, bot1, bot0);
            }
        }

        // One triangle, with its own three vertices.
        void Tri(Vtx a, Vtx b, Vtx c)
        {
            int v = VertexCount;
            AddVertex(a, 0, 0, 0);
            AddVertex(b, 0, 0, 0);
            AddVertex(c, 0, 0, 0);
            Triangles.Add(v);
            Triangles.Add(v + 1);
            Triangles.Add(v + 2);
        }

        // A point in the frame at sample k: x along B (left), h along N (up) and z along T (along the road), from the centre
        // line lifted 0.04 m, as frameMatrix does. The normal's parts are across, up and along the road.
        Vtx FramePoint(int k, double x, double h, double z, double nx, double ny, double nz)
        {
            int o = k * 3;
            return new Vtx(
                tr.P[o] + tr.N[o] * 0.04 + tr.B[o] * x + tr.N[o] * h + tr.T[o] * z,
                tr.P[o + 1] + tr.N[o + 1] * 0.04 + tr.B[o + 1] * x + tr.N[o + 1] * h + tr.T[o + 1] * z,
                tr.P[o + 2] + tr.N[o + 2] * 0.04 + tr.B[o + 2] * x + tr.N[o + 2] * h + tr.T[o + 2] * z,
                tr.B[o] * nx + tr.N[o] * ny + tr.T[o] * nz,
                tr.B[o + 1] * nx + tr.N[o + 1] * ny + tr.T[o + 1] * nz,
                tr.B[o + 2] * nx + tr.N[o + 2] * ny + tr.T[o + 2] * nz);
        }

        // A point of the road's own profile: sideways offset d (left is +) and height h above the centre line of sample k, with a normal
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

        // One vertex, with its colour and panel data from the part being added. s is the panel's s coordinate along the strip,
        // pw and ph the panel's width and height.
        void AddVertex(Vtx v, double s, double pw, double ph)
        {
            Positions.Add(v.X); Positions.Add(v.Y); Positions.Add(v.Z);
            Normals.Add(v.Nx); Normals.Add(v.Ny); Normals.Add(v.Nz);
            Colours.Add(part.Colour[0]); Colours.Add(part.Colour[1]); Colours.Add(part.Colour[2]);
            St.Add(s); St.Add(v.T);
            Pan.Add(pw); Pan.Add(ph);
            Fab.Add(part.Fabric); Fab.Add(part.Pattern); Fab.Add(Math.Floor(part.Scale * 16 + 0.5)); Fab.Add(part.Seam);
            for (int k = 0; k < 4; k++) Pat.Add(part.Pp[k]);
        }

        // A strip along samples i..j, for one part: profile(k) gives the points across it, in order, and the strip joins
        // consecutive points and consecutive samples. As sweep() in stuntpark.js, s runs along the strip from the first sample i
        // (or from the start of the track, when globalS), the panel is panelL wide, and it is as high as each point says, or
        // panelT when the point gives no height.
        void Sweep(Part p, int i, int j, Func<int, Vtx[]> profile, double panelL, double panelT, bool globalS = false)
        {
            part = p;
            int start = VertexCount, cnt = 0, rows = 0;
            for (int k = i; k <= j; k++)
            {
                Vtx[] pts = profile(k);
                cnt = pts.Length;
                double s = globalS ? k * TrackPath.Ds : (k - i) * TrackPath.Ds;
                foreach (Vtx v in pts) AddVertex(v, s, panelL, double.IsNaN(v.Ph) ? panelT : v.Ph);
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

        // The slab, in buildRoad's order: the road, a cream shoulder each side, the track's side colour each side, and the
        // cream quilted underside.
        void Slab(int i, int j)
        {
            double len = (j - i) * TrackPath.Ds; // L in buildRoad: the run's length
            Sweep(road, i, j, k =>
            {
                double hw = tr.Hw[k];
                return new[] { Pt(k, hw, 0, 0, 1).At(0, 2 * hw), Pt(k, -hw, 0, 0, 1).At(2 * hw, 2 * hw) };
            }, tr.Length, 0, true);
            Sweep(shoulder, i, j, k =>
            {
                double hw = tr.Hw[k];
                return new[] { Pt(k, hw + Shoulder, 0, 0, 1).At(0), Pt(k, hw, 0, 0, 1).At(Shoulder) };
            }, len, Shoulder);
            Sweep(shoulder, i, j, k =>
            {
                double hw = tr.Hw[k];
                return new[] { Pt(k, -hw, 0, 0, 1).At(0), Pt(k, -hw - Shoulder, 0, 0, 1).At(Shoulder) };
            }, len, Shoulder);
            Sweep(side, i, j, k =>
            {
                double w = tr.Hw[k] + Shoulder;
                return new[] { Pt(k, -w, 0, -1, 0).At(Thickness), Pt(k, -w, -Thickness, -1, 0).At(0) };
            }, len, Thickness);
            Sweep(side, i, j, k =>
            {
                double w = tr.Hw[k] + Shoulder;
                return new[] { Pt(k, w, -Thickness, 1, 0).At(0), Pt(k, w, 0, 1, 0).At(Thickness) };
            }, len, Thickness);
            Sweep(under, i, j, k =>
            {
                double w = tr.Hw[k] + Shoulder;
                return new[] { Pt(k, -w, -Thickness, 0, -1).At(0), Pt(k, w, -Thickness, 0, -1).At(2 * w) };
            }, len, 2 * tr.Hw[i] + 2 * Shoulder);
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
                        if (railed) Ring(a, e, rail, sd, 0.4, 0.3, 0.5, 8);
                        else Ring(a, e, pipe, sd, Shoulder, 0.18, 0.18, 6);
                    }
                }
                a = e == a ? a + 1 : e;
            }
        }

        // A padded tube along one edge (sd: -1 right, +1 left), centred `outward` past the edge and rx across, ry tall.
        void Ring(int i, int j, Part p, int sd, double outward, double rx, double ry, int segs)
        {
            double circ = Math.PI * (rx + ry);
            Sweep(p, i, j, k =>
            {
                double hw = tr.Hw[k];
                var pts = new Vtx[segs + 1];
                for (int q = 0; q <= segs; q++)
                {
                    double a = (q / (double)segs) * Math.PI * 2 + Math.PI; // the seam underneath
                    double sx = -Math.Sin(a), cy = Math.Cos(a);
                    double len = Math.Sqrt((sx / rx) * (sx / rx) + (cy / ry) * (cy / ry));
                    pts[q] = Pt(k, sd * (hw + outward) + sx * rx, ry + 0.02 + cy * ry, sx / rx / len, cy / ry / len)
                        .At((q / (double)segs) * circ);
                }
                return pts;
            }, 0, circ);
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
