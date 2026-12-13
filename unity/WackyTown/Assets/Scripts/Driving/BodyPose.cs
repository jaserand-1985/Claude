using System;

namespace WackyTown.Driving
{
    // The body's pose from the car's springs, as vehicles.js sync() draws it. The pitch and roll tilt the body, the squash
    // scales it and drops it, and a battered body rattles. The air pitch is not in Pitch: TownPitch adds it on the town's roads,
    // and a stunt track has none, as every stunt track counts as the road. The numbers are in the game's frame, in radians. TrackCar turns them into
    // Unity's rotation, which reverses the roll's sign because the car is mirrored in x.
    public static class BodyPose
    {
        // How hard a battered body rattles: nothing below half damage, then more as the damage grows and the car moves.
        public static double Rattle(double dmg, double speed)
        {
            return dmg > 0.5 ? (dmg - 0.5) * 0.06 * Math.Min(1, Math.Abs(speed) / 8) : 0;
        }

        // The body's pitch (about x), the spring's pitch plus the rattle, as sync() sets it.
        public static double Pitch(Car car)
        {
            return car.Pitch + Rattle(car.Dmg, car.Speed) * Math.Sin(car.WobT * 13);
        }

        // The town's body pitch: the spring's pitch, the air pitch (a car in the air tips with its fall, as sync() does on the town's roads), and
        // the rattle. A stunt track gives no air pitch.
        public static double TownPitch(Car car)
        {
            double air = car.OnGround || car.Trk != null ? 0 : Mathx.Clamp(-car.Vy * 0.015, -0.25, 0.25);
            return car.Pitch + air + Rattle(car.Dmg, car.Speed) * Math.Sin(car.WobT * 13);
        }

        // The body's roll (about z), the spring's roll plus the rattle, as sync() sets it.
        public static double Roll(Car car)
        {
            return car.Roll + Rattle(car.Dmg, car.Speed) * Math.Sin(car.WobT * 9.3);
        }

        // The body is narrower and taller or shorter with the squash.
        public static double ScaleAcross(double squash)
        {
            return 1 - squash * 0.25;
        }

        public static double ScaleUp(double squash)
        {
            return 1 + squash;
        }

        // The body drops when it is squashed and stays level when it is stretched.
        public static double Drop(double squash)
        {
            return Math.Min(0, squash * 0.4);
        }
    }
}
