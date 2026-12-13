using System;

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

        static int Clamp(int level)
        {
            return Math.Max(0, Math.Min(MaxLevel, level));
        }
    }
}
