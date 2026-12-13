using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // vehicles.js's collideStatic and hitStatic: a car on the ground is pushed out of the town's solids (buildings, trees, poles,
    // the fountain) and bounces off them. The traffic and the player's car use this same code, as they do in the browser.
    public static class WallPush
    {
        // circles: the car's two circle centres, as x, z, x, z (Circles()). r: half the car's width. bodyY: the car's height, which a
        // solid that tops out below it does not stop. bounce: the car's bounce (CARS). scratch: a list for the query, cleared first.
        public static void Collide(SpatialHash<TownSolid> solid, double[] circles, double r, double bodyY, double bounce,
            ref Vec3 pos, ref Vec3 vel, ref double yawRate, ref double squashV, ref double rollV,
            List<CarEvent> events, List<TownSolid> scratch)
        {
            for (int i = 0; i < 4; i += 2)
            {
                double cx = circles[i], cz = circles[i + 1];
                scratch.Clear();
                solid.Query(cx - r, cz - r, cx + r, cz + r, scratch);
                foreach (TownSolid o in scratch)
                {
                    if (o.Top < bodyY - 0.2) continue; // flying over it
                    if (o.Circle)
                    {
                        double dx = cx - o.X, dz = cz - o.Z, d2 = dx * dx + dz * dz, rs = r + o.R;
                        if (d2 > rs * rs || d2 < 1e-8) continue;
                        double d = Math.Sqrt(d2);
                        Hit(dx / d, dz / d, rs - d, o.X + (dx / d) * o.R, o.Z + (dz / d) * o.R, bounce, o.Kind,
                            ref pos, ref vel, ref yawRate, ref squashV, ref rollV, events);
                        continue;
                    }
                    double qx = Mathx.Clamp(cx, o.MinX, o.MaxX), qz = Mathx.Clamp(cz, o.MinZ, o.MaxZ);
                    double bx = cx - qx, bz = cz - qz;
                    double bd2 = bx * bx + bz * bz;
                    if (bd2 > r * r) continue;
                    double nx, nz, pen;
                    if (bd2 < 1e-6)
                    {
                        // the centre is inside the box: push out the shortest way
                        double l = cx - o.MinX, rr = o.MaxX - cx, t = cz - o.MinZ, bb = o.MaxZ - cz;
                        double m = Math.Min(Math.Min(l, rr), Math.Min(t, bb));
                        if (m == l) { nx = -1; nz = 0; pen = l + r; }
                        else if (m == rr) { nx = 1; nz = 0; pen = rr + r; }
                        else if (m == t) { nx = 0; nz = -1; pen = t + r; }
                        else { nx = 0; nz = 1; pen = bb + r; }
                    }
                    else
                    {
                        double bd = Math.Sqrt(bd2);
                        nx = bx / bd;
                        nz = bz / bd;
                        pen = r - bd;
                    }
                    Hit(nx, nz, pen, cx - nx * r, cz - nz * r, bounce, o.Kind,
                        ref pos, ref vel, ref yawRate, ref squashV, ref rollV, events);
                }
            }
        }

        // hitStatic: push the car out by pen along (nx, nz), then bounce it off the solid. A knock over 2 m/s is reported as a hit.
        static void Hit(double nx, double nz, double pen, double cpx, double cpz, double bounce, string kind,
            ref Vec3 pos, ref Vec3 vel, ref double yawRate, ref double squashV, ref double rollV, List<CarEvent> events)
        {
            pos.X += nx * pen;
            pos.Z += nz * pen;
            double vn = vel.X * nx + vel.Z * nz;
            if (vn >= 0) return;
            double J = -(1 + bounce) * vn;
            vel.X += nx * J;
            vel.Z += nz * J;
            double tx = -nz, tz = nx, vt = vel.X * tx + vel.Z * tz;
            vel.X -= tx * vt * 0.12;
            vel.Z -= tz * vt * 0.12;
            double rx = cpx - pos.X, rz = cpz - pos.Z;
            yawRate += (rz * nx - rx * nz) * J * 0.05;
            squashV -= J * 0.25;
            rollV += (rx * nz - rz * nx) * J * 0.02;
            if (J > 2) events.Add(new CarEvent { T = "hit", S = J, X = cpx, Z = cpz, Kind = kind ?? "wall" });
        }
    }
}
