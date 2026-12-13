using System;
using System.Globalization;
using WackyTown.Driving;

namespace WackyTown.Game
{
    // The numbers the HUD and the results screen print, as ui.js and garage.js print them (fmtTime and fmtPts).
    public static class HudFormat
    {
        // fmtTime(t): minutes and seconds to a tenth, as m:ss.d, and '--:--' for a time that is not a number.
        public static string Time(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds)) return "--:--";
            double minutes = Math.Floor(seconds / 60), s = seconds - minutes * 60;
            return minutes.ToString("F0", CultureInfo.InvariantCulture) + ":" + (s < 10 ? "0" : "") + JsNumber.ToFixed(s, 1);
        }

        // fmtPts(n): Math.round(n) with commas, as the en-US locale prints it. Math.round sends halves up, even below zero.
        public static string Points(double n)
        {
            return JsNumber.Round(n).ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
