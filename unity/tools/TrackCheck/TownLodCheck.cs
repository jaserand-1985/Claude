using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Town;

// --town-lod prints which chunks show their full detail, and which ferris wheels their near shape, after each step of a walk of
// cameras, for diff against tools/town/dump_lod_js.mjs (town.js's updateLOD). The values are the high tier's (tiers.js): lod0 160
// and a shadow span of 75 times 1.5 (main.js). It needs no data files.
public static class TownLodCheck
{
    const double R0 = 160;
    const double Span = 75 * 1.5;

    public static int Run(TextWriter output)
    {
        var town = new TownBuilder(new TownLayout(), 7);
        town.Build();
        var chunks = new List<TownChunk>(town.Chunks.All);
        chunks.Sort((a, b) => a.Key.CompareTo(b.Key));
        var boxes = new double[chunks.Count][];
        for (int i = 0; i < chunks.Count; i++) boxes[i] = chunks[i].Bounds();
        var lods = new int[chunks.Count];   // every chunk starts at full detail, as town.js makes them
        double[][] steps = Steps();
        for (int s = 0; s < steps.Length; s++)
        {
            double[] step = steps[s];
            bool changed = TownLod.UpdateChunks(boxes, lods, step[0], step[1], step[2], step[3], R0, Span);
            output.WriteLine("step " + s + " changed " + (changed ? 1 : 0));
            var near = new List<string>();
            for (int i = 0; i < chunks.Count; i++)
            {
                if (lods[i] == 0) near.Add(chunks[i].Key.ToString(CultureInfo.InvariantCulture));
            }
            output.WriteLine("near " + (near.Count == 0 ? "-" : string.Join(" ", near)));
            for (int w = 0; w < town.Wheels.Count; w++)
            {
                TownLod.UpdateWheel(town.Wheels[w], step[0], step[1], R0);
                output.WriteLine("wheel " + w + " near " + (town.Wheels[w].NearShown ? 1 : 0) + " far "
                    + (town.Wheels[w].FarShown ? 1 : 0));
            }
        }
        return 0;
    }

    // The walk: the camera's x and z, then the focus's x and z, at each step. It crosses the town and the hysteresis bands, and
    // it steps back to the centre and out to the corners again.
    static double[][] Steps()
    {
        return new[]
        {
            new[] { -330.0, -330.0, -330.0, -330.0 },
            new[] { 0.0, 0.0, 0.0, 0.0 },
            new[] { 120.0, -40.0, 150.0, -40.0 },
            new[] { -40.0, 90.0, -40.0, 120.0 },
            new[] { 250.0, 200.0, 250.0, 200.0 },
            new[] { 250.5, 200.0, 250.5, 200.0 },
            new[] { -250.0, 250.0, -250.0, 230.0 },
            new[] { 0.0, 0.0, 0.0, 0.0 },
            new[] { 320.0, -320.0, 300.0, -300.0 },
            new[] { 318.0, -322.0, 318.0, -322.0 },
        };
    }
}
