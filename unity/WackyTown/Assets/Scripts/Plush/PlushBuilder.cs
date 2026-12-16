using System;
using System.Collections.Generic;

namespace WackyTown.Plush
{
    // The fabric kinds of fabric.js (the ones in use so far).
    public static class FabKind
    {
        public const int Felt = 0, Knit = 1, Cord = 2, Terry = 3, Weave = 4, Twill = 5, Fleece = 6, Burlap = 7, Vinyl = 8, Satin = 9;
    }

    // The pattern kinds of fabric.js.
    public static class PatKind
    {
        public const int None = 0, Windows = 1, Stripes = 2, Quilt = 3, Bricks = 4, Shingles = 5, Dots = 6, CarWin = 7,
            Road = 8, Cobble = 9, Sign = 10, Checker = 11, Clock = 12, Patchwork = 13, Water = 14, Signal = 15, Lamp = 16,
            Button = 17, Siren = 18, Foliage = 19, Highway = 20;
    }

    // The seam kinds of fabric.js.
    public static class SeamKind
    {
        public const int None = 0, Crease = 1, Stitched = 2, StitchOnly = 3;
    }

    // plushgeo.js style(): which fabric a panel is cut from and what is printed or sewn on it.
    public sealed class PlushStyle
    {
        // Set on the style that leaves a face out, as plushgeo.js does with faces: { py: false }. See SkipFace.
        public bool Skipped;

        internal PlushStyle ForWind(double[] sway)
        {
            var copy=(PlushStyle)MemberwiseClone();
            copy.Pat=PatKind.Foliage;
            copy.Pp=sway;
            return copy;
        }

        public static PlushStyle SkipFace()
        {
            return new PlushStyle { Skipped = true };
        }

        public double[] C = { 1, 1, 1 };   // linear colour
        public int Fab = FabKind.Felt;
        public int Pat = PatKind.None;
        public double[] Pp = { 0, 0, 0, 0 };
        public int Seam = SeamKind.Stitched;
        public double Scale = 1;           // fabric scale multiplier
        public int Tint;                   // 1: the instance colour multiplies this panel
        public double Ao = 1;

        public static PlushStyle Make(string color = "#ffffff", int fab = FabKind.Felt, int pat = PatKind.None,
            double[] pp = null, int seam = SeamKind.Stitched, double scale = 1, int tint = 0)
        {
            return new PlushStyle
            {
                C = PlushMath.LinearFromHex(color),
                Fab = fab,
                Pat = pat,
                Pp = pp ?? new double[] { 0, 0, 0, 0 },
                Seam = seam,
                Scale = scale,
                Tint = tint,
                Ao = 1,
            };
        }
    }

    // The far-detail copies of town chunks (plushgeo.js FAR): rounded edges under Edge metres become sharp, rows along flat
    // runs are Seg times further apart (at least MinSeg metres), and cylinders and balls get Around times the segments
    // around (at least MinAround).
    public static class FarDetail
    {
        public const double Edge = 0.3, Seg = 3, MinSeg = 8, Around = 0.6;
        public const int MinAround = 5;
    }

    // plushgeo.js box(o): a rounded, puffed box centred on the origin of its transform.
    public sealed class BoxOpts
    {
        public double W, H, D;
        public double? R;                              // edge radius; null: a third of the smallest half size
        public double Puff;
        public double Seg = 2.5;                       // target row spacing across the flat faces (m)
        public PlushStyle Style;                       // null: the default style
        public Dictionary<string, PlushStyle> Faces;   // per-face overrides; PlushStyle.SkipFace() leaves a face out
        public bool Bottom;                            // also draw the underside
        public double[] M;                             // transform; null: none
    }

    // plushgeo.js cyl(o): a rounded cylinder along local Y.
    public sealed class CylOpts
    {
        public double R, H;
        public double? RR;             // rim rounding; null: a quarter of R
        public int N = 16;             // segments around
        public double? Seg;            // target segment length along the side (m); null: 1.2
        public PlushStyle Style;
        public PlushStyle Cap;         // top cap style; null: the same as Style
        public bool NoCap;             // true: no top cap (plushgeo.js cap: false)
        public PlushStyle CapBottom;   // bottom cap style; null: no bottom cap
        public bool SeamAround;        // plushgeo.js seamAround: the side is one panel that wraps the whole way round
        public double[] M;
    }

    // plushgeo.js sphere(o): a ball, optionally stretched by sx, sy, sz.
    public sealed class SphereOpts
    {
        public double R;
        public double Sx = 1, Sy = 1, Sz = 1;
        public int W = 12, H = 7;      // segments around, and from pole to pole
        public int Gores;              // sewn panels; 0: one seamless ball
        public bool TopOnly;           // plushgeo.js topOnly: the upper half only
        public PlushStyle Style;
        public double[] M;
    }

    // plushgeo.js quad(o): a flat, four-cornered panel.
    public sealed class QuadOpts
    {
        public double[][] Pts;         // the four corners, counter-clockwise seen from the front
        public double[][] St;          // panel coordinates of each corner; null: from Panel
        public double[] Panel;         // panel size [w, h] in metres; null: none
        public double[] N;             // normal; null: worked out from the corners
        public PlushStyle Style;
        public double[] M;
    }

    // plushgeo.js flat(o): a ground-level rectangle, subdivided every Seg metres so that lighting and fog stay smooth.
    public sealed class FlatOpts
    {
        public double X0, Z0, X1, Z1;
        public double Y;               // height in metres
        public double? Seg;            // metres between rows; null: 12
        public PlushStyle Style;
        public bool World;             // st 'world': the panel runs in world metres
        public bool AlongZ;            // along 'z' (else 'x')
        public bool FlipAcross;
        public bool NoPanel;           // panel: false
        public Func<double, double, double> Jit;   // optional brightness at each vertex's (x, z), for patchy colour
    }

    // plushgeo.js roof(o): two puffy slabs meeting at a ridge along local X, felt gable ends and a ridge roll.
    public sealed class RoofOpts
    {
        public double W, D, H;         // length along the ridge, span and rise, in metres
        public double? T;              // slab thickness; null: 0.45
        public double? Over;           // overhang; null: 0.6
        public PlushStyle Style;
        public PlushStyle Gable;       // null: the same as Style
        public PlushStyle Ridge;       // null: the same as Style
        public bool NoRidge;           // plushgeo.js ridge: false
        public double[] M;
    }

    // A three.js BufferGeometry with an index, as the torus makes it.
    public sealed class IndexedGeometry
    {
        public double[] Pos, Nrm, Uv;
        public int[] Indices;
    }

    // plushgeo.js PlushBuilder: sewn, stuffed shapes built from fabric panels. Every vertex keeps its style, so the fabric
    // (seams, patterns, sheen) can be drawn later from the same data.
    // Not ported yet: the packed format for town chunks (buildPacked), and the town's tree and signal models (plushchunks.js).
    public sealed class PlushBuilder
    {
        public readonly List<double> Pos = new List<double>();
        public readonly List<double> Nrm = new List<double>();
        public readonly List<double> Col = new List<double>();   // linear colour, before any instance tint
        public readonly List<double> St = new List<double>();
        public readonly List<double> Pan = new List<double>();
        public readonly List<PlushStyle> Styles = new List<PlushStyle>();
        public readonly List<int> Idx = new List<int>();

        // The brightness of the vertices being added: 1, except while flat() samples its jit function (plushgeo.js jk).
        public double Jk = 1;
        // When set, vertices near this height get darker: contact occlusion (plushgeo.js groundY).
        public double? GroundY;
        // Town geometry. Lean: fewer rows where they don't show. Far: the far-detail copy of a chunk (see FarDetail).
        public bool Lean;
        public bool Far;

        public int VCount { get { return Pos.Count / 3; } }

        // Bake a root, inverse height and tip bend into existing panel attributes.
        // Only the specified plant changes. Other shapes may share its original dye.
        public void Wind(int first,double ground,double height,double bend)
        {
            double[] sway={ground,1/Math.Max(.01,height),bend,0};
            PlushStyle last=null,tag=null;
            for(int i=first;i<VCount;i++)
            {
                var source=Styles[i];
                if(source.Pat!=PatKind.None) continue;
                if(last!=source)
                {
                    last=source;
                    tag=source.ForWind(sway);
                }
                Styles[i]=tag;
            }
        }

        int Vert(double[] p, double[] n, double s, double t, double pw, double ph, PlushStyle S, double[] m, double[] nm)
        {
            double x = p[0], y = p[1], z = p[2];
            double nx = n[0], ny = n[1], nz = n[2];
            if (m != null)
            {
                PlushMath.Point(m, p[0], p[1], p[2], out x, out y, out z);
                PlushMath.NormalPoint(nm, n[0], n[1], n[2], out nx, out ny, out nz);
            }
            Pos.Add(x); Pos.Add(y); Pos.Add(z);
            Nrm.Add(nx); Nrm.Add(ny); Nrm.Add(nz);
            double k = S.Ao * Jk;
            if (GroundY.HasValue)
            {
                double h = y - GroundY.Value;
                k *= 0.62 + 0.38 * Math.Min(1, Math.Max(0, h / 1.4));
            }
            Col.Add(S.C[0] * k); Col.Add(S.C[1] * k); Col.Add(S.C[2] * k);
            St.Add(s); St.Add(t);
            Pan.Add(pw); Pan.Add(ph);
            Styles.Add(S);
            return VCount - 1;
        }

        sealed class Face { public double[] N, U, V; }

        // The six faces of a box in plushgeo.js's order: the normal of each, and the directions across (U) and up (V) it.
        static Face FaceOf(string key)
        {
            switch (key)
            {
                case "px": return new Face { N = new double[] { 1, 0, 0 }, U = new double[] { 0, 0, -1 }, V = new double[] { 0, 1, 0 } };
                case "nx": return new Face { N = new double[] { -1, 0, 0 }, U = new double[] { 0, 0, 1 }, V = new double[] { 0, 1, 0 } };
                case "pz": return new Face { N = new double[] { 0, 0, 1 }, U = new double[] { 1, 0, 0 }, V = new double[] { 0, 1, 0 } };
                case "nz": return new Face { N = new double[] { 0, 0, -1 }, U = new double[] { -1, 0, 0 }, V = new double[] { 0, 1, 0 } };
                case "py": return new Face { N = new double[] { 0, 1, 0 }, U = new double[] { 1, 0, 0 }, V = new double[] { 0, 0, -1 } };
                case "ny": return new Face { N = new double[] { 0, -1, 0 }, U = new double[] { 1, 0, 0 }, V = new double[] { 0, 0, 1 } };
                default: throw new ArgumentException("No box face called " + key + ".");
            }
        }

        static double Sq(double x) { return x * x; }

        static int IndexOfNonZero(double[] v)
        {
            for (int k = 0; k < v.Length; k++) if (v[k] != 0) return k;
            return -1;
        }

        // plushgeo.js axisSamples: the rows across one face, with two rows round a big edge radius, then the flat middle every
        // `seg` metres, then the edge rows again. lean: edges up to 0.25 m get one row, and a thin side gets one row down its
        // middle. far: one row per rounded edge whatever its radius.
        static List<double> AxisSamples(double half, double r, double seg, bool lean, bool far)
        {
            double inner = Math.Max(half - r, 0);
            var outList = new List<double>();
            double edgeLimit = far ? 1e9 : (lean ? 0.25 : 0.06);
            double[] edge = r > edgeLimit ? new[] { 0.42, 1.0 } : (r > 1e-4 ? new[] { 1.0 } : new double[0]);
            for (int k = edge.Length - 1; k >= 0; k--) outList.Add(-inner - r * edge[k]);
            if (lean && 2 * inner <= Math.Max(r, 0.1))
                outList.Add(0);
            else
            {
                int n = Math.Max(1, (int)Math.Ceiling((2 * inner) / seg));
                for (int i = 0; i <= n; i++) outList.Add(-inner + (2 * inner * i) / n);
            }
            for (int k = 0; k < edge.Length; k++) outList.Add(inner + r * edge[k]);
            var res = new List<double>();
            foreach (double v in outList)
                if (res.Count == 0 || v - res[res.Count - 1] > 1e-4) res.Add(v);
            return res;
        }

        public PlushBuilder Box(BoxOpts o)
        {
            double hx = o.W / 2, hy = o.H / 2, hz = o.D / 2;
            double[] half = { hx, hy, hz };
            double r0 = o.R ?? Math.Min(hx, Math.Min(hy, hz)) * 0.35;
            double r = Math.Min(Math.Min(r0, hx * 0.999), Math.Min(hy * 0.999, hz * 0.999));
            double puff = o.Puff;
            double seg = o.Seg;
            if (Far)
            {
                if (r < FarDetail.Edge) r = 0;
                seg = Math.Max(seg * FarDetail.Seg, FarDetail.MinSeg);
            }
            // lean ground (no contact darkening to grade): a slab whose puff is too small to see needs no middle rows
            if (Lean && !GroundY.HasValue && puff <= 0.1) seg = Math.Max(seg, 2 * Math.Max(hx, Math.Max(hy, hz)) + 1);
            double[] m = o.M;
            double[] nm = m != null ? PlushMath.NormalMatrix(m) : null;
            PlushStyle baseStyle = o.Style ?? PlushStyle.Make();

            foreach (string key in new[] { "px", "nx", "pz", "nz", "py", "ny" })
            {
                if (key == "ny" && !o.Bottom) continue;
                PlushStyle fo = null;
                if (o.Faces != null && o.Faces.TryGetValue(key, out fo) && fo.Skipped) continue;
                PlushStyle S = fo ?? baseStyle;
                Face F = FaceOf(key);
                int ai = IndexOfNonZero(F.U), bi = IndexOfNonZero(F.V), ni = IndexOfNonZero(F.N);
                double hu = half[ai], hv = half[bi], hn = half[ni];
                List<double> asm = AxisSamples(hu, r, seg, Lean, Far), bsm = AxisSamples(hv, r, seg, Lean, Far);
                int start = VCount;
                var p = new double[3];
                var q = new double[3];
                var nn = new double[3];

                for (int j = 0; j < bsm.Count; j++)
                    for (int i = 0; i < asm.Count; i++)
                    {
                        double a = asm[i], b = bsm[j];
                        for (int k = 0; k < 3; k++) p[k] = F.N[k] * hn + F.U[k] * a + F.V[k] * b;
                        double len = 0;
                        for (int k = 0; k < 3; k++)
                        {
                            double lim = half[k] - r;
                            double c = Math.Max(-lim, Math.Min(lim, p[k]));
                            nn[k] = p[k] - c;
                            q[k] = c;
                            len += nn[k] * nn[k];
                        }
                        len = Math.Sqrt(len);
                        if (len == 0 || double.IsNaN(len)) len = 1;
                        for (int k = 0; k < 3; k++) { nn[k] /= len; q[k] += nn[k] * r; }
                        if (r < 1e-4)
                            for (int k = 0; k < 3; k++) { q[k] = p[k]; nn[k] = F.N[k]; }
                        if (puff != 0)
                        {
                            double fa = Math.Max(0, 1 - Sq(a / hu)), fb = Math.Max(0, 1 - Sq(b / hv));
                            double amt = puff * fa * fb;
                            double da = (puff * 2 * a) / (hu * hu) * fb, db = (puff * 2 * b) / (hv * hv) * fa;
                            for (int k = 0; k < 3; k++) { q[k] += nn[k] * amt; nn[k] = nn[k] + F.U[k] * da + F.V[k] * db; }
                            double l2 = Math.Sqrt(nn[0] * nn[0] + nn[1] * nn[1] + nn[2] * nn[2]);
                            nn[0] /= l2; nn[1] /= l2; nn[2] /= l2;
                        }
                        Vert(q, nn, a + hu, b + hv, 2 * hu, 2 * hv, S, m, nm);
                    }

                int W = asm.Count;
                for (int j = 0; j < bsm.Count - 1; j++)
                    for (int i = 0; i < W - 1; i++)
                    {
                        int v0 = start + j * W + i, v1 = v0 + 1, v2 = v0 + W + 1, v3 = v0 + W;
                        Idx.Add(v0); Idx.Add(v1); Idx.Add(v2);
                        Idx.Add(v0); Idx.Add(v2); Idx.Add(v3);
                    }
            }
            return this;
        }

        // plushgeo.js cyl(o): a rounded cylinder along local Y.
        public PlushBuilder Cyl(CylOpts o)
        {
            double R = o.R, H = o.H;
            double rr = Math.Min(Math.Min(o.RR ?? R * 0.25, R * 0.9), H * 0.49);
            int n = o.N;
            double segL = o.Seg ?? 1.2;
            if (Far)
            {
                if (rr < FarDetail.Edge) rr = 0;
                n = Math.Max(FarDetail.MinAround, (int)Math.Floor(n * FarDetail.Around + 0.5));
                segL = Math.Max(segL * FarDetail.Seg, FarDetail.MinSeg);
            }
            double[] m = o.M;
            double[] nm = m != null ? PlushMath.NormalMatrix(m) : null;
            PlushStyle S = o.Style ?? PlushStyle.Make();

            // The side profile, from the bottom rim round the edge, up the side and round the top edge. Each point is
            // [radius, height, normal radius, normal height].
            var prof = new List<double[]>();
            int arcN = rr > 0.08 ? 2 : (rr > 1e-4 ? 1 : 0);
            for (int k = 0; k <= arcN; k++)
            {
                double th = -Math.PI / 2 + ((double)k / Math.Max(arcN, 1)) * (Math.PI / 2);
                prof.Add(new[] { R - rr + Math.Cos(th) * rr, -H / 2 + rr + Math.Sin(th) * rr, Math.Cos(th), Math.Sin(th) });
            }
            int sideN = Math.Max(1, (int)Math.Ceiling((H - 2 * rr) / segL));
            for (int k = 1; k < sideN; k++)
                prof.Add(new[] { R, -H / 2 + rr + ((H - 2 * rr) * k) / sideN, 1.0, 0.0 });
            for (int k = 0; k <= arcN; k++)
            {
                double th = ((double)k / Math.Max(arcN, 1)) * (Math.PI / 2);
                prof.Add(new[] { R - rr + Math.Cos(th) * rr, H / 2 - rr + Math.Sin(th) * rr, Math.Cos(th), Math.Sin(th) });
            }
            if (arcN == 0)
            {
                prof.Clear();
                prof.Add(new[] { R, -H / 2, 1.0, 0.0 });
                for (int k = 1; k < sideN; k++) prof.Add(new[] { R, -H / 2 + (H * k) / sideN, 1.0, 0.0 });
                prof.Add(new[] { R, H / 2, 1.0, 0.0 });
            }

            var tl = new double[prof.Count];
            for (int k = 1; k < prof.Count; k++)
                tl[k] = tl[k - 1] + Math.Sqrt(Sq(prof[k][0] - prof[k - 1][0]) + Sq(prof[k][1] - prof[k - 1][1]));
            double total = tl[prof.Count - 1];
            double circ = 2 * Math.PI * R;

            int start = VCount;
            for (int j = 0; j < prof.Count; j++)
                for (int i = 0; i <= n; i++)
                {
                    double a = ((double)i / n) * Math.PI * 2, ca = Math.Cos(a), sa = Math.Sin(a);
                    double[] pr = prof[j];
                    Vert(new[] { pr[0] * sa, pr[1], pr[0] * ca },
                         new[] { pr[2] * sa, pr[3], pr[2] * ca },
                         ((double)i / n) * circ, tl[j], o.SeamAround ? circ : 0, total, S, m, nm);
                }
            int Wd = n + 1;
            for (int j = 0; j < prof.Count - 1; j++)
                for (int i = 0; i < n; i++)
                {
                    int v0 = start + j * Wd + i, v1 = v0 + 1, v2 = v0 + Wd + 1, v3 = v0 + Wd;
                    Idx.Add(v0); Idx.Add(v1); Idx.Add(v2);
                    Idx.Add(v0); Idx.Add(v2); Idx.Add(v3);
                }

            double capR = R - rr;
            if (!o.NoCap) Cap(1, o.Cap ?? S, capR, H, n, m, nm);
            if (o.CapBottom != null) Cap(-1, o.CapBottom, capR, H, n, m, nm);
            return this;
        }

        void Cap(int sgn, PlushStyle CS, double capR, double H, int n, double[] m, double[] nm)
        {
            int c0 = Vert(new double[] { 0, sgn * H / 2, 0 }, new double[] { 0, sgn, 0 }, capR, capR, 0, 0, CS, m, nm);
            for (int i = 0; i <= n; i++)
            {
                double a = ((double)i / n) * Math.PI * 2;
                Vert(new double[] { capR * Math.Sin(a), sgn * H / 2, capR * Math.Cos(a) }, new double[] { 0, sgn, 0 },
                     capR + capR * Math.Sin(a), capR + capR * Math.Cos(a), 0, 0, CS, m, nm);
            }
            for (int i = 0; i < n; i++)
            {
                if (sgn > 0) { Idx.Add(c0); Idx.Add(c0 + 1 + i); Idx.Add(c0 + 2 + i); }
                else { Idx.Add(c0); Idx.Add(c0 + 2 + i); Idx.Add(c0 + 1 + i); }
            }
        }

        // plushgeo.js sphere(o): a ball made of `Gores` sewn panels (0: one seamless ball), optionally stretched.
        public PlushBuilder Sphere(SphereOpts o)
        {
            double R = o.R, sx = o.Sx, sy = o.Sy, sz = o.Sz;
            int gores = o.Gores;
            int segW = o.W, segH = o.H;
            if (Far)
            {
                segW = Math.Max(FarDetail.MinAround, (int)Math.Floor(segW * FarDetail.Around + 0.5));
                segH = Math.Max(3, (int)Math.Floor(segH * FarDetail.Around + 0.5));
            }
            double[] m = o.M;
            double[] nm = m != null ? PlushMath.NormalMatrix(m) : null;
            PlushStyle S = o.Style ?? PlushStyle.Make();

            int panels = Math.Max(1, gores);
            int perPanel = Math.Max(2, (int)Math.Ceiling((double)segW / panels));
            double dLon = (Math.PI * 2) / panels;
            double latMin = o.TopOnly ? 0 : -Math.PI / 2;
            for (int g = 0; g < panels; g++)
            {
                int start = VCount;
                for (int j = 0; j <= segH; j++)
                {
                    double lat = latMin + ((Math.PI / 2 - latMin) * j) / segH;
                    double cl = Math.Cos(lat), sl = Math.Sin(lat);
                    for (int i = 0; i <= perPanel; i++)
                    {
                        double lon = g * dLon + (dLon * i) / perPanel;
                        double nx = cl * Math.Sin(lon), ny = sl, nz = cl * Math.Cos(lon);
                        var p = new[] { nx * R * sx, ny * R * sy, nz * R * sz };
                        var nrm = new[] { nx / sx, ny / sy, nz / sz };
                        double l = Math.Sqrt(nrm[0] * nrm[0] + nrm[1] * nrm[1] + nrm[2] * nrm[2]);
                        double s = gores > 0 ? (lon - g * dLon) * R * sx : lon * R * sx;
                        double t = (lat - latMin) * R * sy;
                        double pw = gores > 0 ? dLon * R * sx : 0;
                        Vert(p, new[] { nrm[0] / l, nrm[1] / l, nrm[2] / l }, s, t, pw, 0, S, m, nm);
                    }
                }
                int Wd = perPanel + 1;
                for (int j = 0; j < segH; j++)
                    for (int i = 0; i < perPanel; i++)
                    {
                        int v0 = start + j * Wd + i, v1 = v0 + 1, v2 = v0 + Wd + 1, v3 = v0 + Wd;
                        Idx.Add(v0); Idx.Add(v1); Idx.Add(v2);
                        Idx.Add(v0); Idx.Add(v2); Idx.Add(v3);
                    }
            }
            return this;
        }

        // plushgeo.js quad(o): a flat panel from four corners, with panel coordinates.
        public PlushBuilder Quad(QuadOpts o)
        {
            double[] m = o.M;
            double[] nm = m != null ? PlushMath.NormalMatrix(m) : null;
            PlushStyle S = o.Style ?? PlushStyle.Make();
            double[][] p = o.Pts;
            double[] n = o.N;
            if (n == null)
            {
                double ax = p[1][0] - p[0][0], ay = p[1][1] - p[0][1], az = p[1][2] - p[0][2];
                double bx = p[3][0] - p[0][0], by = p[3][1] - p[0][1], bz = p[3][2] - p[0][2];
                n = new[] { ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx };
                double l = Math.Sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]);
                if (l == 0 || double.IsNaN(l)) l = 1;
                n = new[] { n[0] / l, n[1] / l, n[2] / l };
            }
            double pw = o.Panel != null ? o.Panel[0] : 0, ph = o.Panel != null ? o.Panel[1] : 0;
            double[][] st = o.St ?? new[]
            {
                new double[] { 0, 0 },
                new double[] { o.Panel != null ? o.Panel[0] : 1, 0 },
                new double[] { o.Panel != null ? o.Panel[0] : 1, o.Panel != null ? o.Panel[1] : 1 },
                new double[] { 0, o.Panel != null ? o.Panel[1] : 1 },
            };
            int a = Vert(p[0], n, st[0][0], st[0][1], pw, ph, S, m, nm);
            Vert(p[1], n, st[1][0], st[1][1], pw, ph, S, m, nm);
            Vert(p[2], n, st[2][0], st[2][1], pw, ph, S, m, nm);
            Vert(p[3], n, st[3][0], st[3][1], pw, ph, S, m, nm);
            Idx.Add(a); Idx.Add(a + 1); Idx.Add(a + 2);
            Idx.Add(a); Idx.Add(a + 2); Idx.Add(a + 3);
            return this;
        }

        // plushgeo.js flat(o): a ground-level rectangle, subdivided every Seg metres (the far-detail copies: one cell).
        public PlushBuilder Flat(FlatOpts o)
        {
            double seg = Far ? 1e4 : (o.Seg ?? 12);
            int nx = Math.Max(1, (int)Math.Ceiling((o.X1 - o.X0) / seg));
            int nz = Math.Max(1, (int)Math.Ceiling((o.Z1 - o.Z0) / seg));
            PlushStyle S = o.Style ?? PlushStyle.Make();
            double W = o.X1 - o.X0, D = o.Z1 - o.Z0;
            int start = VCount;
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    double x = o.X0 + (W * i) / nx, z = o.Z0 + (D * j) / nz;
                    Jk = o.Jit != null ? o.Jit(x, z) : 1;
                    double s, t, pw, ph;
                    if (o.World) { s = x; t = -z; pw = 0; ph = 0; }
                    else if (o.AlongZ) { s = z - o.Z0; t = o.FlipAcross ? (o.X1 - x) : (x - o.X0); pw = D; ph = W; }
                    else { s = x - o.X0; t = o.FlipAcross ? (z - o.Z0) : (o.Z1 - z); pw = W; ph = D; }
                    if (o.NoPanel) { pw = 0; ph = 0; }
                    Vert(new[] { x, o.Y, z }, new[] { 0.0, 1.0, 0.0 }, s, t, pw, ph, S, null, null);
                }
            Jk = 1;
            int Wn = nx + 1;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int v0 = start + j * Wn + i, v1 = v0 + 1, v2 = v0 + Wn + 1, v3 = v0 + Wn;
                    Idx.Add(v0); Idx.Add(v3); Idx.Add(v2);
                    Idx.Add(v0); Idx.Add(v2); Idx.Add(v1);
                }
            return this;
        }

        // plushgeo.js roof(o): two puffy slabs meeting at a ridge along local X, felt gable ends and a ridge roll.
        public PlushBuilder Roof(RoofOpts o)
        {
            double t = o.T ?? 0.45, over = o.Over ?? 0.6;
            double half = o.D / 2, ang = Math.Atan2(o.H, half);
            double L = Math.Sqrt(o.H * o.H + half * half) + over;
            double[] baseM = o.M ?? PlushMath.Identity();
            foreach (int side in new[] { 1, -1 })
            {
                // slab local: top face up, -Z end at the ridge
                double[] rot = PlushMath.RotationX(ang);
                double[] yaw = PlushMath.RotationY(side > 0 ? 0 : Math.PI);
                double[] tr0 = PlushMath.Translation(0, -t / 2, L / 2);   // the ridge end at the origin
                double[] tr1 = PlushMath.Translation(0, o.H, 0);
                double[] m = PlushMath.Mul(PlushMath.Mul(PlushMath.Mul(PlushMath.Mul(baseM, tr1), yaw), rot), tr0);
                Box(new BoxOpts
                {
                    W = o.W + over * 2, H = t, D = L, R = t * 0.45, Puff = t * 0.35,
                    Seg = Far ? 1e3 : (Lean ? 3 : 2), Style = o.Style, M = m,
                });
            }
            PlushStyle gs = o.Gable ?? o.Style ?? PlushStyle.Make();
            double[] gnm = o.M != null ? PlushMath.NormalMatrix(o.M) : null;
            foreach (int sx in new[] { 1, -1 })
            {
                double x = sx * (o.W / 2 - 0.02);
                double[] p0, p1;
                if (sx > 0) { p0 = new[] { x, 0, half }; p1 = new[] { x, 0, -half }; }
                else { p0 = new[] { x, 0, -half }; p1 = new[] { x, 0, half }; }
                double[] p2 = new[] { x, o.H, 0.0 };
                int a = Vert(p0, new[] { (double)sx, 0.0, 0.0 }, 0, 0, 0, 0, gs, o.M, gnm);
                Vert(p1, new[] { (double)sx, 0.0, 0.0 }, o.D, 0, 0, 0, gs, o.M, gnm);
                Vert(p2, new[] { (double)sx, 0.0, 0.0 }, half, o.H, 0, 0, gs, o.M, gnm);
                Idx.Add(a); Idx.Add(a + 1); Idx.Add(a + 2);
            }
            if (!o.NoRidge)
            {
                double[] rm = PlushMath.Mul(PlushMath.Mul(baseM, PlushMath.Translation(0, o.H + 0.05, 0)), PlushMath.RotationZ(Math.PI / 2));
                PlushStyle rs = o.Ridge ?? o.Style;
                // the ridge roll is straight, so lean builds give it no rows along its length
                Cyl(new CylOpts
                {
                    R = t * 0.75, H = o.W + over * 2 + 0.1, RR = t * 0.5, N = Lean ? 8 : 10,
                    Seg = Lean ? 1e3 : (double?)null, Style = rs, M = rm, CapBottom = rs,
                });
            }
            return this;
        }

        // plushgeo.js geometry(geo, S, m, stScale): a three.js geometry added with one style. An indexed geometry is copied
        // out triangle by triangle, so its vertices are no longer shared. three.js keeps a geometry's positions, normals and uvs
        // in float32 arrays, and geometry() reads them from there, so each value is rounded to float32 first.
        public PlushBuilder Geometry(IndexedGeometry geo, PlushStyle S, double[] m, double stScale = 1)
        {
            double[] nm = m != null ? PlushMath.NormalMatrix(m) : null;
            int start = VCount;
            for (int i = 0; i < geo.Indices.Length; i++)
            {
                int v = geo.Indices[i];
                Vert(new[] { Float32(geo.Pos[v * 3]), Float32(geo.Pos[v * 3 + 1]), Float32(geo.Pos[v * 3 + 2]) },
                     new[] { Float32(geo.Nrm[v * 3]), Float32(geo.Nrm[v * 3 + 1]), Float32(geo.Nrm[v * 3 + 2]) },
                     Float32(geo.Uv[v * 2]) * stScale, Float32(geo.Uv[v * 2 + 1]) * stScale, 0, 0, S, m, nm);
                Idx.Add(start + i);
            }
            return this;
        }

        // A value as a float32 holds it, read back as a double.
        static double Float32(double x)
        {
            return (float)x;
        }

        // One vertex, for a surface built by hand (the stunt park's tunnels, as stunthemes.js's _vert): its position, its normal, its panel
        // coordinates and its style. Returns its index.
        public int AddVertex(double[] p, double[] n, double s, double t, double pw, double ph, PlushStyle S)
        {
            return Vert(p, n, s, t, pw, ph, S, null, null);
        }

        // plushgeo.js append(b): add another builder's geometry to this one.
        public PlushBuilder Append(PlushBuilder b)
        {
            int baseV = VCount;
            Pos.AddRange(b.Pos);
            Nrm.AddRange(b.Nrm);
            Col.AddRange(b.Col);
            St.AddRange(b.St);
            Pan.AddRange(b.Pan);
            Styles.AddRange(b.Styles);
            foreach (int i in b.Idx) Idx.Add(i + baseV);
            return this;
        }

        // plushgeo.js halfExtent: the largest half-size of the vertex bounds along any axis (metres).
        public double HalfExtent()
        {
            double e = 0;
            for (int k = 0; k < 3; k++)
            {
                double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
                for (int i = k; i < Pos.Count; i += 3)
                {
                    double v = Pos[i];
                    if (v < lo) lo = v;
                    if (v > hi) hi = v;
                }
                if (hi >= lo) e = Math.Max(e, (hi - lo) / 2);
            }
            return e;
        }

        // three.js TorusGeometry(radius, tube, radialSegments, tubularSegments) with the full arc.
        public static IndexedGeometry Torus(double radius, double tube, int radialSegments, int tubularSegments)
        {
            int rs = radialSegments, ts = tubularSegments;
            int count = (rs + 1) * (ts + 1);
            var g = new IndexedGeometry { Pos = new double[count * 3], Nrm = new double[count * 3], Uv = new double[count * 2] };
            int k = 0;
            for (int j = 0; j <= rs; j++)
                for (int i = 0; i <= ts; i++)
                {
                    double u = (double)i / ts * (Math.PI * 2);
                    double v = (double)j / rs * Math.PI * 2;
                    double vx = (radius + tube * Math.Cos(v)) * Math.Cos(u);
                    double vy = (radius + tube * Math.Cos(v)) * Math.Sin(u);
                    double vz = tube * Math.Sin(v);
                    double cx = radius * Math.Cos(u), cy = radius * Math.Sin(u);
                    double nx = vx - cx, ny = vy - cy, nz = vz;
                    double len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    if (len == 0) len = 1;
                    g.Pos[k * 3] = vx; g.Pos[k * 3 + 1] = vy; g.Pos[k * 3 + 2] = vz;
                    g.Nrm[k * 3] = nx / len; g.Nrm[k * 3 + 1] = ny / len; g.Nrm[k * 3 + 2] = nz / len;
                    g.Uv[k * 2] = (double)i / ts; g.Uv[k * 2 + 1] = (double)j / rs;
                    k++;
                }
            var idx = new List<int>();
            for (int j = 1; j <= rs; j++)
                for (int i = 1; i <= ts; i++)
                {
                    int a = (ts + 1) * j + i - 1;
                    int b = (ts + 1) * (j - 1) + i - 1;
                    int c = (ts + 1) * (j - 1) + i;
                    int d = (ts + 1) * j + i;
                    idx.Add(a); idx.Add(b); idx.Add(d);
                    idx.Add(b); idx.Add(c); idx.Add(d);
                }
            g.Indices = idx.ToArray();
            return g;
        }

        // three.js OctahedronGeometry(radius, 0): eight flat faces on a sphere of that radius, in three's vertex and face order. Each
        // face's normal is its own, as computeVertexNormals makes it. The uvs are PolyhedronGeometry's: azimuth and inclination, with
        // its fixes for the seam (a face that straddles it) and for the two poles (each takes the azimuth of its face's centre).
        public static IndexedGeometry Octahedron(double radius)
        {
            double[][] corners =
            {
                new double[] { 1, 0, 0 }, new double[] { -1, 0, 0 }, new double[] { 0, 1, 0 },
                new double[] { 0, -1, 0 }, new double[] { 0, 0, 1 }, new double[] { 0, 0, -1 },
            };
            int[][] faces =
            {
                new[] { 0, 2, 4 }, new[] { 0, 4, 3 }, new[] { 0, 3, 5 }, new[] { 0, 5, 2 },
                new[] { 1, 2, 5 }, new[] { 1, 5, 3 }, new[] { 1, 3, 4 }, new[] { 1, 4, 2 },
            };
            var g = new IndexedGeometry
            {
                Pos = new double[faces.Length * 9], Nrm = new double[faces.Length * 9],
                Uv = new double[faces.Length * 6], Indices = new int[faces.Length * 3],
            };
            for (int f = 0; f < faces.Length; f++)
            {
                double[][] p = new double[3][];
                for (int k = 0; k < 3; k++)
                {
                    // three.js emits each face from its second corner, as (b, c, a)
                    double[] c = corners[faces[f][(k + 1) % 3]];
                    p[k] = new[] { c[0] * radius, c[1] * radius, c[2] * radius };
                }
                // computeVertexNormals on unindexed faces: the normal is (C - B) x (A - B)
                double cbx = p[2][0] - p[1][0], cby = p[2][1] - p[1][1], cbz = p[2][2] - p[1][2];
                double abx = p[0][0] - p[1][0], aby = p[0][1] - p[1][1], abz = p[0][2] - p[1][2];
                double nx = cby * abz - cbz * aby, ny = cbz * abx - cbx * abz, nz = cbx * aby - cby * abx;
                double nl = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                for (int k = 0; k < 3; k++)
                {
                    int v = f * 3 + k;
                    g.Pos[v * 3] = p[k][0]; g.Pos[v * 3 + 1] = p[k][1]; g.Pos[v * 3 + 2] = p[k][2];
                    g.Nrm[v * 3] = nx / nl; g.Nrm[v * 3 + 1] = ny / nl; g.Nrm[v * 3 + 2] = nz / nl;
                    g.Indices[v] = v;
                }
            }
            // generateUVs: each vertex's azimuth and inclination, with v turned round
            for (int v = 0; v < faces.Length * 3; v++)
            {
                double x = g.Pos[v * 3], y = g.Pos[v * 3 + 1], z = g.Pos[v * 3 + 2];
                g.Uv[v * 2] = OctaAzimuth(x, z) / 2 / Math.PI + 0.5;
                g.Uv[v * 2 + 1] = 1 - (OctaInclination(x, y, z) / Math.PI + 0.5);
            }
            // correctUVs: a vertex at the seam's far side goes round by one, and a pole takes its face's azimuth
            for (int f = 0; f < faces.Length; f++)
            {
                double cx = 0, cz = 0;
                for (int k = 0; k < 3; k++) { cx += g.Pos[(f * 3 + k) * 3]; cz += g.Pos[(f * 3 + k) * 3 + 2]; }
                double azi = OctaAzimuth(cx / 3, cz / 3);
                for (int k = 0; k < 3; k++)
                {
                    int v = f * 3 + k;
                    if (azi < 0 && g.Uv[v * 2] == 1) g.Uv[v * 2] = g.Uv[v * 2] - 1;
                    if (g.Pos[v * 3] == 0 && g.Pos[v * 3 + 2] == 0) g.Uv[v * 2] = azi / 2 / Math.PI + 0.5;
                }
            }
            // correctSeam: a face that straddles the seam has its small u's taken round by one
            for (int f = 0; f < faces.Length; f++)
            {
                int i0 = f * 6, i1 = f * 6 + 2, i2 = f * 6 + 4;
                double x0 = g.Uv[i0], x1 = g.Uv[i1], x2 = g.Uv[i2];
                double max = Math.Max(x0, Math.Max(x1, x2)), min = Math.Min(x0, Math.Min(x1, x2));
                if (max > 0.9 && min < 0.1)
                {
                    if (x0 < 0.2) g.Uv[i0] += 1;
                    if (x1 < 0.2) g.Uv[i1] += 1;
                    if (x2 < 0.2) g.Uv[i2] += 1;
                }
            }
            return g;
        }

        // three.js's azimuth (atan2(z, -x)) and inclination (atan2(-y, the length of x and z)) of a point
        static double OctaAzimuth(double x, double z) { return Math.Atan2(z, -x); }
        static double OctaInclination(double x, double y, double z) { return Math.Atan2(-y, Math.Sqrt(x * x + z * z)); }

        // three.js CylinderGeometry(radiusTop, radiusBottom, height, radialSegments, heightSegments, openEnded), the whole turn.
        // A cone is one with a zero top radius, as ConeGeometry is. The torso runs from the top row (v = 0) down to the bottom
        // (v = 1), its normals tilted by the taper. Each cap is a fan: a centre vertex for every segment, then the rim, so the
        // cap's uvs are its own. The sines and cosines are V8's (JsMath), so the rim matches the three.js one.
        public static IndexedGeometry Cylinder(double radiusTop, double radiusBottom, double height, int radialSegments, int heightSegments, bool openEnded)
        {
            int rs = radialSegments, hs = heightSegments;
            double halfHeight = height / 2;
            var pos = new List<double>();
            var nrm = new List<double>();
            var uv = new List<double>();
            var idx = new List<int>();
            var rows = new List<int[]>();
            int index = 0;
            double slope = (radiusBottom - radiusTop) / height;
            for (int y = 0; y <= hs; y++)
            {
                double v = (double)y / hs;
                double radius = v * (radiusBottom - radiusTop) + radiusTop;
                var row = new int[rs + 1];
                for (int x = 0; x <= rs; x++)
                {
                    double u = (double)x / rs;
                    double theta = u * (Math.PI * 2);
                    double sin = WackyTown.Driving.JsMath.Sin(theta), cos = WackyTown.Driving.JsMath.Cos(theta);
                    pos.Add(radius * sin); pos.Add(-v * height + halfHeight); pos.Add(radius * cos);
                    // Vector3.normalize: each component times 1 / length
                    double inv = 1.0 / Math.Sqrt(sin * sin + slope * slope + cos * cos);
                    nrm.Add(sin * inv); nrm.Add(slope * inv); nrm.Add(cos * inv);
                    uv.Add(u); uv.Add(1 - v);
                    row[x] = index++;
                }
                rows.Add(row);
            }
            for (int x = 0; x < rs; x++)
                for (int y = 0; y < hs; y++)
                {
                    int a = rows[y][x], b = rows[y + 1][x], c = rows[y + 1][x + 1], d = rows[y][x + 1];
                    // three.js leaves out the triangle that would be degenerate where a radius is zero (a cone's tip)
                    if (radiusTop > 0 || y != 0) { idx.Add(a); idx.Add(b); idx.Add(d); }
                    if (radiusBottom > 0 || y != hs - 1) { idx.Add(b); idx.Add(c); idx.Add(d); }
                }

            void Cap(bool top)
            {
                int centerStart = index;
                double radius = top ? radiusTop : radiusBottom;
                double sign = top ? 1 : -1;
                for (int x = 1; x <= rs; x++)
                {
                    pos.Add(0); pos.Add(halfHeight * sign); pos.Add(0);
                    nrm.Add(0); nrm.Add(sign); nrm.Add(0);
                    uv.Add(0.5); uv.Add(0.5);
                    index++;
                }
                int centerEnd = index;
                for (int x = 0; x <= rs; x++)
                {
                    double u = (double)x / rs;
                    double theta = u * (Math.PI * 2);
                    double sin = WackyTown.Driving.JsMath.Sin(theta), cos = WackyTown.Driving.JsMath.Cos(theta);
                    pos.Add(radius * sin); pos.Add(halfHeight * sign); pos.Add(radius * cos);
                    nrm.Add(0); nrm.Add(sign); nrm.Add(0);
                    uv.Add(cos * 0.5 + 0.5); uv.Add(sin * 0.5 * sign + 0.5);
                    index++;
                }
                for (int x = 0; x < rs; x++)
                {
                    int c = centerStart + x, i = centerEnd + x;
                    if (top) { idx.Add(i); idx.Add(i + 1); idx.Add(c); }
                    else { idx.Add(i + 1); idx.Add(i); idx.Add(c); }
                }
            }

            if (!openEnded)
            {
                if (radiusTop > 0) Cap(true);
                if (radiusBottom > 0) Cap(false);
            }
            return new IndexedGeometry { Pos = pos.ToArray(), Nrm = nrm.ToArray(), Uv = uv.ToArray(), Indices = idx.ToArray() };
        }
    }

    // The finished geometry, as the Unity side and the checks read it. Colours are linear.
    public sealed class PlushMesh
    {
        public double[] Pos, Nrm, Col, St, Pan, Fab, Pat, Tint;   // Fab 4 a vertex, Pat 4, Tint 1 (see SetPerVertexStyles)
        public int[] Idx;

        public int VertexCount { get { return Pos.Length / 3; } }
        public int TriangleCount { get { return Idx.Length / 3; } }

        // The builder's geometry. With an instance colour, the panels that take the tint get it multiplied in, as the
        // plush shader does (fabric.js: vColor.rgb *= mix(1, instanceColor, aTint)). Without one, the base colours.
        public static PlushMesh From(PlushBuilder b, double[] instance = null)
        {
            var m = new PlushMesh
            {
                Pos = b.Pos.ToArray(),
                Nrm = b.Nrm.ToArray(),
                Col = b.Col.ToArray(),
                St = b.St.ToArray(),
                Pan = b.Pan.ToArray(),
                Idx = b.Idx.ToArray(),
            };
            m.SetPerVertexStyles(b);
            if (instance != null)
                for (int v = 0; v < b.VCount; v++)
                    if (b.Styles[v].Tint == 1)
                        for (int k = 0; k < 3; k++) m.Col[v * 3 + k] *= instance[k];
            return m;
        }

        // The per-vertex attributes of each vertex's panel, as plushgeo.js pushes them: aFab (fabric, pattern, scale times 16
        // rounded, seam), aPat (the four pattern parameters) and aTint. aST and aPanel come from the builder's St and Pan.
        void SetPerVertexStyles(PlushBuilder b)
        {
            int n = b.VCount;
            Fab = new double[n * 4];
            Pat = new double[n * 4];
            Tint = new double[n];
            for (int v = 0; v < n; v++)
            {
                PlushStyle s = b.Styles[v];
                Fab[v * 4] = s.Fab;
                Fab[v * 4 + 1] = s.Pat;
                Fab[v * 4 + 2] = Math.Floor(s.Scale * 16 + 0.5);   // Math.round in JavaScript
                Fab[v * 4 + 3] = s.Seam;
                for (int k = 0; k < 4; k++) Pat[v * 4 + k] = s.Pp[k];
                Tint[v] = s.Tint;
            }
        }

        // A copy of every array, so that changing the copy leaves this mesh alone.
        PlushMesh Copy()
        {
            return new PlushMesh
            {
                Pos = (double[])Pos.Clone(),
                Nrm = (double[])Nrm.Clone(),
                Col = (double[])Col.Clone(),
                St = (double[])St.Clone(),
                Pan = (double[])Pan.Clone(),
                Fab = (double[])Fab.Clone(),
                Pat = (double[])Pat.Clone(),
                Tint = (double[])Tint.Clone(),
                Idx = (int[])Idx.Clone(),
            };
        }

        // A copy with x mirrored (when mirrorX is true), turned so every triangle faces along its normals. The car models
        // use this to go from the game's frame to Unity's: see CarModels and TrackCar.
        public PlushMesh InUnityFrame(bool mirrorX)
        {
            var m = Copy();
            if (mirrorX)
                for (int v = 0; v < m.VertexCount; v++)
                {
                    m.Pos[v * 3] = -m.Pos[v * 3];
                    m.Nrm[v * 3] = -m.Nrm[v * 3];
                }
            m.Inward(true);
            return m;
        }

        // A copy with z mirrored, as TrackView.ToUnity mirrors the road: the game's frame to Unity's. Mirroring turns every
        // triangle inside out, so the triangles are turned round again. With turnByNormals, only those that face against their
        // normals are (the stunt track pieces). Without it, every triangle is, which keeps each front face on the side the game
        // culls it from; the town's materials cull back faces, as three.js does.
        public PlushMesh MirrorZ(bool turnByNormals = true)
        {
            var m = Copy();
            for (int v = 0; v < m.VertexCount; v++)
            {
                m.Pos[v * 3 + 2] = -m.Pos[v * 3 + 2];
                m.Nrm[v * 3 + 2] = -m.Nrm[v * 3 + 2];
            }
            if (turnByNormals) m.Inward(true);
            else m.TurnAll();
            return m;
        }

        // Turns every triangle round by swapping its second and third indices. The triangles keep their places in the index list.
        public void TurnAll()
        {
            for (int t = 0; t < TriangleCount; t++)
            {
                int b = Idx[t * 3 + 1];
                Idx[t * 3 + 1] = Idx[t * 3 + 2];
                Idx[t * 3 + 2] = b;
            }
        }

        // Counts the triangles whose front (cross(b - a, c - a)) faces against their vertex normals. With turn, those
        // triangles are turned round, so every front faces outward.
        public int Inward(bool turn)
        {
            int count = 0;
            for (int t = 0; t < TriangleCount; t++)
            {
                int a = Idx[t * 3], b = Idx[t * 3 + 1], c = Idx[t * 3 + 2];
                double ux = Pos[b * 3] - Pos[a * 3], uy = Pos[b * 3 + 1] - Pos[a * 3 + 1], uz = Pos[b * 3 + 2] - Pos[a * 3 + 2];
                double vx = Pos[c * 3] - Pos[a * 3], vy = Pos[c * 3 + 1] - Pos[a * 3 + 1], vz = Pos[c * 3 + 2] - Pos[a * 3 + 2];
                double cx = uy * vz - uz * vy, cy = uz * vx - ux * vz, cz = ux * vy - uy * vx;
                double nx = Nrm[a * 3] + Nrm[b * 3] + Nrm[c * 3];
                double ny = Nrm[a * 3 + 1] + Nrm[b * 3 + 1] + Nrm[c * 3 + 1];
                double nz = Nrm[a * 3 + 2] + Nrm[b * 3 + 2] + Nrm[c * 3 + 2];
                if (cx * nx + cy * ny + cz * nz < 0)
                {
                    count++;
                    if (turn)
                    {
                        Idx[t * 3 + 1] = c;
                        Idx[t * 3 + 2] = b;
                    }
                }
            }
            return count;
        }

        // Triangles with no area.
        public int Degenerate()
        {
            int count = 0;
            for (int t = 0; t < TriangleCount; t++)
            {
                int a = Idx[t * 3], b = Idx[t * 3 + 1], c = Idx[t * 3 + 2];
                double ux = Pos[b * 3] - Pos[a * 3], uy = Pos[b * 3 + 1] - Pos[a * 3 + 1], uz = Pos[b * 3 + 2] - Pos[a * 3 + 2];
                double vx = Pos[c * 3] - Pos[a * 3], vy = Pos[c * 3 + 1] - Pos[a * 3 + 1], vz = Pos[c * 3 + 2] - Pos[a * 3 + 2];
                double cx = uy * vz - uz * vy, cy = uz * vx - ux * vz, cz = ux * vy - uy * vx;
                if (cx * cx + cy * cy + cz * cz < 1e-24) count++;
            }
            return count;
        }
    }
}
