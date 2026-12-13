using System;
using System.IO;
using System.Globalization;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Tracks;
using WackyTown.Town;

// --town-car drives three cars (Car.cs with CarTown.cs, vehicles.js's Car on the streets) through Town(7) for 90 s. The jumper goes
// down the road, straight for two seconds so the sundae meets it head-on, then a wave of steering, a hard turn and a handbrake. The
// sundae comes back up the same road at it. The hotdog splashes through the park's pond, then goes off the road into the river at ten
// seconds. Each car uses its ability once, the jumper's damage is set and heals, the cars push each other (Car.CollideCars), and a car
// that sinks is respawned at its safe spot. The state is printed every quarter second and each event as it happens, for diff against
// tools/town/dump_town_car_js.mjs (vehicles.js). It needs no data files.
public static class TownCarCheck
{
    const uint Seed = 4242;
    const int Steps = 60 * 90;
    const double Dt = 1.0 / 60.0;
    const double RoofHeight = 1.2;

    public static int Run(TextWriter output)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        // the three cars share one random stream, drawn in the order they are made and stepped, as they share Math.random in the game
        var random = new SeededRandom(Seed);
        var jumper = new Car("jumper", null, RoofHeight, random.Next);
        var sundae = new Car("sundae", null, RoofHeight, random.Next);
        var hotdog = new Car("hotdog", null, RoofHeight, random.Next);
        jumper.Bind(layout, builder);
        sundae.Bind(layout, builder);
        hotdog.Bind(layout, builder);
        jumper.Place(0, -250, 0);       // the road along x = 0, heading towards +z
        sundae.Place(0, -200, Math.PI); // the same road, coming back at the jumper
        hotdog.Place(144, -96, 0);      // the middle of the park's pond
        output.WriteLine("town car seed " + Seed + " steps " + Steps);
        double t = 0;
        for (int s = 1; s <= Steps; s++)
        {
            t += Dt;
            Drive(jumper, t);
            Straight(sundae);
            Straight(hotdog);
            if (s == 600) hotdog.Place(20, 50, 0);                      // off the bridge, heading into the river, ten seconds in
            if (s == 120) hotdog.UseAbility();                          // grip, two seconds in
            if (s == 360) sundae.UseAbility();                          // shock, six seconds in
            if (s == 720) jumper.UseAbility();                          // jump, twelve seconds in
            if (s == 1200) { jumper.Dmg = 0.6; jumper.SetDmgMul(); }    // battered, then it heals
            jumper.Step(Dt);
            sundae.Step(Dt);
            hotdog.Step(Dt);
            Pair(output, s, "AB", jumper, sundae);
            Pair(output, s, "AC", jumper, hotdog);
            Pair(output, s, "BC", sundae, hotdog);
            Report(output, s, jumper, "");
            Report(output, s, sundae, "B");
            Report(output, s, hotdog, "C");
        }
        return 0;
    }

    // The jumper: a steady throttle, a brake for 2 s, a wave of steering, a hard turn for 8 s, and a handbrake for 2 s.
    static void Drive(Car car, double t)
    {
        double ph = (t * 0.15) % 1.0;
        car.Steer = t < 2 ? 0 : 0.4 * (ph < 0.5 ? ph * 2 - 0.5 : 1.5 - ph * 2) + (t >= 40 && t < 48 ? 0.9 : 0);
        car.Throttle = t < 70 ? 1 : 0.7;
        car.Brake = t >= 30 && t < 32 ? 1 : 0;
        car.Handbrake = t >= 55 && t < 57;
    }

    // The sundae and the hotdog: flat out, straight ahead.
    static void Straight(Car car)
    {
        car.Steer = 0;
        car.Throttle = 1;
        car.Brake = 0;
        car.Handbrake = false;
    }

    // The cars' events, a respawn for a car that sank, and its state every quarter second. name: "" for the jumper, "B", "C".
    static void Report(TextWriter output, int s, Car car, string name)
    {
        foreach (CarEvent e in car.Events)
        {
            output.WriteLine(string.Join(" ", "ev" + name, N(s), e.T, N(e.S), N(e.X), N(e.Z), e.Kind ?? "-", N(e.Air), N(e.Small ? 1 : 0)));
        }
        car.Events.Clear();
        if (car.Sunk)
        {
            car.Respawn();
            output.WriteLine("respawn" + name + " " + N(s));
        }
        if (s % 15 == 0) output.WriteLine(StateLine("car" + name, s, car));
    }

    // Two cars that touch push each other (vehicles.js collideCars); the knock is printed when there is one.
    static void Pair(TextWriter output, int s, string names, Car a, Car b)
    {
        double j = Car.CollideCars(a, b);
        if (j != 0) output.WriteLine(string.Join(" ", "pair", N(s), names, N(j)));
    }

    static string StateLine(string label, int s, Car c)
    {
        return string.Join(" ", label, N(s), N(c.Pos.X), N(c.Pos.Y), N(c.Pos.Z), N(c.Heading), N(c.Speed), N(c.Vel.X), N(c.Vel.Z),
            N(c.YawRate), N(c.Vy), N(c.OnGround ? 1 : 0), N(c.Air), N(c.Pitch), N(c.Roll), N(c.Squash), N(c.SquashV), N(c.RollV),
            N(c.PitchV), N(c.Dmg), N(c.Sunk ? 1 : 0), c.Surface, N(c.SafeX), N(c.SafeZ), N(c.SafeT), N(c.Slip), N(c.SlopeVy),
            N(c.Steer), N(c.Throttle), N(c.Brake), N(c.TopMul)) + " " + BodyWords(c);
    }

    // The body's world matrix, as vehicles.js draws it (its group times its body): sixteen numbers, column by column.
    static string BodyWords(Car c)
    {
        double[] m = TownCarBody.Matrix(c.Pos.X, c.Pos.Y, c.Pos.Z, c.Heading, BodyPose.TownPitch(c), BodyPose.Roll(c), c.Squash);
        return string.Join(" ", Array.ConvertAll(m, v => N(v)));
    }

    // Nine decimals. Adding 0.0 turns a negative zero into zero, which JavaScript's toFixed prints without a sign.
    static string N(double v)
    {
        return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
    }
}
