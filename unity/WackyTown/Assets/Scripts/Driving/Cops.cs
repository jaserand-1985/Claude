using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // The game around the cops, as cops.js reaches it through the game object g: the player's car, the town and its navigation,
    // the obstacles the drivers dodge, the camera's view, and the cars, effects, messages and mode that the cops change.
    public interface ICopsHost
    {
        Car Player { get; }
        TownLayout Town { get; }
        Nav Nav { get; }
        IList<IDanger> Obstacles { get; }

        // traffic.frustum.containsPoint: is the point in the camera's view?
        bool InView(double x, double y, double z);

        // g.addCar('police', '#ffffff'): a new police cruiser, made and kept among the game's cars (not yet placed)
        Car AddPolice();

        // g.removeCar: takes a car out of the game
        void RemoveCar(Car car);

        // g.ui.big: a message across the screen, in a tone such as 'bad'
        void Big(string text, string tone);

        // g.fx.stuffing: the puff of stuffing where a cruiser bursts
        void Stuffing(double x, double y, double z, double count, double size);

        // the mode's onBusted, or its onEscaped with the level the chase reached
        void ChaseEnded(bool escaped, double level);
    }

    // The Fuzz: plush police cruisers that come after the player once the heat is up (cops.js). Stop with one on your bumper and you
    // are busted; leave them all far behind and you got away. It follows cops.js line for line, so TrackCheck --town-cops can diff
    // it against the browser.
    public sealed class Cops
    {
        // one cruiser, the driver that drives it, and how long it has been chasing
        public sealed class Chaser
        {
            public Car Car;
            public Driver Driver;
            public double T;
        }

        readonly ICopsHost g;
        readonly Func<double> random; // Math.random

        public readonly List<Chaser> List = new List<Chaser>();
        public double Heat;
        public bool Enabled, Chasing;
        public double BustT, EscapeT, FieldT, SpawnT, Peak;
        public double Nearest = double.NaN; // undefined until the first update, as in cops.js
        public NavField F;

        public Cops(ICopsHost host, Func<double> random)
        {
            g = host;
            this.random = random;
        }

        public void AddHeat(double h)
        {
            if (Enabled) Heat = Math.Min(100, Heat + h);
        }

        public int Level()
        {
            return Heat >= 70 ? 3 : Heat >= 40 ? 2 : Heat >= 16 ? 1 : 0;
        }

        // a cruiser at a junction 90 to 190 m from the player, out of view, which the player's speed and upgrades keep up with
        void Spawn()
        {
            Car p = g.Player;
            var cand = new List<TownNode>();
            foreach (TownNode n in g.Town.Nodes)
            {
                double d = Mathx.Hypot2(n.X - p.Pos.X, n.Z - p.Pos.Z);
                if (d < 90 || d > 190) continue;
                if (g.InView(n.X, 1, n.Z)) continue;
                cand.Add(n);
            }
            if (cand.Count == 0) return;
            TownNode n0 = cand[(int)Math.Floor(random() * cand.Count)];
            Car car = g.AddPolice();
            // the Fuzz keep up with however fast (and upgraded) your car is
            car.TopMul = Math.Max(1, (p.Spec.Top * 0.98) / car.Spec.Top);
            car.AccMul = Math.Max(1, p.Spec.Accel / car.Spec.Accel);
            // the junction next to the spot that is nearest the player (the first of them, when two are as near)
            TownNode nb = n0.Adj[0];
            foreach (TownNode a in n0.Adj)
            {
                if (Mathx.Hypot2(a.X - p.Pos.X, a.Z - p.Pos.Z) < Mathx.Hypot2(nb.X - p.Pos.X, nb.Z - p.Pos.Z)) nb = a;
            }
            car.Place(n0.X, n0.Z, JsMath.Atan2(nb.X - n0.X, nb.Z - n0.Z));
            var driver = new Driver(car, g.Nav, 1.06);
            driver.Target = p;
            if (F != null) driver.SetField(F);
            List.Add(new Chaser { Car = car, Driver = driver, T = 0 });
        }

        public void Clear()
        {
            foreach (Chaser c in List) g.RemoveCar(c.Car);
            List.Clear();
            Chasing = false;
            Heat = 0;
            BustT = 0;
            EscapeT = 0;
        }

        public void Update(double dt)
        {
            Car p = g.Player;
            if (!Enabled || p == null) return;
            int lvl = Level();
            if (!Chasing)
            {
                Heat = Math.Max(0, Heat - dt * 2.5);
                if (lvl > 0)
                {
                    Chasing = true;
                    Peak = lvl;
                    SpawnT = 0;
                    g.Big("Uh oh, the Fuzz!", "bad");
                }
            }
            if (!Chasing) return;
            Peak = Math.Max(Peak, lvl);
            Heat = Math.Max(16, Heat - dt * 0.6);
            SpawnT -= dt;
            if (List.Count < Peak && SpawnT <= 0)
            {
                Spawn();
                SpawnT = 4;
            }
            FieldT -= dt;
            if (FieldT <= 0)
            {
                F = g.Nav.Field(p.Pos.X, p.Pos.Z);
                FieldT = 0.8;
                foreach (Chaser c in List) c.Driver.SetField(F);
            }
            double nearest = 1e9;
            bool close = false;
            foreach (Chaser c in List)
            {
                c.T += dt;
                if (c.Car.WreckT != 0) continue; // burst: gone in a moment
                Car car = c.Car;
                double d = Mathx.Hypot2(car.Pos.X - p.Pos.X, car.Pos.Z - p.Pos.Z);
                nearest = Math.Min(nearest, d);
                // in sight and close: drive straight at you
                c.Driver.HasDirect = d < 80 && g.Nav.Los(car.Pos.X, car.Pos.Z, p.Pos.X, p.Pos.Z);
                if (c.Driver.HasDirect)
                {
                    c.Driver.DirectX = p.Pos.X + p.Vel.X * 0.5;
                    c.Driver.DirectZ = p.Pos.Z + p.Vel.Z * 0.5;
                }
                c.Driver.Update(dt, g.Obstacles);
                if (c.Driver.Hopeless) c.Driver.Unstick();
                if (d < 7.5) close = true;
            }

            // busted?
            if (close && Math.Abs(p.Speed) < 3.5 && p.WreckT == 0) BustT += dt;
            else BustT = Math.Max(0, BustT - dt * 1.5);
            if (BustT > 2.0)
            {
                EndChase(false);
                return;
            }

            // got away?
            if (List.Count > 0 && nearest > 130) EscapeT += dt;
            else EscapeT = Math.Max(0, EscapeT - dt * 2);
            if (EscapeT > 7) EndChase(true);
            Nearest = nearest;
        }

        void EndChase(bool escaped)
        {
            double lvl = Peak;
            g.ChaseEnded(escaped, lvl);
            foreach (Chaser c in List)
            {
                g.Stuffing(c.Car.Pos.X, c.Car.Pos.Y + 1, c.Car.Pos.Z, 14, 1.2);
                g.RemoveCar(c.Car);
            }
            List.Clear();
            Chasing = false;
            Heat = 0;
            BustT = 0;
            EscapeT = 0;
            Peak = 0;
        }

        // 0..1 for the siren volume
        public double Siren()
        {
            return Chasing && List.Count > 0 ? Mathx.Clamp(1 - (Nearest - 10) / 120, 0, 1) : 0;
        }

        public double BustProgress
        {
            get { return Mathx.Clamp(BustT / 2, 0, 1); }
        }
    }
}
