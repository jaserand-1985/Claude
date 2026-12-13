using System;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;

// --race <data folder> <track id> <race|clock> [clock seconds] [engine,accel,handling,special] runs one race on a stunt track,
// with the player's car tuned to those upgrade levels (the stock car when none is given) and driven by a
// TrackDriver in place of the keys. It prints each event and the results, and checks that the race ends and that the bank
// holds what the race paid. Returns 1 when the race does not end in four minutes or the bank is wrong.
public static class RaceCheck
{
    public static int Run(TrackFile file, string trackId, RaceKind kind, double clockSeconds, UpgradeLevels upgrades, TextWriter output)
    {
        TrackData data = Array.Find(file.tracks, t => t.id == trackId);
        StuntCourse course = StuntCourses.Find(trackId);
        if (data == null || course == null)
        {
            output.WriteLine("no stunt track called " + trackId);
            return 1;
        }
        if (clockSeconds > 0) course.Clock = clockSeconds;

        TrackPath path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
        var store = new MemoryGameStore();
        if (upgrades != null) store.SetLevels("jumper", upgrades); // the player's car, tuned as the garage would tune it
        var rng = new Random(7);
        Func<double> random = () => rng.NextDouble();
        var race = new StuntRace(path, course, kind, "jumper", 2.0, random, store);
        var autopilot = new TrackDriver(race.Player.Car, race.Player.Rider, 0.95, 0, random);
        output.WriteLine(course.Name + " (" + trackId + "): " + path.Count + " samples, " + race.Gates.Count + " gates, "
            + kind + ", clock " + course.Clock + " s");

        int steps = 0;
        while (race.Result == null && steps < 60 * 240)
        {
            autopilot.Update(StuntRace.FixedStep);
            Car c = race.Player.Car;
            race.SetInput(new RaceInput { Steer = -c.Steer, Throttle = c.Throttle, Brake = c.Brake, Handbrake = c.Handbrake });
            race.Step(StuntRace.FixedStep);
            steps++;
            foreach (RaceEvent e in race.Events)
                output.WriteLine($"  {steps * StuntRace.FixedStep,7:F2} s  {e.Kind,-10} racer {e.Racer}  {e.Text}");
            race.Events.Clear();
        }

        RaceResult result = race.Result;
        if (result == null)
        {
            output.WriteLine("the race did not end in four minutes of race time");
            return 1;
        }
        output.WriteLine("results: " + result.Title + "; earned " + result.Earned + " (bonus " + result.Bonus + "); time "
            + Show(result.Time) + "; best " + Show(result.Best) + (result.IsBest ? " (a new best)" : ""));
        if (result.Rows != null)
            foreach (RaceRow row in result.Rows)
                output.WriteLine($"  {row.Pos}. {row.Name,-10} {Show(row.Time)}");

        bool bankOk = store.Bank == result.Earned;
        output.WriteLine(bankOk
            ? "OK    the bank holds what the race paid (" + store.Bank + ")"
            : "FAIL  the bank holds " + store.Bank + " but the race paid " + result.Earned);
        return bankOk ? 0 : 1;
    }

    static string Show(double? seconds)
    {
        return seconds.HasValue ? seconds.Value.ToString("F2") + " s" : "--";
    }
}
