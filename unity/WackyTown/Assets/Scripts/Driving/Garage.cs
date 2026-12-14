using System;
using System.Globalization;

namespace WackyTown.Driving
{
    // The levels of one car's four upgrades (garage.js): Engine (top speed), Acceleration, Handling and Special (the ability).
    public sealed class UpgradeLevels
    {
        public int Engine, Accel, Handling, Special;

        // The level of an upgrade, by the id the game uses ('engine', 'accel', 'handling' or 'special'); -1 for no such upgrade.
        public int Get(string id)
        {
            switch (id)
            {
                case "engine": return Engine;
                case "accel": return Accel;
                case "handling": return Handling;
                case "special": return Special;
                default: return -1;
            }
        }

        public UpgradeLevels With(string id, int level)
        {
            UpgradeLevels copy = Copy();
            switch (id)
            {
                case "engine": copy.Engine = level; break;
                case "accel": copy.Accel = level; break;
                case "handling": copy.Handling = level; break;
                case "special": copy.Special = level; break;
            }
            return copy;
        }

        public UpgradeLevels Copy()
        {
            return new UpgradeLevels { Engine = Engine, Accel = Accel, Handling = Handling, Special = Special };
        }
    }

    // One meter on the garage's car page: its label, its value as text (empty for none), and how full it is (0 to 1 and beyond).
    public struct GarageStat
    {
        public string Label;
        public string Value;
        public double Fraction;
    }

    // The garage's bank and upgrades (garage.js). Every point scored goes into the bank, and each car buys five levels of
    // Engine, Acceleration, Handling and Special. Every car reaches 180 mph at the top Engine level, so none keeps an edge.
    public static class Garage
    {
        public const int MaxLevel = 5;
        public const double TopMax = 180 / CarSpec.Mph; // TOP_MAX in vehicles.js

        // The points for the next level after this one: 400, 900, 1600, 2600 and 4000 for levels 0 to 4. Null when the
        // upgrade is maxed, or the level is not one the game has.
        public static int? Price(int level)
        {
            switch (level)
            {
                case 0: return 400;
                case 1: return 900;
                case 2: return 1600;
                case 3: return 2600;
                case 4: return 4000;
                default: return null;
            }
        }

        public static int Bank(IGameStore store)
        {
            return Math.Max(0, store.Bank);
        }

        // earn() in garage.js: pays into the bank, when there is anything to pay
        public static void Earn(IGameStore store, int amount)
        {
            if (amount > 0) store.Bank = Bank(store) + amount;
        }

        // levels(type): the car's saved levels, kept between 0 and MaxLevel
        public static UpgradeLevels Levels(IGameStore store, string car)
        {
            UpgradeLevels saved = store.GetLevels(car);
            return new UpgradeLevels
            {
                Engine = Clamp(saved.Engine),
                Accel = Clamp(saved.Accel),
                Handling = Clamp(saved.Handling),
                Special = Clamp(saved.Special)
            };
        }

        // buy(type, id): spends the points on the next level of one upgrade. False when it is maxed, not an upgrade, or the
        // bank is short.
        public static bool Buy(IGameStore store, string car, string id)
        {
            UpgradeLevels levels = Levels(store, car);
            int current = levels.Get(id);
            int? cost = Price(current);
            if (cost == null || Bank(store) < cost.Value) return false;
            store.Bank = Bank(store) - cost.Value;
            store.SetLevels(car, levels.With(id, current + 1));
            return true;
        }

        // tunedSpec(type, L): the stats a car drives with at these levels. Each Engine level closes a fifth of the gap to
        // 180 mph; each Acceleration level adds 12%; each Handling level adds 8% of grip and 4% of steering; and Special
        // sets the ability's level.
        public static CarSpec Tuned(string car, UpgradeLevels levels)
        {
            CarSpec s = CarSpec.Stock(car);
            s.Top = s.Top + (TopMax - s.Top) * ((double)levels.Engine / MaxLevel);
            s.Accel = s.Accel * (1 + 0.12 * levels.Accel);
            s.Grip = s.Grip * (1 + 0.08 * levels.Handling);
            s.Steer = s.Steer * (1 + 0.04 * levels.Handling);
            s.AbilityLvl = levels.Special;
            return s;
        }

        // rivalLevels(playerType): the rivals race with the player's Engine, Acceleration and Handling, but no Special
        public static UpgradeLevels RivalLevels(UpgradeLevels player)
        {
            UpgradeLevels rival = player.Copy();
            rival.Special = 0;
            return rival;
        }

        // describe(type, id, L): what the next level of an upgrade changes, for the garage ("128 mph → 138 mph"). At the top level it
        // says what the level gives now.
        public static string Describe(string car, string id, UpgradeLevels levels)
        {
            int level = levels.Get(id);
            bool more = level < MaxLevel;
            CarSpec now = Tuned(car, levels);
            CarSpec next = more ? Tuned(car, levels.With(id, level + 1)) : null;
            CarSpec stock = CarSpec.Stock(car);
            switch (id)
            {
                case "engine":
                    return more ? TopText(now) + " → " + TopText(next) : TopText(now);
                case "accel":
                    return more ? Percent(now.Accel, stock.Accel) + " → " + Percent(next.Accel, stock.Accel) : Percent(now.Accel, stock.Accel);
                case "handling":
                    return more ? Percent(now.Grip, stock.Grip) + " → " + Percent(next.Grip, stock.Grip) : Percent(now.Grip, stock.Grip);
                default:
                    {
                        // each Special level: 10% stronger (higher, longer or wider) and 8% quicker to refill
                        double cool = CarConstants.Cool(stock.Ability);
                        if (!more) return "+" + (10 * level).ToString(CultureInfo.InvariantCulture) + "%, refill " + Refill(cool, level);
                        return "+" + (10 * level).ToString(CultureInfo.InvariantCulture) + "% → +" + (10 * (level + 1)).ToString(CultureInfo.InvariantCulture)
                            + "%, refill " + Refill(cool, level) + " → " + Refill(cool, level + 1);
                    }
            }
        }

        // The upgrades in the garage's order (UPGRADES in garage.js).
        public static string[] UpgradeIds()
        {
            return new[] { "engine", "accel", "handling", "special" };
        }

        public static string UpgradeName(string id)
        {
            switch (id)
            {
                case "engine": return "Engine";
                case "accel": return "Acceleration";
                case "handling": return "Handling";
                default: return "Special";
            }
        }

        public static string UpgradeWhat(string id)
        {
            switch (id)
            {
                case "engine": return "Top speed";
                case "accel": return "Pickup";
                case "handling": return "Grip and steering";
                default: return "Stronger, refills faster";
            }
        }

        // CARS[car].blurb (vehicles.js), for the player's four cars
        public static string CarBlurb(string car)
        {
            switch (car)
            {
                case "jumper": return "Bouncy little all-rounder, quickest off the line";
                case "zippy": return "The fastest of the lot, and slippery with it";
                case "sundae": return "Heavy ice-cream truck: shoves everything";
                case "hotdog": return "A sausage on wheels. Drifts like a dream";
                default: throw new ArgumentException("No player car called " + car);
            }
        }

        // ABILITIES[kind] (vehicles.js): a special's name and what it does
        public static string AbilityName(string kind)
        {
            switch (kind)
            {
                case "jump": return "Spring Jump";
                case "nitro": return "Nitro";
                case "grip": return "Super Grip";
                case "shock": return "Sprinkle Blast";
                default: throw new ArgumentException("No special called " + kind);
            }
        }

        public static string AbilityBlurb(string kind)
        {
            switch (kind)
            {
                case "jump": return "Suspension jacks pop the car into the air, over traffic, cops and even the river.";
                case "nitro": return "A blast of extra speed for a few seconds.";
                case "grip": return "Sticky tyres for a few seconds: take corners flat out.";
                case "shock": return "A shockwave that knocks cars, cops and props flying.";
                default: throw new ArgumentException("No special called " + kind);
            }
        }

        // How the special is used (Car.UseAbility), for the garage's car page: when it goes off, and what more charge does.
        public static string AbilityUse(string kind)
        {
            switch (kind)
            {
                case "jump": return "Jump when grounded. More charge means more height.";
                case "nitro": return "Use it with some charge. More charge means a longer boost.";
                case "grip": return "Use it with some charge. More charge means longer grip.";
                case "shock": return "Use it with some charge. More charge means a bigger blast.";
                default: throw new ArgumentException("No special called " + kind);
            }
        }

        // The colours a car can be painted in (CAR_COLORS in ui.js); the first is its own colour.
        public static string[] ColourChoices(string car)
        {
            switch (car)
            {
                case "jumper": return new[] { "#3fb8af", "#f2c14e", "#e84a5f", "#7fc8f0", "#c3aed6" };
                case "zippy": return new[] { "#e84a5f", "#3d7fd9", "#2a2d43", "#90be6d", "#ff8a3d" };
                case "sundae": return new[] { "#f7a1c4", "#a8e6cf", "#fff3dc", "#7fc8f0", "#ffd166" };
                case "hotdog": return new[] { "#f2a541", "#e84a5f", "#8a5a3c", "#90be6d", "#6a4c93" };
                default: throw new ArgumentException("No player car called " + car);
            }
        }

        // The four meters on the garage's car page (ui.js garage): the top speed in mph, then pickup, handling and heft. The meter is
        // drawn at least a twelfth full and at most whole, as ui.js clamps it.
        public static GarageStat[] Stats(CarSpec s)
        {
            double mph = JsNumber.Round(s.Top * CarSpec.Mph);
            return new[]
            {
                new GarageStat { Label = "Speed", Value = mph.ToString(CultureInfo.InvariantCulture) + " mph", Fraction = (mph - 100) / 80 },
                new GarageStat { Label = "Pickup", Value = "", Fraction = s.Accel / 26 },
                new GarageStat { Label = "Handling", Value = "", Fraction = (s.Grip * 0.55 + s.Steer * 0.2) / 1.75 },
                new GarageStat { Label = "Heft", Value = "", Fraction = s.Mass / 2.3 },
            };
        }

        static string TopText(CarSpec s)
        {
            return JsNumber.Round(s.Top * CarSpec.Mph).ToString(CultureInfo.InvariantCulture) + " mph";
        }

        static string Percent(double value, double stock)
        {
            return "+" + JsNumber.Round((value / stock - 1) * 100).ToString(CultureInfo.InvariantCulture) + "%";
        }

        // +(cool * (1 - 0.08 * level)).toFixed(1) and then s: one decimal place, with no trailing zero
        static string Refill(double cool, int level)
        {
            string tenths = JsNumber.ToFixed(cool * (1 - 0.08 * level), 1);
            double seconds = double.Parse(tenths, CultureInfo.InvariantCulture);
            return seconds.ToString("R", CultureInfo.InvariantCulture) + "s";
        }

        static int Clamp(int level)
        {
            return Math.Max(0, Math.Min(MaxLevel, level));
        }
    }
}
