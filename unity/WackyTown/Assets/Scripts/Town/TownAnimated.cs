using System;
using WackyTown.Plush;

namespace WackyTown.Town
{
    // A ferris wheel of the fair (town.js's buildAnimated): its near and far shapes as two builders, and the gondola model that
    // twelve instanced gondolas share. The wheel turns about its axis, and each gondola stays level as it goes round.
    public sealed class TownWheel
    {
        public double X, Y, Z, R;
        public PlushBuilder Near, Far, Gondola;

        // Which of the two shapes shows (the visible flags of town.js's wheel and wheelFar): the near one at first.
        public bool NearShown = true, FarShown;
    }

    // buildAnimated's wheels and their moving parts, as town.js's update moves them.
    public static class TownAnimated
    {
        public const int Gondolas = 12;

        // The gondolas' colours in order: gondola k has colour k % 6 of these, in linear RGB.
        public static string[] GondolaColours()
        {
            return new[] { "#e84a5f", "#2a9d8f", "#f2c14e", "#6a4c93", "#7fc8f0", "#f4978e" };
        }

        // The wheel's shapes: two rims with their spokes (the far copy coarser, with the far flags set, as a chunk's far detail is),
        // and the pins where the gondolas hang.
        public static PlushBuilder SewWheel(double r, bool far)
        {
            var b = new PlushBuilder();
            b.Lean = far;
            b.Far = far;
            PlushStyle rim = PlushStyle.Make("#e84a5f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
            foreach (double sz in new[] { -1.6, 1.6 })
            {
                b.Geometry(PlushBuilder.Torus(r, 0.35, far ? 5 : 8, far ? 24 : 48), rim, PlushMath.TRS(0, 0, sz), 6);
                for (int k = 0; k < 12; k++)
                {
                    double ang = (k / 12.0) * Math.PI * 2;
                    b.Box(new BoxOpts
                    {
                        W = 0.28, H = r, D = 0.28, R = 0.1, Puff = 0, Seg = 6,
                        Style = PlushStyle.Make("#fff3dc", FabKind.Cord, PatKind.None, null, SeamKind.None),
                        M = PlushMath.Mul(PlushMath.TRS(0, 0, sz, 0, 0, ang), PlushMath.TRS(0, r / 2, 0)),
                    });
                }
            }
            PlushStyle pin = PlushStyle.Make("#f2c14e", FabKind.Terry, PatKind.None, null, SeamKind.None);
            for (int k = 0; k < 12; k++)
            {
                double ang = (k / 12.0) * Math.PI * 2;
                b.Sphere(new SphereOpts { R = 0.45, W = 8, H = 5, Style = pin, M = PlushMath.TRS(Math.Sin(ang) * r, Math.Cos(ang) * r, 1.9) });
                b.Sphere(new SphereOpts { R = 0.45, W = 8, H = 5, Style = pin, M = PlushMath.TRS(Math.Sin(ang) * r, Math.Cos(ang) * r, -1.9) });
            }
            return b;
        }

        // The gondola: a tinted box and seat, built once for the twelve instanced copies.
        public static PlushBuilder Gondola()
        {
            var gb = new PlushBuilder();
            PlushStyle body = PlushStyle.Make("#ffffff", FabKind.Fleece, PatKind.None, null, SeamKind.Stitched, 1, 1);
            gb.Box(new BoxOpts { W = 2.2, H = 1.6, D = 2.0, R = 0.4, Puff = 0.15, Seg = 1, Style = body, M = PlushMath.TRS(0, -1.4, 0) });
            double[] stripe = PlushMath.LinearFromHex("#e84a5f");
            gb.Sphere(new SphereOpts
            {
                R = 1.4, Sy = 0.5, W = 10, H = 4, TopOnly = true,
                Style = PlushStyle.Make("#fff3dc", FabKind.Weave, PatKind.Stripes, new double[] { 0.4, stripe[0], stripe[1], stripe[2] }, SeamKind.None),
                M = PlushMath.TRS(0, -0.35, 0),
            });
            return gb;
        }

        // update(dt, t)'s turn of a wheel at time t, in radians
        public static double WheelTurn(double t)
        {
            return t * 0.12;
        }

        // update(dt, t): gondola k's matrix at time t, a translation to where it hangs on the turning wheel. Its sixteen elements
        // are float32 values, as THREE keeps an instance matrix.
        public static double[] GondolaMatrix(TownWheel w, int k, double t)
        {
            double a = (k / 12.0) * Math.PI * 2 + WheelTurn(t);
            double[] e =
            {
                1, 0, 0, 0,
                0, 1, 0, 0,
                0, 0, 1, 0,
                w.X - Math.Sin(a) * w.R, w.Y + Math.Cos(a) * w.R, w.Z, 1,
            };
            for (int i = 0; i < 16; i++) e[i] = (float)e[i];
            return e;
        }
    }
}
