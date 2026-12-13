using System;
using System.Globalization;
using System.IO;
using WackyTown.Driving;

// --garage prints the garage's numbers from Driving/Garage.cs, in the same lines as tools/garage/dump_garage_js.mjs, which
// prints them from garage.js. Compare the two with diff. It needs no data files, so Program.cs handles it first.
public static class GarageCheck
{
    public static int Run(TextWriter output)
    {
        string[] cars = { "jumper", "zippy", "sundae", "hotdog", "police", "sedan", "van", "bus" };
        int[][] combos = { new[] { 0, 0, 0, 0 }, new[] { 5, 5, 5, 5 }, new[] { 1, 2, 3, 4 }, new[] { 3, 0, 5, 1 }, new[] { 2, 4, 0, 5 } };
        foreach (string car in cars)
        {
            foreach (int[] c in combos)
            {
                var levels = new UpgradeLevels { Engine = c[0], Accel = c[1], Handling = c[2], Special = c[3] };
                output.WriteLine(Spec("tuned " + car + " " + c[0] + " " + c[1] + " " + c[2] + " " + c[3], Garage.Tuned(car, levels)));
            }
        }

        // the player's saved upgrades, and the rivals' levels
        var store = new MemoryGameStore();
        store.SetLevels("jumper", new UpgradeLevels { Engine = 2, Accel = 3, Handling = 1, Special = 4 });
        output.WriteLine(Spec("player jumper", Garage.Tuned("jumper", Garage.Levels(store, "jumper"))));
        output.WriteLine(Levels("rival", Garage.RivalLevels(Garage.Levels(store, "jumper"))));

        // the bank, and buying and earning
        store = new MemoryGameStore { Bank = 500 };
        output.WriteLine("bank " + Garage.Bank(store));
        output.WriteLine("buy " + Flag(Garage.Buy(store, "jumper", "engine")) + " bank " + Garage.Bank(store));
        output.WriteLine(Levels("levels jumper", Garage.Levels(store, "jumper")));
        Garage.Earn(store, 800);
        output.WriteLine("earn 800 bank " + Garage.Bank(store));
        output.WriteLine("buy " + Flag(Garage.Buy(store, "jumper", "engine")) + " bank " + Garage.Bank(store));
        output.WriteLine(Levels("levels jumper", Garage.Levels(store, "jumper")));
        output.WriteLine("buy " + Flag(Garage.Buy(store, "jumper", "engine")) + " bank " + Garage.Bank(store));
        output.WriteLine("price " + string.Join(" ", new[] { PriceText(0), PriceText(1), PriceText(2), PriceText(3), PriceText(4), PriceText(5) }));

        // saved levels outside 0 to 5 are kept inside them
        store = new MemoryGameStore();
        store.SetLevels("zippy", new UpgradeLevels { Engine = 9, Accel = -2, Handling = 2, Special = 5 });
        output.WriteLine(Levels("levels zippy", Garage.Levels(store, "zippy")));
        return 0;
    }

    // one car's stats, to the same nine decimal places the JavaScript prints
    static string Spec(string prefix, CarSpec s)
    {
        return prefix + " top=" + Fixed(s.Top) + " accel=" + Fixed(s.Accel) + " grip=" + Fixed(s.Grip) + " steer=" + Fixed(s.Steer)
            + " ability=" + s.AbilityLvl.ToString(CultureInfo.InvariantCulture);
    }

    static string Levels(string prefix, UpgradeLevels levels)
    {
        return prefix + " " + levels.Engine.ToString(CultureInfo.InvariantCulture) + " " + levels.Accel.ToString(CultureInfo.InvariantCulture)
            + " " + levels.Handling.ToString(CultureInfo.InvariantCulture) + " " + levels.Special.ToString(CultureInfo.InvariantCulture);
    }

    static string PriceText(int level)
    {
        int? points = Garage.Price(level);
        return points.HasValue ? points.Value.ToString(CultureInfo.InvariantCulture) : "null";
    }

    static string Fixed(double value)
    {
        return value.ToString("F9", CultureInfo.InvariantCulture);
    }

    static string Flag(bool value)
    {
        return value ? "true" : "false";
    }
}
