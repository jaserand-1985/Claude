using NUnit.Framework;
using WackyTown.Driving;

namespace WackyTown.Tests
{
    // Checks the garage (Driving/Garage.cs) against garage.js: the levels, the prices, what each level does to a car, and the
    // bank. GarageCheck.cs (TrackCheck --garage) prints the same numbers that tools/garage/dump_garage_js.mjs reads from garage.js.
    [TestFixture]
    public class GarageTests
    {
        static UpgradeLevels Upgrades(int engine, int accel, int handling, int special)
        {
            return new UpgradeLevels { Engine = engine, Accel = accel, Handling = handling, Special = special };
        }

        [Test]
        public void TheStockCarIsUnchangedWithNoUpgrades()
        {
            CarSpec stock = CarSpec.Stock("jumper");
            CarSpec tuned = Garage.Tuned("jumper", new UpgradeLevels());
            Assert.AreEqual(stock.Top, tuned.Top, 1e-12);
            Assert.AreEqual(stock.Accel, tuned.Accel, 1e-12);
            Assert.AreEqual(stock.Grip, tuned.Grip, 1e-12);
            Assert.AreEqual(stock.Steer, tuned.Steer, 1e-12);
            Assert.AreEqual(0, tuned.AbilityLvl);
        }

        [Test]
        public void TheTopEngineLevelReachesOneEightyMph()
        {
            Assert.AreEqual(180 / CarSpec.Mph, Garage.Tuned("sundae", Upgrades(5, 0, 0, 0)).Top, 1e-9, "the sundae at the top level");
            Assert.AreEqual(180 / CarSpec.Mph, Garage.Tuned("zippy", Upgrades(5, 0, 0, 0)).Top, 1e-9, "the zippy at the top level");

            // each level closes a fifth of the gap between the stock speed and 180 mph
            double stock = 128 / CarSpec.Mph;
            Assert.AreEqual(stock + (180 / CarSpec.Mph - stock) * 0.4, Garage.Tuned("jumper", Upgrades(2, 0, 0, 0)).Top, 1e-9,
                "the jumper at engine level 2");
        }

        [Test]
        public void AccelerationHandlingAndSteerGrowByTheirShares()
        {
            CarSpec s = Garage.Tuned("jumper", Upgrades(0, 3, 2, 0));
            Assert.AreEqual(17 * 1.36, s.Accel, 1e-9, "three levels of Acceleration add 36%");
            Assert.AreEqual(1.65 * 1.16, s.Grip, 1e-9, "two levels of Handling add 16% grip");
            Assert.AreEqual(2.3 * 1.08, s.Steer, 1e-9, "and 8% steering");
            Assert.AreEqual(CarSpec.Stock("jumper").Top, s.Top, 1e-12, "Acceleration and Handling leave the top speed alone");
        }

        [Test]
        public void TheSpecialSetsOnlyTheAbilityLevel()
        {
            CarSpec hot = Garage.Tuned("hotdog", Upgrades(0, 0, 0, 4));
            CarSpec stock = CarSpec.Stock("hotdog");
            Assert.AreEqual(4, hot.AbilityLvl);
            Assert.AreEqual(stock.Top, hot.Top, 1e-12);
            Assert.AreEqual(stock.Accel, hot.Accel, 1e-12);
            Assert.AreEqual(stock.Grip, hot.Grip, 1e-12);
            Assert.AreEqual(stock.Steer, hot.Steer, 1e-12);
        }

        [Test]
        public void TheRivalsKeepYourEngineAccelAndHandlingButNotYourSpecial()
        {
            UpgradeLevels player = Upgrades(2, 3, 1, 4);
            UpgradeLevels rival = Garage.RivalLevels(player);
            Assert.AreEqual(2, rival.Engine);
            Assert.AreEqual(3, rival.Accel);
            Assert.AreEqual(1, rival.Handling);
            Assert.AreEqual(0, rival.Special);
            Assert.AreEqual(4, player.Special, "the player keeps the special");
        }

        [Test]
        public void BuyingSpendsThePointsOnTheNextLevel()
        {
            var store = new MemoryGameStore { Bank = 500 };
            Assert.IsTrue(Garage.Buy(store, "jumper", "engine"), "400 points buy level 1");
            Assert.AreEqual(100, store.Bank);
            Assert.AreEqual(1, Garage.Levels(store, "jumper").Engine);

            Assert.IsFalse(Garage.Buy(store, "jumper", "engine"), "level 2 costs 900, and there are 100 points");
            Assert.AreEqual(100, store.Bank, "a refused purchase spends nothing");
            Assert.AreEqual(1, Garage.Levels(store, "jumper").Engine);

            Garage.Earn(store, 800);
            Assert.IsTrue(Garage.Buy(store, "jumper", "engine"), "900 points buy level 2");
            Assert.AreEqual(0, store.Bank);
            Assert.AreEqual(2, Garage.Levels(store, "jumper").Engine);
            Assert.AreEqual(0, Garage.Levels(store, "zippy").Engine, "other cars keep their levels");
        }

        [Test]
        public void ThePricesAreTheGamesPrices()
        {
            Assert.AreEqual(400, Garage.Price(0).Value);
            Assert.AreEqual(900, Garage.Price(1).Value);
            Assert.AreEqual(1600, Garage.Price(2).Value);
            Assert.AreEqual(2600, Garage.Price(3).Value);
            Assert.AreEqual(4000, Garage.Price(4).Value);
            Assert.IsNull(Garage.Price(5), "a maxed upgrade has no price");
        }

        [Test]
        public void AMaxedUpgradeCannotBeBought()
        {
            var store = new MemoryGameStore { Bank = 100000 };
            for (int i = 0; i < Garage.MaxLevel; i++) Assert.IsTrue(Garage.Buy(store, "bus", "handling"));
            Assert.AreEqual(Garage.MaxLevel, Garage.Levels(store, "bus").Handling);
            Assert.IsFalse(Garage.Buy(store, "bus", "handling"), "maxed at level 5");
            Assert.IsFalse(Garage.Buy(store, "bus", "nope"), "there is no such upgrade");
        }

        [Test]
        public void SavedLevelsAreKeptBetweenZeroAndFive()
        {
            var store = new MemoryGameStore();
            store.SetLevels("zippy", Upgrades(9, -2, 2, 5));
            UpgradeLevels levels = Garage.Levels(store, "zippy");
            Assert.AreEqual(5, levels.Engine);
            Assert.AreEqual(0, levels.Accel);
            Assert.AreEqual(2, levels.Handling);
            Assert.AreEqual(5, levels.Special);
        }

        [Test]
        public void EarningPaysOnlyWhenThereIsSomethingToPay()
        {
            var store = new MemoryGameStore { Bank = 300 };
            Garage.Earn(store, 0);
            Garage.Earn(store, -50);
            Assert.AreEqual(300, store.Bank);
            Garage.Earn(store, 1260);
            Assert.AreEqual(1560, store.Bank);
        }

        // The garage's car page says how each player car's special is used: the jump only from the ground, and more charge does more.
        [Test]
        public void EverySpecialSaysHowItIsUsed()
        {
            Assert.AreEqual("Jump when grounded. More charge means more height.", Garage.AbilityUse("jump"));
            foreach (string car in new[] { "jumper", "zippy", "sundae", "hotdog" })
            {
                string use = Garage.AbilityUse(CarSpec.Stock(car).Ability);
                Assert.IsTrue(use.Contains("More charge"), car + ": " + use);
            }
        }
    }
}
