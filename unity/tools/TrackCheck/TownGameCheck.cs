using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Town;
using WackyTown.Tracks;

// A smoke run of TownGame (Driving/TownGame.cs) on the real town, with scripted keys. The player's car drives, bumps the traffic,
// smashes the props, crashes, and collects points for the joyride. It is not a parity check, because there is no browser dump of
// main.js's update to diff against. It catches the exceptions and the stalls the glue could hit, and it prints short summaries that are
// the same on every run for the seed. Run it with --town-game.
public static class TownGameCheck
{
    const uint Seed = 11;
    const double Dt = 1.0 / 60.0;

    // The view as the game sees it: it counts what it is told, and writes the banners and popups out.
    sealed class View : ITownView
    {
        readonly TextWriter output;
        public int Bigs, Popups, Toasts, Stuffed, Resets, Results;
        public RaceResult Result;

        public View(TextWriter output)
        {
            this.output = output;
        }

        // The checks have no sound, so the game skips its sound calls.
        public ITownSound Sounds { get { return null; } }

        public void Big(string text, string tone)
        {
            Bigs++;
            output.WriteLine("big " + text + " " + tone);
        }

        public void Popup(string text, string colour)
        {
            Popups++;
            output.WriteLine("popup " + text);
        }

        public void Toast(string text)
        {
            Toasts++;
            output.WriteLine("toast " + text);
        }

        public void Sparkle(double x, double y, double z, int n, string colour) { }
        public void Coin() { }
        public void ShowButtons(IList<JoyButton> buttons, double seconds) { }
        public void HideMarks() { }

        public void ResetChase(Car car)
        {
            Resets++;
        }

        public void ShowResults(RaceResult result)
        {
            Results++;
            Result = result;
            output.WriteLine("results " + result.Title + " | " + result.Sub + "; earned " + result.Earned + " (bonus " + result.Bonus +
                             "); time " + (result.Time.HasValue ? F(result.Time.Value) : "--") + "; best " +
                             (result.Best.HasValue ? F(result.Best.Value) : "--") + (result.IsBest ? " (a new best)" : ""));
            if (result.Rows != null)
            {
                foreach (RaceRow row in result.Rows)
                {
                    output.WriteLine("  " + row.Pos + ". " + row.Name + " " + (row.Time.HasValue ? F(row.Time.Value) : "--") +
                                     (row.Me ? " (you)" : ""));
                }
            }
        }

        public void Stuffing(double x, double y, double z, double count, double size)
        {
            Stuffed++;
        }

        public void Stuffing(double x, double y, double z, double count, double size, string colour)
        {
            Stuffed++;
        }

        public void Splash(double x, double y, double z, double count, double power) { }

        public void Wreck(Car car) { }

        public void BlastRing(double x, double y, double z) { }

        public void ShovePeople(double x, double z, double r, IDanger src) { }

        public void Bump(double s) { }
    }

    static string F(double v)
    {
        return v.ToString("F3", CultureInfo.InvariantCulture);
    }

    public static int Run(TextWriter output)
    {
        int a = Scenario(output, 1, 3600);  // scenario 1: a minute of gentle driving, with turns and tapped brakes
        int b = Scenario(output, 2, 10800); // scenario 2: three minutes of full throttle, weaving, and handbrake drifts
        return a != 0 ? a : b;
    }

    // --town-game-abilities: a smoke run of the specials. The player's car has the Sprinkle Blast (the jumper's own is the jump), and it
    // presses Q every 12 s while it drives gently. Each blast shoves the cars, the traffic and the props near it. Nothing here is a parity
    // check: main.js's glue has no browser dump. It catches the exceptions and the bad numbers the glue could hit.
    public static int RunAbilities(TextWriter output)
    {
        return Scenario(output, 3, 5400);
    }

    // --town-game-race: a smoke run of the town race through TownGame (StartRace, Frame, Finish, the rivals and the results). A nav driver
    // steers the player, and its steering goes in as keys, as a player's would, so the game's own steering runs too. It is not a parity
    // check: main.js's glue has no browser dump. It catches the exceptions and the stalls, and checks that the race ends and that the bank
    // holds what the race paid.
    public static int RunRace(TextWriter output)
    {
        return RaceScenario(output, "dash", RaceKind.Race, 14400);
    }

    static int RaceScenario(TextWriter output, string courseId, RaceKind kind, int maxFrames)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var random = new SeededRandom(Seed);
        var traffic = new Traffic(layout, builder, random.Next, 34);
        var props = new Props(layout, builder.Props, random.Next);
        var particles = new Particles(random.Next);
        var store = new MemoryGameStore();
        var view = new View(output);
        var game = new TownGame(layout, builder, traffic, props, (p, sp) => Props.Smash(particles, p, sp), store, view, random.Next);
        TownCourse course = TownCourses.Find(courseId);
        game.StartRace(course, kind);
        TownRace race = game.Race;
        output.WriteLine("race " + course.Id + " " + (kind == RaceKind.Race ? "race" : "clock") + " length " + F(race.Length) +
                         " checkpoints " + race.Checkpoints.Count + " racers " + race.Racers.Count);

        var pilot = new Driver(game.Player, game.Nav, 1);
        int lastField = -1, frame = 0;
        for (; frame < maxFrames && view.Results == 0; frame++)
        {
            Car p = game.Player;
            if (p == null)
            {
                output.WriteLine("ended early at frame " + frame);
                return 1;
            }
            bool gas = false, brake = false, left = false, right = false, handbrake = false;
            TownRacer mine = race.Racers[0];
            if (race.Started && !race.Over)
            {
                if (mine.Cp < race.Checkpoints.Count && mine.Cp != lastField)
                {
                    pilot.SetField(race.FieldAt(mine.Cp));
                    lastField = mine.Cp;
                }
                pilot.Update(Dt, game.Obstacles);
                if (pilot.Hopeless) pilot.Unstick();
                gas = p.Throttle > 0;
                brake = p.Brake > 0;
                left = p.Steer > 0.05;
                right = p.Steer < -0.05;
                handbrake = p.Handbrake;
            }
            game.Frame(Dt, gas, brake, left, right, handbrake);
            traffic.Update(Dt, game.Time, p.Pos.X, p.Pos.Z, true, game.StopFor);
            props.Update(Dt, p.Pos.X, p.Pos.Z);
            game.Finish(Dt);
            if (frame % 900 == 0)
            {
                output.WriteLine("t " + F(race.T) + " cp " + mine.Cp + "/" + race.Checkpoints.Count + " place " + mine.Pos +
                                 " x " + F(p.Pos.X) + " z " + F(p.Pos.Z) + " speed " + F(p.Speed) + " cars " + game.Cars.Count);
            }
        }

        int bank = Garage.Bank(store);
        output.WriteLine("end frame " + frame + " finished " + race.Finished + " failed " + (race.Failed ? 1 : 0) + " results " +
                         view.Results + " cars " + game.Cars.Count + " bank " + bank);
        if (view.Results == 0)
        {
            output.WriteLine("the race did not end in " + maxFrames + " frames");
            return 1;
        }
        bool bankOk = bank == view.Result.Earned;
        output.WriteLine(bankOk
            ? "OK    the bank holds what the race paid (" + bank + ")"
            : "FAIL  the bank holds " + bank + " but the race paid " + view.Result.Earned);
        return bankOk ? 0 : 1;
    }

    // The keys for a frame of a scenario, as DriveInput would read them.
    static void Keys(int which, int frame, out bool gas, out bool brake, out bool left, out bool right, out bool handbrake)
    {
        if (which == 1 || which == 3)
        {
            int m = frame % 360;
            gas = frame < 2400;
            left = m < 60;
            right = m >= 180 && m < 220;
            brake = frame % 540 > 500;
            handbrake = frame % 1200 > 1150;
            return;
        }
        gas = true;
        brake = false;
        int w = frame % 420;
        left = w < 200;
        right = w >= 210;
        handbrake = frame % 240 < 30;
    }

    static int Scenario(TextWriter output, int which, int frames)
    {
        output.WriteLine("scenario " + which);
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var random = new SeededRandom(Seed);
        var traffic = new Traffic(layout, builder, random.Next, 34);
        var props = new Props(layout, builder.Props, random.Next);
        var particles = new Particles(random.Next);
        var store = new MemoryGameStore();
        var view = new View(output);
        var game = new TownGame(layout, builder, traffic, props, (p, sp) => Props.Smash(particles, p, sp), store, view, random.Next);
        game.StartJoyride();
        if (which == 3) game.Player.Abil.Kind = "shock"; // the Sprinkle Blast, so that the presses shove things

        int looseCarFrames = 0, copFrames = 0, wrecked = 0;
        for (int frame = 0; frame < frames; frame++)
        {
            bool gas, brake, left, right, handbrake;
            Keys(which, frame, out gas, out brake, out left, out right, out handbrake);
            Car p = game.Player;
            if (p == null)
            {
                output.WriteLine("ended early at frame " + frame);
                return 1;
            }
            // Scenario 2 also forces the rare paths, so that the check runs them: a hard landing after a jump, a wave of heat that brings the
            // cops out, a wreck, and a splash in the river. The game takes these as it would take the real events.
            if (which == 2)
            {
                if (frame == 600) p.Events.Add(new CarEvent { T = "land", S = 20, Air = 1.5 });
                if (frame == 900) game.CopsAddHeat(60);
                if (frame == 1500) p.TakeHit(80);
                if (frame == 2700) p.Events.Add(new CarEvent { T = "splash", S = 10 });
            }
            // Scenario 3 presses Q every 12 s, as a player would. The special charges in 11 s, so each press goes off.
            if (which == 3 && frame % 720 == 60)
            {
                double before = p.Abil.Charge;
                game.PressAbility();
                output.WriteLine("press t " + F(game.Time) + " went " + (p.Abil.Charge < before ? "yes" : "no") +
                                 " flying " + props.Flying.Count);
            }
            game.Frame(Dt, gas, brake, left, right, handbrake);
            traffic.Update(Dt, game.Time, p.Pos.X, p.Pos.Z, true, game.StopFor);
            props.Update(Dt, p.Pos.X, p.Pos.Z);
            game.Finish(Dt);

            foreach (TrafficCar t in traffic.Cars)
            {
                if (t.State == "loose") looseCarFrames++;
            }
            foreach (Car c in game.Cars)
            {
                if (c != game.Player) copFrames++;
                if (c.WreckT > 0) wrecked++;
            }
            if (frame % 900 == 0)
            {
                int cops = 0;
                foreach (Car c in game.CopCars()) cops++;
                output.WriteLine("t " + F(game.Time) + " x " + F(p.Pos.X) + " z " + F(p.Pos.Z) + " heading " + F(p.Heading) +
                                 " speed " + F(p.Speed) + " score " + F(game.Mode.Score) + " cops " + cops + " cars " + game.Cars.Count);
            }
        }

        Car last = game.Player;
        int found = 0;
        foreach (int button in game.JoyrideButtons) found++;
        output.WriteLine("end score " + F(game.Mode.Score) + " best " + F(game.Mode.Best) + " smashed " + game.Mode.Smashed +
                         " buttons " + found + " loose car frames " + looseCarFrames + " cop frames " + copFrames +
                         " wreck frames " + wrecked + " cars " + game.Cars.Count);
        output.WriteLine("view bigs " + view.Bigs + " popups " + view.Popups + " toasts " + view.Toasts + " stuffing " + view.Stuffed +
                         " resets " + view.Resets);
        output.WriteLine("last speed " + F(last.Speed) + " finite " + last.Finite());
        if (which == 3)
        {
            int wrecks = 0, sunk = 0;
            foreach (Car c in game.Cars)
            {
                if (!c.Finite())
                {
                    output.WriteLine("car not finite");
                    return 1;
                }
                if (c.WreckT > 0) wrecks++;
                if (c.SinkT > 0) sunk++;
            }
            output.WriteLine("abilities end wrecked " + wrecks + " sunk " + sunk + " flying props " + props.Flying.Count +
                             " cars " + game.Cars.Count);
        }
        return 0;
    }
}
