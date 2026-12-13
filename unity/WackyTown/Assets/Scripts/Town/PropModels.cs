using System;
using System.Collections.Generic;
using WackyTown.Driving;
using WackyTown.Plush;

namespace WackyTown.Town
{
    // What a kind of prop is like (props.js PROP_TYPES): its radius, its mass, the points it is worth, and whether it sprays.
    public sealed class PropKind
    {
        public double R, Mass;
        public int Pts;
        public bool Spray;
    }

    // The breakable street furniture of props.js: the kinds and their models. Each Build adds the same parts as the JavaScript build(b),
    // in the same order and with the same styles.
    public static class PropModels
    {
        // PROP_TYPES[type]: the radius, mass, points and spray of a kind.
        public static PropKind Info(string type)
        {
            switch (type)
            {
                case "lamp": return new PropKind { R = 0.35, Mass = 0.45, Pts = 10 };
                case "hydrant": return new PropKind { R = 0.35, Mass = 0.3, Pts = 15, Spray = true };
                case "mailbox": return new PropKind { R = 0.35, Mass = 0.25, Pts = 10 };
                case "bin": return new PropKind { R = 0.4, Mass = 0.3, Pts = 10 };
                case "news": return new PropKind { R = 0.45, Mass = 0.3, Pts = 10 };
                case "bench": return new PropKind { R = 0.9, Mass = 0.6, Pts = 15 };
                case "fence": return new PropKind { R = 0.6, Mass = 0.15, Pts = 3 };
                case "rail": return new PropKind { R = 0.6, Mass = 0.2, Pts = 3 };
                case "planter": return new PropKind { R = 0.7, Mass = 0.5, Pts = 8 };
                case "flower": return new PropKind { R = 0.6, Mass = 0.1, Pts = 2 };
                case "cone": return new PropKind { R = 0.35, Mass = 0.08, Pts = 4 };
                default: throw new ArgumentOutOfRangeException("type", "no prop called " + type);
            }
        }

        // PROP_TYPES[type].build(b).
        public static void Build(string type, PlushBuilder b)
        {
            switch (type)
            {
                case "lamp": Lamp(b); break;
                case "hydrant": Hydrant(b); break;
                case "mailbox": Mailbox(b); break;
                case "bin": Bin(b); break;
                case "news": News(b); break;
                case "bench": Bench(b); break;
                case "fence": Fence(b); break;
                case "rail": Rail(b); break;
                case "planter": Planter(b); break;
                case "flower": Flower(b); break;
                case "cone": Cone(b); break;
                default: throw new ArgumentOutOfRangeException("type", "no prop called " + type);
            }
        }

        // props.js felt(c, o): felt, stitched unless the seam is given.
        static PlushStyle Felt(string colour, int seam = SeamKind.Stitched)
        {
            return PlushStyle.Make(colour, FabKind.Felt, PatKind.None, null, seam);
        }

        static void Lamp(PlushBuilder b)
        {
            b.Cyl(new CylOpts { R = 0.16, H = 5.2, RR = 0.06, N = 8, Style = PlushStyle.Make("#3a3f55", FabKind.Cord, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(0, 2.6, 0) });
            b.Cyl(new CylOpts { R = 0.32, H = 0.4, RR = 0.15, N = 8, Style = Felt("#3a3f55"), M = PlushMath.TRS(0, 0.2, 0) });
            b.Sphere(new SphereOpts { R = 0.55, W = 10, H = 7, Style = PlushStyle.Make("#fff4cf", FabKind.Fleece, PatKind.Lamp, new double[] { 0.05, 2.2, 0, 0 }, SeamKind.None), M = PlushMath.TRS(0, 5.5, 0) });
            b.Sphere(new SphereOpts { R = 0.62, Sy = 0.45, W = 10, H = 4, TopOnly = true, Style = Felt("#3a3f55"), M = PlushMath.TRS(0, 5.75, 0) });
        }

        static void Hydrant(PlushBuilder b)
        {
            b.Cyl(new CylOpts { R = 0.3, H = 0.9, RR = 0.12, N = 10, Style = Felt("#e84a5f"), M = PlushMath.TRS(0, 0.45, 0) });
            b.Sphere(new SphereOpts { R = 0.31, W = 10, H = 5, TopOnly = true, Style = Felt("#e84a5f"), M = PlushMath.TRS(0, 0.9, 0) });
            b.Cyl(new CylOpts { R = 0.12, H = 0.85, RR = 0.05, N = 6, Style = Felt("#f2c14e"), M = PlushMath.TRS(0, 0.62, 0, 0, 0, Math.PI / 2) });
        }

        static void Mailbox(PlushBuilder b)
        {
            b.Cyl(new CylOpts { R = 0.08, H = 1.0, RR = 0, N = 6, Style = PlushStyle.Make("#6d4c41", FabKind.Cord, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(0, 0.5, 0) });
            b.Box(new BoxOpts { W = 0.5, H = 0.45, D = 0.8, R = 0.2, Puff = 0.04, Seg = 1, Style = Felt("#3d7fd9"), M = PlushMath.TRS(0, 1.2, 0) });
            b.Box(new BoxOpts { W = 0.05, H = 0.3, D = 0.08, R = 0.02, Puff = 0, Seg = 1, Style = Felt("#e84a5f", SeamKind.None), M = PlushMath.TRS(0.28, 1.45, -0.2) });
        }

        static void Bin(PlushBuilder b)
        {
            b.Cyl(new CylOpts { R = 0.4, H = 1.0, RR = 0.12, N = 10, SeamAround = true, Style = PlushStyle.Make("#4caf6d", FabKind.Knit, PatKind.None, null, SeamKind.Stitched), M = PlushMath.TRS(0, 0.5, 0) });
            b.Sphere(new SphereOpts { R = 0.44, Sy = 0.35, W = 10, H = 4, TopOnly = true, Style = Felt("#3a8a55"), M = PlushMath.TRS(0, 1.0, 0) });
        }

        static void News(PlushBuilder b)
        {
            b.Box(new BoxOpts
            {
                W = 0.7, H = 1.1, D = 0.6, R = 0.15, Puff = 0.04, Seg = 1, Style = Felt("#f2c14e"),
                Faces = new Dictionary<string, PlushStyle>
                {
                    { "pz", PlushStyle.Make("#f2c14e", FabKind.Felt, PatKind.CarWin, new double[] { 0.1, 0.45, 0.12, 0.08 }, SeamKind.Stitched) },
                },
                M = PlushMath.TRS(0, 0.55, 0),
            });
        }

        static void Bench(PlushBuilder b)
        {
            foreach (double z in new double[] { -0.2, 0.15 })
            {
                b.Box(new BoxOpts { W = 2.0, H = 0.12, D = 0.3, R = 0.05, Puff = 0.02, Seg = 1, Style = PlushStyle.Make("#c98b5e", FabKind.Cord, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(0, 0.5, z) });
            }
            b.Box(new BoxOpts { W = 2.0, H = 0.45, D = 0.1, R = 0.04, Puff = 0.02, Seg = 1, Style = PlushStyle.Make("#c98b5e", FabKind.Cord, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(0, 0.85, -0.32) });
            foreach (double x in new double[] { -0.85, 0.85 })
            {
                b.Box(new BoxOpts { W = 0.12, H = 0.5, D = 0.5, R = 0.04, Puff = 0, Seg = 1, Style = Felt("#3a3f55"), M = PlushMath.TRS(x, 0.25, 0) });
            }
        }

        static void Fence(PlushBuilder b)
        {
            foreach (double x in new double[] { -0.65, 0, 0.65 })
            {
                b.Box(new BoxOpts { W = 0.24, H = 1.0, D = 0.1, R = 0.05, Puff = 0, Seg = 1, Style = Felt("#fffaf0", SeamKind.None), M = PlushMath.TRS(x, 0.5, 0) });
                b.Sphere(new SphereOpts { R = 0.13, W = 5, H = 3, TopOnly = true, Style = Felt("#fffaf0", SeamKind.None), M = PlushMath.TRS(x, 1.0, 0) });
            }
            b.Box(new BoxOpts { W = 2.0, H = 0.12, D = 0.08, R = 0.03, Puff = 0, Seg = 2, Style = Felt("#fffaf0", SeamKind.None), M = PlushMath.TRS(0, 0.7, -0.08) });
        }

        static void Rail(PlushBuilder b)
        {
            b.Cyl(new CylOpts { R = 0.09, H = 1.1, RR = 0.03, N = 6, Style = Felt("#2a9d8f", SeamKind.None), M = PlushMath.TRS(-0.9, 0.55, 0) });
            b.Box(new BoxOpts { W = 2.2, H = 0.14, D = 0.14, R = 0.06, Puff = 0, Seg = 2, Style = Felt("#f2c14e", SeamKind.None), M = PlushMath.TRS(0, 1.05, 0) });
            b.Box(new BoxOpts { W = 2.2, H = 0.1, D = 0.1, R = 0.04, Puff = 0, Seg = 2, Style = Felt("#f2c14e", SeamKind.None), M = PlushMath.TRS(0, 0.6, 0) });
        }

        static void Planter(PlushBuilder b)
        {
            b.Cyl(new CylOpts { R = 0.75, H = 0.6, RR = 0.2, N = 12, Style = PlushStyle.Make("#c96a4a", FabKind.Felt, PatKind.Bricks, new double[] { 0.45, 0.22, 0.2, 0 }, SeamKind.None), M = PlushMath.TRS(0, 0.3, 0) });
            string[] petals = { "#f7a1c4", "#ffd166", "#e84a5f", "#b39ddb", "#fff3dc" };
            for (int k = 0; k < 5; k++)
            {
                double a = k * 1.256;
                b.Sphere(new SphereOpts { R = 0.28, W = 6, H = 4, Style = PlushStyle.Make(petals[k], FabKind.Terry, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(JsMath.Cos(a) * 0.4, 0.78, JsMath.Sin(a) * 0.4) });
            }
        }

        static void Flower(PlushBuilder b)
        {
            string[] heads = { "#f7a1c4", "#ffd166", "#e84a5f", "#b39ddb", "#fff3dc", "#7fc8f0" };
            for (int k = 0; k < 6; k++)
            {
                double a = k * 1.05;
                b.Cyl(new CylOpts { R = 0.03, H = 0.6, RR = 0, N = 4, Style = Felt("#3f8f5a", SeamKind.None), M = PlushMath.TRS(JsMath.Cos(a) * 0.45, 0.3, JsMath.Sin(a) * 0.45) });
                b.Sphere(new SphereOpts { R = 0.2, W = 6, H = 4, Style = PlushStyle.Make(heads[k], FabKind.Terry, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(JsMath.Cos(a) * 0.45, 0.65, JsMath.Sin(a) * 0.45) });
            }
        }

        static void Cone(PlushBuilder b)
        {
            double[] cream = PlushMath.LinearFromHex("#fff3dc");
            // a cone with no base (ConeGeometry with openEnded true), its stripes parameters from the JavaScript
            b.Geometry(PlushBuilder.Cylinder(0, 0.32, 0.9, 10, 1, true),
                PlushStyle.Make("#ff8a3d", FabKind.Felt, PatKind.Stripes, new double[] { 0.12, cream[0], cream[1], cream[2] }, SeamKind.None),
                PlushMath.TRS(0, 0.5, 0), 2);
            b.Box(new BoxOpts { W = 0.7, H = 0.08, D = 0.7, R = 0.03, Puff = 0, Seg = 1, Style = Felt("#ff8a3d", SeamKind.None), M = PlushMath.TRS(0, 0.04, 0) });
        }
    }
}
