using System;

namespace WackyTown.Driving
{
    // The Math functions the three.js game uses, computed the way the browser computes them, so the same bits come out.
    // Sin, Cos, Exp and Atan2 are fdlibm's, and V8 uses fdlibm for them as well: they agree with V8's Math.* bit for bit
    // on 200,000 random inputs each, and Atan2 agrees with Java's StrictMath.atan2 on 200,000 more. Pow is fdlibm's
    // e_pow.c, which agrees with Java's StrictMath.pow on every test input; V8's Math.pow differs from it in about 6% of
    // calls, by one ulp, so the JavaScript side of the parity checks (tools/town/dump_*_js.mjs) patches Math.pow to this
    // same code. Every car step calls these, and a last-bit difference from the platform's libm grows into a visible one
    // within a minute of driving, so the checks need the same bits on both sides.
    //
    // Sin and Cos for |x| beyond 2^19 pi/2 (about 823,000), and Exp of NaN, use the platform's Math functions: no car gets
    // near either.
    public static class JsMath
    {
        const double Tiny = 1.0e-300;
        const double Huge = 1.0e300;
        const double Two53 = 9007199254740992.0;
        const double TwoM1000 = 9.33263618503218878990e-302;

        // sin and cos (k_sin.c, k_cos.c, e_rem_pio2.c)
        const double S1 = -1.66666666666666324348e-01, S2 = 8.33333333332248946124e-03, S3 = -1.98412698298579493134e-04,
            S4 = 2.75573137070700676789e-06, S5 = -2.50507602534068634195e-08, S6 = 1.58969099521155010221e-10;
        const double C1 = 4.16666666666666019037e-02, C2 = -1.38888888888741095749e-03, C3 = 2.48015872894767294178e-05,
            C4 = -2.75573143513906633035e-07, C5 = 2.08757232129817482790e-09, C6 = -1.13596475577881948265e-11;
        const double InvPio2 = 6.36619772367581382433e-01, Pio2_1 = 1.57079632673412561417e+00, Pio2_1t = 6.07710050650619224932e-11,
            Pio2_2 = 6.07710050630396597660e-11, Pio2_2t = 2.02226624879595063154e-21, Pio2_3 = 2.02226624871116645580e-21,
            Pio2_3t = 8.47842766036889956997e-32;
        const int MediumLimit = 0x413921fb;

        // exp (e_exp.c)
        const double Ln2Hi = 6.93147180369123816490e-01, Ln2Lo = 1.90821492927058770002e-10, InvLn2 = 1.44269504088896338700e+00;
        const double OThreshold = 7.09782712893383973096e+02, UThreshold = -7.45133219101941108420e+02;

        // exp and pow share these (e_exp.c, e_pow.c)
        const double P1 = 1.66666666666666019037e-01, P2 = -2.77777777770155933842e-03, P3 = 6.61375632143793436117e-05,
            P4 = -1.65339022054652515390e-06, P5 = 4.13813679705723846039e-08;

        // pow (e_pow.c)
        const double L1 = 5.99999999999994648725e-01, L2 = 4.28571428578550184252e-01, L3 = 3.33333329818377432918e-01,
            L4 = 2.72728123808534006489e-01, L5 = 2.30660745775561754067e-01, L6 = 2.06975017800338417784e-01;
        const double Lg2 = 6.93147180559945286227e-01, Lg2H = 6.93147182464599609375e-01, Lg2L = -1.90465429995776804525e-09;
        const double Ovt = 8.0085662595372944372e-17;
        const double Cp = 9.61796693925975554329e-01, CpH = 9.61796700954437255859e-01, CpL = -7.02846165095275826516e-09;
        const double IvLn2 = 1.44269504088896338700e+00, IvLn2H = 1.44269502162933349609e+00, IvLn2L = 1.92596299112661746887e-08;
        const double Dp1H = 5.84962487220764160156e-01, Dp1L = 1.35003920212974897128e-08;

        // atan and atan2 (s_atan.c, e_atan2.c)
        const double AtanHi0 = 4.63647609000806093515e-01, AtanHi1 = 7.85398163397448278999e-01,
            AtanHi2 = 9.82793723247329054082e-01, AtanHi3 = 1.57079632679489655800e+00;
        const double AtanLo0 = 2.26987774529616870924e-17, AtanLo1 = 3.06161699786838301793e-17,
            AtanLo2 = 1.39033110312309984516e-17, AtanLo3 = 6.12323399573676603587e-17;
        const double AT0 = 3.33333333333329318027e-01, AT1 = -1.99999999998764832476e-01, AT2 = 1.42857142725034663711e-01,
            AT3 = -1.11111104054623557880e-01, AT4 = 9.09088713343650656196e-02, AT5 = -7.69187620504482999495e-02,
            AT6 = 6.66107313738753120669e-02, AT7 = -5.83357013379057348645e-02, AT8 = 4.97687799461593236017e-02,
            AT9 = -3.65315727442169155270e-02, AT10 = 1.62858201153657823623e-02;
        const double PiO4 = 7.8539816339744827900e-01, PiO2 = 1.5707963267948965580e+00, Pi = 3.1415926535897931160e+00,
            PiLo = 1.2246467991473531772e-16;

        // The high word of x, and the low word as unsigned bits (fdlibm's __HI and __LO).
        static int Hi(double x)
        {
            return (int)(BitConverter.DoubleToInt64Bits(x) >> 32);
        }

        static uint Lo(double x)
        {
            return (uint)BitConverter.DoubleToInt64Bits(x);
        }

        static double WithHi(double x, int hi)
        {
            long bits = BitConverter.DoubleToInt64Bits(x);
            return BitConverter.Int64BitsToDouble(((long)(uint)hi << 32) | (long)(uint)bits);
        }

        static double WithLo(double x, uint lo)
        {
            long bits = BitConverter.DoubleToInt64Bits(x);
            return BitConverter.Int64BitsToDouble((bits & unchecked((long)0xFFFFFFFF00000000UL)) | lo);
        }

        static double FromWords(int hi, uint lo)
        {
            return BitConverter.Int64BitsToDouble(((long)(uint)hi << 32) | lo);
        }

        public static double Sin(double x)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix <= 0x3fe921fb) return KernelSin(x, 0.0, 0);
            if (ix >= 0x7ff00000) return x - x;
            if (ix > MediumLimit) return Math.Sin(x);
            double y0, y1;
            int n = RemPio2(x, out y0, out y1);
            switch (n & 3)
            {
                case 0: return KernelSin(y0, y1, 1);
                case 1: return KernelCos(y0, y1);
                case 2: return -KernelSin(y0, y1, 1);
                default: return -KernelCos(y0, y1);
            }
        }

        public static double Cos(double x)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix <= 0x3fe921fb) return KernelCos(x, 0.0);
            if (ix >= 0x7ff00000) return x - x;
            if (ix > MediumLimit) return Math.Cos(x);
            double y0, y1;
            int n = RemPio2(x, out y0, out y1);
            switch (n & 3)
            {
                case 0: return KernelCos(y0, y1);
                case 1: return -KernelSin(y0, y1, 1);
                case 2: return -KernelCos(y0, y1);
                default: return KernelSin(y0, y1, 1);
            }
        }

        static double KernelSin(double x, double y, int iy)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix < 0x3e400000 && (int)x == 0) return x;
            double z = x * x;
            double v = z * x;
            double r = S2 + z * (S3 + z * (S4 + z * (S5 + z * S6)));
            if (iy == 0) return x + v * (S1 + z * r);
            return x - ((z * (0.5 * y - v * r) - y) - v * S1);
        }

        static double KernelCos(double x, double y)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix < 0x3e400000 && (int)x == 0) return 1.0;
            double z = x * x;
            double r = z * (C1 + z * (C2 + z * (C3 + z * (C4 + z * (C5 + z * C6)))));
            if (ix < 0x3FD33333) return 1.0 - (0.5 * z - (z * r - x * y));
            double qx = ix > 0x3fe90000 ? 0.28125 : FromWords(ix - 0x00200000, 0);
            double hz = 0.5 * z - qx;
            double a = 1.0 - qx;
            return a - (hz - (z * r - x * y));
        }

        // x reduced to y0 + y1 in [-pi/4, pi/4] and the quadrant it was in (the medium range only)
        static int RemPio2(double x, out double y0, out double y1)
        {
            int hx = Hi(x);
            int ix = hx & 0x7fffffff;
            if (ix <= 0x3fe921fb)
            {
                y0 = x;
                y1 = 0.0;
                return 0;
            }
            if (ix < 0x4002d97c)
            {
                if (hx > 0)
                {
                    double z = x - Pio2_1;
                    if (ix != 0x3ff921fb)
                    {
                        y0 = z - Pio2_1t;
                        y1 = (z - y0) - Pio2_1t;
                    }
                    else
                    {
                        z -= Pio2_2;
                        y0 = z - Pio2_2t;
                        y1 = (z - y0) - Pio2_2t;
                    }
                    return 1;
                }
                else
                {
                    double z = x + Pio2_1;
                    if (ix != 0x3ff921fb)
                    {
                        y0 = z + Pio2_1t;
                        y1 = (z - y0) + Pio2_1t;
                    }
                    else
                    {
                        z += Pio2_2;
                        y0 = z + Pio2_2t;
                        y1 = (z - y0) + Pio2_2t;
                    }
                    return -1;
                }
            }
            double t = Math.Abs(x);
            int n = (int)(t * InvPio2 + 0.5);
            double fn = n;
            double r = t - fn * Pio2_1;
            double w = fn * Pio2_1t;
            int j = ix >> 20;
            y0 = r - w;
            int i = j - ((Hi(y0) >> 20) & 0x7ff);
            if (i > 16)
            {
                double t2 = r;
                w = fn * Pio2_2;
                r = t2 - w;
                w = fn * Pio2_2t - ((t2 - r) - w);
                y0 = r - w;
                i = j - ((Hi(y0) >> 20) & 0x7ff);
                if (i > 49)
                {
                    t2 = r;
                    w = fn * Pio2_3;
                    r = t2 - w;
                    w = fn * Pio2_3t - ((t2 - r) - w);
                    y0 = r - w;
                }
            }
            y1 = (r - y0) - w;
            if (hx < 0)
            {
                y0 = -y0;
                y1 = -y1;
                return -n;
            }
            return n;
        }

        // e^x (e_exp.c)
        public static double Exp(double x)
        {
            int hx = Hi(x);
            int xsb = (int)((uint)hx >> 31) & 1;
            hx &= 0x7fffffff;
            double hi = 0.0, lo = 0.0;
            int k = 0;
            if (hx >= 0x40862E42)
            {
                if (hx >= 0x7ff00000)
                {
                    if (((uint)(hx & 0xfffff) | Lo(x)) != 0) return x + x;
                    return xsb == 0 ? x : 0.0;
                }
                if (x > OThreshold) return double.PositiveInfinity;
                if (x < UThreshold) return 0.0;
            }
            if (hx > 0x3fd62e42)
            {
                if (hx < 0x3FF0A2B2)
                {
                    hi = x - (xsb == 0 ? Ln2Hi : -Ln2Hi);
                    lo = xsb == 0 ? Ln2Lo : -Ln2Lo;
                    k = 1 - xsb - xsb;
                }
                else
                {
                    k = (int)(InvLn2 * x + (xsb == 0 ? 0.5 : -0.5));
                    double t = k;
                    hi = x - t * Ln2Hi;
                    lo = t * Ln2Lo;
                }
                x = hi - lo;
            }
            else if (hx < 0x3e300000)
            {
                return 1.0 + x;
            }
            else
            {
                k = 0;
            }
            double s = x * x;
            double c = x - s * (P1 + s * (P2 + s * (P3 + s * (P4 + s * P5))));
            if (k == 0) return 1.0 - ((x * c) / (c - 2.0) - x);
            double y = 1.0 - ((lo - (x * c) / (2.0 - c)) - hi);
            if (k >= -1021) return WithHi(y, Hi(y) + (k << 20));
            return WithHi(y, Hi(y) + ((k + 1000) << 20)) * TwoM1000;
        }

        // x to the power y (e_pow.c). Math.Pow's cases that the game does not reach are left to the platform.
        public static double Pow(double x, double y)
        {
            int hx = Hi(x);
            uint lx = Lo(x);
            int hy = Hi(y);
            uint ly = Lo(y);
            int ix = hx & 0x7fffffff;
            int iy = hy & 0x7fffffff;

            if (((uint)iy | ly) == 0) return 1.0;
            if (ix > 0x7ff00000 || (ix == 0x7ff00000 && lx != 0) || iy > 0x7ff00000 || (iy == 0x7ff00000 && ly != 0)) return x + y;

            // yisint: 0 if y is not an integer, 1 if it is odd, 2 if it is even (only matters when x < 0)
            int yisint = 0;
            if (hx < 0)
            {
                if (iy >= 0x43400000)
                {
                    yisint = 2;
                }
                else if (iy >= 0x3ff00000)
                {
                    int k = (iy >> 20) - 0x3ff;
                    if (k > 20)
                    {
                        uint jb = ly >> (52 - k);
                        if ((jb << (52 - k)) == ly) yisint = 2 - (int)(jb & 1);
                    }
                    else if (ly == 0)
                    {
                        int ji = iy >> (20 - k);
                        if ((ji << (20 - k)) == iy) yisint = 2 - (ji & 1);
                    }
                }
            }

            if (ly == 0)
            {
                if (iy == 0x7ff00000)
                {
                    if ((((uint)(ix - 0x3ff00000)) | lx) == 0) return y - y;
                    if (ix >= 0x3ff00000) return hy >= 0 ? y : 0.0;
                    return hy < 0 ? -y : 0.0;
                }
                if (iy == 0x3ff00000) return hy < 0 ? 1.0 / x : x;
                if (hy == 0x40000000) return x * x;
                if (hy == 0x3fe00000 && hx >= 0) return Math.Sqrt(x);
            }

            double ax = Math.Abs(x);
            if (lx == 0 && (ix == 0x7ff00000 || ix == 0 || ix == 0x3ff00000))
            {
                double z = ax;
                if (hy < 0) z = 1.0 / z;
                if (hx < 0)
                {
                    if ((((uint)(ix - 0x3ff00000)) | (uint)yisint) == 0) z = (z - z) / (z - z);
                    else if (yisint == 1) z = -z;
                }
                return z;
            }

            int n = (hx >> 31) + 1;
            if ((n | yisint) == 0) return (x - x) / (x - x);
            double sign = 1.0;
            if ((n | (yisint - 1)) == 0) sign = -1.0;

            double t1, t2;
            if (iy > 0x41e00000)
            {
                // |y| > 2^31
                if (iy > 0x43f00000)
                {
                    if (ix <= 0x3fefffff) return hy < 0 ? Huge * Huge : Tiny * Tiny;
                    if (ix >= 0x3ff00000) return hy > 0 ? Huge * Huge : Tiny * Tiny;
                }
                if (ix < 0x3fefffff) return hy < 0 ? sign * Huge * Huge : sign * Tiny * Tiny;
                if (ix > 0x3ff00000) return hy > 0 ? sign * Huge * Huge : sign * Tiny * Tiny;
                double tb = ax - 1.0;
                double wb = (tb * tb) * (0.5 - tb * (0.3333333333333333333333 - tb * 0.25));
                double ub = IvLn2H * tb;
                double vb = tb * IvLn2L - wb * IvLn2;
                t1 = WithLo(ub + vb, 0);
                t2 = vb - (t1 - ub);
            }
            else
            {
                n = 0;
                if (ix < 0x00100000)
                {
                    ax *= Two53;
                    n -= 53;
                    ix = Hi(ax);
                }
                n += (ix >> 20) - 0x3ff;
                int j = ix & 0x000fffff;
                ix = j | 0x3ff00000;
                int k;
                if (j <= 0x3988E) k = 0;
                else if (j < 0xBB67A) k = 1;
                else
                {
                    k = 0;
                    n += 1;
                    ix -= 0x00100000;
                }
                ax = WithHi(ax, ix);
                double bpk = k == 0 ? 1.0 : 1.5;
                double dph = k == 0 ? 0.0 : Dp1H;
                double dpl = k == 0 ? 0.0 : Dp1L;

                double u = ax - bpk;
                double v = 1.0 / (ax + bpk);
                double ss = u * v;
                double sh = WithLo(ss, 0);
                double th = WithHi(0.0, ((ix >> 1) | 0x20000000) + 0x00080000 + (k << 18));
                double tl = ax - (th - bpk);
                double sl = v * ((u - sh * th) - sh * tl);
                double s2 = ss * ss;
                double r = s2 * s2 * (L1 + s2 * (L2 + s2 * (L3 + s2 * (L4 + s2 * (L5 + s2 * L6)))));
                r += sl * (sh + ss);
                s2 = sh * sh;
                th = WithLo(3.0 + s2 + r, 0);
                tl = r - ((th - 3.0) - s2);
                u = sh * th;
                v = sl * th + tl * ss;
                double ph0 = WithLo(u + v, 0);
                double pl0 = v - (ph0 - u);
                double zh = CpH * ph0;
                double zl = CpL * ph0 + pl0 * Cp + dpl;
                double tn = n;
                t1 = WithLo((zh + zl) + dph + tn, 0);
                t2 = zl - (((t1 - tn) - dph) - zh);
            }

            // split y into y1 + y2 and compute (y1 + y2) * (t1 + t2)
            double y1 = WithLo(y, 0);
            double pl = (y - y1) * t1 + y * t2;
            double ph = y1 * t1;
            double z0 = pl + ph;
            int jz = Hi(z0);
            uint iz = Lo(z0);
            if (jz >= 0x40900000)
            {
                if ((((uint)(jz - 0x40900000)) | iz) != 0) return sign * Huge * Huge;
                if (pl + Ovt > z0 - ph) return sign * Huge * Huge;
            }
            else if ((jz & 0x7fffffff) >= 0x4090cc00)
            {
                if ((((uint)(jz - unchecked((int)0xc090cc00))) | iz) != 0) return sign * Tiny * Tiny;
                if (pl <= z0 - ph) return sign * Tiny * Tiny;
            }

            // 2 ** (ph + pl)
            int ij = jz & 0x7fffffff;
            int kk = (ij >> 20) - 0x3ff;
            n = 0;
            if (ij > 0x3fe00000)
            {
                n = jz + (0x00100000 >> (kk + 1));
                kk = ((n & 0x7fffffff) >> 20) - 0x3ff;
                double tt = WithHi(0.0, n & ~(0x000fffff >> kk));
                n = ((n & 0x000fffff) | 0x00100000) >> (20 - kk);
                if (jz < 0) n = -n;
                ph -= tt;
            }
            double tq = WithLo(pl + ph, 0);
            double uq = tq * Lg2H;
            double vq = (pl - (tq - ph)) * Lg2 + tq * Lg2L;
            double zz = uq + vq;
            double wq = vq - (zz - uq);
            double q = zz * zz;
            double t1q = zz - q * (P1 + q * (P2 + q * (P3 + q * (P4 + q * P5))));
            double rq = (zz * t1q) / (t1q - 2.0) - (wq + zz * wq);
            zz = 1.0 - (rq - zz);
            int jo = Hi(zz) + (n << 20);
            if ((jo >> 20) <= 0) return sign * Scalbn(zz, n);
            return sign * WithHi(zz, Hi(zz) + (n << 20));
        }

        static double Scalbn(double x, int n)
        {
            return x * Math.Pow(2.0, n);
        }

        // arctangent (s_atan.c)
        static double Atan(double x)
        {
            int hx = Hi(x);
            int ix = hx & 0x7fffffff;
            int id;
            if (ix >= 0x44100000)
            {
                if (ix > 0x7ff00000 || (ix == 0x7ff00000 && Lo(x) != 0)) return x + x;
                return hx > 0 ? AtanHi3 + AtanLo3 : -AtanHi3 - AtanLo3;
            }
            if (ix < 0x3fdc0000)
            {
                if (ix < 0x3e400000 && Huge + x > 1.0) return x;
                id = -1;
            }
            else
            {
                x = Math.Abs(x);
                if (ix < 0x3ff30000)
                {
                    if (ix < 0x3fe60000)
                    {
                        id = 0;
                        x = (2.0 * x - 1.0) / (2.0 + x);
                    }
                    else
                    {
                        id = 1;
                        x = (x - 1.0) / (x + 1.0);
                    }
                }
                else if (ix < 0x40038000)
                {
                    id = 2;
                    x = (x - 1.5) / (1.0 + 1.5 * x);
                }
                else
                {
                    id = 3;
                    x = -1.0 / x;
                }
            }
            double z = x * x;
            double w = z * z;
            double s1 = z * (AT0 + w * (AT2 + w * (AT4 + w * (AT6 + w * (AT8 + w * AT10)))));
            double s2 = w * (AT1 + w * (AT3 + w * (AT5 + w * (AT7 + w * AT9))));
            if (id < 0) return x - x * (s1 + s2);
            double hi = id == 0 ? AtanHi0 : id == 1 ? AtanHi1 : id == 2 ? AtanHi2 : AtanHi3;
            double lo = id == 0 ? AtanLo0 : id == 1 ? AtanLo1 : id == 2 ? AtanLo2 : AtanLo3;
            z = hi - ((x * (s1 + s2) - lo) - x);
            return hx < 0 ? -z : z;
        }

        // the angle of (x, y) from the x axis (e_atan2.c)
        public static double Atan2(double y, double x)
        {
            int hx = Hi(x);
            int ix = hx & 0x7fffffff;
            uint lx = Lo(x);
            int hy = Hi(y);
            int iy = hy & 0x7fffffff;
            uint ly = Lo(y);
            if ((ix | (int)((lx | (0u - lx)) >> 31)) > 0x7ff00000 || (iy | (int)((ly | (0u - ly)) >> 31)) > 0x7ff00000) return x + y;
            if ((((uint)(hx - 0x3ff00000)) | lx) == 0) return Atan(y);
            int m = ((hy >> 31) & 1) | ((hx >> 30) & 2);

            if (((uint)iy | ly) == 0)
            {
                switch (m)
                {
                    case 0:
                    case 1: return y;
                    case 2: return Pi + Tiny;
                    default: return -Pi - Tiny;
                }
            }
            if (((uint)ix | lx) == 0) return hy < 0 ? -PiO2 - Tiny : PiO2 + Tiny;

            if (ix == 0x7ff00000)
            {
                if (iy == 0x7ff00000)
                {
                    switch (m)
                    {
                        case 0: return PiO4 + Tiny;
                        case 1: return -PiO4 - Tiny;
                        case 2: return 3.0 * PiO4 + Tiny;
                        default: return -3.0 * PiO4 - Tiny;
                    }
                }
                switch (m)
                {
                    case 0: return 0.0;
                    case 1: return -0.0;
                    case 2: return Pi + Tiny;
                    default: return -Pi - Tiny;
                }
            }
            if (iy == 0x7ff00000) return hy < 0 ? -PiO2 - Tiny : PiO2 + Tiny;

            int k = (iy - ix) >> 20;
            double z;
            if (k > 60) z = PiO2 + 0.5 * PiLo;
            else if (hx < 0 && k < -60) z = 0.0;
            else z = Atan(Math.Abs(y / x));
            switch (m)
            {
                case 0: return z;
                case 1: return -z;
                case 2: return Pi - (z - PiLo);
                default: return (z - PiLo) - Pi;
            }
        }
    }
}
