using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using WackyTown.Driving;
using WackyTown.Tracks;
using WackyTown.Town;

// --town-nav checks the town's navigation (Nav.cs) and the driver that follows it (Driver.cs) against nav.js, with the street car
// (CarTown.cs): the junctions, the road distances from a few targets (single precision, as the browser keeps them), the distances
// and routes from starting points, the lines of sight and the road tests, and a 40 s drive past a parked car. It needs no data files.
public static class TownNavCheck
{
    const uint Seed = 4242;
    const int DriveSteps = 60 * 40;
    const double Dt = 1.0 / 60.0;
    const double RoofHeight = 1.2;

    static readonly double[,] Targets =
    {
        { 0, -250 }, { -120, 120 }, { 180, -180 }, { 300, 300 }, { 144, -96 }, { -60, 0 }, { 60, 90 }, { -300, -300 },
    };

    static readonly double[,] Starts =
    {
        { 0, -250 }, { -18, -175 }, { 150, -150 }, { 30, 85 }, { -120, 200 }, { 299, -299 }, { 7, 61 }, { -61, -61 },
        { 120, -120 }, { 144, -96 }, { 0, 0 }, { 60, 60 },
    };

    // a parked car: it stands still in the road
    sealed class Parked : IDanger
    {
        readonly Vec3 pos;

        public Parked(double x, double z)
        {
            pos = new Vec3(x, 0, z);
        }

        public Vec3 Position { get { return pos; } }
        public Vec3 Velocity { get { return new Vec3(0, 0, 0); } }
        public double Radius { get { return 1.6; } }
        public double[] Circles() { return new double[] { pos.X, pos.Z, pos.X, pos.Z }; }
    }

    public static int Run(TextWriter output)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var nav = new Nav(layout, builder);

        output.WriteLine("town nav");
        output.WriteLine("nodes " + N(nav.Junctions.Count));
        foreach (TownNode n in nav.Junctions)
        {
            output.WriteLine(string.Join(" ", "node", N(n.Idx), N(n.K), N(n.X), N(n.Z), N(n.Phase), N(n.Adj.Count), N(n.Segs.Count)));
        }

        for (int ti = 0; ti < Targets.GetLength(0); ti++)
        {
            double tx = Targets[ti, 0], tz = Targets[ti, 1];
            NavField field = nav.Field(tx, tz);
            var keys = new List<string>();
            foreach (TownNode a in nav.Anchors(tx, tz)) keys.Add(N(a.K));
            output.WriteLine("field " + N(tx) + " " + N(tz) + " anchors " + (keys.Count == 0 ? "-" : string.Join(",", keys)));
            var values = new List<string>();
            foreach (float d in field.D) values.Add(N(d));
            output.WriteLine("D " + string.Join(" ", values));

            for (int si = 0; si < Starts.GetLength(0); si++)
            {
                double sx = Starts[si, 0], sz = Starts[si, 1];
                double heading = 0.5 * si;
                output.WriteLine(string.Join(" ", "dist", N(ti), N(sx), N(sz), N(nav.Dist(field, sx, sz))));
                List<NavPoint> route = nav.Route(field, sx, sz, Math.Sin(heading), Math.Cos(heading), new List<NavPoint>());
                output.WriteLine(string.Join(" ", "route", N(ti), N(sx), N(sz), N(route.Count)));
                foreach (NavPoint p in route)
                {
                    output.WriteLine(string.Join(" ", "wp", N(p.X), N(p.Z), N(p.N != null ? p.N.K : -1)));
                }
            }
        }

        for (int i = 0; i < Starts.GetLength(0); i++)
        {
            int j = (i + 5) % Starts.GetLength(0);
            double x0 = Starts[i, 0], z0 = Starts[i, 1], x1 = Starts[j, 0], z1 = Starts[j, 1];
            output.WriteLine(string.Join(" ", "los", N(x0), N(z0), N(x1), N(z1), Flag(nav.Los(x0, z0, x1, z1))));
            output.WriteLine(string.Join(" ", "losLow", N(x0), N(z0), N(x1), N(z1), Flag(nav.Los(x0, z0, x1, z1, 0.5))));
            output.WriteLine(string.Join(" ", "road", N(x0), N(z0), N(x1), N(z1), Flag(nav.SameRoad(x0, z0, x1, z1))));
        }

        // the street car, driven to (-120, 120) by the driver, past a parked car in the road at (0, -150)
        var random = new SeededRandom(Seed);
        var car = new Car("jumper", null, RoofHeight, random.Next);
        car.Bind(layout, builder);
        car.Place(0, -250, 0);
        var driver = new Driver(car, nav, 1);
        driver.SetField(nav.Field(-120, 120));
        Drive(output, "jumper to -120, 120 past a parked car at 0, -150", car, driver, new List<IDanger> { new Parked(0, -150) }, 60 * 40, false);

        // a car wedged between a building and the road, facing the building, has to turn round to get to (0, -250)
        var wedged = new Car("hotdog", null, RoofHeight, random.Next);
        wedged.Bind(layout, builder);
        wedged.Place(-14, -175, -Math.PI / 2);
        var turning = new Driver(wedged, nav, 1);
        turning.SetField(nav.Field(0, -250));
        Drive(output, "hotdog wedged at -14, -175 to 0, -250", wedged, turning, new List<IDanger>(), 60 * 20, false);

        // a car held against a wall, which never moves: the driver sees it stuck, backs off, and in the end gives up on it
        var held = new Car("sundae", null, RoofHeight, random.Next);
        held.Bind(layout, builder);
        held.Place(-14, -175, 0);
        var holder = new Driver(held, nav, 1);
        holder.SetField(nav.Field(0, -250));
        Drive(output, "sundae held at -14, -175 for 20 s", held, holder, new List<IDanger>(), 60 * 20, true);
        return 0;
    }

    // One drive: the driver steers and the car steps. The car's events, and its unsticking when the driver gives up, are printed
    // with both states every quarter second. held: the car is pinned at (-14, -175) with no speed before each step, as if a wall held it.
    static void Drive(TextWriter output, string name, Car car, Driver driver, IList<IDanger> obstacles, int steps, bool held)
    {
        output.WriteLine("drive " + name);
        for (int s = 1; s <= steps; s++)
        {
            if (held)
            {
                car.Pos = new Vec3(-14, car.Pos.Y, -175);
                car.Vel = new Vec3(0, car.Vel.Y, 0);
                car.Speed = 0;
            }
            driver.Update(Dt, obstacles);
            car.Step(Dt);
            foreach (CarEvent e in car.Events)
            {
                output.WriteLine(string.Join(" ", "ev", N(s), e.T, N(e.S), N(e.X), N(e.Z), e.Kind ?? "-", N(e.Air), N(e.Small ? 1 : 0)));
            }
            car.Events.Clear();
            if (driver.Hopeless)
            {
                driver.Unstick();
                output.WriteLine("unstick " + N(s));
            }
            if (s % 15 == 0)
            {
                output.WriteLine(string.Join(" ", "car", N(s), N(car.Pos.X), N(car.Pos.Y), N(car.Pos.Z), N(car.Heading), N(car.Speed),
                    N(car.Vel.X), N(car.Vel.Z), N(car.YawRate), N(car.OnGround ? 1 : 0), N(car.Steer), N(car.Throttle), N(car.Brake),
                    N(car.Handbrake ? 1 : 0)));
                output.WriteLine(string.Join(" ", "drv", N(s), N(driver.Ri), N(driver.Stucks), N(driver.Avoid), N(driver.Tx), N(driver.Tz),
                    N(driver.RevT), N(driver.StuckT), N(driver.StuckWin), N(driver.ReplanT), N(driver.Route.Count)));
            }
        }
    }

    static string Flag(bool b)
    {
        return b ? "true" : "false";
    }

    // Nine decimals. Adding 0.0 turns a negative zero into zero, which JavaScript's toFixed prints without a sign.
    static string N(double v)
    {
        return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
    }
}
