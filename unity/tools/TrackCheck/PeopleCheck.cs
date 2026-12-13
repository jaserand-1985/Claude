using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;
using WackyTown.Town;

// --town-people prints the townsfolk (Townsfolk.cs, peds.js) with the traffic (Traffic.cs, traffic.js) through the same seeded drive:
// five minutes at 1/60 s on Town(7), with the high tier's 34 cars and 60 people, cars shoved loose at fixed steps, and a parked rival
// in the right-hand lane of each of the first 40 roads. Six runners (straight cars that cross the town for a minute each, along a
// road's edge or along a sidewalk) meet the people, and the player (the focus) stays put for 150 s and then drifts east, so that
// people left behind go off and are placed again. The people are in danger from the loose cars, then from the runners, in that
// order. dump_people_js.mjs prints the same lines from peds.js; compare them with compare_traffic.mjs.
// Both sides draw the same random numbers in the same order: the people's walk phases first (as main.js makes them), then the
// traffic and the people are reset, then each step runs the traffic and then the people.
public static class PeopleCheck
{
    const uint Seed = 4242;
    const int CarCount = 34;
    const int PeopleCount = 60;
    const int Steps = 60 * 300;
    const double Dt = 1.0 / 60.0;
    const double Px = 30, Pz = -20;
    const double FocusFrom = 150, FocusSpeed = 1.5; // the player drifts east from this time, at this speed (m/s)

    const double Lane = 3;     // traffic.js's LANE, for the parked rival's place
    const int RivalCount = 40; // the first roads that get a parked rival

    // The shoves: at each step, the first car from ShoveFrom on that is driving is knocked loose, with this velocity and yaw rate.
    // dump_people_js.mjs has the same numbers.
    static readonly int[] ShoveSteps = { 900, 1800, 2700, 3600, 4500, 5400, 6300, 7200, 8100, 9000, 9900, 10800, 11700, 12600, 13500, 14400, 15300, 16200, 17100 };
    static readonly int[] ShoveFrom = { 0, 7, 14, 21, 28, 1, 8, 15, 22, 29, 2, 9, 16, 23, 30, 3, 10, 17, 24 };
    static readonly double[] ShoveVx = { 24, 0, -18, 14, -28, 8, 20, -12, 26, -6, 16, -24, 10, 0, -14, 22, -20, 12, 4 };
    static readonly double[] ShoveVz = { 0, -24, 18, -22, 4, 26, 20, -24, -6, 28, -12, 8, -26, 20, 24, -10, 18, 16, -28 };
    static readonly double[] ShoveW = { 1.2, -0.8, 2.4, -1.9, 0.3, 0, -2.6, 1.0, -0.4, 2.2, -1.1, 0.6, 1.8, -2.0, 0.9, -0.2, 1.4, -1.6, 2.7 };

    public static int Run(TextWriter output)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var random = new SeededRandom(Seed);
        var traffic = new Traffic(layout, builder, random.Next, CarCount);
        var people = new Townsfolk(layout, builder, random.Next, PeopleCount);
        output.WriteLine("people seed " + Seed + " people " + PeopleCount + " cars " + CarCount + " steps " + Steps);
        traffic.Reset(Px, Pz);
        people.Reset(Px, Pz);
        var rivals = new List<Body>();
        for (int r = 0; r < RivalCount && r < layout.Segments.Count; r++) rivals.Add(ParkedRival(layout.Segments[r]));
        // Each runs past the player (within 60 m, where the people react): along a road's edge, 3 m from the sidewalk, they dive;
        // on a sidewalk's edge they bonk the people walking on it.
        var runners = new List<Runner>
        {
            new Runner { X0 = -340, Z0 = -54.7, Vx = 14, Vz = 0, T0 = 30 },    // dives, before the player moves
            new Runner { X0 = 340, Z0 = -8.4, Vx = -12, Vz = 0, T0 = 60 },     // bonks
            new Runner { X0 = 8.4, Z0 = -340, Vx = 0, Vz = 16, T0 = 120 },     // bonks
            new Runner { X0 = 54.7, Z0 = -340, Vx = 0, Vz = 15, T0 = 170 },    // dives
            new Runner { X0 = 340, Z0 = -8.4, Vx = -12, Vz = 0, T0 = 200 },    // bonks, as the player drifts east
            new Runner { X0 = 340, Z0 = 5.3, Vx = -11, Vz = 0, T0 = 230 },     // dives, as the player drifts east
        };
        var dangers = new List<IDanger>();
        double t = 0;
        for (int s = 1; s <= Steps; s++)
        {
            t += Dt;
            double fx = t < FocusFrom ? Px : Px + FocusSpeed * (t - FocusFrom), fz = Pz;
            for (int k = 0; k < ShoveSteps.Length; k++)
            {
                if (ShoveSteps[k] == s) Shove(traffic, s, ShoveFrom[k], ShoveVx[k], ShoveVz[k], ShoveW[k], output);
            }
            traffic.Update(Dt, t, fx, fz, false, rivals);
            foreach (TrafficEvent e in traffic.Events)
            {
                double a = e.T == "honk" ? e.Kind : e.T == "thud" ? e.S : 0;
                output.WriteLine(string.Join(" ", "ev", N(s), e.T, N(e.X), N(e.Z), N(a)));
            }
            traffic.Events.Clear();
            if (s % 900 == 0)
            {
                // a bonk on demand, every 15 s: a runner starts on the first person walking near the player, so a car hits one now and then
                Townsperson walker = FirstWalkerNear(people, fx, fz, 40);
                if (walker != null) runners.Add(new Runner { X0 = walker.X, Z0 = walker.Z, Vx = 14, Vz = 0, T0 = t });
            }
            dangers.Clear();
            foreach (TrafficCar c in traffic.Cars)
            {
                if (c.State == "loose") dangers.Add(c);
            }
            foreach (Runner r in runners)
            {
                r.Now = t;
                if (r.Active) dangers.Add(r);
            }
            people.Update(Dt, fx, fz, dangers);
            foreach (PedEvent e in people.Events)
            {
                output.WriteLine(string.Join(" ", "pev", N(s), PedKind(e.Kind), N(e.X), N(e.Z), N(PedAmount(e)), N(CarIndex(traffic, e.Car))));
            }
            people.Events.Clear();
            if (s % 60 == 0)
            {
                output.WriteLine("t " + N(s / 60) + " " + N(t));
                for (int i = 0; i < traffic.Cars.Count; i++) output.WriteLine(CarLine(i, traffic.Cars[i]));
                for (int i = 0; i < people.People.Count; i++) output.WriteLine(PedLine(i, people.People[i], people));
            }
        }
        return 0;
    }

    // A car that runs straight through the town at a steady speed, to meet the townsfolk. It is a danger for a minute from T0, and
    // its position is the start plus the speed times the time since T0. Now is the time of the frame, set before the people update.
    sealed class Runner : IDanger
    {
        public double X0, Z0, Vx, Vz, T0;
        public double Now;

        public bool Active { get { return Now >= T0 && Now < T0 + 60; } }
        public Vec3 Position { get { return new Vec3(X0 + Vx * (Now - T0), 0, Z0 + Vz * (Now - T0)); } }
        public Vec3 Velocity { get { return new Vec3(Vx, 0, Vz); } }
        public double Radius { get { return 1.075; } }

        public double[] Circles()
        {
            Vec3 p = Position;
            return new[] { p.X, p.Z, p.X, p.Z };
        }
    }

    // A parked rival in the right-hand lane of a road, 20 m from its start: the traffic behind it queues and honks.
    static Obstacle ParkedRival(TownSegment seg)
    {
        double dl = Mathx.Hypot2(seg.B.X - seg.A.X, seg.B.Z - seg.A.Z);
        double ux = (seg.B.X - seg.A.X) / dl, uz = (seg.B.Z - seg.A.Z) / dl;
        return new Obstacle
        {
            Pos = new Vec3(seg.A.X + ux * TownLayout.HR - uz * Lane + ux * 20, 0, seg.A.Z + uz * TownLayout.HR + ux * Lane + uz * 20),
            L = 4.4,
            W = 2.15,
        };
    }

    static void Shove(Traffic traffic, int step, int from, double vx, double vz, double w, TextWriter output)
    {
        for (int i = from; i < traffic.Cars.Count; i++)
        {
            TrafficCar c = traffic.Cars[i];
            if (c.State != "drive") continue;
            traffic.Knock(c);
            c.Vel.Set(vx, 0, vz);
            c.YawRate = w;
            output.WriteLine("shove " + step + " " + i);
            return;
        }
        output.WriteLine("shove " + step + " none");
    }

    // The first person walking within range of (x, z), in the list's order, or null.
    static Townsperson FirstWalkerNear(Townsfolk people, double x, double z, double range)
    {
        foreach (Townsperson p in people.People)
        {
            if (p.State != "walk") continue;
            double dx = p.X - x, dz = p.Z - z;
            if (dx * dx + dz * dz < range * range) return p;
        }
        return null;
    }

    static string PedKind(PedEventKind kind)
    {
        return kind == PedEventKind.Eek ? "eek" : kind == PedEventKind.Bonk ? "bonk" : "flop";
    }

    // An eek's amount is the voice, a bonk's is the car's speed, a flop's is 0 (as the event lists in peds.js).
    static double PedAmount(PedEvent e)
    {
        return e.Kind == PedEventKind.Eek ? e.Voice : e.Kind == PedEventKind.Bonk ? e.S : 0;
    }

    // The traffic car that hit someone, by its index (-1 for a runner, or for no car), as dump_people_js.mjs gives it.
    static double CarIndex(Traffic traffic, IDanger car)
    {
        TrafficCar c = car as TrafficCar;
        return c == null ? -1 : traffic.Cars.IndexOf(c);
    }

    static string CarLine(int i, TrafficCar c)
    {
        return string.Join(" ",
            "car", N(i), c.State, c.Phase, c.Turn,
            N(NodeI(c.B)), N(NodeJ(c.B)), N(NodeI(c.C)), N(NodeJ(c.C)),
            N(c.Pos.X), N(c.Pos.Y), N(c.Pos.Z), N(c.Heading), N(c.Speed), N(c.Cruise), N(c.YawRate), N(c.Roll), N(c.Pitch),
            N(c.Vel.X), N(c.Vel.Z), N(c.S), N(c.U), N(c.LaneLen), N(c.SquashV), N(c.RollV),
            N(c.T), N(c.WaitT), N(c.GhostT), N(c.HonkT));
    }

    static string PedLine(int i, Townsperson p, Townsfolk people)
    {
        return string.Join(" ",
            "ped", N(i), p.State, N(p.T), N(p.X), N(p.Y), N(p.Z), N(p.Yaw), N(p.Pitch), N(p.Roll),
            N(p.Vx), N(p.Vy), N(p.Vz), N(p.Wp), N(p.Wr), N(p.Bob), N(p.Squash), N(p.S), N(p.Dir), N(p.Speed),
            N(p.Phase), N(p.Tx), N(p.Tz), N(p.LandPitch), N(people.Sidewalks.IndexOf(p.Ring)), N(p.Species));
    }

    static double NodeI(TownNode n)
    {
        return n == null ? -1 : n.I;
    }

    static double NodeJ(TownNode n)
    {
        return n == null ? -1 : n.J;
    }

    // Nine decimals. Adding 0.0 turns a negative zero into zero, which JavaScript's toFixed prints without a sign.
    static string N(double v)
    {
        return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
    }
}
