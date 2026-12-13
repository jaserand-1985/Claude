using System;
using System.Collections.Generic;
using WackyTown.Plush;

namespace WackyTown.Tracks
{
    // What a themed stunt park is made of (THEME_LOOK and ARENA_LOOK in stunthemes.js): the mat, the hills, the rock of its mountains and
    // tunnels, its buildings and its props. The fabric patterns are not drawn yet, so each style is its flat colour in the view.
    public sealed class ParkLook
    {
        public string Hill;                                   // "dome", "peak" or "mesa"
        public PlushStyle Ground, HillSt, Rock, Building, Body, Roof, Leaf, Trunk, Metal, Accent;
        public PlushStyle ArenaSeat, ArenaRoof, ArenaMetal, ArenaLamp, ArenaGlass;

        // THEME_LOOK[theme], or null for a theme with no look (its park keeps the quilted mat).
        public static ParkLook Of(string theme)
        {
            ParkLook look;
            switch (theme)
            {
                case "town":
                    look = new ParkLook
                    {
                        Hill = "dome", Ground = M("#a6dc8c", FabKind.Felt, PatKind.None, null, 3), HillSt = M("#7cc16a", FabKind.Knit, PatKind.None, null, 3),
                        Rock = M("#c9b89a", FabKind.Felt, PatKind.Bricks, new[] { 2.2, 1.1, 0.4, 0 }),
                        Building = M("#f2e2c4", FabKind.Felt, PatKind.Windows, new[] { 2.6, 2.6, 0.45, 0.5 }),
                        Body = M("#f7e7c1", FabKind.Felt, PatKind.Windows, new[] { 2.4, 2.6, 0.45, 0.5 }),
                        Roof = M("#c95b4a", FabKind.Felt, PatKind.Shingles, new[] { 0.8, 0.8, 0.4, 0 }),
                        Leaf = M("#4caf50", FabKind.Knit), Trunk = M("#8d6e63", FabKind.Felt), Metal = M("#cfd2dc", FabKind.Vinyl), Accent = M("#ffd166", FabKind.Vinyl),
                    };
                    break;
                case "forest":
                    look = new ParkLook
                    {
                        Hill = "dome", Ground = M("#4e8c3a", FabKind.Knit, PatKind.None, null, 3), HillSt = M("#2f6b34", FabKind.Knit, PatKind.None, null, 3),
                        Rock = M("#6d7a5a", FabKind.Felt, PatKind.Bricks, new[] { 2.6, 1.3, 0.4, 0 }),
                        Building = M("#8e9396", FabKind.Felt, PatKind.Bricks, new[] { 2.6, 1.3, 0.4, 0 }),
                        Body = M("#8a5a3c", FabKind.Felt, PatKind.Stripes, new[] { 0.9, 0.55, 0.36, 0.2 }),
                        Roof = M("#3e3a46", FabKind.Felt, PatKind.Shingles, new[] { 0.8, 0.8, 0.4, 0 }),
                        Leaf = M("#24582c", FabKind.Knit), Trunk = M("#5b3b24", FabKind.Felt), Metal = M("#cfd2dc", FabKind.Vinyl), Accent = M("#e84a5f", FabKind.Vinyl),
                    };
                    break;
                case "desert":
                    look = new ParkLook
                    {
                        Hill = "dome", Ground = M("#e9c46a", FabKind.Burlap, PatKind.None, null, 2.5), HillSt = M("#f4d58d", FabKind.Burlap, PatKind.None, null, 2.5),
                        Rock = M("#c8763c", FabKind.Felt, PatKind.Bricks, new[] { 3.0, 1.5, 0.3, 0 }),
                        Building = M("#e4b07a", FabKind.Burlap, PatKind.Windows, new[] { 2.8, 3.0, 0.4, 0.4 }),
                        Body = M("#e0a86a", FabKind.Burlap, PatKind.Windows, new[] { 2.8, 3.0, 0.4, 0.4 }),
                        Roof = M("#b5653a", FabKind.Felt, PatKind.Shingles, new[] { 0.8, 0.8, 0.4, 0 }),
                        Leaf = M("#5fa35a", FabKind.Vinyl), Trunk = M("#b98b5a", FabKind.Felt), Metal = M("#cfd2dc", FabKind.Vinyl), Accent = M("#2a9d8f", FabKind.Vinyl),
                    };
                    break;
                case "city":
                    look = new ParkLook
                    {
                        Hill = "dome", Ground = M("#4a4f5c", FabKind.Twill, PatKind.Cobble, null, 3), HillSt = M("#7b8190", FabKind.Felt, PatKind.None, null, 3),
                        Rock = M("#8a8f9c", FabKind.Felt, PatKind.Bricks, new[] { 3.4, 1.7, 0.4, 0 }),
                        Building = M("#9fb3c8", FabKind.Vinyl, PatKind.Windows, new[] { 2.2, 2.4, 0.5, 0.55 }),
                        Body = M("#cfd8e3", FabKind.Vinyl, PatKind.Windows, new[] { 2.2, 2.4, 0.5, 0.55 }),
                        Roof = M("#33384a", FabKind.Twill),
                        Leaf = M("#5fa35a", FabKind.Knit), Trunk = M("#5b5f6b", FabKind.Vinyl), Metal = M("#b4bcc8", FabKind.Vinyl), Accent = M("#ffe066", FabKind.Vinyl),
                    };
                    break;
                case "space":
                    look = new ParkLook
                    {
                        Hill = "dome", Ground = M("#4a4f86", FabKind.Vinyl, PatKind.Dots, new[] { 9, 0.35, 0, 0 }, 2), HillSt = M("#8e92bd", FabKind.Felt, PatKind.None, null, 2),
                        Rock = M("#6c6f85", FabKind.Felt, PatKind.Bricks, new[] { 3.0, 1.5, 0.4, 0 }),
                        Building = M("#8fa6c8", FabKind.Vinyl, PatKind.Windows, new[] { 2.0, 2.2, 0.5, 0.5 }),
                        Body = M("#c7d3e6", FabKind.Vinyl, PatKind.Windows, new[] { 2.0, 2.2, 0.5, 0.5 }),
                        Roof = M("#6c6f85", FabKind.Vinyl),
                        Leaf = M("#9d4edd", FabKind.Satin), Trunk = M("#6c6f85", FabKind.Vinyl), Metal = M("#dfe6f0", FabKind.Vinyl), Accent = M("#7fffd4", FabKind.Vinyl),
                    };
                    break;
                case "snow":
                    look = new ParkLook
                    {
                        Hill = "peak", Ground = M("#f5fbff", FabKind.Weave, PatKind.Quilt, new[] { 14, 0, 0, 0.0 }, 4), HillSt = M("#ffffff", FabKind.Weave, PatKind.None, null, 4),
                        Rock = M("#eef6fb", FabKind.Weave, PatKind.None, null, 4),
                        Building = M("#bfe3f5", FabKind.Vinyl, PatKind.Windows, new[] { 2.4, 2.6, 0.45, 0.5 }),
                        Body = M("#e7f3fb", FabKind.Weave, PatKind.Windows, new[] { 2.4, 2.6, 0.45, 0.5 }),
                        Roof = M("#2b6cb0", FabKind.Felt, PatKind.Shingles, new[] { 0.8, 0.8, 0.4, 0 }),
                        Leaf = M("#2e7d5b", FabKind.Knit), Trunk = M("#7b5233", FabKind.Felt), Metal = M("#dfe6f0", FabKind.Vinyl), Accent = M("#e84a5f", FabKind.Vinyl),
                    };
                    break;
                case "beach":
                    look = new ParkLook
                    {
                        Hill = "dome", Ground = M("#f1dca7", FabKind.Burlap, PatKind.None, null, 2.5), HillSt = M("#f4e1b0", FabKind.Burlap, PatKind.None, null, 2.5),
                        Rock = M("#c9a27a", FabKind.Felt, PatKind.Bricks, new[] { 3.2, 1.6, 0.35, 0 }),
                        Building = M("#fdf6ec", FabKind.Felt, PatKind.Windows, new[] { 2.6, 2.8, 0.42, 0.45 }),
                        Body = M("#fdf6ec", FabKind.Felt, PatKind.Windows, new[] { 2.6, 2.8, 0.42, 0.45 }),
                        Roof = M("#e8772e", FabKind.Felt, PatKind.Shingles, new[] { 0.8, 0.8, 0.4, 0 }),
                        Leaf = M("#3c9d5a", FabKind.Knit), Trunk = M("#8d6e63", FabKind.Felt), Metal = M("#ffffff", FabKind.Vinyl), Accent = M("#ff8a3d", FabKind.Vinyl),
                    };
                    break;
                case "stadium":
                    look = new ParkLook
                    {
                        Hill = "dome", Ground = M("#2f8f3f", FabKind.Knit, PatKind.Stripes, new[] { 6, 0.36, 0.7, 0.3 }, 2), HillSt = M("#3f9f4f", FabKind.Knit, PatKind.None, null, 2),
                        Rock = M("#8d98a6", FabKind.Felt, PatKind.Bricks, new[] { 3.0, 1.5, 0.4, 0 }),
                        Building = M("#9aa5b3", FabKind.Felt, PatKind.Stripes, new[] { 1.1, 0.3, 0.35, 0.5 }),
                        Body = M("#eef1f5", FabKind.Felt, PatKind.Stripes, new[] { 1.1, 0.25, 0.4, 0.6 }),
                        Roof = M("#5c6675", FabKind.Vinyl),
                        Leaf = M("#2f8f3f", FabKind.Knit), Trunk = M("#6c7480", FabKind.Vinyl), Metal = M("#b4bcc8", FabKind.Vinyl), Accent = M("#ffd166", FabKind.Vinyl),
                    };
                    break;
                case "canyon":
                    look = new ParkLook
                    {
                        Hill = "mesa", Ground = M("#d9895a", FabKind.Burlap, PatKind.None, null, 2.5), HillSt = M("#c8703c", FabKind.Burlap, PatKind.Stripes, new[] { 2.4, 0.6, 0.35, 0.2 }),
                        Rock = M("#b5653a", FabKind.Felt, PatKind.Stripes, new[] { 2.4, 0.62, 0.35, 0.2 }),
                        Building = M("#e0a86a", FabKind.Burlap, PatKind.Windows, new[] { 2.8, 3.0, 0.4, 0.4 }),
                        Body = M("#e0a86a", FabKind.Burlap, PatKind.Windows, new[] { 2.8, 3.0, 0.4, 0.4 }),
                        Roof = M("#b5653a", FabKind.Felt, PatKind.Shingles, new[] { 0.8, 0.8, 0.4, 0 }),
                        Leaf = M("#5fa35a", FabKind.Vinyl), Trunk = M("#b98b5a", FabKind.Felt), Metal = M("#cfd2dc", FabKind.Vinyl), Accent = M("#e84a5f", FabKind.Vinyl),
                    };
                    break;
                default:
                    return null;
            }
            // ARENA_LOOK: the stadium dressing, the same in every theme
            look.ArenaSeat = M("#2f6fd1", FabKind.Vinyl, PatKind.Stripes, new[] { 1.4, 1, 1, 1 });
            look.ArenaRoof = M("#f4f6fa", FabKind.Vinyl);
            look.ArenaMetal = M("#b4bcc8", FabKind.Vinyl);
            look.ArenaLamp = M("#fff3c4", FabKind.Vinyl);
            look.ArenaGlass = M("#7fc8f0", FabKind.Vinyl, PatKind.Windows, new[] { 3, 3, 0.45, 0.5 });
            return look;
        }

        // a plush material as stunthemes.js's M(): its fabric, pattern, the pattern's numbers and its weave's scale, with no seams
        static PlushStyle M(string color, int fab = FabKind.Felt, int pat = PatKind.None, double[] pp = null, double scale = 1)
        {
            return PlushStyle.Make(color, fab, pat, pp ?? new double[] { 0, 0, 0, 0 }, SeamKind.None, scale);
        }
    }

    // The drawing of a themed park (stunthemes.js): its tunnels, its hills, its props and its ground.
    public static class StuntLook
    {
        const int Round = 14; // ROUND: sides on a round prop

        // A point of a cross-section, with its normal.
        sealed class Pt
        {
            public double[] P, N;
        }

        // ---- tunnels

        // A tunnel through a mountain (rock) or a building (flat roof): the outside of the rock, from the mat over the road, and a lining
        // inside, so a car sees the road under an arch. Each mouth is closed by a ring of rock.
        public static void DrawTunnel(PlushBuilder b, TrackPath tr, StuntPlace.Tunnel t, ParkLook look)
        {
            bool flat = t.Kind == "building";
            PlushStyle S = flat ? look.Building : look.Rock;
            double Wo = StuntPlace.TunnelOut;             // half-width of the roof
            double Ho = flat ? 24 : 20;                    // height of the roof above the road
            double Wb = flat ? Wo : StuntPlace.TunnelFoot; // half-width where the outside meets the mat
            double V0 = flat ? Ho : 0.35 * Ho;             // where a rock arch springs from

            Func<int, double, double, double[]> at = (k, u, v) => new[]
            {
                tr.P[k * 3] + tr.B[k * 3] * u + tr.N[k * 3] * v,
                tr.P[k * 3 + 1] + tr.B[k * 3 + 1] * u + tr.N[k * 3 + 1] * v,
                tr.P[k * 3 + 2] + tr.B[k * 3 + 2] * u + tr.N[k * 3 + 2] * v,
            };
            Func<int, double, double[]> mat = (k, u) => new[] { tr.P[k * 3] + tr.B[k * 3] * u, 0.0, tr.P[k * 3 + 2] + tr.B[k * 3 + 2] * u };
            Func<int, double, double, double[]> dir = (k, u, v) =>
            {
                double x = tr.B[k * 3] * u + tr.N[k * 3] * v, y = tr.B[k * 3 + 1] * u + tr.N[k * 3 + 1] * v;
                double z = tr.B[k * 3 + 2] * u + tr.N[k * 3 + 2] * v;
                double l = Math.Sqrt(x * x + y * y + z * z);
                if (l == 0) l = 1;
                return new[] { x / l, y / l, z / l };
            };

            // the outside, from the left foot over the roof to the right foot: eleven points, as the lining has
            Func<int, List<Pt>> outside = (k) =>
            {
                var pts = new List<Pt> { new Pt { P = mat(k, -Wb), N = dir(k, -1, flat ? 0 : 0.5) } };
                for (int q = 0; q <= 8; q++)
                {
                    double s = q / 8.0;
                    if (flat)
                    {
                        double u = -Wo + 2 * Wo * s, v = Ho - 0.14 * Ho * (1 - Math.Sin(Math.PI * s));
                        pts.Add(new Pt { P = at(k, u, v), N = dir(k, u / Wo, (v - Ho / 2) / Ho) });
                    }
                    else
                    {
                        double a = Math.PI - s * Math.PI;
                        pts.Add(new Pt { P = at(k, Wo * Math.Cos(a), V0 + (Ho - V0) * Math.Sin(a)), N = dir(k, Math.Cos(a), Math.Sin(a)) });
                    }
                }
                pts.Add(new Pt { P = mat(k, Wb), N = dir(k, 1, flat ? 0 : 0.5) });
                return pts;
            };

            // the lining: walls and an arch a little above the car, facing in
            const double Wi = 13, Hi = 9;
            Func<int, List<Pt>> lining = (k) =>
            {
                var pts = new List<Pt> { new Pt { P = at(k, -Wi, -0.6), N = dir(k, 1, 0) } };
                for (int q = 0; q <= 8; q++)
                {
                    double a = Math.PI - (q / 8.0) * Math.PI;
                    pts.Add(new Pt { P = at(k, Wi * Math.Cos(a), Hi * Math.Sin(a) + 0.6), N = dir(k, -Math.Cos(a), -Math.Sin(a)) });
                }
                pts.Add(new Pt { P = at(k, Wi, -0.6), N = dir(k, -1, 0) });
                return pts;
            };

            // the ring of rock at a mouth, from the outside to the lining, facing away from the tunnel: sign -1 at the start of the tunnel,
            // +1 at its end
            Action<int, int> portal = (k, sign) =>
            {
                List<Pt> po = outside(k), pl = lining(k);
                int n = po.Count;
                double[] nrm = { sign * tr.T[k * 3], sign * tr.T[k * 3 + 1], sign * tr.T[k * 3 + 2] };
                int start = b.VCount;
                foreach (List<Pt> pts in new[] { po, pl })
                {
                    double[] L = Arcs(pts);
                    for (int q = 0; q < pts.Count; q++)
                        b.AddVertex(pts[q].P, nrm, k * TrackPath.Ds, L[q], 1, 1, S);
                }
                for (int q = 0; q < n - 1; q++) Quad(b, start + q, start + q + 1, start + n + q + 1, start + n + q);
            };

            Strip(b, tr, t.I0, t.I1, S, outside);
            Strip(b, tr, t.I0, t.I1, S, lining);
            portal(t.I0, -1);
            portal(t.I1, 1);
        }

        // distances along a cross-section from its first point, in metres: the across coordinate of a texture
        static double[] Arcs(List<Pt> pts)
        {
            var o = new double[pts.Count];
            for (int q = 1; q < pts.Count; q++)
            {
                double[] a = pts[q - 1].P, c = pts[q].P;
                double dx = c[0] - a[0], dy = c[1] - a[1], dz = c[2] - a[2];
                o[q] = o[q - 1] + Math.Sqrt(dx * dx + dy * dy + dz * dz);
            }
            return o;
        }

        // two triangles for the quad v0 v1 v2 v3 (in order round it), wound to face the way the quad's normals point: the outside of a rock
        // faces out, and a lining faces in, whichever way its profile runs
        static void Quad(PlushBuilder b, int v0, int v1, int v2, int v3)
        {
            List<double> P = b.Pos, N = b.Nrm;
            double ax = P[v1 * 3] - P[v0 * 3], ay = P[v1 * 3 + 1] - P[v0 * 3 + 1], az = P[v1 * 3 + 2] - P[v0 * 3 + 2];
            double bx = P[v2 * 3] - P[v0 * 3], by = P[v2 * 3 + 1] - P[v0 * 3 + 1], bz = P[v2 * 3 + 2] - P[v0 * 3 + 2];
            double cx = ay * bz - az * by, cy = az * bx - ax * bz, cz = ax * by - ay * bx;
            double nx = N[v0 * 3] + N[v1 * 3] + N[v2 * 3] + N[v3 * 3];
            double ny = N[v0 * 3 + 1] + N[v1 * 3 + 1] + N[v2 * 3 + 1] + N[v3 * 3 + 1];
            double nz = N[v0 * 3 + 2] + N[v1 * 3 + 2] + N[v2 * 3 + 2] + N[v3 * 3 + 2];
            if (cx * nx + cy * ny + cz * nz >= 0)
            {
                b.Idx.Add(v0); b.Idx.Add(v1); b.Idx.Add(v2); b.Idx.Add(v0); b.Idx.Add(v2); b.Idx.Add(v3);
            }
            else
            {
                b.Idx.Add(v0); b.Idx.Add(v2); b.Idx.Add(v1); b.Idx.Add(v0); b.Idx.Add(v3); b.Idx.Add(v2);
            }
        }

        // a tube-like surface along samples i0..i1, every `stride` metres (strip() in stunthemes.js). prof(k) gives the cross-section.
        static void Strip(PlushBuilder b, TrackPath tr, int i0, int i1, PlushStyle S, Func<int, List<Pt>> prof, int stride = 3)
        {
            var ks = new List<int>();
            for (int k = i0; k <= i1; k += stride) ks.Add(k);
            if (ks[ks.Count - 1] != i1) ks.Add(i1);
            int start = b.VCount, cnt = 0;
            foreach (int k in ks)
            {
                List<Pt> pts = prof(k);
                double[] L = Arcs(pts);
                cnt = pts.Count;
                for (int q = 0; q < pts.Count; q++)
                    b.AddVertex(pts[q].P, pts[q].N, k * TrackPath.Ds, L[q], 1, 1, S);
            }
            for (int r = 0; r < ks.Count - 1; r++)
                for (int q = 0; q < cnt - 1; q++)
                {
                    int v0 = start + r * cnt + q;
                    Quad(b, v0, v0 + 1, v0 + cnt + 1, v0 + cnt);
                }
        }

        // ---- hills

        // A hill: a dome of sphere, a peak (a cone) or a mesa (a flat-topped drum), at its place.
        public static void DrawHill(PlushBuilder b, StuntPlace.Hill h, ParkLook look)
        {
            if (look.Hill == "peak")
            {
                double H = h.R * h.Sy * 1.1;
                b.Geometry(PlushBuilder.Cylinder(0, h.R, H, 20, 1, false), look.HillSt, PlushMath.TRS(h.X, H / 2, h.Z), 1);
            }
            else if (look.Hill == "mesa")
            {
                double H = h.R * h.Sy * 1.2, R = h.R * 0.75;
                b.Cyl(new CylOpts { R = R, H = H, RR = 8, N = 28, Style = look.HillSt, CapBottom = look.HillSt, M = PlushMath.TRS(h.X, H / 2, h.Z) });
            }
            else
            {
                b.Sphere(new SphereOpts { R = h.R, Sy = h.Sy, W = 18, H = 6, TopOnly = true, Style = look.HillSt, M = PlushMath.TRS(h.X, h.Cy, h.Z) });
            }
        }

        // ---- props

        // One prop, drawn where it stands: the helpers take their sizes and heights and place the piece turned by the prop's turn.
        sealed class PropDraw
        {
            readonly PlushBuilder b;
            readonly double x, z, ry, s;
            readonly ParkLook L;

            public PropDraw(PlushBuilder b, StuntPlace.Prop p, ParkLook look)
            {
                this.b = b;
                x = p.X;
                z = p.Z;
                ry = p.Ry;
                s = p.S;
                L = look;
            }

            void Cone(double r, double h, int seg, PlushStyle st, double yy, double dy = 0)
            {
                b.Geometry(PlushBuilder.Cylinder(0, r, h, seg, 1, false), st, PlushMath.TRS(x, yy + h / 2 + dy, z, ry), 1);
            }

            void Cyl(double r, double h, PlushStyle st, double yy = 0, double? rr = null)
            {
                b.Cyl(new CylOpts { R = r, H = h, RR = rr ?? Math.Min(0.5, r * 0.4), N = 10, Style = st, CapBottom = st, M = PlushMath.TRS(x, yy + h / 2, z, ry) });
            }

            void Sph(double r, PlushStyle st, double yy, double sy = 1)
            {
                b.Sphere(new SphereOpts { R = r, Sy = sy, W = 10, H = 6, Style = st, M = PlushMath.TRS(x, yy, z, ry) });
            }

            void Box(double w, double h, double d, PlushStyle st, double yy = 0)
            {
                b.Box(new BoxOpts { W = w, H = h, D = d, R = 0.5, Puff = 0, Seg = 2, Style = st, M = PlushMath.TRS(x, yy + h / 2, z, ry) });
            }

            public void Draw(string kind)
            {
                switch (kind)
                {
                    case "house": Box(9 * s, 6.5 * s, 8 * s, L.Body); Cone(7.2 * s, 4.5 * s, 4, L.Roof, 6.5 * s); break;
                    case "church": Box(7 * s, 6 * s, 7 * s, L.Body); Cyl(2 * s, 14 * s, L.Body, 0, 0.5); Cone(2.8 * s, 6 * s, Round, L.Roof, 14 * s); break;
                    case "tree": Cyl(0.9 * s, 4.5 * s, L.Trunk); Sph(4.2 * s, L.Leaf, 6.8 * s); break;
                    case "pine":
                        Cyl(0.7 * s, 3 * s, L.Trunk); Cone(4.4 * s, 6 * s, 9, L.Leaf, 2.5 * s); Cone(3.4 * s, 5 * s, 9, L.Leaf, 6 * s); Cone(2.2 * s, 4 * s, 9, L.Leaf, 9.2 * s);
                        break;
                    case "mushroom": Cyl(0.5 * s, 2.2 * s, L.Body); Sph(2.4 * s, L.Accent, 2.2 * s, 0.5); break;
                    case "stump": Cyl(2.2 * s, 1.6 * s, L.Trunk); break;
                    case "rock":
                    case "boulder": Sph(3.6 * s, L.Rock, 0, 0.6); break;
                    case "cactus": Cyl(1.1 * s, 7 * s, L.Leaf); Cyl(0.8 * s, 3 * s, L.Leaf, 3 * s); Cyl(0.8 * s, 2.5 * s, L.Leaf, 4.5 * s); break;
                    case "dune":
                        b.Sphere(new SphereOpts { R = 12 * s, Sy = 0.18, W = 14, H = 5, TopOnly = true, Style = L.Ground, M = PlushMath.TRS(x, 0, z) });
                        break;
                    case "tower": Box(6 * s, 22 * s, 6 * s, L.Building); Cyl(0.25 * s, 6 * s, L.Metal, 22 * s); break;
                    case "block": Box(9 * s, 12 * s, 9 * s, L.Building); break;
                    case "lamp": Cyl(0.25 * s, 8 * s, L.Metal); Sph(1.2 * s, L.Accent, 8.2 * s); break;
                    case "planet":
                        Sph(10 * s, L.Leaf, 14 * s);
                        b.Geometry(PlushBuilder.Torus(15 * s, 1.1 * s, 8, 36), L.Accent, PlushMath.TRS(x, 14 * s, z, ry, 1.1), 1);
                        break;
                    case "asteroid": Sph(3 * s, L.Rock, 3 * s, 0.8); break;
                    case "star": Sph(0.9 * s, L.Accent, 1.0 * s); break;
                    case "snowpine": Cyl(0.7 * s, 3 * s, L.Trunk); Cone(4.4 * s, 6 * s, 9, L.Metal, 2.5 * s); Cone(3.2 * s, 5 * s, 9, L.Metal, 6 * s); break;
                    case "snowman":
                        Sph(2.6 * s, L.Metal, 2.6 * s); Sph(1.9 * s, L.Metal, 6.2 * s); Sph(1.3 * s, L.Metal, 8.6 * s); Cone(0.4 * s, 1.6 * s, 6, L.Accent, 8.6 * s);
                        break;
                    case "iceberg": Sph(6 * s, L.Metal, 0, 0.6); break;
                    case "palm":
                        Cyl(0.6 * s, 12 * s, L.Trunk);
                        for (int q = 0; q < 5; q++)
                        {
                            double a = (q / 5.0) * Math.PI * 2 + ry;
                            b.Sphere(new SphereOpts { R = 4 * s, Sy = 0.22, W = 8, H = 4, Style = L.Leaf, M = PlushMath.TRS(x + Math.Cos(a) * 3.2 * s, 12.6 * s, z + Math.Sin(a) * 3.2 * s, a) });
                        }
                        break;
                    case "umbrella": Cyl(0.25 * s, 6 * s, L.Metal); Cone(3.4 * s, 2.2 * s, 8, L.Accent, 5.8 * s); break;
                    case "ball": Sph(2.5 * s, L.Accent, 2.5 * s); break;
                    case "stand": Box(16 * s, 6 * s, 6 * s, L.Body); break;
                    case "floodlight": Cyl(0.5 * s, 42 * s, L.ArenaMetal); Box(12 * s, 5 * s, 2 * s, L.ArenaLamp, 41 * s); break;
                    case "flag": Cyl(0.2 * s, 12 * s, L.Metal); Box(4 * s, 2.4 * s, 0.2 * s, L.Accent, 8.6 * s); break;
                    case "grandstand":
                        {
                            // a stepped stand whose blue and white seats rise away from the road, with a roof along the back
                            double W = 70 * s, D = 8 * s;
                            for (int t = 0; t < 4; t++)
                            {
                                double h = (6 + 5 * t) * s, lz = (1.5 - t) * D; // t = 0 is nearest the road, and lowest
                                b.Box(new BoxOpts { W = W, H = h, D = D, R = 0.4, Puff = 0, Seg = 2, Style = L.ArenaSeat, M = PlushMath.TRS(x + lz * Math.Sin(ry), h / 2, z + lz * Math.Cos(ry), ry) });
                            }
                            double top = (6 + 5 * 3) * s, lzr = -2.5 * D;
                            b.Box(new BoxOpts { W = W + 2 * s, H = 1.2 * s, D = 3 * s, R = 0.3, Puff = 0, Seg = 2, Style = L.ArenaRoof, M = PlushMath.TRS(x + lzr * Math.Sin(ry), top + 0.6 * s, z + lzr * Math.Cos(ry), ry) });
                        }
                        break;
                    case "glass":
                        {
                            // a glass tower in the background, with an aerial on its roof
                            double h = 84 * s;
                            Box(14 * s, h, 14 * s, L.ArenaGlass);
                            Cyl(0.3 * s, 12 * s, L.ArenaMetal, h);
                        }
                        break;
                    case "mesa": Cyl(24 * s, 30 * s, L.Rock, 0, 4); break;
                    case "spire": Cone(4 * s, 16 * s, 8, L.Rock, 0); break;
                    default: Sph(2 * s, L.Rock, 0); break;
                }
            }
        }

        // one prop of a theme, at its place, on the mat
        public static void DrawProp(PlushBuilder b, StuntPlace.Prop p, ParkLook look)
        {
            new PropDraw(b, p, look).Draw(p.Kind);
        }

        // ---- the ground

        // The ground of a themed park: the whole mat in the theme's stuff, out to the far edge of the fog.
        public static void DrawGround(PlushBuilder b, ParkLook look, double x0, double z0, double x1, double z1)
        {
            b.Flat(new FlatOpts { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Y = 0, Seg = 100, World = true, Style = look.Ground, Jit = PatchTint });
        }

        // soft lighter and darker patches over the mat (big ones a few hundred metres across, and a little grain), the same everywhere
        static double Hash2D(double i, double j)
        {
            double s = Math.Sin(i * 127.1 + j * 311.7) * 43758.5453;
            return s - Math.Floor(s);
        }

        static double VNoise(double x, double y)
        {
            double i = Math.Floor(x), j = Math.Floor(y), fx = x - i, fy = y - j;
            double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            double a = Hash2D(i, j), b = Hash2D(i + 1, j), c = Hash2D(i, j + 1), d = Hash2D(i + 1, j + 1);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        static double PatchTint(double x, double z)
        {
            return 0.86 + 0.26 * VNoise(x * 0.0045, z * 0.0045) + 0.06 * VNoise(x * 0.04 + 17.1, z * 0.04 - 9.3);
        }
    }
}
