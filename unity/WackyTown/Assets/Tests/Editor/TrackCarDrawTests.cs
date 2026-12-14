using System;
using NUnit.Framework;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    // TrackCar draws a stunt track's car where the ride has it, as vehicles.js sync() does: across the road with the steering, turned
    // with its yaw, and up in the air over a fast crest. Each test attaches the view to a rider on the loom track and steps the car
    // itself, as a stunt race does with its cars.
    public class TrackCarDrawTests
    {
        const double Step = 1.0 / 60.0;
        const float Rad2Deg = 57.29578f;

        static TrackCar Attach(out Car car, out TrackRider rider, out GameObject go)
        {
            TrackPath path = RaceTestTracks.Path("loom");
            car = new Car("jumper", CarSpec.Stock("jumper"), 2.0, () => 0.5);
            rider = new TrackRider(car, path, TrackBuilder.DefaultGravity);
            rider.Place(20, 0, 0);
            rider.SafeS = 20;
            go = new GameObject("Track car draw test");
            TrackCar view = go.AddComponent<TrackCar>();
            view.Attach(path, car, rider, false);
            return view;
        }

        [Test]
        public void TheCarIsDrawnWhereItIsAcrossTheRoad()
        {
            TrackCar view = Attach(out Car car, out TrackRider rider, out GameObject go);
            try
            {
                Vector3 centre = go.transform.position;
                rider.Place(20, 3, 0); // 3 m left of the centre line, on the straight start
                view.Refresh();
                FrameInfo f = TrackBuilder.FrameAt(rider.Tr, 20);
                Vector3 left = TrackView.ToUnity(f.Bx, f.By, f.Bz);
                Assert.AreEqual(3f, Vector3.Dot(go.transform.position - centre, left), 0.01f, "drawn 3 m along the road's left");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TheCarIsDrawnTurnedWithItsYaw()
        {
            TrackCar view = Attach(out Car car, out TrackRider rider, out GameObject go);
            try
            {
                for (int k = 0; k < 90; k++) // a second and a half flat out, steering right (+1 is left inside the car)
                {
                    car.Throttle = 1;
                    car.Steer = -0.6;
                    car.Step(Step);
                    car.Events.Clear();
                }
                Assume.That(rider.Grounded, "still on the road");
                Assert.Greater(Math.Abs(rider.Alpha), 0.1, "the steering has turned the car off the road's line");
                view.Refresh();
                FrameInfo f = TrackBuilder.FrameAt(rider.Tr, rider.S);
                Vector3 along = TrackView.ToUnity(f.Tx, f.Ty, f.Tz);
                float drawn = Vector3.Angle(go.transform.forward, along);
                Assert.AreEqual((float)Math.Abs(rider.Alpha) * Rad2Deg, drawn, 0.5f, "the drawn nose is turned off the road by the car's yaw");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TheCarIsDrawnInTheAirOverAFastCrest()
        {
            TrackCar view = Attach(out Car car, out TrackRider rider, out GameObject go);
            try
            {
                int airSteps = 0;
                for (int k = 0; k < 3600 && airSteps < 15; k++) // flat out round loom until the car has been in the air for a quarter second
                {
                    car.Throttle = 1;
                    car.Steer = 0;
                    car.Step(Step);
                    car.Events.Clear();
                    airSteps = rider.Grounded ? 0 : airSteps + 1;
                }
                Assert.AreEqual(15, airSteps, "flat out, the car leaves the road for a quarter second");
                view.Refresh();
                Vector3 own = TrackView.ToUnity(car.Pos.X, car.Pos.Y, car.Pos.Z);
                Assert.Less(Vector3.Distance(go.transform.position, own), 1e-3f, "in the air, the car is drawn at its own position");
                CarPose road = CarPose.Chord(rider.Tr, rider.S, TrackCar.HalfBase);
                Vector3 onRoad = TrackView.ToUnity(road.Origin.X, road.Origin.Y, road.Origin.Z);
                Assert.Greater(Vector3.Distance(own, onRoad), 0.3f, "and away from the road it left");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
