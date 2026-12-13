using System;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;

// Runs the driving port over every stunt track, the way unity/tools/drive/drive_trace.mjs runs the three.js code, and
// prints the same trace, so the two can be compared number for number (unity/tools/drive/compare_traces.mjs).
public static class DriveTrace
{
    const double Dt = 1.0 / 60.0; // the fixed step
    const int Steps = 2400;       // 40 seconds of driving
    const int Every = 6;          // a line every tenth of a second
    const double Gravity = 15;    // GRAV
    const double Height = 2.0;    // the roof height both harnesses use (the model's own height is not ported yet)

    static readonly string[] Types = { "jumper", "zippy", "sundae", "hotdog" };

    public static void Run(TrackFile file, TextWriter o)
    {
        o.WriteLine("# scenario\ttrack\tcar\tstep\tx\ty\tz\tvx\tvy\tvz\ts\td\talpha\tgrounded\tfell\toff\tspeed\theading\tyawRate\tthrottle\tsteer\tdmg");
        foreach (TrackData def in file.tracks)
        {
            TrackPath tr = TrackBuilder.Build(def, Gravity);

            // one car at a time, from 20 m along, driven by the rivals' driver
            foreach (string type in Types)
            {
                var car = new Car(type, CarSpec.Stock(type), Height, () => 0.5);
                var rider = new TrackRider(car, tr, Gravity);
                rider.Place(20, 0, 0);
                rider.SafeS = 20;
                var driver = new TrackDriver(car, rider, 0.95, 0, () => 0.5);
                for (int k = 1; k <= Steps; k++)
                {
                    driver.Update(Dt);
                    car.Step(Dt);
                    car.Events.Clear();
                    if (k % Every == 0) Line(o, "single", def.id, type, k, car, rider);
                }
            }

            // two cars: the faster one comes up behind the other, so they bump on the way
            var a = new Car("jumper", CarSpec.Stock("jumper"), Height, () => 0.5);
            var b = new Car("zippy", CarSpec.Stock("zippy"), Height, () => 0.5);
            var ra = new TrackRider(a, tr, Gravity);
            var rb = new TrackRider(b, tr, Gravity);
            ra.Place(20, 0, 0);
            ra.SafeS = 20;
            rb.Place(45, 0, 0);
            rb.SafeS = 45;
            var da = new TrackDriver(a, ra, 0.97, 0, () => 0.5);
            var db = new TrackDriver(b, rb, 0.85, 0, () => 0.5);
            for (int k = 1; k <= Steps; k++)
            {
                da.Update(Dt);
                db.Update(Dt);
                a.Step(Dt);
                b.Step(Dt);
                CarCollisions.Collide(a, b);
                a.Events.Clear();
                b.Events.Clear();
                if (k % Every == 0)
                {
                    Line(o, "pair", def.id, "jumper", k, a, ra);
                    Line(o, "pair", def.id, "zippy", k, b, rb);
                }
            }
        }
    }

    static void Line(TextWriter o, string scenario, string track, string type, int k, Car c, TrackRider r)
    {
        string[] cols =
        {
            scenario, track, type, k.ToString(CultureInfo.InvariantCulture),
            Num(c.Pos.X), Num(c.Pos.Y), Num(c.Pos.Z), Num(c.Vel.X), Num(c.Vel.Y), Num(c.Vel.Z),
            Num(r.S), Num(r.D), Num(r.Alpha),
            Flag(r.Grounded), Flag(r.Fell), Flag(r.Off),
            Num(c.Speed), Num(c.Heading), Num(c.YawRate), Num(c.Throttle), Num(c.Steer), Num(c.Dmg),
        };
        o.WriteLine(string.Join("\t", cols));
    }

    static string Num(double v)
    {
        return v.ToString("R", CultureInfo.InvariantCulture);
    }

    static string Flag(bool v)
    {
        return v ? "1" : "0";
    }
}
