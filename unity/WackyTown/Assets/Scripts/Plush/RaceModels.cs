using System;
using System.Collections.Generic;

namespace WackyTown.Plush
{
    // The town race's marks as models (modes.js buildGate, buildBalloon and buildArrow). Plain geometry with no Unity in it, so that the harness
    // can print them for diff against the three.js builders (TrackCheck --race-models, tools/town/dump_race_models_js.mjs).
    //
    // Not the same as modes.js: the arrow's outline is the same, but its extrusion has no bevel, so its faces are flat. The arrow has no dump.
    public static class RaceModels
    {
        const double ArrowHalfDepth = 0.16;   // half the arrow's thickness (buildArrow's depth of 0.32)

        // Indices of the gates' words in SHOP_NAMES (fabric.js): a sign's pattern is its index in that list. buildGate('CHECKPOINT') is 40,
        // buildGate('FINISH', true) is 41 and buildGate('START', true) is 42.
        public const int CheckpointSign = 40;
        public const int FinishSign = 41;
        public const int StartSign = 42;

        // modes.js buildGate: two canes, each with a ball on top, a sign across the top, and the bunting. The finish and start gates are dark,
        // with a checked board and a red bar. signIndex is the word's index in SHOP_NAMES (the constants above).
        public static PlushBuilder Gate(int signIndex, bool finish)
        {
            var b = new PlushBuilder();
            double[] cream = PlushMath.LinearFromHex("#fff6e0");
            PlushStyle cane = PlushStyle.Make(finish ? "#2a2d43" : "#e84a5f", FabKind.Felt, PatKind.Stripes,
                new[] { 0.5, cream[0], cream[1], cream[2] }, SeamKind.None);
            PlushStyle ball = PlushStyle.Make("#f2c14e", FabKind.Terry, PatKind.None, null, SeamKind.None);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cyl(new CylOpts { R = 0.32, H = 8.2, RR = 0.1, N = 10, Style = cane, M = PlushMath.TRS(side * 7.1, 4.1, 0) });
                b.Sphere(new SphereOpts { R = 0.62, W = 10, H = 7, Style = ball, M = PlushMath.TRS(side * 7.1, 8.45, 0) });
            }

            PlushStyle sign = PlushStyle.Make("#3d7fd9", FabKind.Felt, PatKind.Sign, new double[] { signIndex, 0, 0, 0 }, SeamKind.None);
            PlushStyle face = finish
                ? PlushStyle.Make("#ffffff", FabKind.Felt, PatKind.Checker, new double[] { 0.7, 0, 0, 0 }, SeamKind.Stitched)
                : sign;
            PlushStyle board = PlushStyle.Make(finish ? "#2a2d43" : "#3d7fd9", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
            b.Box(new BoxOpts
            {
                W = 13.4, H = 1.7, D = 0.4, R = 0.3, Puff = 0.12, Seg = 2, Style = board,
                Faces = new Dictionary<string, PlushStyle> { { "pz", face }, { "nz", face } },
                M = PlushMath.TRS(0, 7.4, 0),
            });
            if (finish)
            {
                PlushStyle red = PlushStyle.Make("#e84a5f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
                b.Box(new BoxOpts
                {
                    W = 6, H = 1.3, D = 0.5, R = 0.25, Puff = 0.1, Seg = 2, Style = red,
                    Faces = new Dictionary<string, PlushStyle> { { "pz", sign }, { "nz", sign } },
                    M = PlushMath.TRS(0, 8.9, 0),
                });
            }

            // the bunting: thirteen little cones, sagging between the canes
            string[] colours = { "#e84a5f", "#f2c14e", "#2a9d8f", "#7fc8f0", "#f7a1c4", "#90be6d" };
            for (int k = 0; k < 13; k++)
            {
                double x = -6.3 + k * 1.05, u = x / 6.6, sag = 0.45 * (1 - u * u);
                PlushStyle flag = PlushStyle.Make(colours[k % colours.Length], FabKind.Felt, PatKind.None, null, SeamKind.None);
                b.Geometry(PlushBuilder.Cylinder(0, 0.34, 0.75, 3, 1, false), flag, PlushMath.TRS(x, 6.05 - sag, 0, 0, Math.PI), 1);
            }
            b.Cyl(new CylOpts
            {
                R = 0.03, H = 13.4, RR = 0, N = 4,
                Style = PlushStyle.Make("#fff6e0", FabKind.Knit, PatKind.None, null, SeamKind.None),
                M = PlushMath.TRS(0, 6.45, 0, 0, 0, Math.PI / 2),
            });
            return b;
        }

        // modes.js buildBalloon: a satin ball with eight gores, its cone at the bottom, and its string. The ball and the cone are tinted, so that
        // the instance colour (yellow or white) goes on them as it does in modes.js; the string is cream.
        public static PlushBuilder Balloon()
        {
            var b = new PlushBuilder();
            PlushStyle satin = PlushStyle.Make("#ffffff", FabKind.Satin, PatKind.None, null, SeamKind.Stitched, 1, 1);
            b.Sphere(new SphereOpts { R = 2.4, Sy = 1.15, W = 16, H = 12, Gores = 8, Style = satin, M = PlushMath.TRS(0, 0, 0) });
            b.Geometry(PlushBuilder.Cylinder(0, 0.4, 0.7, 8, 1, false), PlushStyle.Make("#ffffff", FabKind.Satin, PatKind.None, null, SeamKind.None, 1, 1),
                       PlushMath.TRS(0, -2.85, 0, 0, Math.PI), 1);
            b.Cyl(new CylOpts
            {
                R = 0.04, H = 17, RR = 0, N = 4,
                Style = PlushStyle.Make("#fff6e0", FabKind.Knit, PatKind.None, null, SeamKind.None),
                M = PlushMath.TRS(0, -11.7, 0),
            });
            return b;
        }

        // modes.js buildArrow: a flat arrow in the ground's plane, with its head along +z. Its outline is the same as modes.js's, and its
        // faces are flat (no bevel).
        public static PlushBuilder Arrow()
        {
            var b = new PlushBuilder();
            PlushStyle felt = PlushStyle.Make("#ffad1f", FabKind.Felt, PatKind.None, null, SeamKind.None, 0.6);
            double[][] outline =
            {
                new[] { -0.34, -0.9 }, new[] { 0.34, -0.9 }, new[] { 0.34, 0.15 }, new[] { 0.85, 0.15 },
                new[] { 0, 1.1 }, new[] { -0.85, 0.15 }, new[] { -0.34, 0.15 },
            };
            foreach (double side in new[] { 1.0, -1.0 })
            {
                double h = side * ArrowHalfDepth;
                double[] up = { 0, side, 0 };
                // the shaft and the head are each a flat piece of the cap (the head's base runs across the shaft's top)
                Face(b, felt, new[] { P(-0.34, h, -0.9), P(0.34, h, -0.9), P(0.34, h, 0.15), P(-0.34, h, 0.15) }, up);
                Face(b, felt, new[] { P(-0.85, h, 0.15), P(0.85, h, 0.15), P(0, h, 1.1), P(0, h, 1.1) }, up);
            }
            for (int k = 0; k < outline.Length; k++)
            {
                double[] a = outline[k], c = outline[(k + 1) % outline.Length];
                double dx = c[0] - a[0], ds = c[1] - a[1];
                double[] outward = { ds, 0, -dx };   // the outline runs counter-clockwise, so its outside is to the right of each edge
                Face(b, felt, new[] { P(a[0], ArrowHalfDepth, a[1]), P(c[0], ArrowHalfDepth, c[1]), P(c[0], -ArrowHalfDepth, c[1]),
                                      P(a[0], -ArrowHalfDepth, a[1]) }, outward);
            }
            return b;
        }

        static double[] P(double x, double y, double z)
        {
            return new[] { x, y, z };
        }

        // One flat face, with its front (counter-clockwise from the front) turned to the outward direction.
        static void Face(PlushBuilder b, PlushStyle style, double[][] corners, double[] outward)
        {
            double[] a = corners[0], p = corners[1], q = corners[2];
            double ux = p[0] - a[0], uy = p[1] - a[1], uz = p[2] - a[2];
            double vx = q[0] - a[0], vy = q[1] - a[1], vz = q[2] - a[2];
            double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
            if (nx * outward[0] + ny * outward[1] + nz * outward[2] < 0)
            {
                corners = new[] { corners[0], corners[3], corners[2], corners[1] };
            }
            b.Quad(new QuadOpts { Pts = corners, Style = style });
        }
    }
}
