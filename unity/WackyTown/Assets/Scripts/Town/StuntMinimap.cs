using System;
using System.Collections.Generic;
using WackyTown.Tracks;

namespace WackyTown.Town
{
    // stuntpark.js's drawMap: the minimap's own picture of a stunt track. It is the track's road on grass: a blue edge, a grey band, and a
    // dashed centre line, with a margin of 60 m round the track. The canvas strokes each run of road as one path, joined round. Each stroke
    // here is made of segments between every other sample, which join round too. The dashes restart on each segment, where the canvas
    // carries them along the path. Nothing here touches Unity.
    public static class StuntMinimap
    {
        const double Pad = 60;   // the margin round the track, in metres (drawMap's pad)

        public static MinimapPicture Picture(TrackPath tr)
        {
            double x0 = double.PositiveInfinity, x1 = double.NegativeInfinity;
            double z0 = double.PositiveInfinity, z1 = double.NegativeInfinity;
            for (int i = 0; i < tr.Count; i++)
            {
                double x = tr.P[i * 3], z = tr.P[i * 3 + 2];
                x0 = Math.Min(x0, x);
                x1 = Math.Max(x1, x);
                z0 = Math.Min(z0, z);
                z1 = Math.Max(z1, z);
            }
            int w = (int)Math.Ceiling((x1 - x0 + 2 * Pad) * Minimap.K);
            int h = (int)Math.Ceiling((z1 - z0 + 2 * Pad) * Minimap.K);
            double ox = -x0 + Pad, oz = -z0 + Pad;

            var shapes = new List<BaseShape>();
            shapes.Add(new BaseShape { Kind = BaseKind.Rect, X = 0, Y = 0, W = w, H = h, Colour = "#8cc97a" });
            List<int[]> runs = Runs(tr);

            // drawMap's three strokes, in its order: the blue edge, the grey road, and the dashed centre line
            Stroke(shapes, tr, runs, ox, oz, 2 * 7 * Minimap.K + 3, "#3d7fd9", 0);
            Stroke(shapes, tr, runs, ox, oz, 2 * 7 * Minimap.K, "#5b5e70", 0);
            Stroke(shapes, tr, runs, ox, oz, 1, "rgba(255,240,200,0.55)", 3);
            return new MinimapPicture(shapes, w, h, ox, oz);
        }

        // The runs of road: each one a stretch of samples flagged as surface, from its first sample to its last (drawMap's runs).
        static List<int[]> Runs(TrackPath tr)
        {
            var runs = new List<int[]>();
            int i = 0;
            while (i < tr.Count)
            {
                if ((tr.Flags[i] & TrackFlags.Surf) == 0)
                {
                    i++;
                    continue;
                }
                int j = i;
                while (j < tr.Count - 1 && (tr.Flags[j + 1] & TrackFlags.Surf) != 0) j++;
                runs.Add(new[] { i, j });
                i = j + 1;
            }
            return runs;
        }

        // One stroke along every run. drawMap steps through each run every other sample, so each segment joins one sample to the next one.
        static void Stroke(List<BaseShape> shapes, TrackPath tr, List<int[]> runs, double ox, double oz, double width, string colour, double dash)
        {
            foreach (int[] run in runs)
            {
                bool first = true;
                double px = 0, pz = 0;
                for (int q = run[0]; q <= run[1]; q += 2)
                {
                    double x = (tr.P[q * 3] + ox) * Minimap.K, z = (tr.P[q * 3 + 2] + oz) * Minimap.K;
                    if (!first)
                    {
                        shapes.Add(new BaseShape { Kind = BaseKind.Line, X = px, Y = pz, X1 = x, Y1 = z, LineWidth = width, Colour = colour, Dash = dash });
                    }
                    px = x;
                    pz = z;
                    first = false;
                }
            }
        }
    }
}
