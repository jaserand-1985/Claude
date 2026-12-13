using System;
using System.Collections.Generic;

namespace WackyTown.Town
{
    // makeAOMap (town.js): the town's contact shadows baked into one top-down map, Size × Size texels over Span metres from
    // Offset. The canvas draws each footprint (TownAo) as a black shape with a shadow of its own. The shadow is the shape's
    // coverage blurred by a Gaussian of sigma half the shadowBlur, at the footprint's strength: 0.62 for a building's box and
    // 0.42 for a tree or lamp's disc. Overlapping shadows darken the map in turn. Texel (col, row) is at x = Offset + col / k
    // and z = Offset + row / k, where k = Size / Span, and row 0 comes first, as the canvas has it.
    public static class TownAoMap
    {
        public const int Size = 1024;

        // The map's span in metres, and the position of its first texel (town.js's span and off).
        public static double Span { get { return (TownLayout.EDGE + 30) * 2; } }
        public static double Offset { get { return -(TownLayout.EDGE + 30); } }

        // The map's brightness at each texel, 0 to 255, row-major from row 0.
        public static byte[] Build(IList<TownAo> footprints)
        {
            double k = Size / Span;
            var light = new double[Size * Size];
            for (int i = 0; i < light.Length; i++) light[i] = 1;
            foreach (TownAo a in footprints)
            {
                if (a.Box)
                {
                    // makeAOMap's box: blur = 3 + min(h, 40) * 0.18 * k, and the box itself at (x0, z0) to (x1, z1) in texels
                    double blur = 3 + Math.Min(a.H, 40) * 0.18 * k;
                    double x0 = (a.X0 - Offset) * k, z0 = (a.Z0 - Offset) * k;
                    double x1 = (a.X1 - Offset) * k, z1 = (a.Z1 - Offset) * k;
                    Darken(light, x0, z0, x1, z1, blur / 2, 0.62, (x, y) => Overlap(x, x + 1, x0, x1) * Overlap(y, y + 1, z0, z1));
                }
                else
                {
                    // makeAOMap's disc: blur = max(2, 1.1 r k), and the disc of 0.7 the radius, centred at (cx, cz) in texels
                    double blur = Math.Max(2, a.R * k * 1.1);
                    double cx = (a.Cx - Offset) * k, cz = (a.Cz - Offset) * k, rp = a.R * k * 0.7;
                    Darken(light, cx - rp, cz - rp, cx + rp, cz + rp, blur / 2, 0.42, (x, y) => DiscCoverage(x, y, cx, cz, rp));
                }
            }
            var bytes = new byte[light.Length];
            for (int i = 0; i < light.Length; i++)
            {
                double level = Math.Floor(light[i] * 255 + 0.5);
                bytes[i] = (byte)Math.Max(0, Math.Min(255, level));
            }
            return bytes;
        }

        // The length of the overlap of [a0, a1) and [b0, b1).
        static double Overlap(double a0, double a1, double b0, double b1)
        {
            return Math.Max(0, Math.Min(a1, b1) - Math.Max(a0, b0));
        }

        // The share of texel (x, y) that a disc covers, sampled on a 4 by 4 grid.
        static double DiscCoverage(int x, int y, double cx, double cz, double rp)
        {
            int hits = 0;
            for (int s = 0; s < 4; s++)
            {
                for (int t = 0; t < 4; t++)
                {
                    double px = x + (s + 0.5) / 4 - cx, pz = y + (t + 0.5) / 4 - cz;
                    if (px * px + pz * pz <= rp * rp) hits++;
                }
            }
            return hits / 16.0;
        }

        // The Gaussian weights of a blur of the given sigma, from -r to r texels, summing to one.
        static double[] Kernel(double sigma, int r)
        {
            var weights = new double[2 * r + 1];
            double sum = 0;
            for (int d = -r; d <= r; d++)
            {
                weights[d + r] = Math.Exp(-(d * d) / (2 * sigma * sigma));
                sum += weights[d + r];
            }
            for (int i = 0; i < weights.Length; i++) weights[i] /= sum;
            return weights;
        }

        // Darkens the map under one shadow. coverage(x, y) is the footprint's share of texel (x, y); the shadow is that share
        // blurred by the Gaussian, and each texel is multiplied by 1 - strength × shadow. The footprint lies in the texels
        // from (bx0, by0) to (bx1, by1). Only texels on the map are changed, but the blur reads the coverage beyond them too.
        static void Darken(double[] light, double bx0, double by0, double bx1, double by1, double sigma, double strength,
            Func<int, int, double> coverage)
        {
            int r = (int)Math.Ceiling(3 * sigma);
            double[] kernel = Kernel(sigma, r);
            // the texels the shadow reaches, and the coverage needed to blur them (r either side more)
            int ux0 = (int)Math.Floor(bx0) - r, uy0 = (int)Math.Floor(by0) - r;
            int uw = (int)Math.Ceiling(bx1) + r - ux0, uh = (int)Math.Ceiling(by1) + r - uy0;
            int ex0 = ux0 - r, ey0 = uy0 - r;
            int ew = uw + 2 * r, eh = uh + 2 * r;
            var cov = new double[eh, ew];
            for (int j = 0; j < eh; j++)
            {
                for (int i = 0; i < ew; i++) cov[j, i] = coverage(ex0 + i, ey0 + j);
            }
            // blur across the rows, then down the columns
            var across = new double[eh, uw];
            for (int j = 0; j < eh; j++)
            {
                for (int i = 0; i < uw; i++)
                {
                    double s = 0;
                    for (int d = -r; d <= r; d++) s += kernel[d + r] * cov[j, i + d + r];
                    across[j, i] = s;
                }
            }
            for (int j = 0; j < uh; j++)
            {
                for (int i = 0; i < uw; i++)
                {
                    int x = ux0 + i, y = uy0 + j;
                    if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
                    double s = 0;
                    for (int d = -r; d <= r; d++) s += kernel[d + r] * across[j + d + r, i];
                    light[y * Size + x] *= 1 - strength * s;
                }
            }
        }
    }
}
