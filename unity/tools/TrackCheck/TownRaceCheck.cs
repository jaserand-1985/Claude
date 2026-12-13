using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using WackyTown.Driving;
using WackyTown.Town;
using WackyTown.Tracks;

// The town race (Driving/TownRace.cs) against modes.js's RaceMode, run the way tools/town/dump_race_js.mjs runs it: the same town, the same
// seeded random numbers, a player steered along the course by a nav driver, and the same lines printed. --town-race runs a Checkpoint Race
// on Button Dash, and --town-clock runs Beat the Clock on Riverside Rumble. Compare the two with:
//   node unity/tools/town/dump_race_js.mjs race   > /tmp/species/race_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-race > /tmp/species/race_cs.txt
//   diff /tmp/species/race_js.txt /tmp/species/race_cs.txt
public static class TownRaceCheck
{
    const uint Seed = 4242;
    const double Dt = 1.0 / 60.0;
    const double RoofHeight = 2.0;
    const int PrintEvery = 30;
    const int MaxSteps = 60 * 300;

    public static int Race(TextWriter output)
    {
        return Run(output, RaceKind.Race, "dash");
    }

    public static int Clock(TextWriter output)
    {
        return Run(output, RaceKind.Clock, "river");
    }

    // Beat the Clock on Button Dash with 20 s on the clock, which the scripted player cannot beat: the time's-up path.
    public static int Timeout(TextWriter output)
    {
        return Run(output, RaceKind.Clock, "dash", 20);
    }

    // The game the race runs in: it keeps the cars, and prints the banners, the sparks and the results. It says when the results are shown.
    sealed class RaceGame : ITownRaceGame
    {
        readonly TextWriter output;
        readonly SeededRandom random;
        readonly TownLayout layout;
        readonly TownBuilder builder;
        public readonly List<Car> Cars = new List<Car>();
        public bool ResultsShown;
        public ITownSound Sounds { get { return null; } } // the checks have no sound

        public RaceGame(TextWriter output, SeededRandom random, TownLayout layout, TownBuilder builder)
        {
            this.output = output;
            this.random = random;
            this.layout = layout;
            this.builder = builder;
        }

        public Car AddCar(string type, CarSpec spec)
        {
            var car = new Car(type, spec, RoofHeight, random.Next);
            car.Bind(layout, builder);
            car.H = RoofHeight;
            Cars.Add(car);
            return car;
        }

        public void RemoveCar(Car car)
        {
            Cars.Remove(car);
        }

        public void SetInputEnabled(bool on)
        {
        }

        public void ResetChase(Car car)
        {
        }

        public void Big(string text, string tone)
        {
            output.WriteLine("big " + text + " " + tone);
        }

        public void Sparkle(double x, double y, double z, int n, string colour)
        {
            output.WriteLine(Line("sparkle", x, y, z, n, colour));
        }

        public void ShowResults(RaceResult result)
        {
            output.WriteLine(Line("results", result.Earned, result.Bonus, result.IsBest, result.Title + " | " + result.Sub));
            if (result.Rows != null)
            {
                foreach (RaceRow row in result.Rows) output.WriteLine(Line("row", row.Pos, row.Name, row.Me));
            }
            output.WriteLine(Line("raw", "time", result.Time ?? -1, "best", result.Best ?? -1, "left", result.Left ?? -1));
            ResultsShown = true;
        }
    }

    static int Run(TextWriter output, RaceKind kind, string courseId, double clockSeconds = 0)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var nav = new Nav(layout, builder);
        var random = new SeededRandom(Seed);
        var store = new MemoryGameStore();
        var game = new RaceGame(output, random, layout, builder);

        // the player's car is made first, so that its wobble is the first number of the seeded stream, as the dump makes it
        var player = new Car("jumper", Garage.Tuned("jumper", Garage.Levels(store, "jumper")), RoofHeight, random.Next);
        player.Bind(layout, builder);
        player.H = RoofHeight;
        game.Cars.Add(player);
        var obstacles = new List<IDanger>();
        TownCourse course = TownCourses.Find(courseId);
        if (clockSeconds > 0) course.Clock = clockSeconds;
        string kindName = kind == RaceKind.Race ? "race" : "clock";
        string bestKey = "best." + course.Id + "." + kindName;
        string winKey = "win." + course.Id;

        var race = new TownRace(course, kind, player, layout, nav, obstacles, game, store);
        race.Start();
        output.WriteLine(Line("course", course.Id, kindName, "length", race.Length, "checkpoints", race.Checkpoints.Count));
        for (int k = 0; k < race.Checkpoints.Count; k++)
        {
            TownCheckpoint c = race.Checkpoints[k];
            output.WriteLine(Line("cp", k, c.X, c.Y, c.Z, c.Yaw));
        }

        // the scripted player: the nav driver takes the player to each checkpoint in turn, once the race has started
        var pilot = new Driver(player, nav, 1);
        int lastField = -1, steps = 0;
        for (int s = 1; s <= MaxSteps && !game.ResultsShown; s++)
        {
            steps = s;
            TownRacer mine = race.Racers[0];
            if (race.Started && !race.Over)
            {
                if (mine.Cp < race.Checkpoints.Count && mine.Cp != lastField)
                {
                    pilot.SetField(race.FieldAt(mine.Cp));
                    lastField = mine.Cp;
                }
                pilot.Update(Dt, obstacles);
                if (pilot.Hopeless) pilot.Unstick();
            }
            else
            {
                player.Throttle = 0;
                player.Brake = 0;
                player.Steer = 0;
            }
            race.Update(Dt);
            foreach (Car c in game.Cars.ToArray()) c.Step(Dt);
            for (int i = 0; i < game.Cars.Count; i++)
            {
                for (int j = i + 1; j < game.Cars.Count; j++) Car.CollideCars(game.Cars[i], game.Cars[j]);
            }
            foreach (Car c in game.Cars) c.Events.Clear();
            if (s % PrintEvery == 0) PrintState(output, race, s);
        }

        race.Cleanup();
        double bank = Garage.Bank(store);
        output.WriteLine(Line("end", "steps", steps, "cars", game.Cars.Count, "failed", race.Failed, "finished", race.Finished,
                              "bank", bank, "best", store.GetBest(bestKey) ?? -1, "win", store.GetFlag(winKey)));
        return 0;
    }

    static void PrintState(TextWriter output, TownRace race, int s)
    {
        output.WriteLine(Line("state", s, race.T, race.Count, race.Started, race.Over, race.Failed, race.Finished));
        for (int i = 0; i < race.Racers.Count; i++)
        {
            TownRacer r = race.Racers[i];
            Car c = r.Car;
            output.WriteLine(Line("racer", i, r.Cp, r.Done, r.Time, r.Prog, r.Pos, c.Pos.X, c.Pos.Y, c.Pos.Z, c.Heading, c.Speed,
                                  c.TopMul, c.Throttle, c.Brake, c.Steer));
        }
    }

    // One line of the output: words as they are, and numbers (and yes or no, as 1 or 0) in the dump's form, toFixed(9).
    static string Line(params object[] parts)
    {
        var sb = new StringBuilder();
        for (int k = 0; k < parts.Length; k++)
        {
            if (k > 0) sb.Append(' ');
            object p = parts[k];
            if (p is string text) sb.Append(text);
            else if (p is bool flag) sb.Append(Num(flag ? 1 : 0));
            else sb.Append(Num(Convert.ToDouble(p, CultureInfo.InvariantCulture)));
        }
        return sb.ToString();
    }

    // toFixed(9), with the minus of a negative zero taken away (as the JavaScript prints it).
    static string Num(double v)
    {
        return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
    }
}
