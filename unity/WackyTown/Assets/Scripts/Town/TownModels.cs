using System;
using System.Collections.Generic;
using WackyTown.Plush;

namespace WackyTown.Town
{
    // One instanced model of plushchunks.js's buildModels: its name and its geometry, with the tints its vertices carry.
    public sealed class TownModel
    {
        public string Name;
        public PlushBuilder Geometry;
    }

    // plushchunks.js's buildModels: the shapes drawn by instancing. Each stands at the origin, with y the height above the
    // pavement, except the traffic light, whose y is the world's height (the pavement is at CURB).
    public static class TownModels
    {
        public const double PomTrunkH = 3.9;   // POM_TRUNK_H: the pompom trunk model's height; each copy is scaled to its own

        // The models, in buildModels' order.
        public static List<TownModel> Build()
        {
            const double curb = TownLayout.CURB;
            var list = new List<TownModel>();

            PlushStyle trunk = PlushStyle.Make("#8a5a3c", FabKind.Cord, PatKind.None, null, SeamKind.Crease, 1, 2);

            var pomTrunk = new PlushBuilder();
            pomTrunk.Cyl(new CylOpts { R = 0.38, H = PomTrunkH, RR = 0.12, N = 7, Style = trunk, M = PlushMath.TRS(0, PomTrunkH / 2, 0) });
            list.Add(new TownModel { Name = "pomTrunk", Geometry = pomTrunk });

            var canopy = new PlushBuilder();
            canopy.Sphere(new SphereOpts { R = 1, W = 11, H = 7, Style = PlushStyle.Make("#ffffff", FabKind.Terry, PatKind.None, null, SeamKind.None, 0.75, 3) });
            canopy.Wind(0,-1.45,2.45,.23);
            list.Add(new TownModel { Name = "canopy", Geometry = canopy });

            var canopyTop = new PlushBuilder();
            canopyTop.Sphere(new SphereOpts { R = 1, W = 8, H = 5, Style = PlushStyle.Make("#ffffff", FabKind.Terry, PatKind.None, null, SeamKind.None, 0.75, 3) });
            canopyTop.Wind(0,-1.45,2.45,.23);
            list.Add(new TownModel { Name = "canopyTop", Geometry = canopyTop });

            var apple = new PlushBuilder();
            apple.Sphere(new SphereOpts { R = 0.24, W = 5, H = 3, Style = PlushStyle.Make("#ffffff", FabKind.Felt, PatKind.None, null, SeamKind.None, 1, 3) });
            apple.Wind(0,-1.45,2.45,.23);
            list.Add(new TownModel { Name = "apple", Geometry = apple });

            var pineBase = new PlushBuilder();
            pineBase.Cyl(new CylOpts { R = 0.35, H = 1.6, RR = 0.1, N = 8, Style = trunk, M = PlushMath.TRS(0, 0.8, 0) });
            pineBase.Sphere(new SphereOpts
            {
                R = 0.35, W = 8, H = 5,
                Style = PlushStyle.Make("#f2c14e", FabKind.Terry, PatKind.None, null, SeamKind.None, 1, 2),
                M = PlushMath.TRS(0, 1.5 + 3 * 1.5 + 0.6, 0),
            });
            list.Add(new TownModel { Name = "pineBase", Geometry = pineBase });

            var pineLayer = new PlushBuilder();
            pineLayer.Sphere(new SphereOpts { R = 1, Sy = 0.75, W = 9, H = 5, TopOnly = false, Style = PlushStyle.Make("#ffffff", FabKind.Knit, PatKind.None, null, SeamKind.None, 0.7, 3) });
            pineLayer.Wind(0,-1.45,2.45,.23);
            list.Add(new TownModel { Name = "pineLayer", Geometry = pineLayer });

            // the traffic light: its contact darkening is baked, so its ground is the pavement
            var signal = new PlushBuilder { GroundY = curb };
            PlushStyle pole = PlushStyle.Make("#3a3f55", FabKind.Cord, PatKind.None, null, SeamKind.None);
            signal.Cyl(new CylOpts { R = 0.18, H = 4.6, RR = 0.06, N = 8, Style = pole, M = PlushMath.TRS(0, curb + 2.3, 0) });
            signal.Box(new BoxOpts
            {
                W = 1.0, H = 2.4, D = 1.0, R = 0.25, Puff = 0.08, Seg = 2,
                Style = PlushStyle.Make("#f2c14e", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(0, curb + 5.4, 0),
            });
            // the bulbs: east-west traffic looks at the +x and -x faces, north-south at +z and -z
            double[][] faces = { new double[] { 1, 0, 0 }, new double[] { -1, 0, 0 }, new double[] { 0, 1, 1 }, new double[] { 0, -1, 1 } };
            foreach (double[] face in faces)
            {
                double fx = face[0], fz = face[1], axis = face[2];
                for (int k = 0; k < 3; k++)
                {
                    double y = curb + 6.15 - k * 0.72;
                    double[] m = PlushMath.TRS(fx * 0.52, y, fz * 0.52, Math.Atan2(fx, fz), Math.PI / 2);
                    PlushStyle bulb = PlushStyle.Make("#ffffff", FabKind.Vinyl, PatKind.Signal, new double[] { axis, k, 0, 0 }, SeamKind.None);
                    signal.Cyl(new CylOpts { R = 0.26, H = 0.12, RR = 0, N = 8, Style = bulb, Cap = bulb, M = m });
                }
            }
            list.Add(new TownModel { Name = "signal", Geometry = signal });

            return list;
        }
    }
}
