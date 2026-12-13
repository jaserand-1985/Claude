using System;
using System.Globalization;

namespace WackyTown.Driving
{
    // The ways JavaScript writes numbers, for the texts the game shows (garage.js and util.js print with them), so that the port's
    // text can be compared with the game's by diff.
    public static class JsNumber
    {
        // Math.round: the nearest whole number, with halves going up (towards +infinity), also below zero
        public static double Round(double x)
        {
            return Math.Floor(x + 0.5);
        }

        // Number.prototype.toFixed(digits) for a finite number: the exact value of the double, rounded to that many decimal places,
        // with an exact half going up. (.NET's "F" format rounds an exact half to even, so it is not used here.)
        public static string ToFixed(double x, int digits)
        {
            if (x < 0) return "-" + ToFixed(-x, digits);
            // the exact decimal digits of the binary value: 80 more than asked for is enough for any value the game shows
            string exact = x.ToString("F" + (digits + 80).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            int dot = exact.IndexOf('.');
            string kept = exact.Substring(0, dot) + exact.Substring(dot + 1, digits);
            if (exact[dot + 1 + digits] >= '5') kept = AddOne(kept);
            if (digits == 0) return kept;
            int whole = kept.Length - digits;
            return kept.Substring(0, whole) + "." + kept.Substring(whole);
        }

        // the digits of a whole number, plus one
        static string AddOne(string digits)
        {
            char[] d = digits.ToCharArray();
            for (int i = d.Length - 1; i >= 0; i--)
            {
                if (d[i] != '9')
                {
                    d[i]++;
                    return new string(d);
                }
                d[i] = '0';
            }
            return "1" + new string(d);
        }
    }
}
