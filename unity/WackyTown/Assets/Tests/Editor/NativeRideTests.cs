using System;
using System.Collections;
using UnityEngine.TestTools;
using NUnit.Framework;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Town;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    [TestFixture]
    public class NativeRideTests
    {
        [UnityTest]
        public IEnumerator PhysicalDriving()
        {
            yield return new EnterPlayMode();
            var failures = new System.Collections.Generic.List<string>();
            void Check(Action test)
            {
                try { test(); }
                catch (Exception e) { failures.Add(test.Method.Name + " " + e); }
            }
            Check(SpringJumpKeepsMomentumAndLandsOnce);
            Check(IntersectionsAreLevelAndRespawnReplacesMotion);
            Check(BridgeEdgeSupportsOnlyOneSide);
            Check(InvertedStationaryCarDropsAwayFromLoop);
            Check(CarImpacts);
            Check(ObstacleAndWater);
            Check(FullGrid);
            Check(RailAndClearance);
            Check(TownSlide);
            Check(TrackSlide);
            Check(Ripple);
            foreach (var track in TrackLibrary.LoadTracks().tracks) Check(() => DriveCourse(track.id));
            foreach(string type in new[]{"sundae","zippy","hotdog"}) Check(()=>DriveCourse("ribbonrush",type));
            if (failures.Count != 0) Assert.Fail(string.Join("\n", failures));
        }

        [UnityTearDown]
        public IEnumerator RestoreEditor()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        static void CarImpacts()
        {
            var layout = new TownLayout();
            int hits = 0;
            using (var world = new NativeRide(layout, null, (a,b,j) => ++hits))
            {
                var a = Make(layout, 0, -7);
                var b = Make(layout);
                a.Vel.Z = 22;
                Car[] cars = { a,b };
                for (int i = 0; i < 42; ++i) world.Step(cars, Dt);
                UnityEngine.Debug.Log($"[Ride test] Impact events={hits}, velocities={a.Vel.Z:F2} {b.Vel.Z:F2}");
                Assert.AreEqual(1, hits);
                Assert.Greater(b.Vel.Z, 5);
            }
        }

        static void FullGrid()
        {
            var path = RaceTestTracks.Path("loom");
            var rng = new Random(11);
            var race = new StuntRace(path, StuntCourses.Find("loom"), RaceKind.Race, "jumper", 2,
                () => rng.NextDouble(), new MemoryGameStore());
            using (var world = new NativeRide(path, race.VehicleImpact))
            {
                var cars = race.Racers.ConvertAll(r => r.Car);
                foreach (var racer in race.Racers) racer.Driver?.PlanForSuspension();
                race.VehicleStep = dt => world.Step(cars, dt);
                race.SetInput(new RaceInput { Throttle = 1 });
                for (int i = 0; i < 60*75; i++) race.Step(1.0/60);
                int done = race.Racers.FindAll(r => r.Done).Count;
                UnityEngine.Debug.Log($"[Ride test] Grid finishers after 75 s: {done}");
                foreach (Car car in cars) Assert.IsTrue(car.Finite());
                Assert.Greater(done, 0);
            }
        }

        static void ObstacleAndWater()
        {
            var layout = new TownLayout();
            var solids = new TownBuilder(layout, 7);
            layout.AddGroundFeatures();
            solids.Solids.Add(new TownSolid { MinX = -4, MaxX = 4, MinZ = 10, MaxZ = 12, Top = 4 });
            using (var world = new NativeRide(layout, solids, null))
            {
                var car = Make(layout);
                var cars = new[] { car };
                car.Vel.Z = 48;
                for (int i = 0; i < 40; i++) world.Step(cars, Dt);
                Assert.Less(car.Pos.Z, 10);
                Assert.IsTrue(car.Events.Exists(e => e.T == "hit" && e.Kind == "wall" && e.S > 15));
                car.Place(30, 69, 0);
                car.Vel.Z = 14;
                for (int i = 0; i < 120; i++) world.Step(cars, Dt);
                Assert.IsTrue(car.Sunk);
                Assert.IsTrue(car.Events.Exists(e => e.T == "splash"));
                car.Respawn();
                world.Step(cars, Dt);
                Assert.IsFalse(car.Sunk);

                car.Place(144, -96, 0);
                car.Vel.Z = 9;
                world.Step(cars, Dt);
                Assert.IsTrue(car.Events.Exists(e => e.T == "splash" && e.Small));
            }
        }

        static void RailAndClearance()
        {
            var path = RaceTestTracks.Path("loom");
            using (var world = new NativeRide(path, null))
            {
                var car = new Car("jumper", null, 2, () => .5);
                var r = new TrackRider(car, path, TrackBuilder.DefaultGravity);
                var cars = new[] { car };
                r.Place(30, 5.8, 45);
                var f = r.Fr;
                car.Vel.X += f.Bx * 9;
                car.Vel.Z += f.Bz * 9;
                for (int i = 0; i < 10; ++i) world.Step(cars, Dt);
                double along = f.Tx * car.Vel.X + f.Tz * car.Vel.Z;
                double outSpeed = f.Bx * car.Vel.X + f.Bz * car.Vel.Z;
                UnityEngine.Debug.Log($"[Ride test] Rail tangent={along:F2} rebound={outSpeed:F2} offset={r.D:F2}");
                Assert.Greater(along, 42);
                Assert.Less(outSpeed, 0);
                Assert.AreEqual(1, car.Events.FindAll(e => e.Kind == "rail").Count);
                car.Events.Clear();
                r.Place(30, 5.8, 45);
                car.Pos.Y += 2.5;
                car.Vel.X += f.Bx * 12;
                car.Vel.Z += f.Bz * 12;
                for (int i = 0; i < 18; ++i) world.Step(cars, Dt);
                Assert.Greater(r.D, f.Hw);
                Assert.IsFalse(car.Events.Exists(e => e.Kind == "rail"));
            }
        }

        static void TownSlide() => Slide(false);
        static void TrackSlide() { Slide(true, -3.5); Slide(true); }
        static void Slide(bool track, double lane = 0)
        {
            var town = new TownLayout();
            var path = track ? RaceTestTracks.Path("loom") : null;
            using (var world = track ? new NativeRide(path, null) : new NativeRide(town, null, null))
            {
                var car = Make(town);
                if (track) new TrackRider(car, path, TrackBuilder.DefaultGravity).Place(30, lane, 32);
                else car.Vel.Z = 32;
                var cars = new[] { car };
                car.Throttle = 1;
                car.Steer = .65;
                car.Brake = track ? 1 : 0;
                car.Handbrake = !track;
                for (int i = 0; i < 38; ++i) world.Step(cars, Dt);
                double slip = car.Slip, speed = car.Speed;
                car.Steer = car.Brake = 0; car.Handbrake = false;
                for (int i = 0; i < 66; ++i)
                {
                    world.Step(cars, Dt);
                    if (track && i % 10 == 5)
                        UnityEngine.Debug.Log($"[Trace] {lane} i={i} d={car.Trk.D:F2} a={car.Trk.Alpha:F2} slip={car.Slip:F1} v={car.Speed:F1} wheels={car.WheelContacts} hits={car.Events.Count}");
                }
                UnityEngine.Debug.Log($"[Ride test] Slide track={track} lateral={slip:F2} recovered={car.Slip:F2} forward={speed:F2}");
                Assert.Greater(slip, 2);
                Assert.Greater(speed, 24);
                if (track && lane == 0 && car.Events.Exists(e => e.Kind == "rail"))
                {
                    Assert.Greater(car.Speed, 23);
                    for (int i = 0; i < 48; ++i) world.Step(cars, Dt);
                    Assert.IsFalse(car.Trk.Off);
                }
                Assert.Less(car.Slip, slip * .5);
            }
        }

        static void Ripple()
        {
            var path = RaceTestTracks.Path("loom");
            path.P[3*50+1] += .12;
            using (var world = new NativeRide(path, null))
            {
                var car = new Car("jumper", null, 2, () => .5);
                var r = new TrackRider(car, path, TrackBuilder.DefaultGravity);
                r.Place(30, 0, 50);
                var cars = new[] { car };
                double start = car.Pos.Y, peak = 0, air = 0;
                for (int i = 0; i < 140; ++i)
                {
                    world.Step(cars, Dt);
                    peak = Math.Max(peak, car.Pos.Y - start);
                    air = Math.Max(air, car.Air);
                }
                UnityEngine.Debug.Log($"[Ride test] Ripple at 50 m/s peak={peak:F3} air={air:F3}");
                Assert.Less(peak, .18);
                Assert.Less(air, .10);
                Assert.Greater(car.Speed, 44);
            }
        }

        static void DriveCourse(string id,string type="jumper")
        {
            var path = RaceTestTracks.Path(id);
            using (var world = new NativeRide(path, null))
            {
                var c = new Car(type, null, 2, () => .5);
                var r = new TrackRider(c, path, TrackBuilder.DefaultGravity);
                var ai = new TrackDriver(c, r, 1, 0, () => .5);
                ai.PlanForSuspension();
                r.Place(30, 0);
                var cars = new[] { c };
                double furthest = 0, minUp = 1, air = 0;
                int i = 0;
                for (; i < 60*130 && r.S < path.Finish && !r.Respawned; ++i)
                {
                    ai.Update(2*Dt);
                    world.Step(cars, 2*Dt);
                    furthest = Math.Max(furthest, r.S);
                    air = Math.Max(air, c.Air);
                    minUp = Math.Min(minUp, r.Fr.Ny);
                }
                UnityEngine.Debug.Log($"[Ride test] {id} {type} {furthest:F0}/{path.Finish:F0} in {i/60f:F1}s minUp={minUp:F2} air={air:F2} v={c.Speed:F1} d={r.D:F2} respawn={r.Respawned}");
                Assert.IsFalse(r.Respawned, id);
                Assert.GreaterOrEqual(r.S, path.Finish, id);
            }
        }

        const double Dt = 1.0 / 120;
        static Car Make(TownLayout layout, double x = 0, double z = 0)
        {
            var car = new Car("jumper", null, 2, () => .5);
            car.Bind(layout, null);
            car.Place(x, z, 0);
            return car;
        }

        public void SpringJumpKeepsMomentumAndLandsOnce()
        {
            var layout = new TownLayout();
            using (var world = new NativeRide(layout, null, null))
            {
                Car c = Make(layout);
                Car[] cars = { c };
                c.Vel.Z = 22;
                c.Throttle = 1;
                for (int i = 0; i < 40; i++) world.Step(cars, Dt);
                Assert.That(c.WheelContacts, Is.EqualTo(4));
                Assert.Greater(c.WheelTravel[1], c.WheelTravel[0]);
                double initial = c.Vel.Z, peak = 0, touch = 0;
                Assert.IsTrue(c.UseAbility());
                c.Throttle = 0;
                for (int i = 1; i <= 230; i++)
                {
                    world.Step(cars, Dt);
                    peak = Math.Max(c.Pos.Y, peak);
                    if (i == 60)
                    {
                        Assert.AreEqual(0, c.WheelContacts);
                        Assert.AreEqual(initial, c.Vel.Z, .15);
                    }
                    if (c.OnGround && touch == 0) touch = i * Dt;
                }
                UnityEngine.Debug.Log($"[Ride test] Jump peak={peak:F3} m touch={touch:F3} s end={c.Pos.Y:F3}");
                Assert.That(peak, Is.InRange(2.1, 3.1));
                Assert.That(touch, Is.InRange(.90, 1.20));
                Assert.AreEqual(1, c.Events.FindAll(e => e.T == "land").Count);
                Assert.AreEqual(0, c.Pos.Y, .04);
                Assert.AreEqual(4, c.WheelContacts);
            }
        }

        public void IntersectionsAreLevelAndRespawnReplacesMotion()
        {
            var layout = new TownLayout();
            var buildings = new TownBuilder(layout, 7);
            buildings.Build();
            using (var world = new NativeRide(layout, buildings, null))
            {
                Car c = Make(layout, 0, -290);
                Car[] cars = { c };
                c.Vel.Z = 42;
                c.Throttle = 1;
                for (int i = 0; i < 745; i++) world.Step(cars, Dt);
                UnityEngine.Debug.Log($"[Ride test] Street z={c.Pos.Z:F2} v={c.Speed:F2} height={c.Pos.Y:F3}");
                Assert.Greater(c.Pos.Z, 0);
                Assert.AreEqual(0, c.Pos.Y, .03);
                Assert.IsEmpty(c.Events);
                c.Throttle = 0;
                c.Place(2, -120, Math.PI / 2);
                world.Step(cars, Dt);
                Assert.AreEqual(2, c.Pos.X, .01);
                Assert.AreEqual(0, c.Speed, .01);
                c.Place(0, -120, 0);
                c.Vel.Z = 26;
                c.Brake = 1;
                for (int i = 0; i < 22; ++i) world.Step(cars, Dt);
                Assert.Greater(c.WheelTravel[0], c.WheelTravel[1]);
                Assert.Less(c.Speed, 25);
                c.Brake = 0;
                c.Steer = .45;
                for (int i = 0; i < 32; ++i) world.Step(cars, Dt);
                Assert.Greater(c.Vel.X, .5);
                Assert.Greater(c.YawRate, .1);
            }
        }

        public void BridgeEdgeSupportsOnlyOneSide()
        {
            var layout = new TownLayout();
            layout.AddGroundFeatures();
            using (var world = new NativeRide(layout, null, null))
            {
                Car c = Make(layout, 5.7, 90);
                world.Step(new[] { c }, Dt);
                Assert.AreEqual(2, c.WheelContacts);
                Assert.AreNotEqual(c.WheelTravel[0], c.WheelTravel[2]);
            }
        }

        public void InvertedStationaryCarDropsAwayFromLoop()
        {
            var path = RaceTestTracks.Path("loom");
            using (var world = new NativeRide(path, null))
            {
                var c = new Car("jumper", null, 2, () => .5);
                var r = new TrackRider(c, path, TrackBuilder.DefaultGravity);
                int top = 0;
                for (int i = 1; i < path.Count; i++)
                    if (path.N[i*3+1] < path.N[top*3+1]) top = i;
                Assert.Less(path.N[top*3+1], -.9);
                r.Place(top, 0);
                double y = c.Pos.Y;
                var cars = new[] { c };
                for (int i = 0; i < 55; ++i) world.Step(cars, Dt);
                UnityEngine.Debug.Log($"[Ride test] Loop top s={top} drop={y-c.Pos.Y:F2} contacts={c.WheelContacts}");
                Assert.Greater(y-c.Pos.Y, .9);
                Assert.AreEqual(0, c.WheelContacts);
            }
        }
    }
}
