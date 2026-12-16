using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // camera.js ChaseCam on the town's streets: the camera sits behind the car and above it, along where the car points with a little of
    // where it is sliding, and pulls in when a building is in the way. It widens with the speed and a boost, and shakes when the car is
    // knocked (main.js chase.bump). C cycles three exterior modes and the driver view. The camera works in the game's frame; the view turns its positions into Unity's.
    [Serializable] // ChaseCamera holds one in a public field, which Unity wants serializable
    public sealed class TownChase
    {
        struct Mode
        {
            public double Dist, H, Look, Ahead;
        }

        // camera.js MODES: how far behind, how high, how far down the view it looks, and how far ahead of the car it looks
        static readonly Mode[] Modes =
        {
            new Mode { Dist = 9.2, H = 3.5, Look = 1.5, Ahead = 4 },
            new Mode { Dist = 14.5, H = 6.2, Look = 1.2, Ahead = 6 },
            new Mode { Dist = 5.6, H = 2.3, Look = 1.6, Ahead = 8 },
        };

        readonly Func<double, double, double, bool> blocked; // is (x, y, z) inside something tall (the town's solids)?
        readonly Func<double, double, double> groundH;       // the height of the ground at (x, z)
        int mode;
        public bool DriverView => mode == 3;
        double yaw, y, d = Modes[0].Dist, fovAdd, shake, t;

        // Where the camera is and where it looks, in the game's frame, and its field of view. Each Update sets them.
        public double PosX, PosY, PosZ, LookX, LookY, LookZ, Fov;

        public TownChase(Func<double, double, double, bool> blocked, Func<double, double, double> groundH)
        {
            this.blocked = blocked;
            this.groundH = groundH;
        }

        // The name main.js toasts for a mode, after C.
        public static string ModeName(int m)
        {
            switch (m)
            {
                case 1: return "Far cam";
                case 2: return "Bumper cam";
                case 3: return "Driver view";
                default: return "Chase cam";
            }
        }

        // main.js C (the camera key): the next mode. The chase camera is the first.
        public int Cycle()
        {
            mode = (mode + 1) % (Modes.Length + 1);
            return mode;
        }

        // main.js reset(car): the camera drops in behind the car, with no smoothing.
        public void Reset(Car car)
        {
            yaw = car.Heading;
            y = car.Pos.Y;
            d = Modes[DriverView ? 0 : mode].Dist;
            Update(0, car, 1);
        }

        // main.js bump(s): a knock shakes the view for a moment, up to 1.2 of shake.
        public void Bump(double s)
        {
            shake = Math.Min(1.2, shake + s);
        }

        // camera.js blocked(x, y, z): is the point inside something tall? near holds the solids around it (the view queries them).
        // A solid lower than y does not count. A box counts within 0.6 m of its walls and a circle within 0.6 m of its edge, but a
        // pole or a tree never does, as the camera sees past them.
        public static bool IsBlocked(IReadOnlyList<TownSolid> near, double x, double y, double z)
        {
            for (int i = 0; i < near.Count; i++)
            {
                TownSolid o = near[i];
                if (o.Top < y) continue;
                if (!o.Circle)
                {
                    if (x > o.MinX - 0.6 && x < o.MaxX + 0.6 && z > o.MinZ - 0.6 && z < o.MaxZ + 0.6) return true;
                }
                else if ((x - o.X) * (x - o.X) + (z - o.Z) * (z - o.Z) < (o.R + 0.6) * (o.R + 0.6) && o.Kind != "pole" && o.Kind != "tree")
                {
                    return true;
                }
            }
            return false;
        }

        // camera.js update(dt, car, baseFov) for a car on the town's streets. With dt 0 (the game is paused) nothing eases.
        public void Update(double dt, Car car, double baseFov)
        {
            Mode m = Modes[DriverView ? 0 : mode];
            double sp = Math.Sqrt(car.Vel.X * car.Vel.X + car.Vel.Z * car.Vel.Z);
            t += dt;
            // follow a blend of where the car points and where it is actually going (drifts look great)
            double aim = car.Heading;
            if (sp > 4 && car.Speed > 1) aim = car.Heading + Mathx.WrapAngle(Math.Atan2(car.Vel.X, car.Vel.Z) - car.Heading) * 0.45;
            double k = dt > 0 ? 1 - Math.Exp(-(car.OnGround ? 5.5 : 2.5) * dt) : 1;
            yaw = Mathx.WrapAngle(yaw + Mathx.WrapAngle(aim - yaw) * k);
            y = dt > 0 ? Mathx.Damp(y, car.Pos.Y, car.OnGround ? 7 : 3.5, dt) : car.Pos.Y;
            double want = m.Dist + Mathx.Clamp(sp, 0, 45) * 0.045 + Mathx.Clamp(sp - 45, 0, 40) * 0.03;
            // pull in when a building is in the way
            double fx = Math.Sin(yaw), fz = Math.Cos(yaw);
            double h = m.H + Mathx.Clamp(sp, 0, 80) * 0.012;
            for (double s = 2.5; s <= want; s += 1.0)
            {
                double f = s / want;
                if (blocked(car.Pos.X - fx * s, y + 0.8 + (h - 0.8) * f, car.Pos.Z - fz * s))
                {
                    want = Math.Max(3.2, s - 1.2);
                    break;
                }
            }
            d = dt > 0 ? (want < d ? Mathx.Damp(d, want, 14, dt) : Mathx.Damp(d, want, 2.2, dt)) : want;
            double close = Mathx.Clamp((m.Dist - d) / m.Dist, 0, 1);
            double px = car.Pos.X - fx * d, py = y + h + close * 1.6, pz = car.Pos.Z - fz * d;
            // never dip below the felt
            double gh = groundH(px, pz);
            if (py < gh + 1) py = gh + 1;
            double lx = car.Pos.X + fx * m.Ahead, ly = y + m.Look, lz = car.Pos.Z + fz * m.Ahead;
            if (shake > 0.001)
            {
                double s = shake * 0.35;
                px += Math.Sin(t * 47) * s;
                py += Math.Sin(t * 61 + 1) * s * 0.7;
                shake = Math.Max(0, shake - dt * 2.5);
            }
            PosX = px; PosY = py; PosZ = pz;
            LookX = lx; LookY = ly; LookZ = lz;
            // camera.js fov: wider with the speed, and wider again on a boost, easing in and out
            double fovT = Mathx.Clamp((sp - 8) / 30, 0, 1) * 9 + Mathx.Clamp((sp - 38) / 42, 0, 1) * 6 + (car.Boost > 1 ? 6 : 0);
            fovAdd = dt > 0 ? Mathx.Damp(fovAdd, fovT, 3, dt) : fovT;
            Fov = baseFov + fovAdd;
        }
    }
}
