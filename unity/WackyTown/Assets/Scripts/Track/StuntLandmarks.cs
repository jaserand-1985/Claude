using System;
using System.Collections.Generic;
using WackyTown.Plush;

namespace WackyTown.Tracks
{
    // The giant toys a stunt track's pieces ask for (buildDecor() and its helpers in stuntpark.js): a cotton reel in the middle of a spiral, a
    // thimble beside a jump, a pincushion in a corkscrew, a stack of buttons holding up an island, a needle in the felt by a bend, a yo-yo
    // beside a drop and a pompom in a corkscrew. Each is drawn on the track's own frame. Their footprints ([x, z, r]) keep the toys and the
    // themed props clear.
    public sealed class StuntLandmarks
    {
        const double Shoulder = RoadMesh.Shoulder;   // SH
        const double Thickness = RoadMesh.Thickness; // TH

        public PlushBuilder Builder { get; } = new PlushBuilder();
        public List<double[]> Footprints { get; } = new List<double[]>();

        // The landmarks of one track, in its palette.
        public static StuntLandmarks Build(TrackPath tr, TrackData def, StuntPalette pal)
        {
            var landmarks = new StuntLandmarks();
            PlushBuilder b = landmarks.Builder;
            for (int pi = 0; pi < def.pieces.Length; pi++)
            {
                PieceData p = def.pieces[pi];
                if (string.IsNullOrEmpty(p.deco)) continue;
                int n = 0;
                double cx = 0, cz = 0, top = 0;
                for (int i = 0; i < tr.Count; i++)
                {
                    if (tr.Piece[i] != pi) continue;
                    cx += tr.P[i * 3];
                    cz += tr.P[i * 3 + 2];
                    top = Math.Max(top, tr.P[i * 3 + 1]);
                    n++;
                }
                if (n == 0) continue;
                cx /= n;
                cz /= n;
                switch (p.deco)
                {
                    case "reel": landmarks.Reel(b, tr, pi, p, pal, top); break;
                    case "thimble": landmarks.Thimble(b, tr, pi, n, cx, cz, top); break;
                    case "pincushion":
                        {
                            double[] c = SpiralCentre(tr, pi, p);
                            landmarks.Footprints.Add(Pincushion(b, tr, c[0], c[1]));
                        }
                        break;
                    case "buttons": landmarks.Buttons(b, tr, pi, n); break;
                    case "needle": landmarks.Needle(b, tr, pi, n, p); break;
                    case "yoyo": landmarks.YoYo(b, tr, pi, n); break;
                    case "pompom":
                        {
                            double[] c = SpiralCentre(tr, pi, p);
                            double R = FitBall(tr, c[0], c[1], 1);
                            b.Sphere(new SphereOpts { R = R, W = 40, H = 20, Style = St(pal.Thread[0], FabKind.Knit, PatKind.None, null, SeamKind.None, 3), M = PlushMath.TRS(c[0], R, c[1]) });
                            landmarks.Footprints.Add(new[] { c[0], c[1], R + 4 });
                        }
                        break;
                }
            }
            if(def.id==RibbonRush.Id) RibbonRush.Decorate(landmarks,tr);
            return landmarks;
        }

        // A giant cotton reel in the middle of a spiral, as wide as the road round it allows.
        void Reel(PlushBuilder b, TrackPath tr, int pi, PieceData p, StuntPalette pal, double top)
        {
            double[] c = SpiralCentre(tr, pi, p);
            double cx = c[0], cz = c[1];
            double H = top + 8;
            double near = 1e9;
            for (int i = 0; i < tr.Count; i++)
                if ((tr.Flags[i] & TrackFlags.Gap) == 0 && tr.P[i * 3 + 1] < H + 6)
                    near = Math.Min(near, Hypot(tr.P[i * 3] - cx, tr.P[i * 3 + 2] - cz) - tr.Hw[i] - Shoulder);
            double R = Math.Max(8, (near - 3) / 1.32);
            PlushStyle wood = St("#d9b48f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched, 3);
            b.Cyl(new CylOpts { R = R, H = H - 6, RR = 0.5, N = 40, Style = St(pal.Thread[0], FabKind.Knit, PatKind.None, null, SeamKind.None, 5), NoCap = true, M = PlushMath.TRS(cx, H / 2, cz) });
            foreach (double y in new[] { 1.6, H - 1.6 })
                b.Cyl(new CylOpts { R = R * 1.32, H = 3.2, RR = 1, N = 44, Style = wood, CapBottom = wood, M = PlushMath.TRS(cx, y, cz) });
            // the end of the thread trailing off round the reel
            b.Cyl(new CylOpts { R = R * 0.35, H = 0.8, RR = 0.3, N = 24, Style = wood, M = PlushMath.TRS(cx, H + 0.4, cz) });
            Footprints.Add(new[] { cx, cz, R * 1.32 });
        }

        // A giant thimble beside the gap, to the left, so that cars which fall short drop past it, as tall as the jump.
        void Thimble(PlushBuilder b, TrackPath tr, int pi, int n, double cx, double cz, double top)
        {
            int i = Array.IndexOf(tr.Piece, pi) + n / 2;
            double r = 19, h = Math.Max(30, top + 2), side = r + 18;
            double x = cx + tr.B[i * 3] * side, z = cz + tr.B[i * 3 + 2] * side;
            b.Cyl(new CylOpts { R = r, H = h, RR = r * 0.4, N = 40, Style = St("#cfd2dc", FabKind.Vinyl, PatKind.Dots, new[] { r * 0.1, r * 0.03, 0, 0 }, SeamKind.None), M = PlushMath.TRS(x, h / 2, z) });
            b.Cyl(new CylOpts { R = r * 1.04, H = 2.4, RR = 0.8, N = 40, Style = St("#b7bccb", FabKind.Vinyl, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(x, 1.2, z) });
            Footprints.Add(new[] { x, z, r * 1.1 });
        }

        // A stack of giant buttons under the middle of an island, from the floor up to the slab's underside.
        void Buttons(PlushBuilder b, TrackPath tr, int pi, int n)
        {
            int i = Array.IndexOf(tr.Piece, pi) + n / 2;
            double ix = tr.P[i * 3], iz = tr.P[i * 3 + 2], topY = tr.P[i * 3 + 1] - Thickness;
            var rng = new SeededRandom((uint)(pi * 7 + 3));
            string[] cols = { "#e84a5f", "#f2c14e", "#2a9d8f", "#7fc8f0", "#c3aed6", "#f7a1c4", "#90be6d", "#ff8a3d" };
            for (double y = 0; y < topY - 0.2;)
            {
                double h = Math.Min(rng.Range(1.6, 2.6), topY - y);
                double r = rng.Range(5, 6.4);
                string c = rng.Pick(cols);
                PlushStyle face = St(c, FabKind.Vinyl, PatKind.Button, new[] { r * 0.2, r * 0.1, r, 0 }, SeamKind.None);
                double mx = ix + rng.Range(-0.35, 0.35);
                double mz = iz + rng.Range(-0.35, 0.35);
                double turn = rng.Range(0, 6.28);
                b.Cyl(new CylOpts
                {
                    R = r, H = h, RR = Math.Min(0.6, h * 0.3), N = 28, Style = St(c, FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                    Cap = face, CapBottom = face, M = PlushMath.TRS(mx, y + h / 2, mz, turn),
                });
                y += h;
            }
            Footprints.Add(new[] { ix, iz, 7 });
        }

        // A giant needle stuck point-down in the felt, on the outside of a bend, where a car sees it coming.
        void Needle(PlushBuilder b, TrackPath tr, int pi, int n, PieceData p)
        {
            int i = Array.IndexOf(tr.Piece, pi) + n / 2;
            double off = -Math.Sign(p.ang) * (tr.Hw[i] + Shoulder + 10);
            double x = tr.P[i * 3] + tr.B[i * 3] * off, z = tr.P[i * 3 + 2] + tr.B[i * 3 + 2] * off, H = tr.P[i * 3 + 1] + 16;
            PlushStyle steel = St("#cfd2dc", FabKind.Vinyl, PatKind.None, null, SeamKind.None);
            b.Cyl(new CylOpts { R = 1, H = H, RR = 0.3, N = 14, Style = steel, NoCap = true, M = PlushMath.TRS(x, H / 2, z) });
            b.Geometry(PlushBuilder.Cylinder(0, 1, 3.5, 14, 1, false), steel, PlushMath.TRS(x, 1.75, z, 0, Math.PI), 1); // the point
            b.Geometry(PlushBuilder.Torus(2.2, 0.4, 8, 20), steel, PlushMath.TRS(x, H - 3, z, 0, Math.PI / 2), 1);      // the eye
            Footprints.Add(new[] { x, z, 3 });
        }

        // A giant yo-yo lying flat on the felt beside a drop: two discs with the axle between them.
        void YoYo(PlushBuilder b, TrackPath tr, int pi, int n)
        {
            int i = Array.IndexOf(tr.Piece, pi) + n / 2;
            double R = 9, side = tr.Hw[i] + Shoulder + 20;
            double x = tr.P[i * 3] + tr.B[i * 3] * side, z = tr.P[i * 3 + 2] + tr.B[i * 3 + 2] * side;
            PlushStyle disc = St("#e84a5f", FabKind.Vinyl, PatKind.Dots, new[] { R * 0.12, R * 0.03, 0, 0 }, SeamKind.None);
            PlushStyle axle = St("#cfd2dc", FabKind.Vinyl, PatKind.None, null, SeamKind.None);
            b.Cyl(new CylOpts { R = R, H = 2.4, RR = 0.8, N = 32, Style = disc, M = PlushMath.TRS(x, 1.2, z) });
            b.Cyl(new CylOpts { R = 1.8, H = 2.4, RR = 0.4, N = 16, Style = axle, M = PlushMath.TRS(x, 3.6, z) });
            b.Cyl(new CylOpts { R = R, H = 2.4, RR = 0.8, N = 32, Style = disc, M = PlushMath.TRS(x, 6, z) });
            Footprints.Add(new[] { x, z, R + 2 });
        }

        // ---- the helpers

        static double Hypot(double a, double b)
        {
            return Math.Sqrt(a * a + b * b);
        }

        // A plush material as stuntpark.js's style(): its colour and fabric, its pattern and the pattern's numbers, its seam and its scale.
        static PlushStyle St(string color, int fab, int pat = PatKind.None, double[] pp = null, int seam = SeamKind.Stitched, double scale = 1)
        {
            return PlushStyle.Make(color, fab, pat, pp ?? new double[] { 0, 0, 0, 0 }, seam, scale);
        }

        // turn(i) in spiralCentre: how far the road turns at sample i, per metre.
        static double Turn(TrackPath tr, int i)
        {
            double d = tr.Yaw[i + 1] - tr.Yaw[i];
            return Math.Abs(Math.Atan2(Math.Sin(d), Math.Cos(d))) / Math.Max(0.2, Math.Cos(tr.Pitch[i]));
        }

        // the middle of a spiral (or corkscrew) piece: the centre of its tightest part, on the side the piece turns to (its angle's sign)
        static double[] SpiralCentre(TrackPath tr, int pi, PieceData p)
        {
            double sign = Math.Sign(p.ang);
            double kmax = 0;
            for (int i = 0; i < tr.Count - 1; i++)
                if (tr.Piece[i] == pi) kmax = Math.Max(kmax, Turn(tr, i));
            double cx = 0, cz = 0;
            int m = 0;
            for (int i = 0; i < tr.Count - 1; i++)
            {
                if (tr.Piece[i] != pi || Turn(tr, i) < kmax * 0.97) continue;
                double bl = Hypot(tr.B[i * 3], tr.B[i * 3 + 2]);
                if (bl == 0 || double.IsNaN(bl)) bl = 1;
                double r = sign / (Turn(tr, i) * bl);
                cx += tr.P[i * 3] + tr.B[i * 3] * r;
                cz += tr.P[i * 3 + 2] + tr.B[i * 3 + 2] * r;
                m++;
            }
            return new[] { cx / m, cz / m };
        }

        // The biggest ball, squashed to SY on its height, that can sit at (cx, cz) and keep clear of the road (and a car on it) at every
        // height. It is at least 12 m across its radius.
        static double FitBall(TrackPath tr, double cx, double cz, double SY)
        {
            int n = tr.Count;
            for (int r = 60; r > 12; r--)
            {
                double cy = r * SY;
                bool ok = true;
                for (int i = 0; i < n && ok; i++)
                {
                    if ((tr.Flags[i] & TrackFlags.Gap) != 0) continue;
                    // the widest the ball is between just under the slab and a car's height above the road
                    double lo = tr.P[i * 3 + 1] - Thickness - 0.6 - cy, hi = tr.P[i * 3 + 1] + 3 - cy;
                    double k = lo > 0 ? lo : hi < 0 ? hi : 0;
                    double q = k / (r * SY);
                    double w = r * Math.Sqrt(Math.Max(0, 1 - q * q));
                    if (w > 0 && Hypot(tr.P[i * 3] - cx, tr.P[i * 3 + 2] - cz) - tr.Hw[i] - Shoulder - 2.5 < w) ok = false;
                }
                if (ok) return r;
            }
            return 12;
        }

        // The matrix that stands a cylinder's axis (its Y) along the direction (dx, dy, dz), centred on (px, py, pz): the rotation that takes Y
        // to the direction, with the twist about it chosen so that X stays level. Column-major, as PlushMath's matrices are.
        static double[] Aim(double dx, double dy, double dz, double px, double py, double pz)
        {
            double rx = Math.Abs(dx) < 0.9 ? 1 : 0, ry = 0, rz = Math.Abs(dx) < 0.9 ? 0 : 1;
            double xx = ry * dz - rz * dy, xy = rz * dx - rx * dz, xz = rx * dy - ry * dx;
            double xl = Math.Sqrt(xx * xx + xy * xy + xz * xz);
            xx /= xl; xy /= xl; xz /= xl;
            double zx = xy * dz - xz * dy, zy = xz * dx - xx * dz, zz = xx * dy - xy * dx;
            return new[] { xx, xy, xz, 0, dx, dy, dz, 0, zx, zy, zz, 0, px, py, pz, 1 };
        }

        // A giant tomato pincushion at (cx, cz): as big as it can be and still keep clear of the road (and a car on it) at every height, with a
        // leafy green top and big pins stuck in it (any pin that would reach the road is left out). Returns its footprint.
        static double[] Pincushion(PlushBuilder b, TrackPath tr, double cx, double cz)
        {
            const double SY = 0.78;
            int n = tr.Count;
            Func<double, double, double, double, bool> clear = (x, y, z, r) =>
            {
                for (int i = 0; i < n; i += 2)
                {
                    if ((tr.Flags[i] & TrackFlags.Gap) != 0) continue;
                    if (Math.Abs(tr.P[i * 3 + 1] - y) < 5 && Hypot(tr.P[i * 3] - x, tr.P[i * 3 + 2] - z) < tr.Hw[i] + Shoulder + 3 + r) return false;
                }
                return true;
            };

            double R = FitBall(tr, cx, cz, SY);
            double cy = R * SY * 0.97, topY = cy + R * SY;
            b.Sphere(new SphereOpts { R = R, Sy = SY, W = 40, H = 16, Gores = 10, Style = St("#d6343f", FabKind.Satin, PatKind.None, null, SeamKind.Stitched, 4), M = PlushMath.TRS(cx, cy, cz) });

            // the leafy top and its stalk
            PlushStyle leaf = St("#5aa469", FabKind.Felt, PatKind.None, null, SeamKind.Stitched, 2);
            for (int k = 0; k < 6; k++)
            {
                double a = (k / 6.0) * Math.PI * 2 + 0.2;
                b.Sphere(new SphereOpts
                {
                    R = R * 0.3, Sx = 0.32, Sy = 0.08, Sz = 1, W = 12, H = 6, Style = leaf,
                    M = PlushMath.TRS(cx + Math.Sin(a) * R * 0.2, topY - R * 0.02, cz + Math.Cos(a) * R * 0.2, a, 0.3),
                });
            }
            b.Cyl(new CylOpts { R = R * 0.05, H = R * 0.16, RR = R * 0.02, N = 12, Style = leaf, M = PlushMath.TRS(cx, topY + R * 0.06, cz) });

            // pins: steel shafts with bright round heads
            PlushStyle steel = St("#cfd2dc", FabKind.Vinyl, PatKind.None, null, SeamKind.None);
            string[] heads = { "#f2c14e", "#7fc8f0", "#fff6e0", "#90be6d", "#c3aed6", "#f7a1c4", "#3d7fd9", "#ff8a3d" };
            for (int k = 0; k < 9; k++)
            {
                double a = k * 0.698 + 0.35, lat = 0.62 + (k % 3) * 0.14, el = 0.95 + (k % 4) * 0.13;
                double bx = cx + Math.Cos(lat) * R * Math.Cos(a), by = cy + Math.Sin(lat) * R * SY, bz = cz + Math.Cos(lat) * R * Math.Sin(a);
                double dx = Math.Cos(el) * Math.Cos(a), dy = Math.Sin(el), dz = Math.Cos(el) * Math.Sin(a);
                double L = R * 0.42, inside = R * 0.15, hr = R * 0.065;
                double hx = bx + dx * (L + hr * 0.8), hy = by + dy * (L + hr * 0.8), hz = bz + dz * (L + hr * 0.8);
                if (!clear(hx, hy, hz, hr) || !clear(bx + dx * L * 0.5, by + dy * L * 0.5, bz + dz * L * 0.5, 1)) continue;
                double[] m = Aim(dx, dy, dz, bx + dx * (L - inside) / 2, by + dy * (L - inside) / 2, bz + dz * (L - inside) / 2);
                b.Cyl(new CylOpts { R = 0.25 + R * 0.01, H = L + inside, RR = 0.1, N = 8, Style = steel, M = m });
                b.Sphere(new SphereOpts { R = hr, W = 14, H = 9, Style = St(heads[k % heads.Length], FabKind.Vinyl, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(hx, hy, hz) });
            }
            return new[] { cx, cz, R + 4 };
        }
    }
}
