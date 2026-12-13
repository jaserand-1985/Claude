using System;
using System.Collections.Generic;
using WackyTown.Plush;

namespace WackyTown.Tracks
{
    // The cotton-reel pillars that hold the road up, and the finish cushion at its end. Ported from buildRoad, reel(),
    // roadBelow() and the cushion in stuntpark.js. Everything is in the game's frame, as RoadMesh is, and the Unity view
    // mirrors it (PlushMesh.MirrorZ). The fabric textures are not ported, so each part is one flat colour.
    public sealed class RoadDecor
    {
        // One reel: the sample it stands under, its footing (x, z), its top, its thread colour, and the size of its mesh.
        public sealed class Reel
        {
            public int Sample;
            public double X, Z, Top;
            public string Thread;
            public int Vertices, Triangles;
        }

        public readonly List<Reel> Reels = new List<Reel>();
        public readonly PlushBuilder ReelBuilder = new PlushBuilder();    // every reel, in one builder
        public readonly PlushBuilder CushionBuilder = new PlushBuilder(); // the finish cushion

        RoadDecor()
        {
        }

        // The pillars and the cushion for one track. The pieces with deco "buttons" hold up their own road, so they get no
        // pillars (noPillars in buildRoad).
        public static RoadDecor Build(TrackPath tr, TrackData def, StuntPalette pal)
        {
            var decor = new RoadDecor();
            var noPillars = new HashSet<int>();
            for (int p = 0; p < def.pieces.Length; p++)
                if (def.pieces[p].deco == "buttons") noPillars.Add(p);

            // The game's chunks cover samples 0 to Count - 2 in order, and the reels draw their thread colours from one RNG
            // seeded 7, so the reels must be visited in that order.
            var rng = new SeededRandom(7);
            for (int i = 0; i < tr.Count - 1; i++)
            {
                if (i % 34 != 17 || (tr.Flags[i] & TrackFlags.Surf) == 0 || (tr.Flags[i] & TrackFlags.Loop) != 0
                    || tr.N[i * 3 + 1] < 0.85 || noPillars.Contains(tr.Piece[i]))
                    continue;
                double x = tr.P[i * 3], z = tr.P[i * 3 + 2];
                double top = tr.P[i * 3 + 1] - RoadMesh.Thickness * tr.N[i * 3 + 1] - 0.15;
                if (top < 3 || RoadBelow(tr, i, x, z, top)) continue;

                string thread = rng.Pick(pal.Thread);
                int v0 = decor.ReelBuilder.VCount, t0 = decor.ReelBuilder.Idx.Count;
                AddReel(decor.ReelBuilder, x, z, top, thread);
                decor.Reels.Add(new Reel
                {
                    Sample = i,
                    X = x,
                    Z = z,
                    Top = top,
                    Thread = thread,
                    Vertices = decor.ReelBuilder.VCount - v0,
                    Triangles = (decor.ReelBuilder.Idx.Count - t0) / 3,
                });
            }

            decor.AddCushion(tr, pal);
            return decor;
        }

        // A giant cotton reel holding the road up (reel() in stuntpark.js): a thread-coloured core between two wooden flanges.
        public static void AddReel(PlushBuilder b, double x, double z, double top, string thread)
        {
            PlushStyle wood = PlushStyle.Make("#d9b48f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
            PlushStyle yarn = PlushStyle.Make(thread, FabKind.Knit, PatKind.None, null, SeamKind.None, 0.6);
            double H = top;
            b.Cyl(new CylOpts { R = 1.15, H = H - 1, RR = 0.1, N = 14, Style = yarn, NoCap = true, M = PlushMath.TRS(x, H / 2, z) });
            b.Cyl(new CylOpts { R = 2.0, H = 0.55, RR = 0.18, N = 16, Style = wood, CapBottom = wood, M = PlushMath.TRS(x, 0.28, z) });
            b.Cyl(new CylOpts { R = 2.0, H = 0.55, RR = 0.18, N = 16, Style = wood, CapBottom = wood, M = PlushMath.TRS(x, H - 0.28, z) });
        }

        // The finish cushion: a fat, puffed box across the road at its last sample, on the road's frame and lifted 1.6 m.
        void AddCushion(TrackPath tr, StuntPalette pal)
        {
            int n = tr.Count;
            double hw = tr.Hw[n - 1] + RoadMesh.Shoulder;
            double[] rail2 = PlushMath.LinearFromHex(pal.Rail2);
            PlushStyle style = PlushStyle.Make(pal.Rail, FabKind.Fleece, PatKind.Stripes,
                new[] { 1.4, rail2[0], rail2[1], rail2[2] }, SeamKind.Stitched);
            CushionBuilder.Box(new BoxOpts
            {
                W = 2 * hw,
                H = 3.2,
                D = 2.4,
                R = 1,
                Puff = 0.5,
                Seg = 1.5,
                Style = style,
                M = FrameMatrix(tr, n - 2, 0, 1.6),
            });
        }

        // roadBelow() in stuntpark.js: is there road (other than near sample i) under the point (x, z) and below height top?
        static bool RoadBelow(TrackPath tr, int i, double x, double z, double top)
        {
            for (int j = 0; j < tr.Count; j += 2)
            {
                if (Math.Abs(j - i) < 40 || tr.P[j * 3 + 1] > top + 1) continue;
                double r = tr.Hw[j] + RoadMesh.Shoulder + 3;
                double dx = tr.P[j * 3] - x, dz = tr.P[j * 3 + 2] - z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        // three.js's frameMatrix(tr, s, d, h) at sample k: the basis B (across), N (up) and T (along) as the columns, and the
        // origin P + B d + N h, as one column-major matrix of 16 numbers.
        static double[] FrameMatrix(TrackPath tr, int k, double d, double h)
        {
            int o = k * 3;
            return new double[]
            {
                tr.B[o], tr.B[o + 1], tr.B[o + 2], 0,
                tr.N[o], tr.N[o + 1], tr.N[o + 2], 0,
                tr.T[o], tr.T[o + 1], tr.T[o + 2], 0,
                tr.P[o] + tr.B[o] * d + tr.N[o] * h,
                tr.P[o + 1] + tr.B[o + 1] * d + tr.N[o + 1] * h,
                tr.P[o + 2] + tr.B[o + 2] * d + tr.N[o + 2] * h,
                1,
            };
        }
    }
}
