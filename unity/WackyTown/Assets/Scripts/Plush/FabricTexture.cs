using System;

namespace WackyTown.Plush
{
    // The fabric textures every plush toy is drawn with: makeFabricTexture() in fabric.js. There are ten layers, 256 by 256
    // texels each, one layer per fabric (felt, knit, corduroy, terry, cotton weave, twill, fleece, burlap, vinyl, satin). A
    // texel holds R = albedo detail, G = height, B and A = the normal's x and y, and every layer tiles. The game makes them
    // at start-up from numbers (no image files). This does the same arithmetic in the same order, so the bytes match the
    // game's (FabricCheck.cs checks them). The bytes are in three.js's DataArrayTexture order: layer by layer, then row by
    // row from v = 0, four bytes a texel.
    //
    // The game stores the heights and albedo in Float32Arrays, so every value written to them is rounded to float first (F32).
    public static class FabricTexture
    {
        public const int Layers = 10;
        public const int Felt = 0, Knit = 1, Cord = 2, Terry = 3, Weave = 4, Twill = 5, Fleece = 6, Burlap = 7, Vinyl = 8, Satin = 9;

        // The bytes of all the layers: Layers * size * size * 4.
        public static byte[] Generate(int size)
        {
            int s = size;
            byte[] data = new byte[s * s * 4 * Layers];
            double[] h = new double[s * s];
            double[] a = new double[s * s];
            for (int k = 0; k < Layers; k++)
            {
                Array.Clear(h, 0, h.Length);
                Array.Clear(a, 0, a.Length);
                GenLayer(k, s, h, a);
                double str = k == Vinyl ? 0 : 3.2;   // normal strength: vinyl has no bumps
                int off = k * s * s * 4;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        int i = y * s + x;
                        double hx = h[y * s + (x + 1) % s] - h[y * s + (x - 1 + s) % s];
                        double hy = h[((y + 1) % s) * s + x] - h[((y - 1 + s) % s) * s + x];
                        double nx = -hx * str, ny = -hy * str;
                        double l = Math.Sqrt(nx * nx + ny * ny);
                        if (l > 0.95) { nx *= 0.95 / l; ny *= 0.95 / l; }
                        data[off + i * 4] = ToByte(a[i] / 1.6 * 255);
                        data[off + i * 4 + 1] = ToByte(h[i] * 255);
                        data[off + i * 4 + 2] = ToByte((nx * 0.5 + 0.5) * 255);
                        data[off + i * 4 + 3] = ToByte((ny * 0.5 + 0.5) * 255);
                    }
                }
            }
            return data;
        }

        static void GenLayer(int k, int s, double[] h, double[] a)
        {
            int ls = k + 3, ls2 = k + 41;   // lattice(k + 3) and lattice(k + 41) in genLayer
            switch (k)
            {
                case Felt: GenFelt(s, h, a, ls); break;
                case Knit: GenKnit(s, h, a, ls); break;
                case Cord: GenCord(s, h, a, ls, ls2); break;
                case Terry: GenTerry(s, h, a, ls); break;
                case Weave: case Twill: case Burlap: GenWeave(k, s, h, a, ls); break;
                case Fleece: GenFleece(s, h, a, ls, ls2); break;
                case Satin: GenSatin(s, h, a, ls); break;
                default:   // vinyl: flat
                    for (int i = 0; i < s * s; i++) { h[i] = 0.5; a[i] = 1; }
                    break;
            }
        }

        static void GenFelt(int s, double[] h, double[] a, int ls)
        {
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    double u = (double)x / s, v = (double)y / s, n = Fbm(ls, u, v, 6, 5);
                    h[y * s + x] = F32(0.35 + n * 0.45);
                    a[y * s + x] = F32(0.9 + (n - 0.5) * 0.35);
                }
            }
            // matted fibres
            long seed = 1;
            for (int i = 0; i < s * 14; i++)
            {
                double x = Lcg(ref seed) * s, y = Lcg(ref seed) * s;
                double ang = Lcg(ref seed) * Math.PI * 2, len = 4 + Lcg(ref seed) * 12, str = 0.06 + Lcg(ref seed) * 0.12;
                double dx = Math.Cos(ang) * 0.5, dy = Math.Sin(ang) * 0.5;
                for (int st = 0; st < len * 2; st++)
                {
                    int j = Idx(RoundInt(x), RoundInt(y), s);
                    h[j] = F32(Math.Min(1, h[j] + str));
                    a[j] = F32(a[j] + str * 0.25);
                    x += dx;
                    y += dy;
                }
            }
        }

        static void GenKnit(int s, double[] h, double[] a, int ls)
        {
            const int cols = 5, rows = 7;
            double cw = (double)s / cols, ch = (double)s / rows;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    double hv = 0;
                    int ci = (int)Math.Floor(x / cw), cj = (int)Math.Floor(y / ch);
                    for (int dj = -1; dj <= 1; dj++)
                    {
                        for (int di = -1; di <= 1; di++)
                        {
                            double cx = (ci + di + 0.5) * cw, cy = (cj + dj + 0.5) * ch;
                            for (int leg = -1; leg <= 1; leg += 2)
                            {
                                double lx = cx + leg * cw * 0.22, ly = cy;
                                double ang = leg * 0.55;   // legs lean into a V
                                double px = x - lx, py = y - ly;
                                double ax = Math.Cos(ang) * px - Math.Sin(ang) * py, ay = Math.Sin(ang) * px + Math.Cos(ang) * py;
                                double ex = ax / (cw * 0.24), ey = ay / (ch * 0.72);
                                double d = ex * ex + ey * ey;
                                if (d < 1)
                                {
                                    double twist = 0.86 + 0.14 * Math.Sin((ay / ch) * 22 + (ax / cw) * 9 * leg);
                                    hv = Math.Max(hv, Math.Sqrt(1 - d) * twist);
                                }
                            }
                        }
                    }
                    double n = Fbm(ls, (double)x / s, (double)y / s, 16, 3);
                    h[y * s + x] = F32(hv * 0.9 + n * 0.1);
                    a[y * s + x] = F32(0.5 + hv * 0.62 + (n - 0.5) * 0.12);
                }
            }
        }

        static void GenCord(int s, double[] h, double[] a, int ls, int ls2)
        {
            const int ribs = 14;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    double u = (double)x / s, v = (double)y / s;
                    double f = (u * ribs) % 1, hv = Bump(f);
                    double n = VNoise(ls, u * 0.5, v, 48) * 0.6 + VNoise(ls2, u, v, 12) * 0.4;
                    h[y * s + x] = F32(hv * 0.85 + n * 0.15);
                    a[y * s + x] = F32(0.66 + hv * 0.42 + (n - 0.5) * 0.14);
                }
            }
        }

        static void GenTerry(int s, double[] h, double[] a, int ls)
        {
            for (int i = 0; i < s * s; i++)
            {
                int x = i % s, y = i / s;
                double n = Fbm(ls, (double)x / s, (double)y / s, 8, 4);
                h[i] = F32(0.2 + n * 0.3);
                a[i] = F32(0.78 + n * 0.2);
            }
            // loops
            long seed = 7;
            for (int i = 0; i < s * 5; i++)
            {
                double cx = Lcg(ref seed) * s, cy = Lcg(ref seed) * s, rad = 2.5 + Lcg(ref seed) * 3.5, th = 1.3;
                for (int y = (int)Math.Floor(cy - rad - 2); y <= cy + rad + 2; y++)
                {
                    for (int x = (int)Math.Floor(cx - rad - 2); x <= cx + rad + 2; x++)
                    {
                        double d = Math.Abs(Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - rad);
                        if (d < th)
                        {
                            int j = Idx(x, y, s);
                            double hv = 0.55 + 0.45 * Math.Cos((d / th) * Math.PI * 0.5);
                            if (hv > h[j]) { h[j] = F32(hv); a[j] = F32(0.8 + hv * 0.3); }
                        }
                    }
                }
            }
        }

        // cotton weave, twill and burlap: threads of t pixels, over and under in a pattern
        static void GenWeave(int k, int s, double[] h, double[] a, int ls)
        {
            int t = k == Weave ? 16 : k == Twill ? 12 : 21;
            double n = (double)s / t;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int i = (int)Math.Floor(x / (double)t), j = (int)Math.Floor(y / (double)t);
                    double fx = (double)x / t - i, fy = (double)y / t - j;
                    bool warpTop = k == Twill ? ((((i - j) % 4) + 4) % 4) < 2 : ((i + j) & 1) == 0;
                    double thick = k == Burlap ? 0.62 + Hash2(i, 3) * 0.2 : 0.95;
                    double thickW = k == Burlap ? 0.62 + Hash2(j, 9) * 0.2 : 0.95;
                    // thread centred in its cell, width `thick` of the cell
                    bool inWarp = Math.Abs(fx - 0.5) < thick * 0.5, inWeft = Math.Abs(fy - 0.5) < thickW * 0.5;
                    double hv = 0, av = 0.35;
                    double pw = Math.Abs(fx - 0.5) / (thick * 0.5), pf = Math.Abs(fy - 0.5) / (thickW * 0.5);
                    double prW = Math.Sqrt(Math.Max(0, 1 - pw * pw)), prF = Math.Sqrt(Math.Max(0, 1 - pf * pf));
                    if (warpTop && inWarp) { hv = 0.55 + 0.45 * prW * (0.75 + 0.25 * Math.Sin(Math.PI * fy)); av = k == Twill ? 0.82 + 0.15 * prW : 0.78 + 0.3 * prW; }
                    else if (!warpTop && inWeft) { hv = 0.55 + 0.45 * prF * (0.75 + 0.25 * Math.Sin(Math.PI * fx)); av = k == Twill ? 1.18 + 0.12 * prF : 0.78 + 0.3 * prF; }
                    else if (inWarp) { hv = 0.3 * prW; av = 0.6; }
                    else if (inWeft) { hv = 0.3 * prF; av = 0.6; }
                    double nz = VNoise(ls, (double)x / s, (double)y / s, n * 2);
                    h[y * s + x] = F32(hv * 0.9 + nz * 0.1);
                    a[y * s + x] = F32(av + (nz - 0.5) * 0.12);
                }
            }
        }

        static void GenFleece(int s, double[] h, double[] a, int ls, int ls2)
        {
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    double u = (double)x / s, v = (double)y / s;
                    double n = Fbm(ls, u, v, 8, 5), m = VNoise(ls2, u, v, 64);
                    h[y * s + x] = F32(0.4 + n * 0.4 + m * 0.2);
                    a[y * s + x] = F32(0.95 + (n - 0.5) * 0.12);
                }
            }
        }

        static void GenSatin(int s, double[] h, double[] a, int ls)
        {
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    double u = (double)x / s, v = (double)y / s;
                    double w = Math.Sin(Math.PI * 2 * (u * 3 + 0.25 * Math.Sin(Math.PI * 2 * v * 2))) * 0.5 + 0.5;
                    h[y * s + x] = F32(0.4 + w * 0.2 + VNoise(ls, u, v, 64) * 0.05);
                    a[y * s + x] = F32(0.96 + w * 0.08);
                }
            }
        }

        // hash2 in util.js: x | 0 and y | 0 (truncation), then the integer mix, with 32-bit wraparound
        static double Hash2(double x, double y)
        {
            int xi = (int)x, yi = (int)y;
            unchecked
            {
                int hv = xi * 374761393 + yi * 668265263;
                hv = (hv ^ (int)((uint)hv >> 13)) * 1274126177;
                return (double)(uint)(hv ^ (int)((uint)hv >> 16)) / 4294967296.0;
            }
        }

        // lattice(seed)(i, j) in fabric.js
        static double Lat(double i, double j, int seed)
        {
            return Hash2(i * 7 + seed * 1013, j * 13 + seed * 7919);
        }

        static double Mod(double a, double period)
        {
            return ((a % period) + period) % period;
        }

        // vnoise in fabric.js: periodic value noise, u and v in [0, 1), period lattice cells per tile
        static double VNoise(int seed, double u, double v, double period)
        {
            double x = u * period, y = v * period;
            double x0 = Math.Floor(x), y0 = Math.Floor(y), fx = x - x0, fy = y - y0;
            double sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            double a = Lat(Mod(x0, period), Mod(y0, period), seed);
            double b = Lat(Mod(x0 + 1, period), Mod(y0, period), seed);
            double c = Lat(Mod(x0, period), Mod(y0 + 1, period), seed);
            double d = Lat(Mod(x0 + 1, period), Mod(y0 + 1, period), seed);
            return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
        }

        static double Fbm(int seed, double u, double v, int bas, int oct)
        {
            double s = 0, amp = 0.5, tot = 0;
            for (int o = 0; o < oct; o++)
            {
                s += VNoise(seed, u, v, bas << o) * amp;
                tot += amp;
                amp *= 0.5;
            }
            return s / tot;
        }

        // the seeded generator of the fibre loops: seed = seed * 16807 mod (2^31 - 1), and r = seed / (2^31 - 1)
        static double Lcg(ref long seed)
        {
            seed = (seed * 16807) % 2147483647;
            return seed / 2147483647.0;
        }

        static double Bump(double f)
        {
            return Math.Pow(Math.Max(0, Math.Sin(Math.PI * f)), 0.6);
        }

        static int Idx(int x, int y, int s)
        {
            return ((y + s) % s) * s + ((x + s) % s);
        }

        // Math.round in JavaScript: halves round up
        static int RoundInt(double v)
        {
            return (int)Math.Floor(v + 0.5);
        }

        static double F32(double v)
        {
            return (double)(float)v;
        }

        static byte ToByte(double v)
        {
            double r = Math.Floor(v + 0.5);   // Math.round, then clamp(0, 255)
            if (r < 0) r = 0;
            if (r > 255) r = 255;
            return (byte)r;
        }
    }
}
