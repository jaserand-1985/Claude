using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;
using WackyTown.Town;

// --town-cops runs the Fuzz (Cops.cs, cops.js) through the town for two minutes against a fake game (the ICopsHost below): the
// player drives about, is heated up, stops for half a minute so the cruisers can bust it, and runs for the escape. It prints the
// player, the chase and each cruiser every quarter second, and the messages, stuffing and chase endings as they happen, for diff
// against tools/town/dump_cops_js.mjs (cops.js). It needs no data files.
public static class CopsCheck
{
    const uint Seed = 4242;
    const int Steps = 60 * 120;
    const double Dt = 1.0 / 60.0;
    const double RoofHeight = 1.2;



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

    // the game the cops are in: its cars, its messages, and the view (x > 60 is in view)
    sealed class Game : ICopsHost
    {
        readonly TextWriter output;
        readonly TownLayout town;
        readonly TownBuilder builder;
        readonly Nav nav;
        readonly Func<double> random;
        readonly List<IDanger> obstacles;

        public readonly List<Car> Cars = new List<Car>();
        public Car PlayerCar;

        public Game(TextWriter output, TownLayout town, TownBuilder builder, Nav nav, Func<double> random, List<IDanger> obstacles)
        {
            this.output = output;
            this.town = town;
            this.builder = builder;
            this.nav = nav;
            this.random = random;
            this.obstacles = obstacles;
        }

        public Car Player { get { return PlayerCar; } }
        public TownLayout Town { get { return town; } }
        public Nav Nav { get { return nav; } }
        public IList<IDanger> Obstacles { get { return obstacles; } }

        public bool InView(double x, double y, double z)
        {
            return x > 60;
        }

        public Car AddPolice()
        {
            var car = new Car("police", null, RoofHeight, random);
            car.Bind(town, builder);
            Cars.Add(car);
            return car;
        }

        public void RemoveCar(Car car)
        {
            Cars.Remove(car);
        }

        public void Big(string text, string tone)
        {
            output.WriteLine("big " + text + " " + tone);
        }

        public void Stuffing(double x, double y, double z, double count, double size)
        {
            output.WriteLine(string.Join(" ", "stuffing", N(x), N(y), N(z), N(count), N(size)));
        }

        public void ChaseEnded(bool escaped, double level)
        {
            output.WriteLine(escaped ? "escaped " + N(level) : "busted");
        }
    }

    public static int Run(TextWriter output)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var nav = new Nav(layout, builder);
        var random = new SeededRandom(Seed);
        var parked = new List<IDanger> { new Parked(0, -150), new Parked(0, 40), new Parked(-120, 120) };
        var game = new Game(output, layout, builder, nav, random.Next, parked);

        var player = new Car("jumper", null, RoofHeight, random.Next);
        player.Bind(layout, builder);
        player.Place(0, -250, 0);
        game.PlayerCar = player;

        var cops = new Cops(game, random.Next);
        cops.Enabled = true;
        output.WriteLine("cops seed " + Seed + " steps " + Steps);
        double t = 0;
        for (int s = 1; s <= Steps; s++)
        {
            t += Dt;
            Drive(player, t);
            if (s == 1) cops.AddHeat(20);
            if (s == 60 * 60) cops.AddHeat(30);
            cops.Update(Dt);
            player.Step(Dt);
            player.Events.Clear();
            foreach (Car c in game.Cars.ToArray())
            {
                c.Step(Dt);
                c.Events.Clear();
            }
            if (s % 15 == 0)
            {
                output.WriteLine(string.Join(" ", "car", N(s), N(player.Pos.X), N(player.Pos.Y), N(player.Pos.Z), N(player.Heading),
                    N(player.Speed), N(player.Vel.X), N(player.Vel.Z), N(player.YawRate), N(player.OnGround ? 1 : 0), N(player.Steer),
                    N(player.Throttle), N(player.Brake)));
                output.WriteLine(string.Join(" ", "cops", N(s), N(cops.Heat), N(cops.Level()), N(cops.Chasing ? 1 : 0), N(cops.Peak),
                    N(cops.BustT), N(cops.EscapeT), N(cops.List.Count), N(cops.Nearest), N(cops.Siren()), N(cops.BustProgress),
                    N(cops.FieldT), N(cops.SpawnT)));
                for (int i = 0; i < cops.List.Count; i++)
                {
                    Cops.Chaser c = cops.List[i];
                    Car car = c.Car;
                    output.WriteLine(string.Join(" ", "cop", N(s), N(i), N(car.Pos.X), N(car.Pos.Y), N(car.Pos.Z), N(car.Heading),
                        N(car.Speed), N(car.Vel.X), N(car.Vel.Z), N(car.Sunk ? 1 : 0), N(car.WreckT), N(car.TopMul), N(car.AccMul)));
                    output.WriteLine(string.Join(" ", "copdrv", N(s), N(i), N(c.Driver.Ri), N(c.Driver.Stucks), N(c.Driver.Avoid),
                        N(c.Driver.Tx), N(c.Driver.Tz), N(c.Driver.RevT), N(c.Driver.StuckT), N(c.Driver.HasDirect ? 1 : 0), N(c.T)));
                }
            }
        }
        return 0;
    }

    // The player: a steady throttle and a wave of steering for a minute, then a stop for half a minute, then a run for the escape.
    static void Drive(Car car, double t)
    {
        double ph = (t * 0.15) % 1.0;
        car.Steer = 0.3 * (ph < 0.5 ? ph * 2 - 0.5 : 1.5 - ph * 2);
        car.Handbrake = false;
        if (t < 60)
        {
            car.Throttle = 0.8;
            car.Brake = 0;
        }
        else if (t < 90)
        {
            car.Steer = 0;
            car.Throttle = 0;
            car.Brake = 0.6;
        }
        else
        {
            car.Throttle = 1;
            car.Brake = 0;
        }
    }

    // Nine decimals. Adding 0.0 turns a negative zero into zero, which JavaScript's toFixed prints without a sign.
    static string N(double v)
    {
        return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
    }
}
