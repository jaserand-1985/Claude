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
            Button = 17, Siren = 18;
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
        public double[] M;
    }

    // plushgeo.js sphere(o): a ball, optionally stretched by sx, sy, sz.
    public sealed class SphereOpts
    {
        public double R;
        public double Sx = 1, Sy = 1, Sz = 1;
        public int W = 12, H = 7;      // segments around, and from pole to pole
        public int Gores;              // sewn panels; 0: one seamless ball
        public PlushStyle Style;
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
    // Not ported, because the car models do not use them: the contact darkening (groundY), the jitter (jk), the town's
    // lean and far-detail modes, and the packed format for town chunks.
    public sealed class PlushBuilder
    {
        public readonly List<double> Pos = new List<double>();
        public readonly List<double> Nrm = new List<double>();
        public readonly List<double> Col = new List<double>();   // linear colour, before any instance tint
        public readonly List<double> St = new List<double>();
        public readonly List<double> Pan = new List<double>();
        public readonly List<PlushStyle> Styles = new List<PlushStyle>();
        public readonly List<int> Idx = new List<int>();

        public int VCount { get { return Pos.Count / 3; } }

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
            Col.Add(S.C[0] * S.Ao); Col.Add(S.C[1] * S.Ao); Col.Add(S.C[2] * S.Ao);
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

        // plushgeo.js axisSamples (the town's lean and far modes are not ported): the rows across one face, with two rows
        // round a big edge radius, then the flat middle every `seg` metres, then the edge rows again.
        static List<double> AxisSamples(double half, double r, double seg)
        {
            double inner = Math.Max(half - r, 0);
            var outList = new List<double>();
            double[] edge = r > 0.06 ? new[] { 0.42, 1.0 } : (r > 1e-4 ? new[] { 1.0 } : new double[0]);
            for (int k = edge.Length - 1; k >= 0; k--) outList.Add(-inner - r * edge[k]);
            int n = Math.Max(1, (int)Math.Ceiling((2 * inner) / seg));
            for (int i = 0; i <= n; i++) outList.Add(-inner + (2 * inner * i) / n);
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
                List<double> asm = AxisSamples(hu, r, seg), bsm = AxisSamples(hv, r, seg);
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

        public PlushBuilder Cyl(CylOpts o)
        {
            double R = o.R, H = o.H;
            double rr = Math.Min(Math.Min(o.RR ?? R * 0.25, R * 0.9), H * 0.49);
            int n = o.N;
            double segL = o.Seg ?? 1.2;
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
                         ((double)i / n) * circ, tl[j], 0, total, S, m, nm);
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

        public PlushBuilder Sphere(SphereOpts o)
        {
            double R = o.R, sx = o.Sx, sy = o.Sy, sz = o.Sz;
            int gores = o.Gores;
            int segW = o.W, segH = o.H;
            double[] m = o.M;
            double[] nm = m != null ? PlushMath.NormalMatrix(m) : null;
            PlushStyle S = o.Style ?? PlushStyle.Make();

            int panels = Math.Max(1, gores);
            int perPanel = Math.Max(2, (int)Math.Ceiling((double)segW / panels));
            double dLon = (Math.PI * 2) / panels;
            double latMin = -Math.PI / 2;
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

        // plushgeo.js geometry(geo, S, m, stScale): a three.js geometry added with one style. An indexed geometry is copied
        // out triangle by triangle, so its vertices are no longer shared.
        public PlushBuilder Geometry(IndexedGeometry geo, PlushStyle S, double[] m, double stScale = 1)
        {
            double[] nm = m != null ? PlushMath.NormalMatrix(m) : null;
            int start = VCount;
            for (int i = 0; i < geo.Indices.Length; i++)
            {
                int v = geo.Indices[i];
                Vert(new[] { geo.Pos[v * 3], geo.Pos[v * 3 + 1], geo.Pos[v * 3 + 2] },
                     new[] { geo.Nrm[v * 3], geo.Nrm[v * 3 + 1], geo.Nrm[v * 3 + 2] },
                     geo.Uv[v * 2] * stScale, geo.Uv[v * 2 + 1] * stScale, 0, 0, S, m, nm);
                Idx.Add(start + i);
            }
            return this;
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

        // A copy with z mirrored, turned so every triangle still faces along its normals. The stunt track pieces use this to go
        // from the game's frame to Unity's, as TrackView.ToUnity does for the road.
        public PlushMesh MirrorZ()
        {
            var m = Copy();
            for (int v = 0; v < m.VertexCount; v++)
            {
                m.Pos[v * 3 + 2] = -m.Pos[v * 3 + 2];
                m.Nrm[v * 3 + 2] = -m.Nrm[v * 3 + 2];
            }
            m.Inward(true);
            return m;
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
