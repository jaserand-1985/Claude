using System;
using System.Collections.Generic;

namespace WackyTown.Driving
{
    // One car's driving stats, as in CARS (vehicles.js). Pow of 0 means "not set": the physics then uses 3, which is
    // what vehicles.js does with `s.pow || 3`. Ability is null for a car without a special.
    public sealed class CarSpec
    {
        public const double Mph = 2.237; // vehicles.js MPH

        public string Key;
        public string Name;
        public double Accel, Pow, Top, Reverse, Brake, Grip, Steer, SteerFall, Drag, Roll, Mass, Length, Width, Bounce;
        public string Model;
        public string Ability;   // 'jump', 'nitro', 'grip', 'shock', or null
        public int AbilityLvl;   // special upgrade level (0 for the stock cars)

        public CarSpec Copy()
        {
            return (CarSpec)MemberwiseClone();
        }

        // A fresh copy of a stock car, so one car's tuning never changes another's
        public static CarSpec Stock(string key)
        {
            CarSpec spec;
            if (!StockTable().TryGetValue(key, out spec)) throw new ArgumentException("No stock car called " + key);
            return spec.Copy();
        }

        // The stock cars, built on each call and not kept in a static field, so no state is shared between cars.
        static Dictionary<string, CarSpec> StockTable()
        {
            return new Dictionary<string, CarSpec>
        {
            { "jumper", new CarSpec { Key = "jumper", Name = "Puddle Jumper", Accel = 17, Pow = 2.2, Top = 128 / Mph,
                Reverse = 10, Brake = 31, Grip = 1.65, Steer = 2.3, SteerFall = 0.012, Drag = 0.012, Roll = 0.6, Mass = 1.0,
                Length = 4.2, Width = 2.1, Bounce = 0.5, Model = "jumper", Ability = "jump" } },
            { "zippy", new CarSpec { Key = "zippy", Name = "Zippity", Accel = 15.5, Pow = 3.4, Top = 145 / Mph,
                Reverse = 10, Brake = 32, Grip = 1.38, Steer = 2.15, SteerFall = 0.014, Drag = 0.01, Roll = 0.5, Mass = 0.85,
                Length = 4.4, Width = 2.2, Bounce = 0.4, Model = "zippy", Ability = "nitro" } },
            { "sundae", new CarSpec { Key = "sundae", Name = "Sundae Supreme", Accel = 12, Pow = 2.6, Top = 120 / Mph,
                Reverse = 8, Brake = 27, Grip = 1.55, Steer = 1.85, SteerFall = 0.01, Drag = 0.014, Roll = 0.7, Mass = 2.2,
                Length = 5.4, Width = 2.4, Bounce = 0.35, Model = "sundae", Ability = "shock" } },
            { "hotdog", new CarSpec { Key = "hotdog", Name = "Hot Dogger", Accel = 15.5, Pow = 2.8, Top = 135 / Mph,
                Reverse = 9, Brake = 29, Grip = 1.25, Steer = 2.45, SteerFall = 0.012, Drag = 0.011, Roll = 0.55, Mass = 1.1,
                Length = 4.8, Width = 2.1, Bounce = 0.5, Model = "hotdog", Ability = "grip" } },
            { "police", new CarSpec { Key = "police", Name = "Fuzz Cruiser", Accel = 15.5, Pow = 2.8, Top = 130 / Mph,
                Reverse = 9, Brake = 30, Grip = 1.6, Steer = 2.2, SteerFall = 0.012, Drag = 0.012, Roll = 0.6, Mass = 1.3,
                Length = 4.5, Width = 2.15, Bounce = 0.4, Model = "police" } },
            { "sedan", new CarSpec { Key = "sedan", Name = "Sedan", Accel = 9, Top = 26, Reverse = 7, Brake = 22,
                Grip = 1.4, Steer = 1.9, SteerFall = 0.01, Drag = 0.015, Roll = 0.7, Mass = 1.1, Length = 4.4, Width = 2.1,
                Bounce = 0.4, Model = "sedan" } },
            { "van", new CarSpec { Key = "van", Name = "Van", Accel = 8, Top = 24, Reverse = 7, Brake = 20, Grip = 1.3,
                Steer = 1.7, SteerFall = 0.01, Drag = 0.016, Roll = 0.8, Mass = 1.5, Length = 4.8, Width = 2.2, Bounce = 0.35,
                Model = "van" } },
            { "bus", new CarSpec { Key = "bus", Name = "Bus", Accel = 6, Top = 21, Reverse = 6, Brake = 18, Grip = 1.3,
                Steer = 1.4, SteerFall = 0.01, Drag = 0.018, Roll = 0.9, Mass = 3.2, Length = 8.4, Width = 2.5, Bounce = 0.3,
                Model = "bus" } },
        };
        }
    }
}
