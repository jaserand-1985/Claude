using System;
using NUnit.Framework;
using WackyTown.Driving;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    public sealed class TrackHandlingTests
    {
        const double H = 1.0 / 60;

        static TrackRider Player(TrackPath path, double d, double speed)
        {
            var rider = new TrackRider(new Car("jumper", null, 2, () => .5), path, TrackBuilder.DefaultGravity);
            rider.DriftControls = true;
            rider.Place(30, d, speed);
            return rider;
        }

        [Test]
        public void DigitalSteeringReleasesAndReversesWithoutLingeringInput()
        {
            Assert.AreEqual(0, TrackRider.Steering(.9, false, false, 0, H));
            Assert.Less(TrackRider.Steering(.9, true, false, 0, H), 0);
            Assert.AreEqual(0, TrackRider.Steering(.3, false, false, .03, H));
            Assert.AreEqual(.6, TrackRider.Steering(0, false, false, .6, H));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void BrakeTapCreatesSlipAndReleaseSettlesWithoutYawReversal(int side)
        {
            var path = RaceTestTracks.Path("loom");
            var r = Player(path, -side * 4, 38);
            Car c = r.Car;
            c.Throttle = 1; c.Steer = .76 * side;
            for (int i=0; i<7; i++) c.Step(H);
            double before = c.Slip;
            c.Brake = 1;
            for (int i=0; i<14; i++) c.Step(H);
            double slip = c.Slip, speed = c.Speed;
            c.Brake = c.Steer = 0;
            for (int i=0; i<20; i++)
            {
                c.Step(H);
                Assert.GreaterOrEqual(c.YawRate * side, -.001);
            }
            UnityEngine.Debug.Log($"[Track] side={side} before={before:F2} drift={slip:F2} recovered={c.Slip:F2} yaw={c.YawRate:F3} forward={speed:F2}");
            Assert.Greater(slip, before + 3);
            Assert.Greater(speed, 31);
            Assert.Less(Math.Abs(c.YawRate), .01);
            Assert.Less(c.Slip, slip * .45);
            Assert.IsTrue(r.Grounded && !r.Off && !r.Respawned);
        }

        [Test]
        public void RailPreservesForwardVelocityAndLetsJumpsThrough()
        {
            var r = Player(RaceTestTracks.Path("loom"), 5.93, 45);
            var c = r.Car;
            var f = r.Fr;
            c.Vel.X += f.Bx * 9;
            c.Vel.Z += f.Bz * 9;
            c.Step(H);
            double along = f.Tx*c.Vel.X + f.Tz*c.Vel.Z;
            double across = f.Bx*c.Vel.X + f.Bz*c.Vel.Z;
            UnityEngine.Debug.Log($"[Track] Rail forward={along:F2} lateral={across:F2}");
            Assert.Greater(along, 43);
            Assert.Less(across, 0);
            Assert.IsTrue(c.Events.Exists(e => e.Kind == "rail"));
            c.Events.Clear();
            r.Place(30, 0, 40);
            Assert.IsTrue(c.UseAbility());
            c.Vel.X += f.Bx * 14;
            c.Vel.Z += f.Bz * 14;
            for (int i=0; i<35; i++) c.Step(H);
            Assert.IsFalse(c.Events.Exists(e => e.Kind == "rail"));
            Assert.IsTrue(r.Over || r.Off);
        }

        [Test]
        public void SustainedLockSlidesWithoutRollingOver()
        {
            var r = Player(RaceTestTracks.Path("slalom"), 0, 44);
            Car c = r.Car;
            c.Throttle = 1;
            double max = 0;
            for (int i=0; i<420; i++)
            {
                c.Steer = (i/45)%2==0 ? 1 : -1;
                c.Handbrake = (i%45) < 14;
                c.Step(H);
                max = Math.Max(max,c.Slip);
                Assert.IsTrue(c.Finite() && r.Grounded && !r.Off && !r.Respawned);
                Assert.LessOrEqual(Math.Abs(c.Roll), .25);
            }
            UnityEngine.Debug.Log($"[Track] Slalom distance={r.S:F1} peak slip={max:F2} exit={c.Speed:F1}");
            Assert.Greater(max, 6);
            Assert.Greater(r.S, 185);
        }

        [Test]
        public void GridUsesRoadFrame()
        {
            var rng = new Random(11);
            var race = new StuntRace(RaceTestTracks.Path("loom"), StuntCourses.Find("loom"), RaceKind.Race,
                "jumper", 2, () => rng.NextDouble(), new MemoryGameStore());
            race.Player.Rider.DriftControls = true;
            foreach (var racer in race.Racers) racer.Driver?.PlanForSuspension();
            race.SetInput(new RaceInput { Throttle = 1 });
            for (int i = 0; i < 60*80; ++i) race.Step(H);
            int done = race.Racers.FindAll(r => r.Done).Count;
            UnityEngine.Debug.Log($"[Track] 80s grid finishers={done}");
            Assert.Greater(done, 0);
            foreach (var r in race.Racers) Assert.IsTrue(r.Car.Finite());
        }

        [Test]
        public void DriveTrackSet()
        {
            int finished = 0, count = 0;
            foreach (var course in TrackLibrary.LoadTracks().tracks)
            {
                ++count;
                var path = RaceTestTracks.Path(course.id);
                var r = Player(path,0,0);
                var driver = new TrackDriver(r.Car, r, 1, 0, () => .5);
                driver.PlanForSuspension();
                for (int i=0; i<60*135 && r.S < path.Finish && !r.Respawned; ++i)
                {
                    driver.Update(H);
                    r.Car.Step(H);
                }
                if (r.S >= path.Finish) ++finished;
                else UnityEngine.Debug.Log($"[Track] {course.id} stopped at {r.S:F1} of {path.Finish:F1}");
            }
            UnityEngine.Debug.Log($"[Track] Solo finishes={finished}/{count}");
            Assert.AreEqual(count, finished);
        }
    }
}
