using System;
using System.Collections.Generic;

namespace WackyTown.Plush
{
    // three.js ExtrudeGeometry, for one outline with no holes and a bevel (modes.js buildArrow uses it for the pointer). As in three.js, the
    // geometry has no index: each triangle has its own three vertices, in three.js's order (the front lid, the back lid, then the walls).
    //
    // three.js works in doubles while it builds, and keeps each attribute in a float32 array once it is done. So each position and uv is
    // rounded to float32 when it is made, and the normals are worked out from those rounded positions, each one rounded as it is stored.
    // The uvs are worked out from the unrounded positions, as WorldUVGenerator does. Translate does what BufferGeometry.translate does.
    public static class ExtrudeGeometry
    {
        // JavaScript's Number.EPSILON, which getBevelVec's collinear test uses. (double.Epsilon in C# is the smallest denormal instead.)
        const double JsEpsilon = 2.220446049250313e-16;

        // The extrusion's settings. The bevel's offset is zero, as in buildArrow. The steps are the rings between the two bevels.
        public sealed class Options
        {
            public double Depth;
            public double BevelThickness;
            public double BevelSize;
            public int BevelSegments;
            public int Steps = 1;
        }

        // outline: the points in three.js's order (clockwise, with no repeated end point). faces: the triangles that ShapeUtils.triangulateShape
        // gives for that outline, as indices into it. The vertices come out in three.js's order, so that the triangles match its.
        public static IndexedGeometry Make(double[][] outline, int[][] faces, Options o)
        {
            int n = outline.Length;
            int bevelSegments = o.BevelSegments, steps = o.Steps;

            // getBevelVec: each point's movement for a bevel of size 1
            var movement = new double[n][];
            for (int i = 0; i < n; i++)
                movement[i] = BevelVec(outline[i], outline[(i + n - 1) % n], outline[(i + 1) % n]);

            // The rings from the front cap to the back cap, as [z, bevel size]. The front bevel rises from the cap's outline, the rings
            // between the bevels sit at the full size, and the back bevel comes in to the back cap's outline.
            var rings = new List<double[]>();
            for (int b = 0; b < bevelSegments; b++)
            {
                double t = (double)b / bevelSegments;
                rings.Add(new[] { -(o.BevelThickness * Cos(t * Math.PI / 2)), o.BevelSize * Sin(t * Math.PI / 2) });
            }
            rings.Add(new[] { 0.0, o.BevelSize });
            for (int s = 1; s <= steps; s++)
                rings.Add(new[] { o.Depth / steps * s, o.BevelSize });
            for (int b = bevelSegments - 1; b >= 0; b--)
            {
                double t = (double)b / bevelSegments;
                rings.Add(new[] { o.Depth + o.BevelThickness * Cos(t * Math.PI / 2), o.BevelSize * Sin(t * Math.PI / 2) });
            }
            int layers = rings.Count, bands = layers - 1;

            // Each ring's points: the outline, each moved by its movement times the ring's size.
            var px = new double[layers * n];
            var py = new double[layers * n];
            var pz = new double[layers * n];
            for (int r = 0; r < layers; r++)
                for (int i = 0; i < n; i++)
                {
                    int v = r * n + i;
                    double size = rings[r][1];
                    px[v] = outline[i][0] + movement[i][0] * size;
                    py[v] = outline[i][1] + movement[i][1] * size;
                    pz[v] = rings[r][0];
                }

            var pos = new List<double>();
            var uv = new List<double>();

            // A vertex, with its uv.
            void Add(int v, double u, double w)
            {
                pos.Add(px[v]); pos.Add(py[v]); pos.Add(pz[v]);
                uv.Add(u); uv.Add(w);
            }

            // A lid's triangle. Its uvs are each vertex's x and y (WorldUVGenerator.generateTopUV).
            void Lid(int a, int b, int c)
            {
                Add(a, px[a], py[a]);
                Add(b, px[b], py[b]);
                Add(c, px[c], py[c]);
            }

            // A wall's quad, as the two triangles (a, b, d) and (b, c, d) (three.js's f4). Each corner's uv is its x, or its y where the wall runs
            // along y, and 1 - z (WorldUVGenerator.generateSideWallUV).
            void Wall(int a, int b, int c, int d)
            {
                bool alongX = Math.Abs(py[a] - py[b]) < Math.Abs(px[a] - px[b]);
                double ua = alongX ? px[a] : py[a], ub = alongX ? px[b] : py[b];
                double uc = alongX ? px[c] : py[c], ud = alongX ? px[d] : py[d];
                double va = 1 - pz[a], vb = 1 - pz[b], vc = 1 - pz[c], vd = 1 - pz[d];
                Add(a, ua, va); Add(b, ub, vb); Add(d, ud, vd);
                Add(b, ub, vb); Add(c, uc, vc); Add(d, ud, vd);
            }

            // Lids first: the front one at layer 0, with each triangle's winding turned round, and the back one at the last layer.
            int backLayer = bands;   // steps + 2 * bevelSegments
            foreach (int[] f in faces) Lid(f[2], f[1], f[0]);
            foreach (int[] f in faces) Lid(f[0] + backLayer * n, f[1] + backLayer * n, f[2] + backLayer * n);

            // Then the walls, from the last point of the outline to the first, band by band from the front.
            for (int i = n - 1; i >= 0; i--)
            {
                int j = i, k = i - 1 < 0 ? n - 1 : i - 1;
                for (int s = 0; s < bands; s++)
                    Wall(j + n * s, k + n * s, k + n * (s + 1), j + n * (s + 1));
            }

            int count = pos.Count / 3;
            var g = new IndexedGeometry
            {
                Pos = new double[count * 3], Nrm = new double[count * 3], Uv = new double[count * 2], Indices = new int[count],
            };
            for (int k = 0; k < count * 3; k++) g.Pos[k] = F32(pos[k]);
            for (int k = 0; k < count * 2; k++) g.Uv[k] = F32(uv[k]);
            for (int k = 0; k < count; k++) g.Indices[k] = k;
            FlatNormals(g);
            return g;
        }

        // BufferGeometry.translate: each position moves by (tx, ty, tz), and each normal is renormalized (the normal matrix of a translation is
        // the identity, and applyNormalMatrix then normalizes). Both are stored as float32.
        public static void Translate(IndexedGeometry g, double tx, double ty, double tz)
        {
            double[] p = g.Pos;
            for (int k = 0; k < p.Length; k += 3)
            {
                p[k] = F32(p[k] + tx);
                p[k + 1] = F32(p[k + 1] + ty);
                p[k + 2] = F32(p[k + 2] + tz);
            }
            NormalizeAll(g.Nrm);
        }

        // BufferGeometry.computeVertexNormals, for a geometry with no index: each triangle's normal is (C - B) x (A - B), and each of its three
        // vertices takes it. Then every normal is normalized.
        static void FlatNormals(IndexedGeometry g)
        {
            double[] p = g.Pos, nrm = g.Nrm;
            for (int t = 0; t < p.Length / 9; t++)
            {
                int a = t * 9, b = a + 3, c = a + 6;   // the positions of the triangle's three vertices
                double cbx = p[c] - p[b], cby = p[c + 1] - p[b + 1], cbz = p[c + 2] - p[b + 2];
                double abx = p[a] - p[b], aby = p[a + 1] - p[b + 1], abz = p[a + 2] - p[b + 2];
                double nx = F32(cby * abz - cbz * aby), ny = F32(cbz * abx - cbx * abz), nz = F32(cbx * aby - cby * abx);
                for (int k = 0; k < 9; k += 3)
                {
                    nrm[a + k] = nx; nrm[a + k + 1] = ny; nrm[a + k + 2] = nz;
                }
            }
            NormalizeAll(nrm);
        }

        // Vector3.normalize for each normal: its components times 1 / length (or 1 / 1 for a zero length), each stored as float32.
        static void NormalizeAll(double[] nrm)
        {
            for (int k = 0; k < nrm.Length; k += 3)
            {
                double len = Math.Sqrt(nrm[k] * nrm[k] + nrm[k + 1] * nrm[k + 1] + nrm[k + 2] * nrm[k + 2]);
                if (len == 0 || double.IsNaN(len)) len = 1;
                double s = 1 / len;
                nrm[k] = F32(nrm[k] * s);
                nrm[k + 1] = F32(nrm[k + 1] * s);
                nrm[k + 2] = F32(nrm[k + 2] * s);
            }
        }

        // getBevelVec: the movement of an outline's point, per unit of bevel size. The point moves to where the two edges beside it, each offset
        // by one unit to the left (outside, for a clockwise outline), cross. That movement is not normalized while it is at most as long as the
        // diagonal of a unit square, so that a corner is not too sharp, and it is shortened beyond that, so that a sharp corner does not spike.
        static double[] BevelVec(double[] inPt, double[] inPrev, double[] inNext)
        {
            double vpx = inPt[0] - inPrev[0], vpy = inPt[1] - inPrev[1];
            double vnx = inNext[0] - inPt[0], vny = inNext[1] - inPt[1];
            double vplensq = vpx * vpx + vpy * vpy;
            double collinear0 = vpx * vny - vpy * vnx;
            if (Math.Abs(collinear0) <= JsEpsilon)
                throw new NotSupportedException("ExtrudeGeometry: collinear edges are not ported. The pointer's outline has none.");
            double vplen = Math.Sqrt(vplensq), vnlen = Math.Sqrt(vnx * vnx + vny * vny);
            double ppx = inPrev[0] - vpy / vplen, ppy = inPrev[1] + vpx / vplen;
            double pnx = inNext[0] - vny / vnlen, pny = inNext[1] + vnx / vnlen;
            double sf = ((pnx - ppx) * vny - (pny - ppy) * vnx) / collinear0;
            double tx = ppx + vpx * sf - inPt[0], ty = ppy + vpy * sf - inPt[1];
            double tlensq = tx * tx + ty * ty;
            if (tlensq <= 2) return new[] { tx, ty };
            double shrink = Math.Sqrt(tlensq / 2);
            return new[] { tx / shrink, ty / shrink };
        }

        // A value as a float32 holds it, read back as a double.
        static double F32(double x)
        {
            return (float)x;
        }

        // V8's sine and cosine (the same as the three.js build's Math.sin and Math.cos), as PlushBuilder's cylinders use.
        static double Sin(double a) { return WackyTown.Driving.JsMath.Sin(a); }
        static double Cos(double a) { return WackyTown.Driving.JsMath.Cos(a); }
    }
}
