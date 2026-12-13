using System;

namespace WackyTown.Plush
{
    // The town car's body as a matrix in the game's frame, as vehicles.js sync() draws it. The body is a child of the car's group, which stands at
    // (x, y, z) and turns by the heading. The body tilts by pitch and roll (Euler YXZ, so Rx(pitch) then Rz(roll)), scales across by
    // 1 - squash / 4 and up by 1 + squash, and drops by 0.4 squash when that is below zero. TownView draws the body with this matrix, and
    // TrackCheck --town-car prints it for diff against tools/town/dump_town_car_js.mjs (the group's matrix times the body's).
    public static class TownCarBody
    {
        // The body's world matrix: the group, then the body's drop and tilt, then its scale. Column by column, as three.js stores it.
        public static double[] Matrix(double x, double y, double z, double heading, double pitch, double roll, double squash)
        {
            double[] group = PlushMath.Mul(PlushMath.Translation(x, y, z), PlushMath.RotationY(heading));
            double[] tilt = PlushMath.Mul(PlushMath.Translation(0, Math.Min(0, squash * 0.4), 0),
                PlushMath.Mul(PlushMath.RotationX(pitch), PlushMath.RotationZ(roll)));
            double[] stretch = ScaleXYZ(1 - squash * 0.25, 1 + squash, 1 - squash * 0.25);
            return PlushMath.Mul(group, PlushMath.Mul(tilt, stretch));
        }

        // three.js makeScale(x, y, z)
        static double[] ScaleXYZ(double x, double y, double z)
        {
            double[] m = PlushMath.Identity();
            m[0] = x;
            m[5] = y;
            m[10] = z;
            return m;
        }
    }
}
