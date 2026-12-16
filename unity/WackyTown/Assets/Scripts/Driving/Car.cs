using System;
using System.Collections.Generic;

namespace WackyTown.Driving
{
    // Constants from vehicles.js
    public static class CarConstants
    {
        public const double Gravity = 15;      // GRAV
        public const double Tyre = 1.5;        // TYRE: tyres hold half as much again sideways
        public const double WheelR = 0.46;     // WHEEL_R
        public const double AbilityMin = 0.05; // ABIL_MIN: a special this empty does nothing yet
        public const int MaxTufts = 6;         // MAX_TUFTS

        // ABILITIES[kind].cool: seconds to refill a special (before the upgrade level is taken off)
        public static double Cool(string kind)
        {
            switch (kind)
            {
                case "jump": return 4.5;
                case "nitro": return 9;
                case "grip": return 10;
                case "shock": return 11;
                default: throw new ArgumentException("No special called " + kind);
            }
        }

        // ARMOR: how hard each car is to hurt. The ice-cream truck shrugs knocks off; Zippity crumples.
        public static double Armor(string type)
        {
            switch (type)
            {
                case "jumper": return 1.1;
                case "zippy": return 0.85;
                case "sundae": return 1.5;
                case "hotdog": return 1.0;
                case "police": return 1.0;
                default: return 1.2;
            }
        }
    }

    // DMG in vehicles.js: knocks under Min only dent; past it they hurt, and one of Wreck wrecks the car outright.
    public static class Damage
    {
        public const double Min = 6;
        public const double Per = 1.0 / 100;
        public const double Wreck = 65;
        public const double Slow = 0.3;
        public const double Heal = 0.035;
        public const double Rest = 5;
    }

    // A special: its kind, how full it is (charge, 0..1, ready at 1), how long its effect still runs (active), and
    // its upgrade level.
    public sealed class CarAbility
    {
        public string Kind;
        public double Charge = 1;
        public double Active;
        public double FullDuration;
        // A partial activation must begin at the amount actually spent.
        public double Meter => Math.Max(0, Math.Min(1,
            Active > 0 && FullDuration > 0 ? Active / FullDuration : Charge));
        public int Lvl;
    }

    // Something the physics reports to the rest of the game: a landing, a knock, a special going off, a wreck, a pad.
    public sealed class CarEvent
    {
        public string T;        // 'land', 'hit', 'rip', 'wreck', 'pad' or 'ability'
        public double S;        // landing or knock size (m/s); for 'rip', the damage it split a seam at
        public double Air;      // seconds in the air (landings)
        public double X, Y, Z;  // where a knock was (hits)
        public string Kind;     // 'rail' or 'wall' for hits; the special's kind for 'ability'
        public double K, P;     // upgrade scale and fill for 'ability'
        public bool Small;      // a splash of a small wheel in a pond (vehicles.js's small splash)
    }

    // A driven car: its driving state and the arcade physics from vehicles.js (Car.drive, springs, specials and
    // damage). The stunt-track physics (TrackRider) moves the car along the road; this class is what it drives with.
    // On the town streets it is stepped by CarTown.cs. The body's dents and tufts are not ported yet (they only draw).
    public sealed partial class Car : IDanger
    {
        public readonly string Type;
        public readonly CarSpec Spec;
        public readonly double L, W, R, Half, Mass, Armor;
        public double H;                 // roof height (from the model; set by the caller)

        public Vec3 Pos, Vel;
        public double Heading, YawRate, Vy, Air, SlopeVy;
        public bool OnGround = true;
        // Unity supplies this wheel state in left-front, left-rear, right-front, right-rear order.
        public float[] WheelTravel;
        public int WheelContacts, Placement;
        public double Steer, Throttle, Brake;
        public bool Handbrake;
        public double Speed, Slip;
        public double Boost = 1, TopMul = 1, AccMul = 1, BoostAcc = 1, GripBoost = 1, YawBoost = 1;
        public CarAbility Abil;
        public double Pitch, PitchV, Roll, RollV, Squash, SquashV, Spin, SteerVis;
        public bool Sunk;
        public string Surface = "road";
        public readonly List<CarEvent> Events = new List<CarEvent>();
        public double Dmg, DmgMul = 1, HitT = 99, WreckT, WobT;
        public readonly List<double> TuftAt = new List<double>(); // damage level of each split seam (for the look)
        public TrackRider Trk;

        double? lvf;        // _lvf: the forward speed springs() last saw (undefined at first)
        internal double Vf; // _vf: forward speed drive() leaves
        internal double Vl; // _vl: sideways speed drive() leaves

        // random: the source of the wobble phase (vehicles.js uses Math.random() * 10 for it)
        public Car(string type, CarSpec spec, double roofHeight, Func<double> random)
        {
            Type = type;
            Spec = spec ?? CarSpec.Stock(type);
            L = Spec.Length;
            W = Spec.Width;
            H = roofHeight;
            R = W * 0.5;
            Half = Math.Max(0.2, L * 0.5 - R * 0.9);
            Mass = Spec.Mass;
            Armor = CarConstants.Armor(type);
            WobT = random() * 10;
            rand = random;
            if (Spec.Ability != null)
                Abil = new CarAbility { Kind = Spec.Ability, Charge = 1, Active = 0, Lvl = Spec.AbilityLvl };
        }

        // every number the physics carries still a real number?
        public bool Finite()
        {
            double sum = Pos.X + Pos.Y + Pos.Z + Vel.X + Vel.Y + Vel.Z + Vy + Heading + YawRate +
                         SlopeVy + Pitch + PitchV + Roll + RollV + Squash + SquashV + Spin + Dmg;
            return Mathx.IsFinite(sum);
        }

        // A bad number must never strand a car: settle the body and put the car back at its last checkpoint.
        public void Recover()
        {
            Pitch = PitchV = Roll = RollV = Squash = SquashV = Spin = SteerVis = 0;
            lvf = null;
            if (!Mathx.IsFinite(Dmg)) { Dmg = 0; SetDmgMul(); }
            if (Trk != null) { Trk.Respawn(); return; }
            RecoverTown();
        }

        // One fixed step of physics. On a stunt track the car's own physics does the moving (trackride.js).
        public void Step(double dt)
        {
            if (!(dt > 0)) return; // a frame that took no time: nothing moves
            if (!Finite()) Recover();
            Wear(dt);
            if (Trk != null)
            {
                Trk.Step(dt);
                if (!Finite()) Recover();
                return;
            }
            StepTown(dt);
        }

        // Engine, brakes, drag, tyres and steering on the road. vf, vl: speed forward and to the right; gripMul: how
        // well the road (here, how hard it presses the tyres) holds them; drag: extra drag. Leaves the new speeds in
        // Vf and Vl, and sets YawRate and Slip.
        public void Drive(double dt, double vf, double vl, double gripMul, double drag, bool trackDrift = false)
        {
            CarSpec s = Spec;
            double a = 0;
            double top = s.Top * Boost * TopMul * DmgMul;
            if (Throttle > 0)
            {
                if (vf < -0.5) a += s.Brake * Throttle;
                else
                {
                    // full pull off the line, fading towards top speed (Pow sets how late it fades)
                    double x = Math.Max(vf, 0) / top;
                    double pw = s.Pow != 0 ? s.Pow : 3;
                    a += s.Accel * AccMul * DmgMul * Throttle * Mathx.Clamp(1 - JsMath.Pow(x, pw), 0, 1) * BoostAcc;
                    if (x > 1) a -= (vf - top) * 1.2; // faster than this car can go (after a nitro, downhill): ease back
                }
            }
            if (Brake > 0)
            {
                if (vf > 0.6) a -= s.Brake * Brake;
                else a -= s.Accel * 0.7 * Brake * Mathx.Clamp(1 + vf / s.Reverse, 0, 1);
            }
            // air drag and engine braking when off the throttle
            a -= (vf * Math.Abs(vf) * s.Drag * 0.08 + vf * s.Drag) * (1 - Throttle);
            if (Throttle == 0 && Brake == 0) a -= Mathx.Sign(vf) * Math.Min(Math.Abs(vf) / dt, s.Roll * 3);
            a -= vf * drag;
            vf += a * dt;
            double surfGrip = gripMul * YawBoost;
            gripMul *= GripBoost; // Super Grip: the tyres hold far more sideways force than the nose can ask of them
            if (Handbrake) { vf -= vf * 0.9 * dt; gripMul *= 0.28; }
            double maxLat = s.Grip * CarConstants.Tyre * gripMul * 9.8 * dt * (1 + Math.Max(0, 6 - Math.Abs(vf)) * 0.3);
            double dl = Mathx.Clamp(-vl, -maxLat, maxLat);
            vl += dl;
            Slip = Math.Abs(vl);
            double spd = Math.Abs(vf);
            double steerScale = Mathx.Clamp(spd / 4, 0, 1) / (1 + spd * s.SteerFall);
            // at speed the tyres can only turn the car as fast as their grip allows (with some arcade slack)
            double yawMax = Math.Min(s.Steer * steerScale * YawBoost, spd > 1 ? 3.2 * s.Grip * surfGrip * 9.8 / spd : 99);
            double target = Steer * yawMax * (vf < -0.3 ? -1 : 1);
            if (Handbrake && spd > 5) target *= trackDrift ? 1.3175 : 1.55;
            // a battered car pulls one way and then the other
            double wob = Mathx.Clamp((Dmg - 0.5) * 2, 0, 1);
            if (wob > 0 && spd > 3) target += JsMath.Sin(WobT * 2.1) * JsMath.Sin(WobT * 0.37 + 1) * wob * 0.22 * s.Steer * steerScale;
            // Faster turn-in and centering on track. Town and reference steering are unchanged.
            double response = trackDrift ? (Math.Abs(Steer) < .04 ? 31 : 20) : (Handbrake ? 6 : 11);
            YawRate = Mathx.Damp(YawRate, target, response, dt);
            Vf = vf;
            Vl = vl;
        }

        // Body springs (pitch, roll, squash) and the wheels' spin, after each physics step
        public void Springs(double dt, double vf)
        {
            double accelVis = (vf - (lvf ?? vf)) / dt;
            lvf = vf;
            PitchV += (-Pitch * 90 - PitchV * 9 - accelVis * 0.06) * dt;
            RollV += (-Roll * 90 - RollV * 9 + YawRate * vf * 0.012) * dt;
            SquashV += (-Squash * 140 - SquashV * 10) * dt;
            Pitch += PitchV * dt;
            Roll += RollV * dt;
            Squash += SquashV * dt;
            Pitch = Mathx.Clamp(Pitch, -0.3, 0.3);
            Roll = Mathx.Clamp(Roll, -0.25, 0.25);
            Squash = Mathx.Clamp(Squash, -0.4, 0.4);
            Spin += vf * dt / CarConstants.WheelR;
            SteerVis = Mathx.Damp(SteerVis, Steer * 0.5, 14, dt);
        }

        // The special: use it any time it has some charge. Full, it does it all; part-filled, it does that share of it.
        // Returns true if it went off.
        public bool UseAbility()
        {
            CarAbility A = Abil;
            if (A == null || A.Active > 0 || A.Charge < CarConstants.AbilityMin || Sunk || WreckT > 0) return false;
            double k = 1 + 0.1 * A.Lvl, p = A.Charge; // upgrades make it stronger; p: how full it was
            switch (A.Kind)
            {
                case "jump":
                    if (!OnGround) return false;
                    OnGround = false;
                    Vy = 11.5 * Math.Sqrt(k * Math.Max(p, 0.15));
                    Air = 0;
                    SlopeVy = 0;
                    SquashV += 5;
                    PitchV -= 2;
                    break;
                case "nitro": A.FullDuration = 2.6 * k; A.Active = A.FullDuration * p; break;
                case "grip": A.FullDuration = 4 * k; A.Active = A.FullDuration * p; break;
                case "shock": SquashV -= 6 * Math.Max(p, 0.3); break;
                default: return false;
            }
            A.Charge = 0;
            Events.Add(new CarEvent { T = "ability", Kind = A.Kind, K = k, P = p });
            return true;
        }

        public void AbilityTick(double dt)
        {
            CarAbility A = Abil;
            Boost = 1;
            BoostAcc = 1;
            GripBoost = 1;
            YawBoost = 1;
            if (A == null) return;
            if (A.Active > 0)
            {
                A.Active = Math.Max(0, A.Active - dt);
                double k = 1 + 0.1 * A.Lvl;
                // Nitro: 20% over the car's top speed (upgrades make it last longer and pull harder, not go faster)
                if (A.Kind == "nitro") { Boost = 1.2; BoostAcc = 1.9 * k; }
                else if (A.Kind == "grip") { GripBoost = 4 * k; YawBoost = 1.3; }
            }
            else if (A.Charge < 1)
            {
                A.Charge = Math.Min(1, A.Charge + dt / (CarConstants.Cool(A.Kind) * (1 - 0.08 * A.Lvl)));
            }
        }

        // The physics of wear: the wobble clock, and fluffing back up once left alone for a while. (The dents that
        // fade with it are for looking at, so they are not here.)
        public void Wear(double dt)
        {
            WobT += dt;
            HitT += dt;
            if (HitT < Damage.Rest || WreckT > 0) return;
            if (Dmg > 0)
            {
                Dmg = Math.Max(0, Dmg - Damage.Heal * dt);
                SetDmgMul();
                while (TuftAt.Count > 0 && TuftAt[TuftAt.Count - 1] - 0.2 > Dmg) TuftAt.RemoveAt(TuftAt.Count - 1);
            }
        }

        public void SetDmgMul()
        {
            DmgMul = 1 - 0.16 * Mathx.Clamp((Dmg - Damage.Slow) / (1 - Damage.Slow), 0, 1);
        }

        // The physics of a knock of s m/s (vehicles.js takeHit, without the dents and tufts that show it). mul: how
        // much this knock counts. Returns true if it wrecked the car.
        public bool TakeHit(double s, double mul = 1)
        {
            if (WreckT > 0 || !(s > Damage.Min * 0.6)) return false;
            double k = s / Armor;
            HitT = 0;
            double over = Math.Max(0, k - Damage.Min) * mul;
            if (over <= 0) return false;
            double was = Dmg;
            Dmg = Math.Min(1, Dmg + over * Damage.Per);
            if (Dmg > 0.25 && over > 7 && TuftAt.Count < CarConstants.MaxTufts)
            {
                TuftAt.Add(Dmg);
                Events.Add(new CarEvent { T = "rip", S = over });
            }
            SetDmgMul();
            if (k * mul >= Damage.Wreck || (Dmg >= 1 && was < 1))
            {
                Wreck();
                return true;
            }
            return false;
        }

        public void Wreck()
        {
            Dmg = 1;
            WreckT = 1.8;
            SetDmgMul();
            Vel.Set(0, 0, 0);
            Speed = 0;
            YawRate = 0;
            Events.Add(new CarEvent { T = "wreck" });
        }
    }
}
