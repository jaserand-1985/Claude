using System;

namespace WackyTown.Driving
{
    // Bumps between cars (vehicles.js collideCars). Cars on a stunt track bump in road terms (trackride.js collide).
    public static class CarCollisions
    {
        // Returns the impulse of the bump, or 0 when they did not touch or were already parting
        public static double Collide(Car a, Car b)
        {
            if (a.Trk == null && b.Trk == null)
                throw new NotSupportedException("Bumps between cars on the town streets are not ported yet (vehicles.js collideCars).");
            TrackRider ra = a.Trk, rb = b.Trk;
            if (ra == null || rb == null || ra.Fell || rb.Fell) return 0;
            double dx0 = a.Pos.X - b.Pos.X, dy0 = a.Pos.Y - b.Pos.Y, dz0 = a.Pos.Z - b.Pos.Z;
            if (dx0 * dx0 + dy0 * dy0 + dz0 * dz0 > 100) return 0;
            // each car is two balls along its nose: take the closest overlapping pair
            bool found = false;
            double bestD2 = 0, bpx = 0, bpy = 0, bpz = 0;
            int bestSa = 0, bestSb = 0;
            double rs = a.R + b.R;
            for (int ia = 0; ia < 2; ia++)
            {
                for (int ib = 0; ib < 2; ib++)
                {
                    int sa = ia == 0 ? -1 : 1, sb = ib == 0 ? -1 : 1;
                    double px = a.Pos.X + ra.Nose[0] * a.Half * sa - b.Pos.X - rb.Nose[0] * b.Half * sb;
                    double py = a.Pos.Y + ra.Nose[1] * a.Half * sa - b.Pos.Y - rb.Nose[1] * b.Half * sb;
                    double pz = a.Pos.Z + ra.Nose[2] * a.Half * sa - b.Pos.Z - rb.Nose[2] * b.Half * sb;
                    double d2 = px * px + py * py + pz * pz;
                    if (d2 < rs * rs && (!found || d2 < bestD2))
                    {
                        found = true;
                        bestD2 = d2;
                        bpx = px; bpy = py; bpz = pz;
                        bestSa = sa; bestSb = sb;
                    }
                }
            }
            if (!found) return 0;
            // push apart in the plane of the road (no shoving each other into it)
            double nx = bpx, ny = bpy, nz = bpz;
            double[] un = ra.Up;
            double nd = nx * un[0] + ny * un[1] + nz * un[2];
            if (ra.Grounded || rb.Grounded) { nx -= un[0] * nd; ny -= un[1] * nd; nz -= un[2] * nd; }
            double l = Mathx.Hypot3(nx, ny, nz);
            if (l < 1e-4) return 0;
            nx /= l; ny /= l; nz /= l;
            double pen = rs - Math.Sqrt(bestD2);
            double wa = 1 / a.Mass, wb = 1 / b.Mass, it = wa + wb;
            RideMath.Shove(ra, nx, ny, nz, pen * (wa / it));
            RideMath.Shove(rb, -nx, -ny, -nz, pen * (wb / it));
            double vn = (a.Vel.X - b.Vel.X) * nx + (a.Vel.Y - b.Vel.Y) * ny + (a.Vel.Z - b.Vel.Z) * nz;
            if (vn >= 0) return 0;
            double J = (-(1 + 0.45) * vn) / it;
            a.Vel.X += nx * J * wa;
            a.Vel.Y += ny * J * wa;
            a.Vel.Z += nz * J * wa;
            b.Vel.X -= nx * J * wb;
            b.Vel.Y -= ny * J * wb;
            b.Vel.Z -= nz * J * wb;
            // a knock on the nose or tail turns the car a little
            a.YawRate += bestSa * RideMath.Side(ra, nx, ny, nz) * J * wa * 0.05 * a.Half;
            b.YawRate -= bestSb * RideMath.Side(rb, nx, ny, nz) * J * wb * 0.05 * b.Half;
            a.SquashV -= J * wa * 0.2;
            b.SquashV -= J * wb * 0.2;
            return J;
        }
    }
}
