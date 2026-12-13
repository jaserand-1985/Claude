using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // A point on a route. Corner is the turn, in radians, at a corner the route rounds; it is 0 elsewhere.
    public struct RoutePoint
    {
        public double X, Z, Corner;
    }

    // Drives a Car along a route to a target: pure pursuit steering along the road path, corner braking, overtaking and getting
    // unstuck (nav.js's Driver). The rival racers and the cops drive with it. It follows nav.js line for line, so TrackCheck
    // --town-nav can diff it against the browser.
    public sealed class Driver
    {
        readonly Car car;
        readonly Nav nav;
        readonly double skill;                              // corner speed multiplier
        readonly List<NavPoint> raw = new List<NavPoint>();

        public readonly List<RoutePoint> Route = new List<RoutePoint>();
        public int Ri;                                      // the leg of the route the car is on
        public NavField F;                                  // the field to the target
        public int Stucks;                                  // times the car has been stuck in the last while
        public double StuckT, RevT, RevSteer, ReplanT, StuckWin, Avoid, Tx, Tz, Sx, Sz;
        public bool HasDirect;                              // when set, the driver steers at (DirectX, DirectZ), not along the path
        public double DirectX, DirectZ;
        public IDanger Target;                              // the car it chases: it does not dodge that one

        public Driver(Car car, Nav nav, double skill = 1)
        {
            this.car = car;
            this.nav = nav;
            this.skill = skill;
        }

        // stuck too often, or sunk: the caller puts the car back on the road
        public bool Hopeless { get { return Stucks >= 3 || car.Sunk; } }

        public void SetField(NavField field)
        {
            F = field;
            Replan();
        }

        // The route from the car to the target, with each corner rounded: two points inside the junction square, instead of its centre.
        public void Replan()
        {
            Car c = car;
            Route.Clear();
            Ri = 0;
            ReplanT = 0;
            Sx = c.Pos.X;
            Sz = c.Pos.Z;
            if (F == null) return;
            List<NavPoint> points = nav.Route(F, c.Pos.X, c.Pos.Z, JsMath.Sin(c.Heading), JsMath.Cos(c.Heading), raw);
            double px = c.Pos.X, pz = c.Pos.Z;
            for (int k = 0; k < points.Count; k++)
            {
                NavPoint w = points[k];
                if (w.N != null && k + 1 < points.Count)
                {
                    NavPoint n2 = points[k + 1];
                    double ax = w.X - px, az = w.Z - pz, al = Mathx.Hypot2(ax, az);
                    double bx = n2.X - w.X, bz = n2.Z - w.Z, bl = Mathx.Hypot2(bx, bz);
                    if (al > 7 && bl > 7)
                    {
                        double turn = Math.Abs(Mathx.WrapAngle(JsMath.Atan2(bx, bz) - JsMath.Atan2(ax, az)));
                        if (turn > 0.3)
                        {
                            Route.Add(new RoutePoint { X = w.X - (ax / al) * 4.5, Z = w.Z - (az / al) * 4.5, Corner = turn });
                            Route.Add(new RoutePoint { X = w.X + (bx / bl) * 4.5, Z = w.Z + (bz / bl) * 4.5 });
                            px = w.X;
                            pz = w.Z;
                            continue;
                        }
                    }
                }
                Route.Add(new RoutePoint { X = w.X, Z = w.Z });
                px = w.X;
                pz = w.Z;
            }
        }

        // One step of driving: sets the car's steer, throttle, brake and handbrake. obstacles: the other cars (their position and velocity).
        public void Update(double dt, IList<IDanger> obstacles)
        {
            Car c = car;
            List<RoutePoint> R = Route;
            ReplanT += dt;
            if (F == null || R.Count == 0)
            {
                c.Throttle = 0;
                c.Brake = c.Speed > 0.5 ? 1 : 0;
                c.Steer = 0;
                c.Handbrake = false;
                return;
            }
            if (ReplanT > 3) Replan();
            double px = c.Pos.X, pz = c.Pos.Z;
            double fx = JsMath.Sin(c.Heading), fz = JsMath.Cos(c.Heading), rx = -fz, rz = fx;
            double sp = Math.Max(0, c.Speed);

            // where are we along the path? advance past the legs we have finished
            double ax = 0, az = 0, bx = 0, bz = 0, t = 0;
            for (;;)
            {
                bool hasPrev = Ri > 0;
                ax = hasPrev ? R[Ri - 1].X : Sx;
                az = hasPrev ? R[Ri - 1].Z : Sz;
                bx = R[Ri].X;
                bz = R[Ri].Z;
                double lx = bx - ax, lz = bz - az, l2 = lx * lx + lz * lz;
                t = l2 > 1e-6 ? ((px - ax) * lx + (pz - az) * lz) / l2 : 1;
                if (t >= 1 && Ri < R.Count - 1) { Ri++; continue; }
                break;
            }
            t = Mathx.Clamp(t, 0, 1);
            double qx = ax + (bx - ax) * t, qz = az + (bz - az) * t;
            double ex = qx - px, ez = qz - pz;
            if (ex * ex + ez * ez > 14 * 14 && ReplanT > 0.5) { Replan(); Update(0, obstacles); return; }

            // a look-ahead point along the path from there
            double ahead = 6 + sp * 0.36, cx = qx, cz = qz, tx = bx, tz = bz;
            for (int k = Ri; k < R.Count; k++)
            {
                RoutePoint w = R[k];
                double d = Mathx.Hypot2(w.X - cx, w.Z - cz);
                if (d >= ahead || k == R.Count - 1)
                {
                    double f = Math.Min(1, ahead / OrElse(d, 1));
                    tx = cx + (w.X - cx) * f;
                    tz = cz + (w.Z - cz) * f;
                    break;
                }
                ahead -= d;
                cx = w.X;
                cz = w.Z;
            }
            if (HasDirect) { tx = DirectX; tz = DirectZ; }

            // dodge slower things ahead by shifting sideways
            double lane = 0, blockD = 1e9;
            foreach (IDanger o in obstacles)
            {
                if (ReferenceEquals(o, c) || ReferenceEquals(o, Target)) continue;
                double dx = o.Position.X - px, dz = o.Position.Z - pz;
                double along = dx * fx + dz * fz;
                if (along < 1 || along > 10 + sp * 1.3) continue;
                double lat = dx * rx + dz * rz;
                if (Math.Abs(lat) > 3.6) continue;
                double ov = o.Velocity.X * fx + o.Velocity.Z * fz;
                if (ov > sp - 2) continue;
                lane = lat > 0 ? -3.8 : 3.8;
                blockD = Math.Min(blockD, along);
            }
            Avoid = Mathx.Lerp(Avoid, lane, 1 - JsMath.Exp(-3 * dt));
            double ddx = tx - px, ddz = tz - pz, dl = OrElse(Mathx.Hypot2(ddx, ddz), 1);
            tx += (-ddz / dl) * Avoid;
            tz += (ddx / dl) * Avoid; // the right of (dx, dz) is (-dz, dx)
            Tx = tx;
            Tz = tz;
            double ang = Mathx.WrapAngle(JsMath.Atan2(tx - px, tz - pz) - c.Heading);
            double steer = Mathx.Clamp(ang * 2.4, -1, 1);

            // speed: brake in time for the corners coming up
            double target = c.Spec.Top * OrElse(c.TopMul, 1);
            double dist = Mathx.Hypot2(bx - px, bz - pz);
            double horizon = 40 + sp * sp / 24; // far enough ahead to brake from top speed in time
            for (int k = Ri; k < R.Count && dist < horizon; k++)
            {
                RoutePoint w = R[k];
                if (w.Corner != 0)
                {
                    double vc = (w.Corner > 1.9 ? 7 : Mathx.Lerp(25, 12.5, Mathx.Clamp((w.Corner - 0.3) / 1.27, 0, 1))) * skill;
                    target = Math.Min(target, Math.Sqrt(vc * vc + 2 * 16 * Math.Max(0, dist - 3)));
                }
                if (k + 1 < R.Count) dist += Mathx.Hypot2(R[k + 1].X - w.X, R[k + 1].Z - w.Z);
            }
            if (Math.Abs(ang) > 1.1 && sp > 8) target = Math.Min(target, 8);
            if (blockD < 1e9 && Math.Abs(Avoid) < 2) target = Math.Min(target, Math.Max(4, blockD * 0.8));

            double thr = 0, brk = 0;
            double v = c.Speed;
            if (v < target - 0.5) thr = 1;
            else if (v > target + 1.5) brk = Mathx.Clamp((v - target) / 5, 0.25, 1);
            else thr = 0.35;

            // stuck? back up a little, then try again
            if (RevT > 0)
            {
                RevT -= dt;
                thr = 0;
                brk = 1;
                steer = -RevSteer;
            }
            else if (thr > 0.5 && Math.Abs(v) < 1.6 && c.OnGround)
            {
                StuckT += dt;
                if (StuckT > 1.1)
                {
                    RevT = 0.9;
                    RevSteer = OrElse(steer, 1);
                    StuckT = 0;
                    Stucks++;
                }
            }
            else StuckT = Math.Max(0, StuckT - dt);
            StuckWin += dt;
            if (StuckWin > 12)
            {
                StuckWin = 0;
                Stucks = 0;
            }
            c.Steer = steer;
            c.Throttle = thr;
            c.Brake = brk;
            c.Handbrake = false;
        }

        // back on the road: the car goes to the nearest junction, facing the way towards the target
        public void Unstick()
        {
            Car c = car;
            TownNode n = nav.Town.NearestNode(c.Pos.X, c.Pos.Z);
            if (n == null || n.Adj.Count == 0) return;
            TownNode best = n.Adj[0];
            double bv = 1e9;
            if (F != null)
            {
                foreach (TownNode a in n.Adj)
                {
                    double v = F.D[a.Idx];
                    if (v < bv) { bv = v; best = a; }
                }
            }
            c.Place(n.X, n.Z, JsMath.Atan2(best.X - n.X, best.Z - n.Z));
            c.Sunk = false;
            Stucks = 0;
            StuckT = 0;
            RevT = 0;
            Replan();
        }

        // JavaScript's `v || fallback`: zero and NaN take the fallback
        static double OrElse(double v, double fallback)
        {
            return v == 0 || double.IsNaN(v) ? fallback : v;
        }
    }
}
