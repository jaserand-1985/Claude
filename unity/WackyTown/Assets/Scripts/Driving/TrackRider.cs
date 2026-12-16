using System;
using WackyTown.Tracks;

namespace WackyTown.Driving
{
    // Driving on a stunt track (trackride.js). On the road a car's place is kept in road terms: how far along it is
    // (S) and how far left of the centre line (D), with the speeds split into along and across. A banked turn, a hill
    // or a loop (upside down at the top) then drives like a flat road whose frame turns under the car. The road presses
    // up on the tyres with what it takes to bend the car's path plus gravity; when that would have to pull instead of
    // push (a fast crest, too slow at the top of a loop) the car leaves the road and flies until it meets the road
    // again. Cushioned rails keep it on the road, but a car in the air higher than they stand can sail over them: then
    // it is off the track, tumbling, and once it comes down on the park floor or on another stretch of road it is put
    // back at its last checkpoint.
    public sealed class TrackRider
    {
        public const double Floor = 0.6;     // FLOOR: the park floor (the car's origin height when lying on it)
        public const double RailGive = 0.6;  // RAIL_GIVE: the rails soak up part of a knock
        public const double RailTop = 2;     // RAIL_TOP: the rails stand a metre high; a car this high in the air goes over
        public const double Lie = 0.9;       // LIE: seconds a car that fell lies where it came down
        public const double FallMax = 3.2;   // FALL_MAX: seconds of falling, off the track, before it is put back anyway

        public readonly Car Car;
        public readonly TrackPath Tr;
        public readonly double G;

        public double S, D, Alpha;           // distance along, distance left of centre, the car's yaw off the road
        public bool Grounded = true;
        // Opt-in for the local track player. The unmodified driver remains the reference
        // simulation used for AI, offline comparisons and the standalone previews.
        public bool DriftControls;
        double slide, railTimer;
        public double Hint, PrevH, PadT;
        public bool Fell;
        public double FallT;
        public bool Respawned;
        public bool Off, WentOff, Over;
        public double Tumble;
        public double LieY = Floor;
        public double SafeS, LastS;

        internal readonly double[] Nose = { 0, 0, 1 }; // f: the way the nose points, square to the road's up
        internal readonly double[] Up = { 0, 1, 0 };   // n: the car's up
        public FrameInfo Fr;                           // the road's frame at S (the last one computed)

        public TrackRider(Car car, TrackPath tr, double grav)
        {
            Car = car;
            Tr = tr;
            G = grav;
            car.Trk = this;
        }

        // Put the car on the road at s, d (left of centre), facing along it at `speed`
        public void Place(double s, double d, double speed = 0)
        {
            Car c = Car;
            slide = railTimer = 0;
            c.Placement++;
            Hint = s;
            FrameInfo F = FrameAt(s);
            S = s; D = d; Alpha = 0; Grounded = true; Fell = false; FallT = 0; PadT = 0;
            Off = false; Over = false; Tumble = 0;
            c.Vel.Set(F.Tx * speed, F.Ty * speed, F.Tz * speed);
            c.YawRate = 0; c.Vy = 0; c.OnGround = true; c.Air = 0; c.Slip = 0; c.Sunk = false;
            c.Pitch = c.PitchV = c.Roll = c.RollV = c.Squash = c.SquashV = 0;
            Pose(F, speed, 0);
        }

        public void Respawn(double speed = 20)
        {
            Place(SafeS, 0, speed);
            Respawned = true;
        }

        // One fixed step of the car on the track
        public void Step(double dt)
        {
            Car c = Car;
            // a bad number must never strand a car: put it back at the last checkpoint
            if (!Mathx.IsFinite(S + D + Alpha + c.Pos.X + c.Pos.Y + c.Pos.Z + c.Vel.X + c.Vel.Y + c.Vel.Z + c.YawRate)) Respawn();
            railTimer = Math.Max(0, railTimer - dt);
            c.AbilityTick(dt);
            if (PadT > 0)
            {
                PadT -= dt;
                c.Boost = Math.Max(c.Boost, 1.12);
                c.BoostAcc = Math.Max(c.BoostAcc, 2.4);
            }
            if (Fell) Lying(dt);
            else
            {
                if (Grounded && !c.OnGround) Leave(c.Vy); // a Spring Jump or a Sprinkle Blast threw it up
                if (Grounded) Ground(dt); else Air(dt);
            }
            c.Springs(dt, c.Speed);
        }

        // World position, heading and the numbers the rest of the game reads, from the road frame F at (vt, vb)
        void Pose(FrameInfo F, double vt, double vb)
        {
            Car c = Car;
            double d = D, ca = Math.Cos(Alpha), sa = Math.Sin(Alpha);
            c.Pos.Set(F.X + F.Bx * d, F.Y + F.By * d, F.Z + F.Bz * d);
            c.Vel.Set(F.Tx * vt + F.Bx * vb, F.Ty * vt + F.By * vb, F.Tz * vt + F.Bz * vb);
            double[] f = Nose, n = Up;
            f[0] = F.Tx * ca + F.Bx * sa; f[1] = F.Ty * ca + F.By * sa; f[2] = F.Tz * ca + F.Bz * sa;
            n[0] = F.Nx; n[1] = F.Ny; n[2] = F.Nz;
            TurnHeading();
            c.Speed = vt * ca + vb * sa;
            c.Vy = c.Vel.Y;
            c.OnGround = true;
        }

        void TurnHeading()
        {
            double[] f = Nose;
            if (f[0] * f[0] + f[2] * f[2] > 0.04) Car.Heading = Math.Atan2(f[0], f[2]);
        }

        // ---- on the road
        public static double Steering(double current, bool left, bool right, double stick, double dt)
        {
            if (!left && !right && Math.Abs(stick) < .08) return 0;
            if (left && right) return 0;
            if (left || right)
            {
                double target = left ? -1 : 1;
                // Drop the previous direction immediately on a reversal.
                if (target * current < 0) current = 0;
                return current + Mathx.Clamp(target - current, -7 * dt, 7 * dt);
            }
            return Mathx.Clamp(stick, -1, 1);
        }

        // Slip is the angle from the nose to the velocity. Existing momentum rotates
        // gradually into the turn. Never rotate the velocity outwards to fake a drift.
        void Drift(double dt, double forward, double lateral, double load, bool loop)
        {
            Car c = Car;
            double steer = Math.Abs(c.Steer);
            bool braking = c.Brake > .1 && c.Throttle > .1 && steer > .12;
            double power = Mathx.Clamp((steer - .62) / .38, 0, 1);
            double request = c.Handbrake ? 1 : braking ? .96 : .52 * power;
            request *= Mathx.Clamp((forward - 6) / 12, 0, 1);
            if (loop) request = 0;
            slide = Mathx.Damp(slide, request, request > slide ? 17 : 5.5, dt);
            double grip = Mathx.Clamp(load, .45, 1.6);
            if (forward < 4 || loop)
            {
                c.Drive(dt, forward, lateral, grip, 0);
                return;
            }

            double speed = Math.Sqrt(forward * forward + lateral * lateral);
            c.Drive(dt, speed, lateral, grip, 0, trackDrift: true);
            double slip = Math.Atan2(lateral, forward);
            bool counter = slip * c.Steer < -.015;
            double response = counter ? .075 : .055 + .48 * slide;
            double decay = Math.Exp(-dt * Mathx.Clamp(c.GripBoost * grip, .55, 1.6) / response);
            double angle = Mathx.Clamp(slip * decay, -.58, .58);
            double exit = c.Vf;
            if (c.Handbrake) exit += speed * .68 * dt;
            else if (braking) exit += c.Spec.Brake * c.Brake * .63 * dt;
            exit *= 1 - dt * Math.Abs(angle) * .23;
            c.Vf = exit * Math.Cos(angle);
            c.Vl = exit * Math.Sin(angle);
            c.Slip = Math.Abs(c.Vl);
        }

        void Ground(double dt)
        {
            Car c = Car;
            TrackPath tr = Tr;
            double g = G;
            FrameInfo F = FrameAt(S);
            double vt = c.Vel.X * F.Tx + c.Vel.Y * F.Ty + c.Vel.Z * F.Tz;
            double vb = c.Vel.X * F.Bx + c.Vel.Y * F.By + c.Vel.Z * F.Bz;
            // how hard the road presses on the tyres, in g: bending the path towards the road's up takes vt^2 kn
            double load = (vt * vt * F.Kn + g * F.Ny) / g;
            if (load < 0) { Leave(0); Air(dt); return; }
            // gravity along and across the road (down hills, down a banked turn's slope)
            vt -= g * F.Ty * dt;
            vb -= g * F.By * dt;
            double ca = Math.Cos(Alpha), sa = Math.Sin(Alpha);
            if (DriftControls) Drift(dt, vt * ca + vb * sa, vt * sa - vb * ca, load, (F.Fl & TrackFlags.Loop) != 0);
            else c.Drive(dt, vt * ca + vb * sa, vt * sa - vb * ca, Mathx.Clamp(load, 0.45, 1.6), 0);
            double vf = c.Vf, vl = c.Vl;
            vt = vf * ca + vl * sa;
            vb = vf * sa - vl * ca;
            if ((F.Fl & TrackFlags.Loop) != 0) // loops hold the car in line (it can't see where it's going up there)
            {
                vb *= 1 - Math.Min(1, 3 * dt);
                c.YawRate += (-Alpha * 5 - c.YawRate) * Math.Min(1, 6 * dt);
            }
            // along the road: the centre line moves faster than the car on the inside of a turn
            double ds = (vt * dt) / Math.Max(0.3, 1 - D * F.Kg), turn = F.Kg * ds;
            double ct = Math.Cos(turn), st = Math.Sin(turn);
            double vt2 = vt * ct + vb * st;
            vb = vb * ct - vt * st;
            vt = vt2; // the road turns under the car
            Alpha = Mathx.WrapRide(Alpha + c.YawRate * dt - turn);
            D += vb * dt;
            S += ds;
            if (S < 0) { S = 0; if (vt < 0) vt = -vt * 0.3; }
            if (S > tr.Length - 1)
            {
                S = tr.Length - 1;
                if (vt > 0) { Bump(vt, "wall", F.Tx, F.Ty, F.Tz); vt = -vt * 0.3; }
            }
            F = FrameAt(S);
            if ((F.Fl & TrackFlags.Surf) == 0) { Pose(F, vt, vb); Leave(0); return; } // off the lip of a gap
            // the edges: cushioned rails, or off the side
            double ext = c.W * 0.5 * Math.Abs(Math.Cos(Alpha)) + c.L * 0.5 * Math.Abs(Math.Sin(Alpha));
            if (DriftControls) ext = c.W * .47 + c.Half * Math.Abs(Math.Sin(Alpha));
            double lim = F.Hw - ext, sd = Mathx.Sign(D);
            // running along a rail turns the nose to run with it
            if ((F.Fl & TrackFlags.Rail) != 0 && Math.Abs(D) > lim - 0.5 && Alpha * sd > 0)
                Alpha -= sd * Math.Min(Math.Abs(Alpha), dt * (0.6 + Math.Abs(vt) * 0.05));
            if (Math.Abs(D) > lim)
            {
                if ((F.Fl & TrackFlags.Rail) != 0)
                {
                    D = sd * lim;
                    double outv = vb * sd;
                    if (outv > 0)
                    {
                        if (DriftControls)
                        {
                            // Return just the outward component. Avoid a steering kick or repeated
                            // rebounds when the player is still pressing into the rail.
                            vb = -sd * (railTimer > 0 ? 0 : Math.Min(5.5, outv * .35));
                            if (Alpha * sd > 0 && vt > 0) Alpha *= .15;
                            if (c.YawRate * sd > 0) c.YawRate = 0;
                            if (railTimer <= 0 && outv > 2)
                            {
                                Bump(outv * RailGive, "rail", F.Bx * sd, F.By * sd, F.Bz * sd);
                                c.SquashV -= Math.Min(3, outv * .1);
                                railTimer = .2;
                            }
                        }
                        else
                        {
                            vb -= sd * outv * 1.3;
                            vt *= 1 - Math.Min(0.25, outv * 0.012);
                            c.YawRate += -sd * Mathx.Sign(vt) * Math.Min(2, outv * 0.25); // the rail turns the nose back in
                            c.RollV -= sd * outv * 0.04;
                            c.SquashV -= outv * 0.1;
                            if (outv > 2.5) Bump(outv * RailGive, "rail", F.Bx * sd, F.By * sd, F.Bz * sd);
                        }
                    }
                }
                else if (Math.Abs(D) > F.Hw + 0.4) // over the edge, and clear of it
                {
                    Pose(F, vt, vb + sd * 1.5);
                    Leave(0);
                    GoOff(sd, vb * sd);
                    return;
                }
            }
            if ((F.Fl & TrackFlags.Pad) != 0 && PadT == 0) { PadT = 1.3; c.Events.Add(new CarEvent { T = "pad" }); }
            Pose(F, vt, vb);
            c.Surface = "road";
            c.Air = 0;
            LastS = S;
            Hint = S;
        }

        // a knock of s m/s; (dx, dy, dz) points from the car's middle to where it was hit
        void Bump(double s, string kind, double dx, double dy, double dz)
        {
            Car c = Car;
            double r = kind == "rail" ? c.W * 0.5 : c.L * 0.5;
            c.Events.Add(new CarEvent
            {
                T = "hit", S = s, X = c.Pos.X + dx * r, Y = c.Pos.Y + dy * r + 0.6, Z = c.Pos.Z + dz * r, Kind = kind,
            });
        }

        // Off the track: over an open edge (sd: 1 left, -1 right; outv: how fast it went over). It rolls over as it
        // falls, the way it went.
        void GoOff(double sd, double outv)
        {
            if (Off) return;
            Off = true;
            WentOff = true;
            Tumble = -sd * Mathx.Clamp(1.2 + outv * 0.35, 1.2, 4.5);
        }

        // Leave the road with the current velocity, plus a pop up off it (a jump, a blast)
        void Leave(double pop)
        {
            Car c = Car;
            double[] n = Up;
            Grounded = false;
            PrevH = 0.02;
            Hint = S;
            if (pop > 0)
            {
                c.Vel.X += n[0] * pop;
                c.Vel.Y += n[1] * pop;
                c.Vel.Z += n[2] * pop;
            }
            c.OnGround = false;
            c.Air = 0;
            c.Vy = c.Vel.Y;
        }

        // ---- in the air
        void Air(double dt)
        {
            Car c = Car;
            double g = G;
            double[] f = Nose, n = Up;
            c.Air += dt;
            c.Vel.Y -= g * dt;
            c.Vel.MultiplyScalar(1 - 0.01 * dt);
            c.Pos.X += c.Vel.X * dt;
            c.Pos.Y += c.Vel.Y * dt;
            c.Pos.Z += c.Vel.Z * dt;
            c.Vy = c.Vel.Y;
            c.Slip = 0;
            // a little air control: the nose turns round the car's up
            if (DriftControls)
            {
                slide = Mathx.Damp(slide, 0, 6, dt);
                c.YawRate = Mathx.DampRide(c.YawRate, c.Steer * .95, 10, dt);
            }
            else c.YawRate = Mathx.DampRide(c.YawRate, c.Steer * 1.4, 3, dt);
            RideMath.Rot(f, n, c.YawRate * dt);
            // find the road under (or around) the car, and turn the car to meet it
            LocateInfo L = TrackBuilder.Locate(Tr, c.Pos.X, c.Pos.Y, c.Pos.Z, Hint, 40, 90);
            FrameInfo Lf = L.Frame;
            double ux = 0, uy = 1, uz = 0;
            if (L.S >= 0 && L.Dist < 45)
            {
                Hint = L.S;
                S = L.S;
                if (L.H > -1) { ux = Lf.Nx; uy = Lf.Ny; uz = Lf.Nz; }
                // well below the road (beside it, or under the far side of a gap it fell short of): off the track
                if (!Off && L.H < -3 && (Lf.Fl & TrackFlags.Surf) != 0)
                {
                    double sideways = Mathx.Sign(L.D) == 0 ? 1 : Mathx.Sign(L.D);
                    GoOff(sideways, Math.Abs(c.Vel.X * Lf.Bx + c.Vel.Y * Lf.By + c.Vel.Z * Lf.Bz));
                }
                // the rails: a car flung sideways into them bounces back in, unless it gets to them higher in the air
                // than they stand: then over it goes (and stays over, even once it drops below their top)
                double railTop = DriftControls ? 1.15 : RailTop;
                double lim = Lf.Hw - 1.1;
                if (Math.Abs(L.D) <= lim) Over = false;
                else if (!Off && !Over && (Lf.Fl & TrackFlags.Rail) != 0 && L.H >= railTop) Over = true;
                if (!Off && !Over && (Lf.Fl & TrackFlags.Rail) != 0 && L.H > -0.5 && L.H < railTop && Math.Abs(L.D) > lim)
                {
                    double sd = Mathx.Sign(L.D), back = Math.Abs(L.D) - lim;
                    c.Pos.X -= Lf.Bx * back * sd;
                    c.Pos.Y -= Lf.By * back * sd;
                    c.Pos.Z -= Lf.Bz * back * sd;
                    double outv = (c.Vel.X * Lf.Bx + c.Vel.Y * Lf.By + c.Vel.Z * Lf.Bz) * sd;
                    if (outv > 0)
                    {
                        c.Vel.X -= Lf.Bx * outv * sd * 1.3;
                        c.Vel.Y -= Lf.By * outv * sd * 1.3;
                        c.Vel.Z -= Lf.Bz * outv * sd * 1.3;
                        if (outv > 2.5) Bump(outv * RailGive, "rail", Lf.Bx * sd, Lf.By * sd, Lf.Bz * sd);
                    }
                    L.D = sd * lim;
                }
                if (L.H <= 0 && L.H > -2.5 && Math.Abs(L.D) < (Over ? lim : Lf.Hw + 0.3) && (Lf.Fl & TrackFlags.Surf) != 0)
                {
                    double vn = c.Vel.X * Lf.Nx + c.Vel.Y * Lf.Ny + c.Vel.Z * Lf.Nz;
                    if (PrevH > -0.6)
                    {
                        if (vn < 0.5)
                        {
                            if (Off) DownOn(c.Pos.X - Lf.Nx * L.H, c.Pos.Y - Lf.Ny * L.H, c.Pos.Z - Lf.Nz * L.H); // off is off
                            else Land(L, -vn);
                            return;
                        }
                    }
                    else if (L.H > -2) // came up short: off the front of the slab and down
                    {
                        double vt = c.Vel.X * Lf.Tx + c.Vel.Y * Lf.Ty + c.Vel.Z * Lf.Tz;
                        if (vt > 0)
                        {
                            c.Vel.X -= Lf.Tx * vt * 1.3;
                            c.Vel.Y -= Lf.Ty * vt * 1.3;
                            c.Vel.Z -= Lf.Tz * vt * 1.3;
                            Bump(vt, "wall", Lf.Tx, Lf.Ty, Lf.Tz);
                        }
                    }
                }
                PrevH = L.H;
            }
            if (Off)
            {
                RideMath.Rot(n, f, Tumble * dt); // tumbling over and over
                // another stretch of road right under it: it comes down on that
                double bx, by, bz;
                if (RideMath.RoadBeneath(Tr, c.Pos.X, c.Pos.Y, c.Pos.Z, Hint, out bx, out by, out bz))
                {
                    DownOn(bx, by, bz);
                    return;
                }
                if (c.Air > FallMax) { Respawn(); return; }
            }
            else RideMath.TurnTo(n, ux, uy, uz, 2.6 * dt);
            // keep the nose square to the up
            double fd = f[0] * n[0] + f[1] * n[1] + f[2] * n[2];
            f[0] -= n[0] * fd;
            f[1] -= n[1] * fd;
            f[2] -= n[2] * fd;
            RideMath.Norm(f);
            TurnHeading();
            c.Speed = c.Vel.X * f[0] + c.Vel.Y * f[1] + c.Vel.Z * f[2];
            c.OnGround = false;
            if (c.Pos.Y < Floor) // down on the park floor
            {
                double impact = -c.Vel.Y;
                c.Pos.Y = Floor;
                c.Vel.Y = 0;
                c.Vel.MultiplyScalar(0.35);
                c.SquashV -= Math.Min(12, impact) * 0.5;
                c.Events.Add(new CarEvent { T = "land", S = Math.Min(impact, 14), Air = 0 });
                Fell = true;
                FallT = 0;
                LieY = Floor;
            }
        }

        // a car off the track comes down on a stretch of road (x, y, z on its surface): it lies there till it's put back
        void DownOn(double x, double y, double z)
        {
            Car c = Car;
            c.Pos.Set(x, y, z);
            c.Vel.Set(0, 0, 0); // (on the road a car's origin is the road surface)
            c.SquashV -= 5;
            c.Events.Add(new CarEvent { T = "land", S = 10, Air = 0 });
            Fell = true;
            FallT = 0;
            LieY = y;
        }

        void Land(LocateInfo L, double impact)
        {
            Car c = Car;
            FrameInfo Lf = L.Frame;
            S = L.S;
            D = Mathx.Clamp(L.D, -Lf.Hw + 1, Lf.Hw - 1);
            double vt = c.Vel.X * Lf.Tx + c.Vel.Y * Lf.Ty + c.Vel.Z * Lf.Tz;
            double vb = c.Vel.X * Lf.Bx + c.Vel.Y * Lf.By + c.Vel.Z * Lf.Bz;
            double[] f = Nose;
            Alpha = Math.Atan2(f[0] * Lf.Bx + f[1] * Lf.By + f[2] * Lf.Bz, f[0] * Lf.Tx + f[1] * Lf.Ty + f[2] * Lf.Tz);
            c.SquashV -= impact * 0.55;
            c.PitchV += impact * 0.15;
            c.Events.Add(new CarEvent { T = "land", S = impact, Air = c.Air });
            Grounded = true;
            PrevH = 0;
            FrameAt(S);
            Pose(Fr, vt, vb);
            if (impact > 7) Leave(impact * 0.22); // plush bounce
            else c.Air = 0;
        }

        // lying on the park floor until put back on the road
        void Lying(double dt)
        {
            Car c = Car;
            FallT += dt;
            c.Vel.MultiplyScalar(Math.Exp(-3 * dt));
            c.Vel.Y = 0;
            c.Pos.X += c.Vel.X * dt;
            c.Pos.Z += c.Vel.Z * dt;
            c.Pos.Y = LieY + (1 - Up[1]) * c.H * 0.5; // on its side or roof: higher
            c.Speed = 0;
            c.OnGround = false;
            c.YawRate = 0;
            RideMath.TurnTo(Up, 0, 1, 0, 4 * dt); // flops back onto its wheels
            double[] f = Nose;
            double fd = f[0] * Up[0] + f[1] * Up[1] + f[2] * Up[2];
            f[0] -= Up[0] * fd;
            f[1] -= Up[1] * fd;
            f[2] -= Up[2] * fd;
            RideMath.Norm(f);
            if (FallT > Lie) Respawn();
        }

        // The road frame at s, kept as this rider's current frame (trackride.js frameAt(tr, s, this.F))
        public FrameInfo FrameAt(double s)
        {
            Fr = TrackBuilder.FrameAt(Tr, s);
            return Fr;
        }
    }

    // The vector helpers trackride.js uses on the car's nose and up
    public static class RideMath
    {
        // a unit vector, pushed back out to length 1 (JavaScript: Math.hypot(...) || 1)
        public static void Norm(double[] v)
        {
            double l = Mathx.Hypot3(v[0], v[1], v[2]);
            if (l == 0 || double.IsNaN(l)) l = 1;
            v[0] /= l;
            v[1] /= l;
            v[2] /= l;
        }

        // turn unit vector v towards (x, y, z) by at most `step` radians
        public static void TurnTo(double[] v, double x, double y, double z, double step)
        {
            double d = Mathx.Clamp(v[0] * x + v[1] * y + v[2] * z, -1, 1), ang = Math.Acos(d);
            if (ang < 1e-5) return;
            double k = Math.Min(1, step / ang);
            v[0] += (x - v[0]) * k;
            v[1] += (y - v[1]) * k;
            v[2] += (z - v[2]) * k;
            if (v[0] * v[0] + v[1] * v[1] + v[2] * v[2] < 1e-6) v[0] += 0.01; // exactly opposite: nudge
            Norm(v);
        }

        // rotate f about the unit axis u by angle a (Rodrigues; f is square to u)
        public static void Rot(double[] f, double[] u, double a)
        {
            if (Math.Abs(a) < 1e-7) return;
            double c = Math.Cos(a), s = Math.Sin(a);
            double cx = u[1] * f[2] - u[2] * f[1], cy = u[2] * f[0] - u[0] * f[2], cz = u[0] * f[1] - u[1] * f[0];
            f[0] = f[0] * c + cx * s;
            f[1] = f[1] * c + cy * s;
            f[2] = f[2] * c + cz * s;
        }

        // move a rider by (x, y, z): on the road that is along and across it
        public static void Shove(TrackRider r, double x, double y, double z, double k)
        {
            Car c = r.Car;
            if (r.Grounded)
            {
                FrameInfo F = r.Fr;
                r.S += (x * F.Tx + y * F.Ty + z * F.Tz) * k;
                r.D += (x * F.Bx + y * F.By + z * F.Bz) * k;
            }
            c.Pos.X += x * k;
            c.Pos.Y += y * k;
            c.Pos.Z += z * k;
        }

        // how much a push along n turns this car (the sideways part of the push, relative to the nose)
        public static double Side(TrackRider r, double nx, double ny, double nz)
        {
            double[] f = r.Nose, u = r.Up;
            double lx = u[1] * f[2] - u[2] * f[1], ly = u[2] * f[0] - u[0] * f[2], lz = u[0] * f[1] - u[1] * f[0];
            return nx * lx + ny * ly + nz * lz;
        }

        // The road surface right under (x, y, z), if the point is just reaching it from above (any stretch of the track
        // that faces up, other than the one round sample `hint` it went off). Returns false if there is none.
        public static bool RoadBeneath(TrackPath tr, double x, double y, double z, double hint, out double ox, out double oy, out double oz)
        {
            double[] P = tr.P;
            float[] T = tr.T, N = tr.N, B = tr.B;
            ox = 0; oy = 0; oz = 0;
            for (int i = 0; i < tr.Count; i++)
            {
                int a = i * 3;
                double vx = x - P[a], vz = z - P[a + 2], r = tr.Hw[i] + 1.2;
                if (vx * vx + vz * vz > r * r || (tr.Flags[i] & TrackFlags.Surf) == 0 || N[a + 1] < 0.35 || Math.Abs(i - hint) < 50)
                    continue;
                double vy = y - P[a + 1];
                double t = vx * T[a] + vy * T[a + 1] + vz * T[a + 2];
                if (t < -0.75 * TrackPath.Ds || t > 0.75 * TrackPath.Ds) continue;
                double d = vx * B[a] + vy * B[a + 1] + vz * B[a + 2];
                if (Math.Abs(d) > tr.Hw[i] + 0.75) continue;
                double h = vx * N[a] + vy * N[a + 1] + vz * N[a + 2];
                if (h > 0.4 || h < -1.6) continue;
                ox = P[a] + B[a] * d + T[a] * t;
                oy = P[a + 1] + B[a + 1] * d + T[a + 1] * t;
                oz = P[a + 2] + B[a + 2] * d + T[a + 2] * t;
                return true;
            }
            return false;
        }
    }
}
