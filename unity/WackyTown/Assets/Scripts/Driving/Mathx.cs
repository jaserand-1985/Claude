using System;

namespace WackyTown.Driving
{
    // Maths for the driving code. Each helper follows the JavaScript it was ported from, down to the order of the
    // arithmetic, so the C# and the three.js versions can be compared number for number (unity/tools/drive).
    public static class Mathx
    {
        // JavaScript: v < a ? a : v > b ? b : v
        public static double Clamp(double v, double a, double b)
        {
            return v < a ? a : v > b ? b : v;
        }

        // util.js's lerp: a + (b - a) * t
        public static double Lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }

        // JavaScript's Math.sign: 1, -1, or 0 for zero
        public static double Sign(double v)
        {
            return v > 0 ? 1 : v < 0 ? -1 : 0;
        }

        // util.js's wrapAngle: an angle brought into [-pi, pi). The same arithmetic as the JavaScript, so the results agree.
        public static double WrapAngle(double a)
        {
            a = (a + Math.PI) % (Math.PI * 2);
            if (a < 0) a += Math.PI * 2;
            return a - Math.PI;
        }

        public static bool IsFinite(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }

        // trackride.js wrap: an angle brought into (-pi, pi]
        public static double WrapRide(double a)
        {
            return Math.Atan2(Math.Sin(a), Math.Cos(a));
        }

        // trackride.js damp: b + (a - b) * exp(-k * dt)
        public static double DampRide(double a, double b, double k, double dt)
        {
            return b + (a - b) * Math.Exp(-k * dt);
        }

        // util.js damp, which vehicles.js uses: lerp(a, b, 1 - exp(-lambda * dt))
        public static double Damp(double a, double b, double lambda, double dt)
        {
            double t = 1 - JsMath.Exp(-lambda * dt);
            return a + (b - a) * t;
        }

        // Math.hypot of three numbers, worked out the way V8 does it (scaled by the largest, Kahan-summed), so the
        // result matches the browser's as closely as the arithmetic allows.
        public static double Hypot3(double x, double y, double z)
        {
            double ax = Math.Abs(x), ay = Math.Abs(y), az = Math.Abs(z);
            double max = 0;
            if (ax > max) max = ax;
            if (ay > max) max = ay;
            if (az > max) max = az;
            if (max == double.PositiveInfinity) return double.PositiveInfinity;
            if (double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z)) return double.NaN;
            if (max == 0) return 0;
            double sum = 0, comp = 0;
            Kahan(ax / max, ref sum, ref comp);
            Kahan(ay / max, ref sum, ref comp);
            Kahan(az / max, ref sum, ref comp);
            return Math.Sqrt(sum) * max;
        }

        // Math.hypot of two numbers, worked out the way Hypot3 is
        public static double Hypot2(double x, double y)
        {
            double ax = Math.Abs(x), ay = Math.Abs(y);
            double max = 0;
            if (ax > max) max = ax;
            if (ay > max) max = ay;
            if (max == double.PositiveInfinity) return double.PositiveInfinity;
            if (double.IsNaN(x) || double.IsNaN(y)) return double.NaN;
            if (max == 0) return 0;
            double sum = 0, comp = 0;
            Kahan(ax / max, ref sum, ref comp);
            Kahan(ay / max, ref sum, ref comp);
            return Math.Sqrt(sum) * max;
        }

        static void Kahan(double n, ref double sum, ref double comp)
        {
            double summand = n * n - comp;
            double preliminary = sum + summand;
            comp = (preliminary - sum) - summand;
            sum = preliminary;
        }
    }
}
