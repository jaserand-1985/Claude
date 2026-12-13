using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // A point on the ground: the ends of a lane, and the control point of a junction curve.
    public struct GroundPoint
    {
        public double X, Z;

        public GroundPoint(double x, double z)
        {
            X = x;
            Z = z;
        }
    }

    // Anything traffic queues behind or steers round: a position and a size, as vehicles.js's Car has them.
    public abstract class Body
    {
        public Vec3 Pos;
        public double L;
        public double W;
    }

    // Something traffic stops for that is not traffic: the player's car, a rival or a cop. The caller copies its position in each frame.
    public sealed class Obstacle : Body
    {
    }

    // One kind of traffic (traffic.js's KINDS). A taxi drives the sedan's model, so it has the sedan's size and spec.
    public sealed class TrafficKind
    {
        public string Model;
        public bool Taxi;
        public double Weight;
        public string[] Colours;
        public double L, W;          // buildCarGeometry's length and width for the model
        public double Mass, Bounce;  // CARS' mass and bounce for the model
    }

    public static class TrafficKinds
    {
        // A new list each call, so the traffic keeps its own.
        public static TrafficKind[] All()
        {
            return new[]
            {
                new TrafficKind
                {
                    Model = "sedan", Weight = 5, L = 4.4, W = 2.15, Mass = 1.1, Bounce = 0.4,
                    Colours = new[] { "#7fc8f0", "#f7a1c4", "#8fd6b4", "#b39ddb", "#ffb38a", "#f2c14e", "#e8735a", "#9ad0ec", "#fff1d6", "#6fb98f", "#c3aed6" },
                },
                new TrafficKind
                {
                    Model = "sedan", Taxi = true, Weight = 1.4, L = 4.4, W = 2.15, Mass = 1.1, Bounce = 0.4,
                    Colours = new[] { "#ffd23f" },
                },
                new TrafficKind
                {
                    Model = "van", Weight = 2, L = 4.8, W = 2.2, Mass = 1.5, Bounce = 0.35,
                    Colours = new[] { "#f2c14e", "#e84a5f", "#7fc8f0", "#fff3dc", "#90be6d", "#f4978e" },
                },
                new TrafficKind
                {
                    Model = "bus", Weight = 0.7, L = 8.4, W = 2.5, Mass = 3.2, Bounce = 0.3,
                    Colours = new[] { "#f2a541", "#e84a5f", "#2a9d8f" },
                },
            };
        }
    }

    // A car of traffic: its own driving (traffic.js's TCar). It keeps to its lane, queues, stops at red lights, and when shoved it
    // slides and bounces off the town's walls like the player's car (Traffic.Knock).
    public sealed class TrafficCar : Body, IDanger, IPropHit
    {
        public readonly int Kind;
        public readonly TrafficKind KindInfo;
        public string Colour;                        // a hex colour, as traffic.js sets it
        public readonly double R, Half, Mass, Bounce; // half the width; the two circles' offset; the spec's mass and bounce
        public Vec3 Vel;
        public double Heading, YawRate, SquashV, RollV, Pitch, Roll;
        public readonly List<CarEvent> Events = new List<CarEvent>();
        public string State = "off";                 // off, drive, loose, dazed or parked
        public double Speed, Cruise = 12;
        public TownNode A, B, C;                     // the lane it is on, from A to B, and the road it takes after B
        public string Phase = "lane";                // lane, or turn along the junction curve
        public string Turn = "straight";             // straight, left, right or uturn
        public double S, U, LaneLen;                 // distance along the lane, the curve's parameter, the lane's length
        public GroundPoint E, Q, X;                  // the junction curve: entry, control point and exit
        public double T, WaitT, GhostT, HonkT;
        public double? LastHeading;                  // last frame's heading, for the yaw rate (none until the car is placed)

        public TrafficCar(int kind, TrafficKind info)
        {
            Kind = kind;
            KindInfo = info;
            L = info.L;
            W = info.W;
            R = W * 0.5;
            Half = Math.Max(0.2, L * 0.5 - R * 0.9);
            Mass = info.Mass;
            Bounce = info.Bounce;
        }

        // What a townsperson sees of a car (IDanger): where it is, how fast it goes, and its half width.
        public Vec3 Position { get { return Pos; } }
        public Vec3 Velocity { get { return Vel; } }
        public double Radius { get { return R; } }

        // The two circles the car is made of, as x, z, x, z (vehicles.js's circles()).
        public double[] Circles()
        {
            double fx = JsMath.Sin(Heading), fz = JsMath.Cos(Heading);
            return new[] { Pos.X + fx * Half, Pos.Z + fz * Half, Pos.X - fx * Half, Pos.Z - fz * Half };
        }

        // What a prop sees of a car when the car knocks it over (IPropHit, props.js's car argument). Radius and Circles are IDanger's.
        double IPropHit.Mass { get { return Mass; } }
        double IPropHit.Height { get { return Pos.Y; } }
        double IPropHit.VelX { get { return Vel.X; } }
        double IPropHit.VelZ { get { return Vel.Z; } }
        void IPropHit.Nudge(double dx, double dz) { Pos.X -= dx; Pos.Z -= dz; }
        void IPropHit.Slow(double factor) { Vel.X *= factor; Vel.Z *= factor; }
        void IPropHit.AddSquash(double dv) { SquashV += dv; }
    }
}
