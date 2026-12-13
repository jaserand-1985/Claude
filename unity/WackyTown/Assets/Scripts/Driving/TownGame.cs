using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // What the town's view does for the game: the banners and popups of the joyride and the cops, the marks on the map, the sparkles,
    // the stuffing puffs and the chase camera. The game calls these, and the view draws them, or logs them while the HUD is not ported.
    public interface ITownView
    {
        void Big(string text, string tone);
        void Popup(string text, string colour);
        void Toast(string text);
        void Sparkle(double x, double y, double z, int n, string colour);
        void Coin();
        void ShowButtons(IList<JoyButton> buttons, double seconds);
        void HideMarks();
        void ResetChase(Car car);
        void Stuffing(double x, double y, double z, double count, double size);
    }

    // The town's game on the streets, as main.js runs it for the joyride: the player's car and the cops' cruisers, with their physics,
    // their collisions and their events. Frame runs one frame in main.js's order. First the steering from the keys, the obstacles, the
    // mode and the cops. Then the physics in up to eight steps of at most 1/120 s, each of which steps the cars and then collides them
    // with the traffic, the props and each other. The view moves the traffic on after this (with StopFor as the cars it keeps away
    // from), and then the cars' events are taken: hits, landings, wrecks and splashes, and the sinking and wreck timers count down.
    //
    // Not ported yet, and left out on purpose: the sounds, the sparkles and the scraps of a smash, the chase camera's shakes, the
    // specials, the townsfolk's bonks (the mode's onBonk), and the bumps between loose traffic and other traffic.
    public sealed class TownGame : IJoyrideGame, ICopsHost
    {
        public const string CarType = "jumper";  // the car the player drives (main.js's settings.car; the garage's choice is not ported)
        public const double RoofHeight = 2.0;    // the roof height the harnesses use; the model's own height is not ported yet
        const double SinkTime = 1.3;             // main.js's _sinkT after a splash
        const double LastHitWindow = 3;          // seconds in which a knock still counts for a wreck (main.js: time - lastHitAt < 3)
        const string BestKey = "joyride";        // the store's best score for the joyride

        readonly TownLayout town;
        readonly TownBuilder builder;
        readonly Traffic traffic;
        readonly Props props;
        readonly Action<PropInstance, double> smashEffect; // the scraps and stuffing of a smash (Props.Smash, with the view's particles)
        readonly Action<PropInstance, IPropHit, double> smashProp;
        readonly IGameStore store;
        readonly ITownView view;
        readonly Func<double> random;
        readonly Nav nav;
        readonly Cops cops;
        readonly List<Car> cars = new List<Car>();                // the player's car first, then the cops' cruisers, in the order they were made
        readonly List<IDanger> carDangers = new List<IDanger>(); // the same cars, as townsfolk and traffic see them
        readonly List<IDanger> obstacles = new List<IDanger>();  // the cars and the traffic on the road, for the cops' drivers (main.js's obstacles)
        readonly List<Body> stopFor = new List<Body>();          // the cars as traffic sees them (main.js's dyn), one Obstacle each
        readonly List<Delayed> delayed = new List<Delayed>();    // setTimeout's callbacks, by game time
        Car player;
        JoyrideMode mode;
        double steer;
        bool inputEnabled = true;
        double time;

        sealed class Delayed
        {
            public double Due;
            public Action Do;
        }

        public TownGame(TownLayout town, TownBuilder builder, Traffic traffic, Props props, Action<PropInstance, double> smashEffect,
                        IGameStore store, ITownView view, Func<double> random)
        {
            this.town = town;
            this.builder = builder;
            this.traffic = traffic;
            this.props = props;
            this.smashEffect = smashEffect;
            this.store = store;
            this.view = view;
            this.random = random;
            nav = new Nav(town, builder);
            cops = new Cops(this, random);
            smashProp = Smash;
        }

        public Car Player { get { return player; } }
        public IReadOnlyList<Car> Cars { get { return cars; } }
        public bool Driving { get { return player != null; } }
        public JoyrideMode Mode { get { return mode; } }
        public Cops Cops { get { return cops; } }
        public double Time { get { return time; } }

        // The cars as the traffic sees them, for TrafficView.Frame (traffic.update's dyn). Each entry is an Obstacle that copies its car
        // each frame.
        public List<Body> StopFor { get { return stopFor; } }

        // The cars as the townsfolk see them (peds.update's dangers, before the traffic that is loose).
        public IList<IDanger> CarDangers { get { return carDangers; } }

        // main.js startMode for the joyride: the player's car with its garage upgrades, then the joyride's start. After that the traffic
        // is reset round the car, and the cars near the starting grid are cleared (clearNearStart).
        public void StartJoyride()
        {
            EndDrive();
            player = new Car(CarType, Garage.Tuned(CarType, Garage.Levels(store, CarType)), RoofHeight, random);
            player.Bind(town, builder);
            cars.Add(player);
            inputEnabled = true;
            mode = new JoyrideMode(this);
            mode.Start();
            traffic.Reset(player.Pos.X, player.Pos.Z);
            ClearNearStart();
            SyncStopFor();
        }

        // main.js endMode: the mode is cleaned up, the cops go, and the player's car is taken out of the game.
        public void EndJoyride()
        {
            EndDrive();
        }

        void EndDrive()
        {
            if (mode != null)
            {
                mode.Cleanup();
                mode = null;
            }
            cops.Clear();
            cops.Enabled = false;
            cars.Clear();
            player = null;
            delayed.Clear();
            inputEnabled = true;
            SyncStopFor();
        }

        // One frame of main.js's update, up to the traffic (which the view moves on after this). gas, brake, left, right and handbrake
        // are the keys held this frame (DriveInput), and dt is the frame's time, which the view has already capped at 0.1 s.
        public void Frame(double dt, bool gas, bool brake, bool left, bool right, bool handbrake)
        {
            if (player == null) return;
            RunDelayed();
            steer = SteerSmoothing.FromKeys(steer, left, right, dt); // input.js ramps the steer whether or not the input is on
            bool on = inputEnabled;
            player.Steer = on ? -steer : 0;
            player.Throttle = on && gas ? 1 : 0;
            player.Brake = on && brake ? 1 : 0;
            player.Handbrake = on && handbrake;
            FillObstacles();
            mode.Update(dt);
            cops.Update(dt);
            Physics(dt);
            time += dt;
            SyncStopFor();
        }

        // main.js's events(dt), the last thing in its frame: the view calls this after the traffic, the townsfolk and the props have moved
        // on, as main.js does. The cars' events are taken here, and their sinking and wreck timers count down.
        public void Finish(double dt)
        {
            if (player == null) return;
            Events(dt);
            SyncStopFor();
        }

        // setTimeout: the callbacks whose time has come run between frames, in the order they were set.
        void RunDelayed()
        {
            for (int i = 0; i < delayed.Count; i++)
            {
                if (delayed[i].Due > time) continue;
                Action act = delayed[i].Do;
                delayed.RemoveAt(i);
                i--;
                act();
            }
        }

        // main.js's obstacles, computed at the start of the frame: the cars, then the traffic that is on the road.
        void FillObstacles()
        {
            obstacles.Clear();
            foreach (Car c in cars) obstacles.Add(c);
            foreach (TrafficCar t in traffic.Cars)
            {
                if (t.State != "off") obstacles.Add(t);
            }
        }

        // The cars as traffic and townsfolk see them, after this frame's physics.
        void SyncStopFor()
        {
            carDangers.Clear();
            for (int i = 0; i < cars.Count; i++)
            {
                Car c = cars[i];
                carDangers.Add(c);
                if (i == stopFor.Count) stopFor.Add(new Obstacle());
                var o = (Obstacle)stopFor[i];
                o.Pos = c.Pos;
                o.L = c.L;
                o.W = c.W;
            }
            if (stopFor.Count > cars.Count) stopFor.RemoveRange(cars.Count, stopFor.Count - cars.Count);
        }

        // main.js startMode's clearNearStart: no traffic parked on the starting grid.
        void ClearNearStart()
        {
            foreach (TrafficCar c in traffic.Cars)
            {
                if (c.State == "off") continue;
                double dx = c.Pos.X - player.Pos.X, dz = c.Pos.Z - player.Pos.Z;
                if (dx * dx + dz * dz < 40 * 40) c.State = "off";
            }
        }

        // main.js update's physics: the frame is cut into up to eight steps of at most 1/120 s. Each step moves the cars that are not
        // sinking or wrecked, and then collides them.
        void Physics(double dt)
        {
            int n = (int)Math.Max(1, Math.Min(8, Math.Ceiling(dt * 120 - 0.01)));
            double h = dt / n;
            for (int s = 0; s < n; s++)
            {
                for (int i = 0; i < cars.Count; i++)
                {
                    Car c = cars[i];
                    if (c.SinkT <= 0 && c.WreckT <= 0) c.Step(h);
                }
                Collide();
            }
        }

        // main.js collide(): the cars bump each other and the traffic, a bump over 2.5 is a crash, a car that bumps a traffic car over
        // the limit knocks it loose, and each car smashes the props it meets. The loose traffic smashes props too.
        void Collide()
        {
            for (int i = 0; i < cars.Count; i++)
            {
                for (int j = i + 1; j < cars.Count; j++)
                {
                    Car a = cars[i], b = cars[j];
                    if (a.WreckT > 0 || b.WreckT > 0) continue;
                    double J = Car.CollideCars(a, b);
                    if (J > 2.5) Crash(a, b, J);
                }
            }
            for (int i = 0; i < cars.Count; i++)
            {
                Car c = cars[i];
                if (c.WreckT > 0) continue;
                foreach (TrafficCar t in traffic.Cars)
                {
                    if (t.State == "off") continue;
                    double dx = t.Pos.X - c.Pos.X, dz = t.Pos.Z - c.Pos.Z;
                    if (dx * dx + dz * dz > 100) continue;
                    double J = CollideWithTraffic(c, t);
                    if (J > 0)
                    {
                        if (J / t.Mass > 2.2 || t.State != "drive")
                        {
                            string was = t.State;
                            traffic.Knock(t);
                            if (was == "drive" && mode != null) mode.OnKnock(c);
                        }
                        if (J > 2.5) Crash(c, t, J);
                    }
                }
                props.Collide(c, smashProp);
            }
            foreach (TrafficCar t in traffic.Cars)
            {
                if (t.State == "loose") props.Collide(t, smashProp);
            }
        }

        // main.js smash: the prop's scraps and stuffing, then the mode hears of the smash, with the car that did it (a traffic car
        // gives null, which the joyride ignores, as it ignores any car but the player's).
        void Smash(PropInstance prop, IPropHit hit, double speed)
        {
            smashEffect(prop, speed);
            if (mode != null) mode.OnSmash(prop, hit as Car);
        }

        // vehicles.js's collideCars for a car and a traffic car: the closest pair of circles that overlap is pushed apart in proportion to
        // the masses, and the two bounce along the normal. Returns the impulse, or 0 if they did not meet or were already parting.
        double CollideWithTraffic(Car a, TrafficCar b)
        {
            double[] ca = a.Circles(), cb = b.Circles();
            double rs = a.R + b.R;
            bool meet = false;
            double bestD2 = 0, bestDx = 0, bestDz = 0, bpx = 0, bpz = 0, bqx = 0, bqz = 0;
            for (int i = 0; i + 1 < ca.Length; i += 2)
            {
                for (int j = 0; j + 1 < cb.Length; j += 2)
                {
                    double dx = ca[i] - cb[j], dz = ca[i + 1] - cb[j + 1], d2 = dx * dx + dz * dz;
                    if (d2 < rs * rs && (!meet || d2 < bestD2))
                    {
                        meet = true;
                        bestD2 = d2;
                        bestDx = dx;
                        bestDz = dz;
                        bpx = ca[i];
                        bpz = ca[i + 1];
                        bqx = cb[j];
                        bqz = cb[j + 1];
                    }
                }
            }
            if (!meet) return 0;
            if (Math.Abs(a.Pos.Y - b.Pos.Y) > 1.6) return 0;
            double d = Math.Sqrt(bestD2);
            if (d == 0 || double.IsNaN(d)) d = 0.01; // JavaScript's `Math.sqrt(d2) || 0.01`
            double nx = bestDx / d, nz = bestDz / d, pen = rs - d;
            double ia = 1 / a.Mass, ib = 1 / b.Mass, it = ia + ib;
            a.Pos.X += nx * pen * (ia / it);
            a.Pos.Z += nz * pen * (ia / it);
            b.Pos.X -= nx * pen * (ib / it);
            b.Pos.Z -= nz * pen * (ib / it);
            double vn = (a.Vel.X - b.Vel.X) * nx + (a.Vel.Z - b.Vel.Z) * nz;
            if (vn >= 0) return 0;
            double e = 0.45;
            double J = (-(1 + e) * vn) / it;
            a.Vel.X += nx * J * ia;
            a.Vel.Z += nz * J * ia;
            b.Vel.X -= nx * J * ib;
            b.Vel.Z -= nz * J * ib;
            double cpx = (bpx + bqx) / 2, cpz = (bpz + bqz) / 2;
            a.YawRate += ((cpz - a.Pos.Z) * nx - (cpx - a.Pos.X) * nz) * J * ia * 0.05;
            b.YawRate -= ((cpz - b.Pos.Z) * nx - (cpx - b.Pos.X) * nz) * J * ib * 0.05;
            a.SquashV -= J * ia * 0.2;
            b.SquashV -= J * ib * 0.2;
            return J;
        }

        // main.js crash between two cars: the dust, then the knock each car takes.
        void Crash(Car a, Car b, double J)
        {
            Dust((a.Pos.X + b.Pos.X) / 2, (a.Pos.Y + b.Pos.Y) / 2 + 1, (a.Pos.Z + b.Pos.Z) / 2, J);
            double share = Share(a.Pos, a.Vel, a.Mass, b.Pos, b.Vel, b.Mass, J);
            TakeCrashKnock(a, b, true, share, J);
            TakeCrashKnock(b, a, true, 1 - share, J);
        }

        // main.js crash between a car and a traffic car: traffic does not take hits, so only the car does.
        void Crash(Car c, TrafficCar t, double J)
        {
            Dust((c.Pos.X + t.Pos.X) / 2, (c.Pos.Y + t.Pos.Y) / 2 + 1, (c.Pos.Z + t.Pos.Z) / 2, J);
            double share = Share(c.Pos, c.Vel, c.Mass, t.Pos, t.Vel, t.Mass, J);
            TakeCrashKnock(c, null, false, share, J);
        }

        void Dust(double x, double y, double z, double J)
        {
            if (J > 5) view.Stuffing(x, y, z, Math.Min(10, Math.Floor(J / 2 + 0.5)), 0.7);
        }

        // The share of a crash's knock that falls on the first car: whoever drove into the other takes the larger share.
        static double Share(Vec3 ap, Vec3 av, double am, Vec3 bp, Vec3 bv, double bm, double J)
        {
            double nx = ap.X - bp.X, nz = ap.Z - bp.Z;
            double nl = Mathx.Hypot2(nx, nz);
            if (nl == 0 || double.IsNaN(nl)) nl = 1; // JavaScript's `Math.hypot(nx, nz) || 1`
            double inA = Math.Max(0, J / am - (av.X * nx + av.Z * nz) / nl);
            double inB = Math.Max(0, J / bm + (bv.X * nx + bv.Z * nz) / nl);
            return inA + inB > 0.5 ? inA / (inA + inB) : 0.5;
        }

        // The knock one car takes in a crash. other is the car it hit, or null for traffic; a car that hits traffic takes the knock a
        // little lighter, and the player a little lighter still.
        void TakeCrashKnock(Car c, Car other, bool otherTakesHits, double share, double J)
        {
            c.LastHitBy = other;
            c.LastHitAt = time;
            double mul = (1.1 - 0.2 * share) * (otherTakesHits ? 1 : 0.6) * (c == player ? 0.7 : 1);
            c.TakeHit(J / c.Mass, mul);
        }

        // main.js events(dt), and the countdowns after it, for every car on the streets. A car's events list can grow while its events
        // are taken (a hit can split a seam, or wreck the car), so it is read by index, as the browser's for-of reads it.
        void Events(double dt)
        {
            Car[] list = cars.ToArray();
            foreach (Car c in list)
            {
                bool me = c == player;
                for (int k = 0; k < c.Events.Count; k++)
                {
                    CarEvent e = c.Events[k];
                    if (e.T == "hit")
                    {
                        c.TakeHit(e.S);
                        if (e.S > 6) view.Stuffing(e.X, c.Pos.Y + 1, e.Z, Math.Min(8, Math.Floor(e.S / 3 + 0.5)), 0.6);
                    }
                    else if (e.T == "land")
                    {
                        if (e.S > 15) c.TakeHit(Damage.Min + (e.S - 15) * 1.5);
                        if (e.S > 6) view.Stuffing(c.Pos.X, c.Pos.Y + 0.3, c.Pos.Z, 6, 0.6);
                        if (me && mode != null) mode.OnLand(c, e.Air);
                    }
                    else if (e.T == "wreck")
                    {
                        Wrecked(c, me);
                    }
                    else if (e.T == "splash")
                    {
                        if (c.SinkT <= 0)
                        {
                            c.SinkT = SinkTime;
                            if (me) view.Big("Splash!", "bad");
                        }
                    }
                }
                c.Events.Clear();

                if (c.SinkT > 0)
                {
                    c.SinkT -= dt;
                    c.Pos.Y -= dt * 1.5;
                    c.Vel.Set(0, 0, 0);
                    if (c.SinkT <= 0)
                    {
                        c.SinkT = 0;
                        if (me)
                        {
                            c.Respawn();
                            view.ResetChase(c);
                            view.Stuffing(c.Pos.X, c.Pos.Y + 1, c.Pos.Z, 10, 0.6);
                        }
                        else if (IsCop(c)) RemoveCop(c);
                        else c.Respawn();
                    }
                }
                if (c.WreckT > 0)
                {
                    c.WreckT -= dt;
                    c.Vel.Set(0, 0, 0);
                    if (c.WreckT <= 0) Unwreck(c, me);
                }
            }
        }

        // main.js wrecked: a car that took one knock too many bursts into stuffing (the view hides it while its wreck timer runs). The
        // player is told, and the wreck is credited to whoever last knocked the car about, if that was only a moment ago.
        void Wrecked(Car c, bool me)
        {
            view.Stuffing(c.Pos.X, c.Pos.Y + 1, c.Pos.Z, 34, 1.5);
            if (me) view.Big("Wrecked!", "bad");
            Car by = c.LastHitBy != null && time - c.LastHitAt < LastHitWindow ? c.LastHitBy : null;
            bool told = mode != null && mode.OnWreck(c, by);
            if (!me && !told && player != null && by == player)
                view.Popup(IsCop(c) ? "COP WRECKED!" : "WRECKED THEM!", "#ff8a3d");
        }

        // main.js unwreck: a cop's cruiser is taken away, and the player's car is mended and put back at its last safe spot.
        void Unwreck(Car c, bool me)
        {
            c.WreckT = 0;
            if (IsCop(c))
            {
                RemoveCop(c);
                return;
            }
            c.Repair();
            c.Respawn();
            if (me) view.ResetChase(c);
            view.Stuffing(c.Pos.X, c.Pos.Y + 1, c.Pos.Z, 12, 0.7);
        }

        void RemoveCop(Car car)
        {
            cops.List.RemoveAll(k => k.Car == car);
            cars.Remove(car);
        }

        // IJoyrideGame

        public TownLayout Town { get { return town; } }
        public IGameStore Store { get { return store; } }

        public double JoyrideBest
        {
            get { return store.GetBest(BestKey) ?? 0; }
            set { store.SetBest(BestKey, value); }
        }

        // The golden buttons found, kept as one flag each in the store (the store has no list of numbers).
        public int[] JoyrideButtons
        {
            get
            {
                var found = new List<int>();
                for (int i = 0; i < JoyrideMode.ButtonCount; i++)
                {
                    if (store.GetFlag(ButtonKey(i))) found.Add(i);
                }
                return found.ToArray();
            }
            set
            {
                var got = new HashSet<int>(value ?? new int[0]);
                for (int i = 0; i < JoyrideMode.ButtonCount; i++) store.SetFlag(ButtonKey(i), got.Contains(i));
            }
        }

        static string ButtonKey(int i)
        {
            return "joyride.button." + i;
        }

        public bool CopsEnabled
        {
            get { return cops.Enabled; }
            set { cops.Enabled = value; }
        }

        public void CopsAddHeat(double heat) { cops.AddHeat(heat); }
        public int CopsLevel() { return cops.Level(); }
        public void CopsClear() { cops.Clear(); }
        public bool IsCop(Car car) { return cops.List.Exists(k => k.Car == car); }

        public IEnumerable<Car> CopCars()
        {
            foreach (Cops.Chaser k in cops.List) yield return k.Car;
        }

        public void SetInputEnabled(bool on) { inputEnabled = on; }
        public void ResetChase(Car car) { view.ResetChase(car); }
        public void Big(string text, string kind) { view.Big(text, kind); }
        public void Popup(string text, string colour) { view.Popup(text, colour); }
        public void Toast(string text) { view.Toast(text); }

        public void Later(double seconds, Action action)
        {
            delayed.Add(new Delayed { Due = time + seconds, Do = action });
        }

        public void Sparkle(double x, double y, double z, int n, string colour) { view.Sparkle(x, y, z, n, colour); }
        public void Coin() { view.Coin(); }
        public void ShowButtons(IList<JoyButton> buttons, double seconds) { view.ShowButtons(buttons, seconds); }
        public void HideMarks() { view.HideMarks(); }

        // ICopsHost

        public Nav Nav { get { return nav; } }
        public IList<IDanger> Obstacles { get { return obstacles; } }

        public bool InView(double x, double y, double z)
        {
            return traffic.InView(x, y, z);
        }

        // main.js addCar('police', ...): a new cruiser, kept among the cars (the cops place it).
        public Car AddPolice()
        {
            var car = new Car("police", CarSpec.Stock("police"), RoofHeight, random);
            car.Bind(town, builder);
            cars.Add(car);
            return car;
        }

        public void RemoveCar(Car car)
        {
            cars.Remove(car);
        }

        public void Stuffing(double x, double y, double z, double count, double size)
        {
            view.Stuffing(x, y, z, count, size);
        }

        // main.js's onBusted, or onEscaped with the level the chase reached.
        public void ChaseEnded(bool escaped, double level)
        {
            if (mode == null) return;
            if (escaped) mode.OnEscaped((int)Math.Floor(level));
            else mode.OnBusted();
        }
    }
}
