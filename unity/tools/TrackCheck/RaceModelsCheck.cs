using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Plush;

// --race-models prints the town race's marks (Plush/RaceModels.cs: the checkpoint, finish and start gates, the balloon and the pointer) for
// diff against tools/town/dump_race_models_js.mjs, which prints them from modes.js. It needs no data files, so Program.cs handles it first.
public static class RaceModelsCheck
{
    public static int Run(TextWriter o)
    {
        PrimitivesCheck.Write(o, "checkpoint", RaceModels.Gate(RaceModels.CheckpointSign, false));
        PrimitivesCheck.Write(o, "finish", RaceModels.Gate(RaceModels.FinishSign, true));
        PrimitivesCheck.Write(o, "start", RaceModels.Gate(RaceModels.StartSign, true));
        PrimitivesCheck.Write(o, "balloon", RaceModels.Balloon());
        PrimitivesCheck.Write(o, "arrow", RaceModels.Arrow());
        PrimitivesCheck.Write(o, "button", RaceModels.Button());
        Buttons(o);
        return 0;
    }

    // WorldMarks.setButtons: the places of the golden buttons not yet found, at three times (the same list as dump_race_models_js.mjs).
    static void Buttons(TextWriter o)
    {
        double[][] list =
        {
            new double[] { 3.5, 1.2, -40.25, 0 }, new double[] { -12, 0.5, 18, 1 }, new double[] { 60.75, 4.4, 9.5, 0 }, new double[] { 0, 2, 0, 0 },
        };
        foreach (double t in new[] { 0.0, 1.5, 7.25 })
        {
            var placed = new List<double[]>();
            foreach (double[] b in list)
                if (b[3] == 0) placed.Add(RaceModels.ButtonPlace(b[0], b[1], b[2], t));
            string at = t.ToString(CultureInfo.InvariantCulture);
            o.WriteLine("buttons " + at + " count " + placed.Count);
            for (int i = 0; i < placed.Count; i++)
                o.WriteLine("button " + at + " " + i + " " + string.Join(" ", Array.ConvertAll(placed[i], v => F(v))));
        }
    }

    // Numbers as PrimitivesCheck writes them: six decimals, and no minus sign on a zero, as toFixed writes it.
    static string F(double v)
    {
        if (Math.Abs(v) < 5e-7) v = 0;
        return v.ToString("F6", CultureInfo.InvariantCulture);
    }
}
