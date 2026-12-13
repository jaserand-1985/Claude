using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;
using WackyTown.Town;

// --props prints the town's breakable props (Props.cs, props.js) through the same seeded run as tools/town/dump_props_js.mjs: 40 cars
// drive at props, one brushes a prop too slowly to knock it over, and every prop knocked over puffs out stuffing and scraps. Each step
// runs the cars, then the props, then the particles. Both sides draw the same random numbers in the same order. Compare the two outputs
// with diff. It needs no data files, so Program.cs handles it first.
public static class PropsCheck
{
    const uint Seed = 99;
    const int Steps = 3600;
    const double Dt = 1.0 / 60.0;
    const double CamX = -1000, CamZ = -1000;
    const int CarCount = 40;
    const int SnapFx = 120, SnapAll = 300;

    // A car as props.js sees it: a radius, a mass, a height, a velocity, two circles along its heading, and its squash.
    sealed class FakeCar : IPropHit
    {
        public double R, M, Hx, Hz, Px, Py, Pz, Vx, Vz, Squash;

        public double Radius { get { return R; } }
        public double Mass { get { return M; } }
        public double Height { get { return Py; } }
        public double VelX { get { return Vx; } }
        public double VelZ { get { return Vz; } }

        public double[] Circles()
        {
            return new double[] { Px + Hx * 1.2, Pz + Hz * 1.2, Px - Hx * 1.2, Pz - Hz * 1.2 };
        }

        public void Nudge(double dx, double dz)
        {
            Px -= dx;
            Pz -= dz;
        }

        public void Slow(double factor)
        {
            Vx *= factor;
            Vz *= factor;
        }

        public void AddSquash(double dv)
        {
            Squash += dv;
        }
    }

    public static int Run(TextWriter o)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var random = new SeededRandom(Seed);
        var fx = new Particles(random.Next);
        var props = new Props(layout, builder.Props, random.Next);
        List<PropInstance> list = props.Items;

        var lines = new List<string>();
        lines.Add("props " + list.Count + " cars " + (CarCount + 1) + " steps " + Steps);
        for (int i = 0; i < Math.Min(10, list.Count); i++)
        {
            PropInstance p = list[i];
            lines.Add("prop " + i + " " + p.Type + " " + N(p.X) + " " + N(p.Z) + " " + N(p.Orot));
        }

        // Each car drives straight at one prop from 14 m away, at its own speed; every fifth flies over what it reaches.
        // The last one brushes a prop at 0.7 m/s, too slow to knock it over.
        var cars = new List<FakeCar>();
        for (int j = 0; j < CarCount; j++)
        {
            PropInstance p = list[(j * 9 + 3) % list.Count];
            double th = j * 0.7, hx = JsMath.Cos(th), hz = JsMath.Sin(th);
            double v = 6 + ((j * 5) % 15), y = j % 5 == 4 ? 3.5 : 0.3;
            cars.Add(new FakeCar
            {
                R = 1.1, M = 1 + (j % 3) * 0.5, Hx = hx, Hz = hz,
                Px = p.X - hx * 14, Py = y, Pz = p.Z - hz * 14,
                Vx = hx * v, Vz = hz * v,
            });
        }
        PropInstance p0 = list[1];
        cars.Add(new FakeCar
        {
            R = 1.1, M = 1.2, Hx = JsMath.Cos(0.7), Hz = JsMath.Sin(0.7),
            Px = p0.X + 0.9, Py = 0.3, Pz = p0.Z + 0.2,
            Vx = 0.5, Vz = 0.5,
        });

        int step = 0;
        Action<PropInstance, IPropHit, double> onSmash = (p, car, sp) =>
        {
            lines.Add("smash " + step + " " + p.Index + " " + p.Type + " " + N(sp) + " " + N(p.Vx) + " " + N(p.Vy) + " " + N(p.Vz)
                + " " + N(p.Wx) + " " + N(p.Wy) + " " + N(p.Wz));
            Props.Smash(fx, p, sp);
        };

        for (step = 1; step <= Steps; step++)
        {
            foreach (FakeCar car in cars)
            {
                car.Px += car.Vx * Dt;
                car.Pz += car.Vz * Dt;
            }
            foreach (FakeCar car in cars) props.Collide(car, onSmash);
            props.Update(Dt, CamX, CamZ);
            fx.Update(Dt);

            if (step % SnapFx == 0)
            {
                lines.Add("fx " + step + " count " + fx.Parts.Count);
                foreach (Particle p in fx.Parts)
                {
                    lines.Add("p " + p.Kind + " " + N(p.X) + " " + N(p.Y) + " " + N(p.Z) + " " + N(p.Vx) + " " + N(p.Vy) + " " + N(p.Vz)
                        + " " + N(p.T) + " " + N(p.Rx) + " " + N(p.Ry) + " " + N(p.Scale));
                }
            }
            if (step % SnapAll == 0)
            {
                int s0 = 0, s1 = 0, s2 = 0, displaced = 0;
                foreach (PropInstance p in list)
                {
                    if (p.State == 0) s0++;
                    else if (p.State == 1) s1++;
                    else s2++;
                    if (p.X != p.Ox || p.Z != p.Oz) displaced++;
                }
                lines.Add("state " + step + " standing " + s0 + " flying " + s1 + " down " + s2 + " displaced " + displaced
                    + " particles " + fx.Parts.Count);
                foreach (PropInstance p in props.Flying)
                {
                    lines.Add("fly " + p.Index + " " + p.State + " " + N(p.X) + " " + N(p.Y) + " " + N(p.Z) + " " + N(p.Vx) + " " + N(p.Vy)
                        + " " + N(p.Vz) + " " + N(p.Q.X) + " " + N(p.Q.Y) + " " + N(p.Q.Z) + " " + N(p.Q.W) + " " + N(p.T));
                }
                for (int k = 0; k < cars.Count; k++)
                {
                    FakeCar car = cars[k];
                    lines.Add("car " + k + " " + N(car.Px) + " " + N(car.Py) + " " + N(car.Pz) + " " + N(car.Vx) + " " + N(car.Vz) + " " + N(car.Squash));
                }
            }
        }
        lines.Add("next " + N(random.Next()));

        foreach (string line in lines) o.WriteLine(line);
        return 0;
    }

    // A number as the JavaScript check writes it: nine decimals, and no minus sign on a zero.
    static string N(double v)
    {
        return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
    }
}
