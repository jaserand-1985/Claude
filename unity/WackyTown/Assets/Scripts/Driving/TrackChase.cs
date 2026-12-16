using System;
using WackyTown.Tracks;

namespace WackyTown.Driving
{
    // camera.js ChaseCam for a car on a stunt track: the chase camera (ChaseCam.updateTrack), the view of a car that has
    // fallen off (watchFall), the speed zoom (fov) and the shake from knocks and landings (bump), plus reset and cycle.
    // It works in the game's frame, as trackgeo.js and the car do, and the Unity camera turns the result with
    // TrackView.ToUnity. The town part of camera.js, which pulls in towards buildings, needs the town's boxes and is
    // not ported yet.
    public sealed class TrackChase
    {
        // MODES in camera.js: how far behind the car the camera sits, how high, how far ahead it looks, and how high
        // above the car's up it looks. The modes are the chase cam (0), the far cam (1) and the bumper cam (2).
        public const int ModeCount = 4;

        public struct CamMode
        {
            public double Dist, H, Look, Ahead;
        }

        public static CamMode ModeOf(int mode)
        {
            switch (((mode % ModeCount) + ModeCount) % ModeCount)
            {
                case 3: // keep the chase pose warm while driving inside the car
                case 0: return new CamMode { Dist = 9.2, H = 3.5, Look = 1.5, Ahead = 4 };
                case 1: return new CamMode { Dist = 14.5, H = 6.2, Look = 1.2, Ahead = 6 };
                default: return new CamMode { Dist = 5.6, H = 2.3, Look = 1.6, Ahead = 8 };
            }
        }

        // The names the game's toasts give the modes.
        public static string ModeName(int mode)
        {
            switch (((mode % ModeCount) + ModeCount) % ModeCount)
            {
                case 0: return "Chase cam";
                case 1: return "Far cam";
                case 3: return "Driver view";
                default: return "Bumper cam";
            }
        }

        public int ModeIndex;          // this.mode
        public double D;               // this.d: how far behind the car the camera is now
        public double Shake, T;        // the shake still to do, and the clock it runs on
        public double FovAdd;          // the speed zoom, in degrees
        public double Fov;             // the camera's field of view, in degrees

        // The camera: where it is, which way is up for it, and where it looks (game frame).
        public double PosX, PosY, PosZ;
        public double UpX = 0, UpY = 1, UpZ = 0;
        public double LookX, LookY, LookZ;

        bool trkOn, wasGrounded, watchSet;
        double rel;                    // this.rel: the car's angle to the road, eased
        double ox, oy, oz;             // O: the offset from the car to the camera, eased
        double ux, uy, uz;             // U: the camera's up, eased
        double wX, wY, wZ;             // this.watch: where the camera stood when the car fell off

        // camera.js cycle(): the next mode, wrapping round.
        public int Cycle()
        {
            ModeIndex = (ModeIndex + 1) % ModeCount;
            return ModeIndex;
        }

        // camera.js bump(s): a knock, a landing or a boost shakes the view for a moment.
        public void Bump(double s)
        {
            Shake = Math.Min(1.2, Shake + s);
        }

        // camera.js reset(car): put the camera behind the car at once, as when a run starts.
        public void Reset(Car car)
        {
            D = ModeOf(ModeIndex).Dist;
            trkOn = false;
            watchSet = false;
            Update(0, car, 1);
        }

        // camera.js update(dt, car, baseFov) for a car on a stunt track. dt is the frame's time in seconds (0 snaps the
        // camera into place); baseFov is the field of view before the speed zoom, in degrees.
        public void Update(double dt, Car car, double baseFov)
        {
            TrackRider R = car.Trk;
            if (R == null) throw new InvalidOperationException("TrackChase follows a car on a stunt track; the town camera is not ported yet.");
            if ((R.Off || R.Fell) && trkOn)
            {
                WatchFall(dt, car, baseFov); // (paused too, so it holds still)
                return;
            }
            watchSet = false;

            CamMode M = ModeOf(ModeIndex);
            double sp = Hypot(car.Vel.X, car.Vel.Y, car.Vel.Z);
            double want = M.Dist + Clamp(sp, 0, 45) * 0.045 + Clamp(sp - 45, 0, 40) * 0.03;
            double h = M.H + Clamp(sp, 0, 80) * 0.012;

            // the targets for O (the offset from the car) and U (the up), and the direction the camera looks along
            double tx, ty, tz, tux, tuy, tuz, lx, ly, lz;
            if (R.Grounded)
            {
                // the way the car points, measured from the road's own direction (0: straight along it, + to the left)
                FrameInfo F = R.Fr;
                double r = R.Alpha;
                if (sp > 4 && car.Speed > 1)
                {
                    double vt = car.Vel.X * F.Tx + car.Vel.Y * F.Ty + car.Vel.Z * F.Tz;
                    double vb = car.Vel.X * F.Bx + car.Vel.Y * F.By + car.Vel.Z * F.Bz;
                    r += WrapAngle(Math.Atan2(vb, vt) - R.Alpha) * 0.45;
                }
                if (dt == 0 || !trkOn || !wasGrounded) rel = r;
                else rel = WrapAngle(rel + WrapAngle(r - rel) * (1 - Math.Exp(-5.5 * dt)));

                double cr = Math.Cos(rel), sr = Math.Sin(rel);
                // straight behind the car along that way, on the road's curve (back along it, and across it)
                FrameInfo Fc = TrackBuilder.FrameAt(R.Tr, Math.Max(0, R.S - D * cr));
                double dd = R.D - D * sr;
                tx = Fc.X + Fc.Bx * dd + Fc.Nx * h - car.Pos.X;
                ty = Fc.Y + Fc.By * dd + Fc.Ny * h - car.Pos.Y;
                tz = Fc.Z + Fc.Bz * dd + Fc.Nz * h - car.Pos.Z;
                tux = Fc.Nx; tuy = Fc.Ny; tuz = Fc.Nz;
                lx = F.Tx * cr + F.Bx * sr;
                ly = F.Ty * cr + F.By * sr;
                lz = F.Tz * cr + F.Bz * sr;
            }
            else
            {
                // in the air: the flight path's direction, levelled a little, and the car's up easing to the sky's
                double l = Math.Max(1, sp);
                double dx = car.Vel.X / l * 0.6 + R.Nose[0] * 0.4;
                double dy = car.Vel.Y / l * 0.3 + R.Nose[1] * 0.4;
                double dz = car.Vel.Z / l * 0.6 + R.Nose[2] * 0.4;
                double dl = Hypot(dx, dy, dz);
                if (dl == 0) dl = 1;
                dx /= dl; dy /= dl; dz /= dl;
                tux = R.Up[0] * 0.3; tuy = R.Up[1] * 0.3 + 0.7; tuz = R.Up[2] * 0.3;
                Normalize(ref tux, ref tuy, ref tuz);
                tx = -dx * D + tux * h;
                ty = -dy * D + tuy * h;
                tz = -dz * D + tuz * h;
                lx = dx; ly = dy; lz = dz;
            }
            wasGrounded = R.Grounded;

            if (dt == 0 || !trkOn)
            {
                ox = tx; oy = ty; oz = tz;
                ux = tux; uy = tuy; uz = tuz;
                D = want;
                trkOn = true;
            }
            else
            {
                D = Damp(D, want, 2.2, dt);
                double ko = 1 - Math.Exp(-(R.Grounded ? 9 : 3) * dt);
                double ku = 1 - Math.Exp(-(R.Grounded ? 7 : 2.5) * dt);
                ox += (tx - ox) * ko; oy += (ty - oy) * ko; oz += (tz - oz) * ko;
                ux += (tux - ux) * ku; uy += (tuy - uy) * ku; uz += (tuz - uz) * ku;
                Normalize(ref ux, ref uy, ref uz);
            }

            PosX = car.Pos.X + ox; PosY = car.Pos.Y + oy; PosZ = car.Pos.Z + oz;
            if (PosY < 1.5) PosY = 1.5; // the park floor
            LookX = car.Pos.X + lx * M.Ahead + ux * M.Look;
            LookY = car.Pos.Y + ly * M.Ahead + uy * M.Look;
            LookZ = car.Pos.Z + lz * M.Ahead + uz * M.Look;
            T += dt;
            if (Shake > 0.001)
            {
                double s = Shake * 0.35;
                PosX += Math.Sin(T * 47) * s;
                PosY += Math.Sin(T * 61 + 1) * s * 0.7;
                Shake = Math.Max(0, Shake - dt * 2.5);
            }
            UpX = ux; UpY = uy; UpZ = uz;
            Zoom(dt, sp, car, baseFov);
        }

        // camera.js fov(): the view widens with speed, and more while a boost is on.
        void Zoom(double dt, double sp, Car car, double baseFov)
        {
            double fovT = Clamp((sp - 8) / 30, 0, 1) * 9 + Clamp((sp - 38) / 42, 0, 1) * 6 + (car.Boost > 1 ? 6 : 0);
            FovAdd = dt > 0 ? Damp(FovAdd, fovT, 3, dt) : fovT;
            Fov = baseFov + FovAdd;
        }

        // camera.js watchFall: off the edge of the track the camera stays where the car went over, level, and zooms in as
        // the car gets further away.
        void WatchFall(double dt, Car car, double baseFov)
        {
            if (!watchSet)
            {
                wX = PosX; wY = PosY; wZ = PosZ;
                watchSet = true;
            }
            PosX = wX; PosY = wY; PosZ = wZ;
            double k = 1 - Math.Exp(-8 * dt);
            LookX += (car.Pos.X - LookX) * k;
            LookY += (car.Pos.Y - LookY) * k;
            LookZ += (car.Pos.Z - LookZ) * k;
            UpX = 0; UpY = 1; UpZ = 0;
            double away = Hypot(PosX - car.Pos.X, PosY - car.Pos.Y, PosZ - car.Pos.Z);
            double zoom = 2 * Math.Atan(11 / Math.Max(1, away)) * (180.0 / Math.PI);
            Fov = Damp(Fov, Clamp(zoom, 14, baseFov + FovAdd), 3, dt);
        }

        // The helpers of trackgeo.js's and util.js's maths, as the game uses them.
        static double Clamp(double v, double a, double b)
        {
            return v < a ? a : v > b ? b : v;
        }

        static double Damp(double a, double b, double lambda, double dt)
        {
            return a + (b - a) * (1 - Math.Exp(-lambda * dt));
        }

        static double WrapAngle(double a)
        {
            a = (a + Math.PI) % (Math.PI * 2);
            if (a < 0) a += Math.PI * 2;
            return a - Math.PI;
        }

        static double Hypot(double x, double y, double z)
        {
            return Math.Sqrt(x * x + y * y + z * z);
        }

        // three.js normalize(): divides by the length, or by 1 for a zero vector.
        static void Normalize(ref double x, ref double y, ref double z)
        {
            double l = Hypot(x, y, z);
            if (l == 0) l = 1;
            x /= l; y /= l; z /= l;
        }
    }
}
