using System;
using System.Collections.Generic;
using WackyTown.Plush;

namespace WackyTown.Town
{
    // One copy of an instanced model (plushchunks.js's piece): the model's name, its matrix (sixteen elements, column by column,
    // as float32 values) and its instance colour (linear RGB), or null where the model has none.
    public sealed class TownPiece
    {
        public string Model;
        public double[] M;
        public double[] C;
    }

    // A felt apple or blossom on a pompom tree: where it hangs, and its colour as a hex string.
    public sealed class TownApple
    {
        public double X, Y, Z;
        public string Colour;
    }

    // plushchunks.js's Pieces: the copies that a tree or a traffic light adds to its chunk while the town is built. The far
    // detail of the same shapes is sewn into the chunk by TownBuilder; these copies are drawn by instancing, model by model.
    public static class TownPieces
    {
        // Pieces.pom: the trunk, the crown, the top's ball when there is one, then each apple
        public static void Pom(List<TownPiece> list, double x, double z, double h, string colr, double R, double[] top, List<TownApple> apples)
        {
            double[] c = PlushMath.LinearFromHex(colr);
            list.Add(Piece("pomTrunk", x, TownLayout.CURB, z, 0, 1, h / TownModels.PomTrunkH, 1, null));
            list.Add(Piece("canopy", x, TownLayout.CURB + h + R * 0.6, z, 0, R, R, R, c));
            if (top != null) list.Add(Piece("canopyTop", top[0], TownLayout.CURB + h + R * 1.3, top[1], 0, R * 0.65, R * 0.65, R * 0.65, c));
            foreach (TownApple a in apples) list.Add(Piece("apple", a.X, a.Y, a.Z, 0, 1, 1, 1, PlushMath.LinearFromHex(a.Colour)));
        }

        // Pieces.pine: the base, then the three layers, each turned by its yaw
        public static void Pine(List<TownPiece> list, double x, double z, string colr, double[] yaws)
        {
            double[] c = PlushMath.LinearFromHex(colr);
            list.Add(Piece("pineBase", x, TownLayout.CURB, z, 0, 1, 1, 1, null));
            for (int k = 0; k < 3; k++)
            {
                double r = (1 - k * 0.26) * 2.4, y = TownLayout.CURB + 1.5 + k * 1.5;
                list.Add(Piece("pineLayer", x, y + r * 0.4, z, yaws[k], r, r, r, c));
            }
        }

        // Pieces.signal: a traffic light's copy, with the junction's phase in the red channel of its colour
        public static void Signal(List<TownPiece> list, double x, double z, double phase)
        {
            list.Add(Piece("signal", x, 0, z, 0, 1, 1, 1, new double[] { phase / 18, 0, 0 }));
        }

        // plushchunks.js's piece(): the model at (x, y, z), turned by ry about y and scaled by (sx, sy, sz). The matrix is built the
        // way THREE's compose builds it, from the quaternion of the Euler angles (0, ry, 0) in order YXZ, and kept as float32.
        static TownPiece Piece(string model, double x, double y, double z, double ry, double sx, double sy, double sz, double[] colour)
        {
            // the quaternion is (0, qy, 0, qw): its x and z are zero, so only the terms with y are left
            double qy = Math.Sin(ry / 2), qw = Math.Cos(ry / 2);
            double y2 = qy + qy;
            double yy = qy * y2, wy = qw * y2;
            double[] e =
            {
                (1 - yy) * sx, 0, (0 - wy) * sx, 0,
                0, sy, 0, 0,
                (0 + wy) * sz, 0, (1 - yy) * sz, 0,
                x, y, z, 1,
            };
            var m = new double[16];
            for (int i = 0; i < 16; i++) m[i] = (float)e[i];
            return new TownPiece { Model = model, M = m, C = colour };
        }
    }
}
