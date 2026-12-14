using System;
using System.Collections.Generic;

namespace WackyTown.Plush
{
    // The town race's and the joyride's marks as models (modes.js buildGate, buildBalloon, buildArrow and buildButton). Plain geometry with no Unity in it, so that the harness
    // can print them for diff against the three.js builders (TrackCheck --race-models, tools/town/dump_race_models_js.mjs).
    // The pointer's bevelled extrusion is ExtrudeGeometry's, as modes.js's is (ExtrudeGeometry.cs).
    public static class RaceModels
    {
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

        public const string ArrowColour = "#ffad1f";
        public const string Ink = "#2a2d43";   // the dark of the menus' lettering, for the pointer's edge

        // modes.js buildArrow: the pointer, an arrow in the ground's plane with its head along +z, extruded with a bevel. Its outline is the one
        // ExtrudeGeometry has once it has reversed the shape (clockwise, without the repeated end point), and its triangles are the ones
        // ShapeUtils.triangulateShape gives for that outline (indices into it). Then the extrusion moves back 0.16 along z and lies flat.
        // The colour is modes.js's orange, or the ink for the edge drawn round it.
        public static PlushBuilder Arrow(string colour = ArrowColour)
        {
            var b = new PlushBuilder();
            PlushStyle felt = PlushStyle.Make(colour, FabKind.Felt, PatKind.None, null, SeamKind.None, 0.6);
            double[][] outline =
            {
                new[] { -0.34, -0.9 }, new[] { -0.34, 0.15 }, new[] { -0.85, 0.15 }, new[] { 0, 1.1 },
                new[] { 0.85, 0.15 }, new[] { 0.34, 0.15 }, new[] { 0.34, -0.9 },
            };
            int[][] faces =
            {
                new[] { 1, 0, 6 }, new[] { 5, 4, 3 }, new[] { 3, 2, 1 }, new[] { 1, 6, 5 }, new[] { 5, 3, 1 },
            };
            IndexedGeometry g = ExtrudeGeometry.Make(outline, faces, new ExtrudeGeometry.Options
            {
                Depth = 0.32, BevelThickness = 0.12, BevelSize = 0.1, BevelSegments = 2, Steps = 1,
            });
            ExtrudeGeometry.Translate(g, 0, 0, -0.16);
            // lie flat, pointing along +z
            b.Geometry(g, felt, PlushMath.TRS(0, 0, 0, 0, Math.PI / 2), 1);
            return b;
        }

        // modes.js buildButton: a golden button, a disc of vinyl with the button's pattern on both faces. It stands upright (its axis along z), so
        // that it turns about the vertical as it spins.
        public static PlushBuilder Button()
        {
            var b = new PlushBuilder();
            PlushStyle rim = PlushStyle.Make("#ffc928", FabKind.Vinyl, PatKind.None, null, SeamKind.None);
            PlushStyle face = PlushStyle.Make("#ffc928", FabKind.Vinyl, PatKind.Button, new double[] { 0.26, 0.13, 0.95, 0 }, SeamKind.None);
            b.Cyl(new CylOpts
            {
                R = 1.25, H = 0.34, RR = 0.15, N = 20, Style = rim, Cap = face, CapBottom = face, M = PlushMath.TRS(0, 0, 0, 0, Math.PI / 2),
            });
            return b;
        }

        // WorldMarks.setButtons: a golden button not yet found is over its place, bobbing, and it turns about the vertical, at time t.
        public static double[] ButtonPlace(double x, double y, double z, double t)
        {
            return PlushMath.TRS(x, y + Math.Sin(t * 2 + x) * 0.25, z, t * 1.6 + z);
        }
    }
}
