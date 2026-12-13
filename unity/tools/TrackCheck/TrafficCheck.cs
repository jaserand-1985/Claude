using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;
using WackyTown.Town;

// --town-traffic prints the town's traffic through a seeded drive of five minutes, with cars shoved loose at fixed times, for diff
// against tools/town/dump_traffic_js.mjs (traffic.js). Both sides draw the same random numbers in the same order (mulberry32 from
// util.js, SeededRandom here), and the town is Town(7) as main.js builds it, with the high tier's 34 cars. It needs no data files.
public static class TrafficCheck
{
    const uint Seed = 4242;
    const int CarCount = 34;
    const int Steps = 60 * 300;
    const double Dt = 1.0 / 60.0;
    const double Px = 30, Pz = -20;

    const double Lane = 3; // traffic.js's LANE, for the parked rival's place

    // The shoves: at each step, the first car from ShoveFrom on that is driving is knocked loose, with this velocity and yaw rate.
    // dump_traffic_js.mjs has the same numbers.
    static readonly int[] ShoveSteps = { 900, 1800, 2700, 3600, 4500, 5400, 6300, 7200, 8100, 9000, 9900, 10800, 11700, 12600, 13500, 14400, 15300, 16200, 17100 };
    static readonly int[] ShoveFrom = { 0, 7, 14, 21, 28, 1, 8, 15, 22, 29, 2, 9, 16, 23, 30, 3, 10, 17, 24 };
    static readonly double[] ShoveVx = { 24, 0, -18, 14, -28, 8, 20, -12, 26, -6, 16, -24, 10, 0, -14, 22, -20, 12, 4 };
    static readonly double[] ShoveVz = { 0, -24, 18, -22, 4, 26, 20, -24, -6, 28, -12, 8, -26, 20, 24, -10, 18, 16, -28 };
    const int RivalCount = 40; // the first roads that get a parked rival
    static readonly double[] ShoveW = { 1.2, -0.8, 2.4, -1.9, 0.3, 0, -2.6, 1.0, -0.4, 2.2, -1.1, 0.6, 1.8, -2.0, 0.9, -0.2, 1.4, -1.6, 2.7 };

    public static int Run(TextWriter output)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var random = new SeededRandom(Seed);
        var traffic = new Traffic(layout, builder, random.Next, CarCount);
        output.WriteLine("traffic seed " + Seed + " cars " + CarCount + " steps " + Steps);
        traffic.Reset(Px, Pz);
        var dyn = new List<Body>();
        for (int r = 0; r < RivalCount && r < layout.Segments.Count; r++) dyn.Add(ParkedRival(layout.Segments[r]));
        double t = 0;
        for (int s = 1; s <= Steps; s++)
        {
            t += Dt;
            for (int k = 0; k < ShoveSteps.Length; k++)
            {
                if (ShoveSteps[k] == s) Shove(traffic, s, ShoveFrom[k], ShoveVx[k], ShoveVz[k], ShoveW[k], output);
            }
            traffic.Update(Dt, t, Px, Pz, false, dyn);
            foreach (TrafficEvent e in traffic.Events)
            {
                double a = e.T == "honk" ? e.Kind : e.T == "thud" ? e.S : 0;
                output.WriteLine(string.Join(" ", "ev", N(s), e.T, N(e.X), N(e.Z), N(a)));
            }
            traffic.Events.Clear();
            if (s % 60 == 0)
            {
                output.WriteLine("t " + N(s / 60) + " " + N(t));
                for (int i = 0; i < traffic.Cars.Count; i++) output.WriteLine(CarLine(i, traffic.Cars[i]));
            }
        }
        return 0;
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

    static string CarLine(int i, TrafficCar c)
    {
        return string.Join(" ",
            "car", N(i), c.State, c.Phase, c.Turn,
            N(NodeI(c.B)), N(NodeJ(c.B)), N(NodeI(c.C)), N(NodeJ(c.C)),
            N(c.Pos.X), N(c.Pos.Y), N(c.Pos.Z), N(c.Heading), N(c.Speed), N(c.Cruise), N(c.YawRate), N(c.Roll), N(c.Pitch),
            N(c.Vel.X), N(c.Vel.Z), N(c.S), N(c.U), N(c.LaneLen), N(c.SquashV), N(c.RollV),
            N(c.T), N(c.WaitT), N(c.GhostT), N(c.HonkT));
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
