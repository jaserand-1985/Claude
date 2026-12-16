using System;
using System.Collections.Generic;
using NUnit.Framework;
using WackyTown.Driving;

namespace WackyTown.Tests
{
    // Checks the race rules (Driving/StuntRace.cs) against modes.js: the countdown, the rubber band, the payouts, the first-win
    // bonus, the clock's best time and the order of the finishers. The races run on the stunt track loom, with no Unity code.
    [TestFixture]
    public class StuntRaceTests
    {
        const double Step = StuntRace.FixedStep;

        static StuntRace NewRace(RaceKind kind, IGameStore store, double clock = 0)
        {
            StuntCourse course = StuntCourses.Find("loom");
            if (clock > 0) course.Clock = clock;
            var rng = new Random(1);
            return new StuntRace(RaceTestTracks.Path("loom"), course, kind, "jumper", 2.0, () => rng.NextDouble(), store);
        }

        [Test]
        public void TheCountdownSaysThreeTwoOneThenGo()
        {
            StuntRace race = NewRace(RaceKind.Race, new MemoryGameStore());
            var said = new List<string>();
            int goStep = -1;
            for (int i = 0; i < 600 && goStep < 0; i++)
            {
                race.Step(Step);
                foreach (RaceEvent e in race.Events)
                {
                    if (e.Kind == RaceEventKind.Count || e.Kind == RaceEventKind.Go) said.Add(e.Text);
                    if (e.Kind == RaceEventKind.Go) goStep = i + 1;
                }
                race.Events.Clear();
            }
            Assert.AreEqual("3,2,1,GO!", string.Join(",", said));
            // the countdown is 3.6 seconds, so GO comes at about 3.6 seconds
            Assert.IsTrue(goStep * Step >= 3.55 && goStep * Step <= 3.7, "GO came at " + goStep * Step + " s");
            Assert.IsTrue(race.Started, "the race started");
            Assert.IsTrue(race.InputOn, "the keys are on from GO");
        }

        // main.js's 'ability' action: the player's special does nothing during the countdown, goes off from GO, and its event
        // reaches the frame's player car events (the controller's sound and camera bump come from them). Once used, it is empty.
        [Test]
        public void ThePlayersSpecialGoesOffFromGo()
        {
            StuntRace race = NewRace(RaceKind.Race, new MemoryGameStore());
            race.Advance(Step);
            Assert.IsFalse(race.PressAbility(), "no special during the countdown");
            for (int i = 0; i < 600 && !race.InputOn; i++) race.Step(Step);
            Assert.IsTrue(race.KeysOn, "the keys are on from GO");
            for (int i = 0; i < 30; i++) race.Step(Step); // half a second on the road, so the jumper is on the ground
            Assert.IsTrue(race.PressAbility(), "the jumper's spring goes off");
            race.Advance(2 * Step);
            Assert.IsTrue(race.PlayerCarEvents.Exists(e => e.T == "ability" && e.Kind == "jump"), "the spring is in the player's car events");
            Assert.IsFalse(race.PressAbility(), "the special is empty once used");
        }

        [Test]
        public void TheRivalsDriveOffWhenTheCountdownEnds()
        {
            StuntRace race = NewRace(RaceKind.Race, new MemoryGameStore());
            for (int i = 0; i < 60 * 12; i++) race.Step(Step); // the countdown, then eight seconds of racing
            Assert.IsTrue(race.Started, "the countdown ended");
            Assert.IsTrue(race.Racers[1].Rider.S > StuntRace.StartS, "a rival moved on along the track");
        }

        [Test]
        public void TheRubberBandKeepsRivalsInTheirRange()
        {
            Assert.AreEqual(0.92, StuntRace.TopMultiplier(0.92, 0), 1e-9);
            Assert.AreEqual(0.84, StuntRace.TopMultiplier(0.95, 100), 1e-9);   // 100 m ahead of the player eases off by 0.11
            Assert.AreEqual(0.7, StuntRace.TopMultiplier(0.92, 1000), 1e-9);   // far ahead: the floor
            Assert.AreEqual(1.06, StuntRace.TopMultiplier(0.92, -1000), 1e-9); // far behind: the ceiling
        }

        [Test]
        public void ThePayoutFollowsThePlaceTheTierAndTheWin()
        {
            Assert.AreEqual(2100, RacePayout.Of(RaceKind.Race, 1, 1, true));  // 1500 at the tier-1 fare of 1.4
            Assert.AreEqual(1260, RacePayout.Of(RaceKind.Race, 1, 2, true));  // 900
            Assert.AreEqual(420, RacePayout.Of(RaceKind.Race, 1, 4, true));   // 300
            Assert.AreEqual(0, RacePayout.Of(RaceKind.Race, 1, 1, false));    // a race not finished pays nothing
            Assert.AreEqual(1680, RacePayout.Of(RaceKind.Clock, 1, 1, true)); // 1200 for beating the clock
            Assert.AreEqual(210, RacePayout.Of(RaceKind.Clock, 1, 1, false)); // 150 for trying
            Assert.AreEqual(3840, RacePayout.Of(RaceKind.Clock, 4, 1, true)); // 1200 at the tier-4 fare of 3.2
        }

        [Test]
        public void AFirstWinPaysTheBonusOnce()
        {
            var store = new MemoryGameStore();
            StuntRace first = NewRace(RaceKind.Race, store);
            first.Player.Done = true;
            first.Player.Place = 1;
            first.Player.Time = 40;
            RaceResult won = first.BuildResults();
            Assert.AreEqual(4100, won.Earned, "2100 for the win and 2000 for the first win");
            Assert.AreEqual(2000, won.Bonus, "the first-win bonus");
            Assert.AreEqual("You won!", won.Title);
            Assert.AreEqual(4100, store.Bank, "the bank");

            StuntRace again = NewRace(RaceKind.Race, store);
            again.Player.Done = true;
            again.Player.Place = 1;
            again.Player.Time = 41;
            RaceResult repeat = again.BuildResults();
            Assert.AreEqual(2100, repeat.Earned, "the same win again pays no bonus");
            Assert.AreEqual(0, repeat.Bonus);
            Assert.AreEqual(6200, store.Bank, "the bank after the second win");
        }

        [Test]
        public void TheClockKeepsTheBestTimeAndPaysForIt()
        {
            var store = new MemoryGameStore();
            StuntRace race = NewRace(RaceKind.Clock, store);
            race.Player.Done = true;
            race.Player.Time = 30;
            RaceResult best = race.BuildResults();
            Assert.IsTrue(best.IsBest, "the first time is the best");
            Assert.AreEqual(1980, best.Earned, "1680 for beating the clock and 300 for a best");
            Assert.AreEqual(15, best.Left.Value, 1e-9, "the loom's clock is 45 s");
            Assert.AreEqual(30, best.Best.Value, 1e-9);

            StuntRace slower = NewRace(RaceKind.Clock, store);
            slower.Player.Done = true;
            slower.Player.Time = 35;
            RaceResult repeat = slower.BuildResults();
            Assert.IsFalse(repeat.IsBest, "35 s is not better than 30 s");
            Assert.AreEqual(1680, repeat.Earned);
            Assert.AreEqual(30, repeat.Best.Value, 1e-9);
        }

        [Test]
        public void RunningOutOfTimeFailsTheClock()
        {
            var store = new MemoryGameStore();
            StuntRace race = NewRace(RaceKind.Clock, store, 0.5); // half a second on the clock, so it runs out as soon as GO comes
            for (int i = 0; i < 60 * 20 && race.Result == null; i++)
            {
                race.Step(Step);
                race.Events.Clear();
            }
            Assert.IsNotNull(race.Result, "the results came");
            Assert.IsTrue(race.Failed, "the clock failed");
            Assert.AreEqual("Time's up!", race.Result.Title);
            Assert.AreEqual(210, race.Result.Earned, "150 for trying, at the tier-1 fare");
            Assert.IsFalse(race.Result.IsBest);
            Assert.AreEqual(210, store.Bank);
        }

        [Test]
        public void TheFinishersRankByTimeAndTheRestByDistance()
        {
            StuntRace race = NewRace(RaceKind.Race, new MemoryGameStore());
            race.Racers[0].Done = true;
            race.Racers[0].Time = 50;     // the player, in 50 s
            race.Racers[1].Done = true;
            race.Racers[1].Time = 40;     // Whiskers, in 40 s
            race.Racers[2].Prog = 500;    // Sprinkles, 500 m along
            race.Racers[3].Prog = 900;    // Ribbit, 900 m along
            List<RaceRacer> order = race.Ranked();
            Assert.AreEqual("Whiskers", order[0].Name);
            Assert.AreEqual("You", order[1].Name);
            Assert.AreEqual("Ribbit", order[2].Name);
            Assert.AreEqual("Sprinkles", order[3].Name);
        }

        [Test]
        public void TheRaceRunsTheUpgradedCars()
        {
            var store = new MemoryGameStore();
            store.SetLevels("jumper", new UpgradeLevels { Engine = 5, Accel = 2, Handling = 1, Special = 3 });
            StuntRace race = NewRace(RaceKind.Race, store);

            CarSpec mine = race.Player.Car.Spec;
            Assert.AreEqual(180 / CarSpec.Mph, mine.Top, 1e-9, "the player's engine reaches 180 mph");
            Assert.AreEqual(17 * 1.24, mine.Accel, 1e-9, "two levels of Acceleration add 24%");
            Assert.AreEqual(3, mine.AbilityLvl, "the player's special");

            // the rivals take the Engine, Acceleration and Handling, and not the Special
            Assert.AreEqual(4, race.Racers.Count);
            for (int i = 1; i < race.Racers.Count; i++)
            {
                CarSpec rival = race.Racers[i].Car.Spec;
                CarSpec stock = CarSpec.Stock(rival.Key);
                Assert.AreEqual(180 / CarSpec.Mph, rival.Top, 1e-9, "rival " + rival.Key + " at the top engine level");
                Assert.AreEqual(stock.Accel * 1.24, rival.Accel, 1e-9, "rival " + rival.Key + " with two levels of Acceleration");
                Assert.AreEqual(stock.Grip * 1.08, rival.Grip, 1e-9, "rival " + rival.Key + " with one level of Handling");
                Assert.AreEqual(0, rival.AbilityLvl, "rival " + rival.Key + " has no special");
            }
        }

        [Test]
        public void TheStuntCoursesMatchTheGame()
        {
            Assert.AreEqual(21, StuntCourses.All().Length);
            Assert.AreEqual("Ribbon Rush",StuntCourses.Find("ribbonrush").Name);
            StuntCourse loom = StuntCourses.Find("loom");
            Assert.AreEqual("Loop-de-Loom", loom.Name);
            Assert.AreEqual(1, loom.Tier);
            Assert.AreEqual(45, loom.Clock, 1e-9);
            Assert.AreEqual(105, StuntCourses.Find("finale").Clock, 1e-9);
            Assert.AreEqual(3, StuntCourses.Find("gate").Tier);
            Assert.IsNull(StuntCourses.Find("nowhere"));
        }
    }
}
