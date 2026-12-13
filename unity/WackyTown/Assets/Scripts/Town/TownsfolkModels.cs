using System;
using WackyTown.Plush;

namespace WackyTown.Town
{
    // The townsfolk's plush bodies, from peds.js: the five species (SPECIES) and the doll they are all sewn from (dollBase).
    // Each Build adds the same balls, cones, cylinders and boxes as the JavaScript, in the same order and with the same styles,
    // so the triangles come out in the same order. Species numbers are Townsperson.Species: 0 bear, 1 bunny, 2 cat, 3 frog, 4 pig.
    public static class TownsfolkModels
    {
        // How many species there are (SPECIES.length).
        public const int Count = 5;

        // The species' names, as the JavaScript names them (SPECIES[i].name).
        public static string NameOf(int species)
        {
            switch (species)
            {
                case 0: return "bear";
                case 1: return "bunny";
                case 2: return "cat";
                case 3: return "frog";
                case 4: return "pig";
                default: throw new ArgumentOutOfRangeException("species");
            }
        }

        // peds.js SPECIES[i].build(b).
        public static void Build(int species, PlushBuilder b)
        {
            switch (species)
            {
                case 0: Bear(b); break;
                case 1: Bunny(b); break;
                case 2: Cat(b); break;
                case 3: Frog(b); break;
                case 4: Pig(b); break;
                default: throw new ArgumentOutOfRangeException("species");
            }
        }

        // peds.js vinyl(c): a plastic eye or nose.
        static PlushStyle Vinyl(string c)
        {
            return PlushStyle.Make(c, FabKind.Vinyl, PatKind.None, null, SeamKind.None);
        }

        // peds.js dollBase(b, skin, fab, shirtPat): the body, the arms and legs, the ears and the head, and the eyes. Returns the
        // plain fur (no seams), which the species use for their own parts.
        static PlushStyle DollBase(PlushBuilder b, string skin, int fab, bool shirtPat)
        {
            PlushStyle fur = PlushStyle.Make(skin, fab, PatKind.None, null, SeamKind.Stitched, 0.45);
            PlushStyle furPlain = PlushStyle.Make(skin, fab, PatKind.None, null, SeamKind.None, 0.45);
            PlushStyle shirt = PlushStyle.Make("#ffffff", FabKind.Fleece, shirtPat ? PatKind.Stripes : PatKind.None,
                shirtPat ? new double[] { 0.16, 1, 1, 1 } : new double[] { 0, 0, 0, 0 }, SeamKind.Stitched, 0.45, 1);
            b.Sphere(new SphereOpts { R = 0.42, Sy = 1.12, W = 12, H = 8, Gores = 6, Style = shirt, M = PlushMath.TRS(0, 0.66, 0) });
            foreach (int sx in new[] { -1, 1 })
            {
                b.Sphere(new SphereOpts { R = 0.15, Sz = 1.45, W = 8, H = 5, Style = furPlain, M = PlushMath.TRS(sx * 0.17, 0.11, 0.05) });
                b.Sphere(new SphereOpts { R = 0.12, Sy = 2.3, W = 8, H = 5, Style = shirt, M = PlushMath.TRS(sx * 0.43, 0.74, 0.02, 0, 0, sx * 0.45) });
                b.Sphere(new SphereOpts { R = 0.11, W = 6, H = 4, Style = furPlain, M = PlushMath.TRS(sx * 0.55, 0.5, 0.04) });
            }
            b.Sphere(new SphereOpts { R = 0.37, W = 12, H = 9, Gores = 6, Style = fur, M = PlushMath.TRS(0, 1.33, 0) });
            foreach (int sx in new[] { -1, 1 })
                b.Sphere(new SphereOpts { R = 0.062, Sz = 0.5, W = 6, H = 4, Style = Vinyl("#1c1a24"), M = PlushMath.TRS(sx * 0.13, 1.4, 0.335) });
            return furPlain;
        }

        // peds.js SPECIES: bear, skin #a0704a, terry.
        static void Bear(PlushBuilder b)
        {
            PlushStyle furPlain = DollBase(b, "#a0704a", FabKind.Terry, false);
            foreach (int sx in new[] { -1, 1 })
                b.Sphere(new SphereOpts { R = 0.13, Sz = 0.55, W = 8, H = 5, Style = furPlain, M = PlushMath.TRS(sx * 0.27, 1.62, -0.02) });
            b.Sphere(new SphereOpts { R = 0.15, Sz = 0.7, W = 8, H = 5, Style = PlushStyle.Make("#e8cfa8", FabKind.Felt, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(0, 1.26, 0.31) });
            b.Sphere(new SphereOpts { R = 0.055, W = 6, H = 4, Style = Vinyl("#1c1a24"), M = PlushMath.TRS(0, 1.3, 0.41) });
        }

        // peds.js SPECIES: bunny, skin #f4efe6, fleece, with the striped shirt.
        static void Bunny(PlushBuilder b)
        {
            PlushStyle furPlain = DollBase(b, "#f4efe6", FabKind.Fleece, true);
            foreach (int sx in new[] { -1, 1 })
            {
                b.Sphere(new SphereOpts { R = 0.095, Sy = 3.2, Sz = 0.6, W = 8, H = 6, Style = furPlain, M = PlushMath.TRS(sx * 0.13, 1.86, -0.02, 0, -0.1, sx * -0.18) });
                b.Sphere(new SphereOpts { R = 0.06, Sy = 3.0, Sz = 0.4, W = 6, H = 5, Style = PlushStyle.Make("#f7a1c4", FabKind.Felt, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(sx * 0.135, 1.86, 0.02, 0, -0.1, sx * -0.18) });
            }
            b.Sphere(new SphereOpts { R = 0.05, W = 6, H = 4, Style = Vinyl("#f08ca8"), M = PlushMath.TRS(0, 1.3, 0.36) });
        }

        // peds.js SPECIES: cat, skin #f2a541, felt. Cone ears, a pink nose and a stripy tail.
        static void Cat(PlushBuilder b)
        {
            PlushStyle furPlain = DollBase(b, "#f2a541", FabKind.Felt, false);
            foreach (int sx in new[] { -1, 1 })
                b.Geometry(PlushBuilder.Cylinder(0, 0.13, 0.26, 6, 1, false), furPlain, PlushMath.TRS(sx * 0.2, 1.68, 0, 0, 0, sx * -0.3), 1);
            b.Sphere(new SphereOpts { R = 0.05, W = 6, H = 4, Style = Vinyl("#f08ca8"), M = PlushMath.TRS(0, 1.3, 0.36) });
            // a stripy tail
            b.Sphere(new SphereOpts { R = 0.08, Sy = 3.2, W = 6, H = 5, Style = PlushStyle.Make("#f2a541", FabKind.Felt, PatKind.Stripes, new double[] { 0.08, 0.85, 0.5, 0.2 }, SeamKind.None), M = PlushMath.TRS(0, 0.62, -0.5, 0, -0.7) });
        }

        // peds.js SPECIES: frog, skin #7cc46e, felt. A red box for a mouth.
        static void Frog(PlushBuilder b)
        {
            PlushStyle furPlain = DollBase(b, "#7cc46e", FabKind.Felt, false);
            foreach (int sx in new[] { -1, 1 })
            {
                b.Sphere(new SphereOpts { R = 0.14, W = 8, H = 6, Style = furPlain, M = PlushMath.TRS(sx * 0.17, 1.62, 0.12) });
                b.Sphere(new SphereOpts { R = 0.07, Sz = 0.5, W = 6, H = 4, Style = Vinyl("#1c1a24"), M = PlushMath.TRS(sx * 0.17, 1.65, 0.25) });
            }
            b.Box(new BoxOpts { W = 0.36, H = 0.05, D = 0.05, R = 0.02, Puff = 0, Seg = 1, Style = PlushStyle.Make("#e84a5f", FabKind.Felt, PatKind.None, null, SeamKind.None), M = PlushMath.TRS(0, 1.24, 0.34) });
        }

        // peds.js SPECIES: pig, skin #f7b5c4, fleece, with the striped shirt. Cone ears and a button snout.
        static void Pig(PlushBuilder b)
        {
            PlushStyle furPlain = DollBase(b, "#f7b5c4", FabKind.Fleece, true);
            foreach (int sx in new[] { -1, 1 })
                b.Geometry(PlushBuilder.Cylinder(0, 0.11, 0.2, 5, 1, false), furPlain, PlushMath.TRS(sx * 0.22, 1.64, 0, 0, 0.3, sx * -0.5), 1);
            b.Cyl(new CylOpts
            {
                R = 0.12, H = 0.1, RR = 0.04, N = 10,
                Style = PlushStyle.Make("#f08ca8", FabKind.Fleece, PatKind.None, null, SeamKind.None),
                Cap = PlushStyle.Make("#f08ca8", FabKind.Vinyl, PatKind.Button, new double[] { 0.03, 0.018, 0.08, 0 }, SeamKind.None),
                M = PlushMath.TRS(0, 1.27, 0.36, 0, Math.PI / 2),
            });
        }
    }
}
