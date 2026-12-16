using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // The town streets: vehicles.js's Car where it is not on a stunt track. Car.cs keeps what the track and the streets share (the drive,
    // the springs, the special, the damage and the wear). This part is the car's step on the streets (Car.step's non-track branch),
    // where it is put and where it respawns, and its hits on the town's solids and on other cars (collideStatic, hitStatic,
    // collideCars). It follows vehicles.js line for line, so TrackCheck --town-car can diff it against the browser.
    public sealed partial class Car
    {
        public TownLayout Town;                      // the town the car drives in (bound by the game)
        public TownBuilder Builder;                  // and its solids
        public double SafeX, SafeZ, SafeH, SafeT;    // the last safe road spot, and the time since it was taken
        Func<double> rand;                           // the source of the splash draw (vehicles.js's Math.random)
        readonly List<TownSolid> found = new List<TownSolid>();

        // The part of the car that a townsperson sees (IDanger): where it is, how fast it goes, and its half width.
        public Vec3 Position { get { return Pos; } }
        public Vec3 Velocity { get { return Vel; } }
        public double Radius { get { return R; } }

        public void Bind(TownLayout town, TownBuilder builder)
        {
            Town = town;
            Builder = builder;
        }

        // The two circles the car is made of, as x, z, x, z pairs (vehicles.js's circles()).
        public double[] Circles()
        {
            double fx = JsMath.Sin(Heading), fz = JsMath.Cos(Heading);
            return new[] { Pos.X + fx * Half, Pos.Z + fz * Half, Pos.X - fx * Half, Pos.Z - fz * Half };
        }

        // vehicles.js's place: on the ground at (x, z), facing heading, at rest, and that spot is the safe one. (vehicles.js also syncs the
        // body here, which only draws it.)
        public void Place(double x, double z, double heading)
        {
            Placement++;
            Pos.Set(x, Town.GroundAt(x, z).H, z);
            Heading = heading;
            Vel.Set(0, 0, 0);
            YawRate = 0;
            Vy = 0;
            OnGround = true;
            Air = 0;
            SlopeVy = 0;
            SafeX = x;
            SafeZ = z;
            SafeH = heading;
            SafeT = 0;
        }

        // vehicles.js's respawn: back to the last safe road spot, after a dunk in the river.
        public void Respawn()
        {
            Place(SafeX, SafeZ, SafeH);
            Sunk = false;
        }

        // The streets' part of vehicles.js's recover: a lost safe spot goes back to the origin, then the car is put back there.
        void RecoverTown()
        {
            if (!Mathx.IsFinite(SafeX + SafeZ + SafeH))
            {
                SafeX = 0;
                SafeZ = 0;
                SafeH = 0;
                SafeT = 0;
            }
            Respawn();
        }

        // vehicles.js's step on the streets: the ground under the wheels sets the grip and drag, the car drives or falls, it moves and
        // follows the ground (bouncing off a wall-like step), it sinks in the river or lands on a ramp, and it hits what stands in its way.
        void StepTown(double dt)
        {
            TownLayout T = Town;
            double fx = JsMath.Sin(Heading), fz = JsMath.Cos(Heading), rx = -fz, rz = fx;
            double vf = Vel.X * fx + Vel.Z * fz;
            double vl = Vel.X * rx + Vel.Z * rz;
            TownGround g = T.GroundAt(Pos.X, Pos.Z);
            Surface = g.Type;
            AbilityTick(dt);
            if (OnGround)
            {
                double gripMul = 1, drag = 0;
                if (g.Type == "grass")
                {
                    drag = 0.35;
                    gripMul = 0.85;
                }
                else if (g.Type == "pond")
                {
                    drag = 1.6;
                    gripMul = 0.6;
                    if (Math.Abs(vf) > 4 && rand() < 0.5) Events.Add(new CarEvent { T = "splash", S = Math.Abs(vf), Small = true });
                }
                Drive(dt, vf, vl, gripMul, drag);
                vf = Vf;
                vl = Vl;
            }
            else
            {
                Vy -= CarConstants.Gravity * dt;
                YawRate *= 1 - 0.6 * dt;
                vf *= 1 - 0.02 * dt;
                Slip = 0;
            }
            Vel.X = fx * vf + rx * vl;
            Vel.Z = fz * vf + rz * vl;
            Heading = Mathx.WrapAngle(Heading + YawRate * dt);
            Speed = vf;

            // move and follow the ground
            double px = Pos.X, pz = Pos.Z;
            double nx = px + Vel.X * dt, nz = pz + Vel.Z * dt;
            TownGround gN = T.GroundAt(nx, nz);
            if (OnGround)
            {
                if (gN.H > Pos.Y + 0.75)
                {
                    // a wall-like step (the back of a ramp, a hedge): bounce off it
                    double d = Mathx.Hypot2(Vel.X, Vel.Z);
                    if (d == 0 || double.IsNaN(d)) d = 1;
                    HitStatic(-Vel.X / d, -Vel.Z / d, 0.01, nx, nz, null);
                    nx = px;
                    nz = pz;
                }
                else
                {
                    double ballistic = Pos.Y + SlopeVy * dt - 0.5 * CarConstants.Gravity * dt * dt;
                    if (gN.H < ballistic - 0.08 && (SlopeVy > 1.5 || gN.H < Pos.Y - 0.6))
                    {
                        // off a ramp: at 180 mph a ramp would throw the car out of town, so the climb is capped
                        OnGround = false;
                        Vy = Math.Min(SlopeVy, 16);
                        Air = 0;
                    }
                    else
                    {
                        double dy = gN.H - Pos.Y;
                        if (Math.Abs(dy) < 0.2) SlopeVy = Mathx.Damp(SlopeVy, dy / dt, 20, dt);
                        else if (dy > 0)
                        {
                            SquashV -= dy * 6; // curb bump
                            PitchV -= dy * 4;
                        }
                        Pos.Y = gN.H;
                    }
                }
            }
            if (!OnGround)
            {
                Air += dt;
                Pos.Y += Vy * dt;
                if (Pos.Y <= gN.H)
                {
                    double impact = -Vy;
                    Pos.Y = gN.H;
                    if (gN.Type == "water")
                    {
                        // sinking: handled below
                    }
                    else
                    {
                        OnGround = true;
                        SlopeVy = 0;
                        SquashV -= impact * 0.55;
                        PitchV += impact * 0.15;
                        if (impact > 7)
                        {
                            Vy = impact * 0.22; // plush bounce
                            OnGround = false;
                        }
                        Events.Add(new CarEvent { T = "land", S = impact, Air = Air });
                        Air = 0;
                    }
                }
            }
            Pos.X = nx;
            Pos.Z = nz;
            if (gN.Type == "water" || Pos.Y < TownLayout.WaterY + 0.2)
            {
                if (Pos.Y < TownLayout.WaterY + 0.4)
                {
                    Events.Add(new CarEvent { T = "splash", S = 10 });
                    Sunk = true;
                }
            }
            // static colliders
            CollideStatic();
            // remember a safe spot on the road to come back to after a dunk
            SafeT += dt;
            if (OnGround && Surface == "road" && SafeT > 1 && Mathx.IsFinite(Pos.X + Pos.Z + Heading))
            {
                SafeX = Pos.X;
                SafeZ = Pos.Z;
                SafeH = Heading;
                SafeT = 0;
            }
            Springs(dt, vf);
            if (!Finite()) Recover(); // never let a bad number out of the physics
        }

        // vehicles.js's collideStatic: each of the car's two circles against the solids near it. A box is hit at its nearest edge, or
        // pushed out the shortest way if the circle's centre is inside it; a circle, along the line between the two centres.
        void CollideStatic()
        {
            double r = R;
            double[] cs = Circles();
            for (int i = 0; i + 1 < cs.Length; i += 2)
            {
                double cx = cs[i], cz = cs[i + 1];
                found.Clear();
                Builder.Solid.Query(cx - r, cz - r, cx + r, cz + r, found);
                foreach (TownSolid o in found)
                {
                    if (o.Top < Pos.Y - 0.2) continue; // flying over it
                    double nx, nz, pen;
                    if (!o.Circle)
                    {
                        double qx = Mathx.Clamp(cx, o.MinX, o.MaxX), qz = Mathx.Clamp(cz, o.MinZ, o.MaxZ);
                        double dx = cx - qx, dz = cz - qz;
                        double d2 = dx * dx + dz * dz;
                        if (d2 > r * r) continue;
                        if (d2 < 1e-6)
                        {
                            // centre inside the box: push out the shortest way
                            double l = cx - o.MinX, rr = o.MaxX - cx, t = cz - o.MinZ, bb = o.MaxZ - cz;
                            double m = Math.Min(Math.Min(l, rr), Math.Min(t, bb));
                            if (m == l) { nx = -1; nz = 0; pen = l + r; }
                            else if (m == rr) { nx = 1; nz = 0; pen = rr + r; }
                            else if (m == t) { nx = 0; nz = -1; pen = t + r; }
                            else { nx = 0; nz = 1; pen = bb + r; }
                        }
                        else
                        {
                            double d = Math.Sqrt(d2);
                            nx = dx / d;
                            nz = dz / d;
                            pen = r - d;
                        }
                        HitStatic(nx, nz, pen, cx - nx * r, cz - nz * r, o);
                    }
                    else
                    {
                        double dx = cx - o.X, dz = cz - o.Z, d2 = dx * dx + dz * dz, rs = r + o.R;
                        if (d2 > rs * rs || d2 < 1e-8) continue;
                        double d = Math.Sqrt(d2);
                        HitStatic(dx / d, dz / d, rs - d, o.X + (dx / d) * o.R, o.Z + (dz / d) * o.R, o);
                    }
                }
            }
        }

        // vehicles.js's hitStatic: pushed out by pen along the normal, then bounced (the spec's bounce), with a little grip lost along the
        // wall, a yaw and a squash from the knock, and a 'hit' event if the knock was hard (over 2 m/s).
        void HitStatic(double nx, double nz, double pen, double cpx, double cpz, TownSolid o)
        {
            Pos.X += nx * pen;
            Pos.Z += nz * pen;
            double vn = Vel.X * nx + Vel.Z * nz;
            if (vn >= 0) return;
            double e = Spec.Bounce;
            double J = -(1 + e) * vn;
            Vel.X += nx * J;
            Vel.Z += nz * J;
            double tx = -nz, tz = nx, vt = Vel.X * tx + Vel.Z * tz;
            Vel.X -= tx * vt * 0.12;
            Vel.Z -= tz * vt * 0.12;
            double rx = cpx - Pos.X, rz = cpz - Pos.Z;
            YawRate += (rz * nx - rx * nz) * J * 0.05;
            SquashV -= J * 0.25;
            RollV += (rx * nz - rz * nx) * J * 0.02;
            if (J > 2) Events.Add(new CarEvent { T = "hit", S = J, X = cpx, Z = cpz, Kind = o != null ? o.Kind : "wall" });
        }

        // vehicles.js's collideCars for two cars on the streets: the closest pair of circles that overlap is pushed apart in
        // proportion to the masses, and they exchange a bounce along the normal. Returns the impulse, 0 if they did not meet.
        public static double CollideCars(Car a, Car b)
        {
            if (a.Trk != null || b.Trk != null) throw new NotSupportedException("Car collisions on a stunt track are not ported here (trackride.js collide).");
            double[] ca = a.Circles(), cb = b.Circles();
            double rs = a.R + b.R;
            bool meet = false;
            double bestD2 = 0, bestDx = 0, bestDz = 0, bpx = 0, bpz = 0, bqx = 0, bqz = 0;
            for (int i = 0; i + 1 < ca.Length; i += 2)
            {
                for (int j = 0; j + 1 < cb.Length; j += 2)
                {
                    double dx = ca[i] - cb[j], dz = ca[i + 1] - cb[j + 1], d2 = dx * dx + dz * dz;
                    if (d2 < rs * rs && (!meet || d2 < bestD2))
                    {
                        meet = true;
                        bestD2 = d2; bestDx = dx; bestDz = dz;
                        bpx = ca[i]; bpz = ca[i + 1]; bqx = cb[j]; bqz = cb[j + 1];
                    }
                }
            }
            if (!meet) return 0;
            if (Math.Abs(a.Pos.Y - b.Pos.Y) > 1.6) return 0;
            double d = Math.Sqrt(bestD2);
            if (d == 0 || double.IsNaN(d)) d = 0.01;
            double nx = bestDx / d, nz = bestDz / d, pen = rs - d;
            double ia = 1 / a.Mass, ib = 1 / b.Mass, it = ia + ib;
            a.Pos.X += nx * pen * (ia / it);
            a.Pos.Z += nz * pen * (ia / it);
            b.Pos.X -= nx * pen * (ib / it);
            b.Pos.Z -= nz * pen * (ib / it);
            double rvx = a.Vel.X - b.Vel.X, rvz = a.Vel.Z - b.Vel.Z;
            double vn = rvx * nx + rvz * nz;
            if (vn >= 0) return 0;
            double e = 0.45;
            double J = (-(1 + e) * vn) / it;
            a.Vel.X += nx * J * ia;
            a.Vel.Z += nz * J * ia;
            b.Vel.X -= nx * J * ib;
            b.Vel.Z -= nz * J * ib;
            double cpx = (bpx + bqx) / 2, cpz = (bpz + bqz) / 2;
            a.YawRate += ((cpz - a.Pos.Z) * nx - (cpx - a.Pos.X) * nz) * J * ia * 0.05;
            b.YawRate -= ((cpz - b.Pos.Z) * nx - (cpx - b.Pos.X) * nz) * J * ib * 0.05;
            a.SquashV -= J * ia * 0.2;
            b.SquashV -= J * ib * 0.2;
            return J;
        }
    }
}
