using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Town;

// --town prints the town's layout and ground in the same lines as tools/town/dump_town_js.mjs, which prints them from town.js:
// the block types, the junctions, the roads, the ground at a grid of points, and the traffic lights. Then the features that
// stand on the ground (the bridges, the ramps, the pond and the jump hill) and the ground across each one. Compare the two with diff.
// It needs no data files, so Program.cs handles it first.
public static class TownCheck
{
    public static int Run(TextWriter output)
    {
        var layout = new TownLayout();

        for (int bi = 0; bi < TownLayout.N; bi++)
        {
            for (int bj = 0; bj < TownLayout.N; bj++)
            {
                output.WriteLine("cell " + bi + " " + bj + " " + layout.Cell(bi, bj).Type);
            }
        }

        foreach (TownNode n in layout.Nodes)
        {
            output.WriteLine("node " + n.K + " " + n.I + " " + n.J + " " + Fixed(n.X, 6) + " " + Fixed(n.Z, 6) + " " + Fixed(n.Phase, 12) + " " + n.Deg);
        }

        int index = 0;
        foreach (TownSegment s in layout.Segments)
        {
            output.WriteLine("seg " + index + " " + s.Axis + " " + s.A.K + " " + s.B.K + " " + Fixed(s.Len, 6) + " " + Flag(s.Bridge));
            index++;
        }

        foreach (double x in Samples())
        {
            foreach (double z in Samples())
            {
                TownGround g = layout.GroundAt(x, z);
                output.WriteLine("ground " + Fixed(x, 6) + " " + Fixed(z, 6) + " " + Fixed(g.H, 6) + " " + g.Type);
            }
        }

        int[] picked = { 0, 10, 40, 77 }; // four junctions to time the lights at
        foreach (int p in picked)
        {
            TownNode n = layout.Nodes[p];
            foreach (string axis in new[] { "x", "z" })
            {
                for (int k = 0; k <= 72; k++)
                {
                    double t = k * 0.5;
                    output.WriteLine("light " + n.K + " " + axis + " " + Fixed(t, 1) + " " + TownLayout.Signal(n, axis, t));
                }
            }
        }

        // the features that stand on the ground, added as town.js's build adds them: each one's box, then the ground at a grid of
        // points across its box and 2 m around it
        layout.AddGroundFeatures();
        for (int f = 0; f < layout.Features.Count; f++)
        {
            TownFeature feature = layout.Features[f];
            output.WriteLine("feature " + f + " " + feature.Type + " " + Fixed(feature.MinX, 6) + " " + Fixed(feature.MaxX, 6)
                + " " + Fixed(feature.MinZ, 6) + " " + Fixed(feature.MaxZ, 6));
        }
        for (int f = 0; f < layout.Features.Count; f++)
        {
            TownFeature feature = layout.Features[f];
            for (double x = feature.MinX - 2; x <= feature.MaxX + 2; x += 0.75)
            {
                for (double z = feature.MinZ - 2; z <= feature.MaxZ + 2; z += 0.75)
                {
                    TownGround g = layout.GroundAt(x, z);
                    output.WriteLine("probe " + f + " " + Fixed(x, 6) + " " + Fixed(z, 6) + " " + Fixed(g.H, 6) + " " + g.Type);
                }
            }
        }
        return 0;
    }

    // The x or z values to sample the ground at: every grid line with offsets across and beside it, and the edges and the river's banks.
    static List<double> Samples()
    {
        double[] offsets = { -6.5, -2, 0, 2, 6.5, 12, 25 };
        var values = new List<double>();
        for (int i = 0; i <= TownLayout.N; i++)
        {
            foreach (double d in offsets) values.Add(TownLayout.LX(i) + d);
        }
        values.AddRange(new[]
        {
            TownLayout.EDGE - 1, TownLayout.EDGE + 1, -TownLayout.EDGE + 1, -TownLayout.EDGE - 1,
            69.5, 70.5, 109.5, 110.5, 0.5, -0.5
        });
        return values;
    }

    static string Fixed(double value, int digits)
    {
        return value.ToString("F" + digits, CultureInfo.InvariantCulture);
    }

    static string Flag(bool value)
    {
        return value ? "true" : "false";
    }
}
