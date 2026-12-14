using System;
using System.Collections.Generic;

namespace WackyTown.Tracks
{
    // Port of wacky-town-rampage/www/js/trackgeo.js. The same maths and the same 1 m sample spacing, so a track
    // built here lines up with the three.js version. Plain C#, with no UnityEngine types, so EditMode tests can run it.

    public static class TrackFlags
    {
        public const byte Surf = 1, Rail = 2, Loop = 4, Pad = 8, Gap = 16;
    }

    public struct GapInfo
    {
        public double S;     // distance along the track where the gap starts
        public double Len;   // metres without road
        public double V;     // speed a car should leave at, for the gravity the track was built with
    }

    public struct FrameInfo
    {
        public double X, Y, Z;      // point on the centre line
        public double Tx, Ty, Tz;   // along the road
        public double Nx, Ny, Nz;   // up
        public double Bx, By, Bz;   // left
        public double Hw;           // half width
        public double Kn, Kg;       // curvature: how fast the road turns up, and left
        public int I;               // the nearer sample
        public byte Fl;             // that sample's flags
    }

    public struct LocateInfo
    {
        public double S;            // distance along the track, or -1 when nothing is near
        public double D;            // distance to the left of the centre line
        public double H;            // height above the road surface
        public double Dist;         // distance to the nearest sample
        public FrameInfo Frame;     // the road's frame at S
    }

    public sealed class TrackPath
    {
        public const double Ds = 1.0; // metres between samples, as DS in trackgeo.js

        public string Name;
        public int Count;             // samples
        public double Length;         // (Count - 1) * Ds
        public double Finish;         // distance to the finish line
        public List<double> Checkpoints = new List<double>();
        public List<GapInfo> Gaps = new List<GapInfo>();
        public double[] P;            // x, y, z per sample (Float64Array in trackgeo.js)
        public float[] T;             // along, 3 per sample (Float32Array in trackgeo.js, so stored as float here too)
        public float[] N;             // up, 3 per sample
        public float[] B;             // left, 3 per sample
        public float[] Yaw, Pitch, Bank, Hw, Kn, Kg;
        public byte[] Flags;
        public int[] Piece;
    }

    public static class TrackBuilder
    {
        const double D2R = Math.PI / 180.0;
        const double Ramp = 0.22;     // turns ease in and out over this share of their length
        // The web game's gravity (GRAV in trackride.js, 15 m/s^2). The stunt tracks' gap speeds (a G piece's v) were set for it.
        public const double DesignGravity = 15.0;
        // The gravity the port's stunt tracks drive with: between real gravity (9.81) and the web game's 15, so that a hump throws the car
        // at lower speeds than the web game's and its flight is shorter than at 9.81 (it felt floaty there). A track built with any gravity
        // keeps the web game's shape: each gap's speed is scaled by sqrt(g / DesignGravity), which leaves its arc (g / v^2) as it was.
        // The parity checks build with 15.
        public const double DefaultGravity = 12.0;

        static double SStep(double x) => x <= 0 ? 0 : x >= 1 ? 1 : x * x * (3 - 2 * x);
        static double SStepD(double x) => (x <= 0 || x >= 1) ? 0 : 6 * x * (1 - x);

        // The turtle that lays the road down.
        struct Turtle
        {
            public double X, Y, Z;
            public double Psi, Th, Ph, DD, Hw;
            public byte Fl;
        }

        struct Sample
        {
            public double X, Y, Z, Psi, Th, Ph, DD, Hw;
            public byte Fl;
            public int Pi;
        }

        struct Frame
        {
            public double Step, Sx, Sy, Sz;
            public double Tx, Ty, Tz, Nx, Ny, Nz, Bx, By, Bz;
        }

        // One piece as functions of x = u / len: the port of program() in trackgeo.js.
        sealed class Program
        {
            public char Kind;             // 'S', 'T', 'L' or 'G'
            public double Len;
            public byte Flags;
            public double Hw;
            public bool HasPitch;
            public double PitchTarget;    // radians
            public double Th0;            // pitch where the piece starts
            public double Sign, K, Bank;  // turns: direction, 1/radius, bank in radians
            public double Shape, Shift;   // loops: shape and sideways shift
            public double Gravity, V2, Y0; // gaps

            double Ease(double x) => x < Ramp ? SStep(x / Ramp) : x > 1 - Ramp ? SStep((1 - x) / Ramp) : 1;

            public double Yaw(double x) => Kind == 'T' ? Sign * K * Ease(x) : 0;

            public double BankAt(double x) => Kind == 'T' ? Sign * Bank * Ease(x) : 0;

            public double Drift(double x) => Kind == 'L' ? (Shift * Math.PI * Math.Sin(Math.PI * x)) / (2 * Len) : 0;

            public double Pitch(double x, double th, double y)
            {
                switch (Kind)
                {
                    case 'L':
                        return (2 * Math.PI * (1 - Shape * Math.Cos(2 * Math.PI * x))) / Len;
                    case 'G':
                        // a projectile's path bends down by g cos(pitch) / v^2 per metre, v slowing as it climbs
                        // (the floor of 25 m^2/s^2 is the web game's, scaled with the gravity so the arc keeps its shape)
                        return (-Gravity * Math.Cos(th)) / Math.Max(25 * Gravity / DesignGravity, V2 - 2 * Gravity * (y - Y0));
                    default:
                        return HasPitch ? ((PitchTarget - Th0) * SStepD(x)) / Len : 0;
                }
            }
        }

        static Program MakeProgram(PieceData p, Turtle st, double hwDef, double g, bool railDef)
        {
            // railed = p.rails ?? (loop, or banked 45 degrees or more ? true : railDef)
            bool railed = p.hasRails ? p.rails : ((p.t == "L" || Math.Abs(p.bank) >= 45) ? true : railDef);
            byte flags = p.t == "G"
                ? TrackFlags.Gap
                : (byte)(TrackFlags.Surf | (railed ? TrackFlags.Rail : 0) | (p.t == "L" ? TrackFlags.Loop : 0));
            double hw = p.hasHw ? p.hw : (p.t == "L" ? Math.Min(hwDef, 6.5) : hwDef);
            var pr = new Program
            {
                Flags = flags,
                Hw = hw,
                HasPitch = p.hasPitch,
                PitchTarget = p.pitch * D2R,
                Th0 = st.Th
            };
            switch (p.t)
            {
                case "S":
                    pr.Kind = 'S';
                    pr.Len = p.len;
                    break;
                case "T":
                {
                    double a = Math.Abs(p.ang) * D2R;
                    pr.Kind = 'T';
                    pr.Sign = Math.Sign(p.ang);
                    pr.K = 1.0 / p.r;
                    pr.Len = (p.r * a) / (1 - Ramp);
                    pr.Bank = p.bank * D2R;
                    break;
                }
                case "L":
                    pr.Kind = 'L';
                    pr.Len = 2 * Math.PI * p.r;
                    pr.Shape = p.a;
                    pr.Shift = p.shift;
                    break;
                case "G":
                    pr.Kind = 'G';
                    pr.Len = p.len;
                    pr.Gravity = g;
                    pr.V2 = p.v * p.v * (g / DesignGravity); // the gap's speed for this gravity (see DefaultGravity)
                    pr.Y0 = st.Y;
                    break;
                default:
                    throw new ArgumentException("unknown track piece " + p.t);
            }
            return pr;
        }

        // The frame from the turtle's yaw, pitch, bank and sideways drift: along (T), up (N), left (B).
        static Frame ComputeFrame(double psi, double th, double ph, double dD)
        {
            double sp = Math.Sin(psi), cp = Math.Cos(psi);
            double sTh = Math.Sin(th), cTh = Math.Cos(th);
            double sb = Math.Sin(ph), cb = Math.Cos(ph);
            double T0x = sp * cTh, T0y = sTh, T0z = cp * cTh;
            double N0x = -sp * sTh, N0y = cTh, N0z = -cp * sTh;
            double B0x = cp, B0z = -sp; // N0 x T0 (always level)
            double Nx = N0x * cb + B0x * sb, Ny = N0y * cb, Nz = N0z * cb + B0z * sb;
            double B1x = B0x * cb - N0x * sb, B1y = -N0y * sb, B1z = B0z * cb - N0z * sb;
            double sx = T0x + B1x * dD, sy = T0y + B1y * dD, sz = T0z + B1z * dD; // the turtle's step per metre
            double l = WackyTown.Driving.Mathx.Hypot3(sx, sy, sz);
            var f = new Frame { Step = l, Sx = sx, Sy = sy, Sz = sz };
            f.Tx = sx / l; f.Ty = sy / l; f.Tz = sz / l;
            f.Nx = Nx; f.Ny = Ny; f.Nz = Nz;
            f.Bx = Ny * f.Tz - Nz * f.Ty; f.By = Nz * f.Tx - Nx * f.Tz; f.Bz = Nx * f.Ty - Ny * f.Tx;
            return f;
        }

        // Lays the track down piece by piece. Same algorithm as buildTrack() in trackgeo.js.
        public static TrackPath Build(TrackData def, double g = DefaultGravity)
        {
            double hwDef = def.hw > 0 ? def.hw : 7;
            var st = new Turtle
            {
                X = def.at[0], Y = def.at[1], Z = def.at[2],
                Psi = def.yaw * D2R, Th = 0, Ph = 0, DD = 0,
                Hw = hwDef,
                Fl = (byte)(TrackFlags.Surf | TrackFlags.Rail)
            };
            var raw = new List<Sample>();
            var cps = new List<double>();
            var gaps = new List<GapInfo>();
            double? finish = null;
            double sig = 0, next = 0;

            void Emit(double x, double y, double z, double psi, double th, double ph, double dD, double hw, byte fl, int pieceIndex)
            {
                raw.Add(new Sample { X = x, Y = y, Z = z, Psi = psi, Th = th, Ph = ph, DD = dD, Hw = hw, Fl = fl, Pi = pieceIndex });
                next += TrackPath.Ds;
            }

            Emit(st.X, st.Y, st.Z, st.Psi, st.Th, st.Ph, st.DD, st.Hw, st.Fl, 0);
            for (int pi = 0; pi < def.pieces.Length; pi++)
            {
                PieceData p = def.pieces[pi];
                if (p.t == "CP") { cps.Add(sig); continue; }
                if (p.t == "FIN") { finish = sig; continue; }
                if (p.t == "G") gaps.Add(new GapInfo { S = sig, Len = p.len, V = p.v * Math.Sqrt(g / DesignGravity) });

                Program pr = MakeProgram(p, st, hwDef, g, def.rails);
                int n = Math.Max(1, (int)Math.Ceiling(pr.Len / 0.2));
                double h = pr.Len / n;
                double hw0 = st.Hw;
                double padEnd = p.pad ? 10 : -1;
                for (int k = 0; k < n; k++)
                {
                    double xa = (double)k / n, xm = (k + 0.5) / n, xb = (k + 1.0) / n;
                    // rates at the middle of the sub-step (midpoint rule), the state at its end
                    double thMid = st.Th + 0.5 * pr.Pitch(xa, st.Th, st.Y) * h;
                    double dpsi = pr.Yaw(xm) * h;
                    double dth = pr.Pitch(xm, thMid, st.Y) * h;
                    double phB = pr.BankAt(xb), dDB = pr.Drift(xb);
                    Frame fo = ComputeFrame(st.Psi + dpsi / 2, st.Th + dth / 2, (st.Ph + phB) / 2, (st.DD + dDB) / 2);
                    double dsig = fo.Step * h, dx = fo.Sx * h, dy = fo.Sy * h, dz = fo.Sz * h;
                    double u = xb * pr.Len;
                    double hwB = hw0 + (pr.Hw - hw0) * SStep(u / 12);
                    byte flB = (byte)(pr.Flags | (u <= padEnd ? TrackFlags.Pad : 0));
                    while (sig + dsig >= next - 1e-9)
                    {
                        double f = (next - sig) / dsig;
                        Emit(st.X + dx * f, st.Y + dy * f, st.Z + dz * f,
                             st.Psi + dpsi * f, st.Th + dth * f, st.Ph + (phB - st.Ph) * f,
                             st.DD + (dDB - st.DD) * f, st.Hw + (hwB - st.Hw) * f,
                             f < 0.5 ? st.Fl : flB, pi);
                    }
                    st.X += dx; st.Y += dy; st.Z += dz;
                    st.Psi += dpsi; st.Th += dth; st.Ph = phB; st.DD = dDB; st.Hw = hwB; st.Fl = flB;
                    sig += dsig;
                }
                st.Fl = pr.Flags;
                st.DD = 0;
                st.Th = Math.Atan2(Math.Sin(st.Th), Math.Cos(st.Th)); // a loop leaves the pitch a full turn up
            }

            int count = raw.Count;
            var path = new TrackPath
            {
                Name = def.name,
                Count = count,
                Length = (count - 1) * TrackPath.Ds,
                Finish = finish ?? ((count - 1) * TrackPath.Ds - 60),
                Checkpoints = cps,
                Gaps = gaps,
                P = new double[count * 3],
                T = new float[count * 3],
                N = new float[count * 3],
                B = new float[count * 3],
                Yaw = new float[count],
                Pitch = new float[count],
                Bank = new float[count],
                Hw = new float[count],
                Kn = new float[count],
                Kg = new float[count],
                Flags = new byte[count],
                Piece = new int[count]
            };
            for (int i = 0; i < count; i++)
            {
                Sample r = raw[i];
                Frame fo = ComputeFrame(r.Psi, r.Th, r.Ph, r.DD);
                path.P[i * 3] = r.X; path.P[i * 3 + 1] = r.Y; path.P[i * 3 + 2] = r.Z;
                path.T[i * 3] = (float)fo.Tx; path.T[i * 3 + 1] = (float)fo.Ty; path.T[i * 3 + 2] = (float)fo.Tz;
                path.N[i * 3] = (float)fo.Nx; path.N[i * 3 + 1] = (float)fo.Ny; path.N[i * 3 + 2] = (float)fo.Nz;
                path.B[i * 3] = (float)fo.Bx; path.B[i * 3 + 1] = (float)fo.By; path.B[i * 3 + 2] = (float)fo.Bz;
                path.Yaw[i] = (float)r.Psi; path.Pitch[i] = (float)r.Th; path.Bank[i] = (float)r.Ph;
                path.Hw[i] = (float)r.Hw; path.Flags[i] = r.Fl; path.Piece[i] = r.Pi;
            }
            // curvature: how fast the road's direction turns towards its up (Kn) and towards its left (Kg)
            for (int i = 0; i < count; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(count - 1, i + 1);
                double d = (b - a) * TrackPath.Ds;
                double dTx = ((double)path.T[b * 3] - path.T[a * 3]) / d;
                double dTy = ((double)path.T[b * 3 + 1] - path.T[a * 3 + 1]) / d;
                double dTz = ((double)path.T[b * 3 + 2] - path.T[a * 3 + 2]) / d;
                path.Kn[i] = (float)(dTx * path.N[i * 3] + dTy * path.N[i * 3 + 1] + dTz * path.N[i * 3 + 2]);
                path.Kg[i] = (float)(dTx * path.B[i * 3] + dTy * path.B[i * 3 + 1] + dTz * path.B[i * 3 + 2]);
            }
            return path;
        }

        // The road's frame at distance s along it, blended between samples and squared up again (frameAt).
        public static FrameInfo FrameAt(TrackPath tr, double s)
        {
            int n = tr.Count;
            int i = (int)Math.Floor(s / TrackPath.Ds);
            if (i < 0) i = 0; else if (i > n - 2) i = n - 2;
            double f = Math.Min(1, Math.Max(0, s / TrackPath.Ds - i)), g = 1 - f;
            int a = i * 3, b = a + 3;
            var o = new FrameInfo();
            o.X = tr.P[a] * g + tr.P[b] * f;
            o.Y = tr.P[a + 1] * g + tr.P[b + 1] * f;
            o.Z = tr.P[a + 2] * g + tr.P[b + 2] * f;
            double tx = tr.T[a] * g + tr.T[b] * f, ty = tr.T[a + 1] * g + tr.T[b + 1] * f, tz = tr.T[a + 2] * g + tr.T[b + 2] * f;
            double l = WackyTown.Driving.Mathx.Hypot3(tx, ty, tz);
            tx /= l; ty /= l; tz /= l;
            double nx = tr.N[a] * g + tr.N[b] * f, ny = tr.N[a + 1] * g + tr.N[b + 1] * f, nz = tr.N[a + 2] * g + tr.N[b + 2] * f;
            double dn = nx * tx + ny * ty + nz * tz;
            nx -= tx * dn; ny -= ty * dn; nz -= tz * dn;
            l = WackyTown.Driving.Mathx.Hypot3(nx, ny, nz);
            nx /= l; ny /= l; nz /= l;
            o.Tx = tx; o.Ty = ty; o.Tz = tz;
            o.Nx = nx; o.Ny = ny; o.Nz = nz;
            o.Bx = ny * tz - nz * ty; o.By = nz * tx - nx * tz; o.Bz = nx * ty - ny * tx;
            o.Hw = tr.Hw[i] * g + tr.Hw[i + 1] * f;
            o.Kn = tr.Kn[i] * g + tr.Kn[i + 1] * f;
            o.Kg = tr.Kg[i] * g + tr.Kg[i + 1] * f;
            o.I = f < 0.5 ? i : i + 1;
            o.Fl = tr.Flags[o.I];
            return o;
        }

        // Where the point (x, y, z) is relative to the road near sample `hint`: searches `back` samples behind and
        // `ahead` in front (locate in trackgeo.js).
        public static LocateInfo Locate(TrackPath tr, double x, double y, double z, double hint, int back, int ahead)
        {
            int center = (int)Math.Floor(hint);
            int i0 = Math.Max(0, center - back), i1 = Math.Min(tr.Count - 1, center + ahead);
            int best = -1;
            double bd = double.PositiveInfinity, bt = 0;
            for (int i = i0; i <= i1; i++)
            {
                int a = i * 3;
                double vx = x - tr.P[a], vy = y - tr.P[a + 1], vz = z - tr.P[a + 2];
                double t = vx * tr.T[a] + vy * tr.T[a + 1] + vz * tr.T[a + 2];
                if (t < -0.75 * TrackPath.Ds || t > 0.75 * TrackPath.Ds) continue;
                double ex = vx - tr.T[a] * t, ey = vy - tr.T[a + 1] * t, ez = vz - tr.T[a + 2] * t;
                double d2 = ex * ex + ey * ey + ez * ez;
                if (d2 < bd) { bd = d2; best = i; bt = t; }
            }
            var o = new LocateInfo();
            if (best < 0)
            {
                o.S = -1;
                o.Dist = double.PositiveInfinity;
                return o;
            }
            o.S = best * TrackPath.Ds + bt;
            o.Frame = FrameAt(tr, o.S);
            double px = x - o.Frame.X, py = y - o.Frame.Y, pz = z - o.Frame.Z;
            o.D = px * o.Frame.Bx + py * o.Frame.By + pz * o.Frame.Bz;
            o.H = px * o.Frame.Nx + py * o.Frame.Ny + pz * o.Frame.Nz;
            o.Dist = Math.Sqrt(bd);
            return o;
        }
    }
}
