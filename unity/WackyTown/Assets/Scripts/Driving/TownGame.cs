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
        void Bump(double s);                  // the town's chase camera shakes (main.js chase.bump)
        void Stuffing(double x, double y, double z, double count, double size);
        void Stuffing(double x, double y, double z, double count, double size, string colour);
        void Splash(double x, double y, double z, double count, double power);
        void Wreck(Car car);                  // a wrecked car's scraps: its own colour, and its wheels
        void BlastRing(double x, double y, double z);
        void ShovePeople(double x, double z, double r, IDanger src);
        void ShowResults(RaceResult result);  // the town race's results screen (ui.js results)
        ITownSound Sounds { get; }            // the joyride's sounds (audio.js): null where there are none, as in the checks
    }

    // The town's game on the streets, as main.js runs it for the joyride: the player's car and the cops' cruisers, with their physics,
    // their collisions and their events. Frame runs one frame in main.js's order. First the steering from the keys, the obstacles, the
    // mode and the cops. Then the physics in up to eight steps of at most 1/120 s, each of which steps the cars and then collides them
    // with the traffic, the props and each other. The view moves the traffic on after this (with StopFor as the cars it keeps away
    // from), and then the cars' events are taken: hits, landings, wrecks and splashes, and the sinking and wreck timers count down.
    //
    // The sounds go to the view's ITownSound, and are skipped where the view has none (the checks). The particles of the events go to the
    // view, which draws them with its own random numbers, so the game's stay the same.
    public sealed class TownGame : IJoyrideGame, ICopsHost, ITownRaceGame
    {
        // the car the player drives (main.js's settings.car): set by the front end before a drive starts; the joyride and the races use it
        public string PlayerType = "jumper";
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
        TownRace race;
        double steer;
        bool inputEnabled = true;
        double time;
        double focusX = -30, focusZ = -30; // main.js's focus, where the sounds are heard from: the player's car, once it has driven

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

        // main.js's distance to the focus, which the sounds are heard from. The focus is the player's car while it drives, and where it was
        // last after that.
        public double DistanceToFocus(double x, double z)
        {
            return Mathx.Hypot2(x - focusX, z - focusZ);
        }

        // main.js's near: how close a car is to the focus, 1 at the focus and 0 from 70 m out.
        double Near(Car c)
        {
            return Mathx.Clamp(1 - DistanceToFocus(c.Pos.X, c.Pos.Z) / 70, 0, 1);
        }

        // main.js's focus.copy(P.pos): the focus follows the player's car, once a frame after its physics and before the traffic and the
        // townsfolk, and at the start of a drive.
        void FollowPlayer()
        {
            if (player == null) return;
            focusX = player.Pos.X;
            focusZ = player.Pos.Z;
        }

        // main.js events, the townsfolk: a townsperson bonked within 45 m of the focus. The mode hears of it, with the car that did it (a
        // traffic car gives null, which the joyride ignores), and whether the bonk came from a Sprinkle Blast, which gives less heat.
        public void Bonked(IDanger car, bool blast)
        {
            if (mode != null) mode.OnBonk(blast, car as Car);
        }
        public TownRace Race { get { return race; } }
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
            player = new Car(PlayerType, Garage.Tuned(PlayerType, Garage.Levels(store, PlayerType)), RoofHeight, random);
            player.Bind(town, builder);
            cars.Add(player);
            inputEnabled = true;
            mode = new JoyrideMode(this);
            mode.Start();
            FollowPlayer();
            traffic.Reset(player.Pos.X, player.Pos.Z);
            ClearNearStart();
            SyncStopFor();
        }

        // main.js endMode: the mode is cleaned up, the cops go, and the player's car is taken out of the game.
        public void EndJoyride()
        {
            EndDrive();
        }

        // modes.js RaceMode.make and main.js startMode for a town race: the player's car with its garage upgrades, then the race's start (the
        // grid, the rivals, and the input off until GO). After that the traffic is reset round the car, and the cars near the grid are
        // cleared, as they are for the joyride.
        public void StartRace(TownCourse course, RaceKind kind)
        {
            EndDrive();
            player = new Car(PlayerType, Garage.Tuned(PlayerType, Garage.Levels(store, PlayerType)), RoofHeight, random);
            player.Bind(town, builder);
            cars.Add(player);
            inputEnabled = true;
            race = new TownRace(course, kind, player, town, nav, obstacles, this, store);
            race.Start();
            traffic.PassClosed = course.PassDirection != 0;
            FollowPlayer();
            traffic.Reset(player.Pos.X, player.Pos.Z);
            ClearNearStart();
            SyncStopFor();
        }

        // main.js unstickPlayer, for the town: the player's car goes back to the nearest junction, turned to its first road, and the chase camera
        // is reset behind it. The puffs of stuffing mark the spot, as they do in the game.
        public void Unstick()
        {
            if (player == null) return;
            if (race != null && race.Course.PassDirection != 0)
            {
                race.RecoverPass(race.Racers[0]);
                view.ResetChase(player);
                return;
            }
            TownNode n = town.NearestNode(player.Pos.X, player.Pos.Z);
            TownNode nb = n.Adj[0];
            player.Place(n.X, n.Z, Math.Atan2(nb.X - n.X, nb.Z - n.Z));
            view.ResetChase(player);
            view.Stuffing(n.X, 1, n.Z, 12, 1);
        }

        // main.js endMode: the mode and the race are cleaned up, and the player's car is taken out of the game.
        public void EndDrive()
        {
            if (mode != null)
            {
                mode.Cleanup();
                mode = null;
            }
            if (race != null)
            {
                traffic.PassClosed = false;
                race.Cleanup();
                race = null;
                view.HideMarks();
            }
            cops.Clear();
            cops.Enabled = false;
            cars.Clear();
            player = null;
            delayed.Clear();
            inputEnabled = true;
            SyncStopFor();
        }

        // The keys alone, as booleans: a key held is a full throttle or brake.
        public void Frame(double dt, bool gas, bool brake, bool left, bool right, bool handbrake)
        {
            Frame(dt, gas ? 1 : 0, brake ? 1 : 0, left, right, 0, handbrake);
        }

        // One frame of main.js's update, up to the traffic (which the view moves on after this). gas and brake are 0 to 1 (a key is 1, a
        // gamepad trigger is its value), left, right and handbrake are the keys held this frame, and padSteer is the gamepad's stick past its
        // dead zone (0 when there is none). dt is the frame's time, which the view has already capped at 0.1 s.
        public void Frame(double dt, double gas, double brake, bool left, bool right, double padSteer, bool handbrake)
        {
            if (player == null) return;
            RunDelayed();
            steer = SteerSmoothing.FromInput(steer, left, right, padSteer, dt); // input.js ramps the steer whether or not the input is on
            bool on = inputEnabled;
            player.Steer = on ? -steer : 0;
            player.Throttle = on ? gas : 0;
            player.Brake = on ? brake : 0;
            player.Handbrake = on && handbrake;
            FillObstacles();
            if (mode != null) mode.Update(dt);
            if (race != null) race.Update(dt);
            cops.Update(dt);
            Physics(dt);
            time += dt;
            FollowPlayer();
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
        // The portable simulation remains available for the offline tools.
        public Action<double> VehicleStep;
        public void VehicleImpact(Car a, Car b, double impulse) => Crash(a, b, impulse);

        void Physics(double dt)
        {
            int n = (int)Math.Max(1, Math.Min(12, Math.Ceiling(dt * 120 - 0.01)));
            double h = dt / n;
            for (int s = 0; s < n; s++)
            {
                if (VehicleStep != null) VehicleStep(h);
                else for (int i = 0; i < cars.Count; i++)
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
            if (VehicleStep == null) for (int i = 0; i < cars.Count; i++)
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
            // knocked-loose traffic bowls into the other traffic and the street furniture too (the end of main.js collide): each loose car
            // bumps the others in its reach, knocks over the ones it bumps hard enough, then smashes the props it meets
            foreach (TrafficCar t in traffic.Cars)
            {
                if (t.State != "loose") continue;
                foreach (TrafficCar o in traffic.Cars)
                {
                    if (o == t || o.State == "off") continue;
                    double dx = o.Pos.X - t.Pos.X, dz = o.Pos.Z - t.Pos.Z;
                    if (dx * dx + dz * dz > 100) continue;
                    double J = CollideTraffic(t, o);
                    if (J / o.Mass > 2.2) traffic.Knock(o);
                    if (J > 3) CrashTraffic(t, o, J);
                }
                props.Collide(t, smashProp);
            }
        }

        // main.js smash: the prop's scraps and stuffing, then the mode hears of the smash, with the car that did it (a traffic car
        // gives null, which the joyride ignores, as it ignores any car but the player's).
        void Smash(PropInstance prop, IPropHit hit, double speed)
        {
            smashEffect(prop, speed);
            if (DistanceToFocus(prop.X, prop.Z) < 70) view.Sounds?.Smash(prop.Def.Mass > 0.4);
            if (mode != null) mode.OnSmash(prop, hit as Car);
            if (player != null && ReferenceEquals(hit, player)) view.Bump(0.12);
        }

        // main.js's 'ability' action (the Q or N key): the player's special goes off if it can, while the game runs and the input is on.
        // The click that main.js makes when a special cannot go off is not ported.
        public void PressAbility()
        {
            if (player == null || !inputEnabled) return;
            player.UseAbility();
        }

        // main.js abilityFx: what a special does on the streets. A jump puffs its stuffing and bumps the camera, a nitro bumps it and pops up
        // its word for the player, and a super grip sparkles and pops up its word. The Sprinkle Blast shoves everything near it, harder
        // the fuller the special was.
        void AbilityFx(Car c, CarEvent e, bool me)
        {
            double d = DistanceToFocus(c.Pos.X, c.Pos.Z);
            if (me || d < 70) view.Sounds?.Ability(e.Kind, me ? 1 : Mathx.Clamp(1 - d / 70, 0.1, 1));
            if (e.Kind == "jump")
            {
                view.Stuffing(c.Pos.X, c.Pos.Y + 0.3, c.Pos.Z, 8, 0.7, "#e8e4dc");
                if (me) view.Bump(0.15);
            }
            else if (e.Kind == "nitro")
            {
                if (me)
                {
                    view.Bump(0.2);
                    view.Popup("NITRO!", "#ff8a3d");
                }
            }
            else if (e.Kind == "grip")
            {
                view.Sparkle(c.Pos.X, c.Pos.Y + 1, c.Pos.Z, 16, "#90be6d");
                if (me) view.Popup("SUPER GRIP!", "#90be6d");
            }
            else if (e.Kind == "shock")
            {
                double p = Math.Max(e.P, 0.3);
                Blast(c, 17 * e.K * p, 24 * e.K * p);
            }
        }

        // main.js blast(src, r, power), the Sprinkle Blast: everything within r of the car is shoved away from it, harder the nearer it is.
        // The cars, the traffic, the props and the townsfolk are shoved here, and the ring of stars is the view's. The player's blast bumps
        // the chase camera.
        void Blast(Car src, double r, double power)
        {
            double x = src.Pos.X, z = src.Pos.Z;
            view.BlastRing(x, src.Pos.Y + 0.8, z);
            view.Stuffing(x, src.Pos.Y + 1, z, 16, 1.4);
            if (src == player) view.Bump(0.5);
            for (int i = 0; i < cars.Count; i++)
            {
                Car c = cars[i];
                if (c == src || c.SinkT > 0 || c.WreckT > 0) continue;
                double ux, uz;
                double f = BlastShove(x, z, r, power, c.Pos.X, c.Pos.Z, c.Mass, out ux, out uz);
                if (f < 0) continue;
                c.Vel.X += ux * f;
                c.Vel.Z += uz * f;
                c.YawRate += (random() - 0.5) * f * 0.5;
                if (f > 0)
                {
                    c.OnGround = false;
                    c.Vy = Math.Min(9, 2 + f * 0.3);
                    c.Air = 0;
                    c.LastHitBy = src;
                    c.LastHitAt = time;
                    c.TakeHit(f * 0.9, 0.8);
                }
            }
            for (int i = 0; i < traffic.Cars.Count; i++)
            {
                TrafficCar t = traffic.Cars[i];
                if (t.State == "off") continue;
                string was = t.State;
                double ux, uz;
                double f = BlastShove(x, z, r, power, t.Pos.X, t.Pos.Z, t.Mass, out ux, out uz);
                if (f < 0) continue;
                t.Vel.X += ux * f;
                t.Vel.Z += uz * f;
                t.YawRate += (random() - 0.5) * f * 0.5;
                if (f > 0)
                {
                    traffic.Knock(t);
                    if (was == "drive" && mode != null) mode.OnKnock(src);
                }
            }
            var near = new List<PropInstance>();
            props.Near(x - r, z - r, x + r, z + r, near);
            foreach (PropInstance p in near)
            {
                if (p.State != 0) continue;
                double dx = p.X - x, dz = p.Z - z, d = Mathx.Hypot2(dx, dz);
                if (d > r) continue;
                double unit = d == 0 ? 1 : d; // main.js's (d || 1)
                double v = power * (1 - d / r) * 0.8 + 6;
                props.Launch(p, new BlastHit((dx / unit) * v, (dz / unit) * v), v);
                Smash(p, src, v);
            }
            view.ShovePeople(x, z, r, src);
        }

        // main.js push(o, mass), for a thing at (ox, oz): the shove the blast at (x, z) gives it. The shove falls to nothing at the edge of the
        // blast, and the mass cuts it. It returns -1 if the thing is out of reach or right at the middle; otherwise the shove, with (ux, uz) the
        // way it goes, away from the blast.
        static double BlastShove(double x, double z, double r, double power, double ox, double oz, double mass, out double ux, out double uz)
        {
            double dx = ox - x, dz = oz - z, d = Mathx.Hypot2(dx, dz);
            ux = 0;
            uz = 0;
            if (d > r || d < 0.01) return -1;
            ux = dx / d;
            uz = dz / d;
            return power * (1 - d / r) / Math.Max(0.6, mass);
        }

        // The shove a Sprinkle Blast gives a prop: main.js's plain object, with the velocity it flies with and a mass of 99. It is not a car, so
        // slowing a car and squashing it do nothing here.
        sealed class BlastHit : IPropHit
        {
            readonly double velX, velZ;

            public BlastHit(double velX, double velZ)
            {
                this.velX = velX;
                this.velZ = velZ;
            }

            public double Radius { get { return 0; } }
            public double Mass { get { return 99; } }
            public double Height { get { return 0; } }
            public double VelX { get { return velX; } }
            public double VelZ { get { return velZ; } }
            public double[] Circles() { return new double[0]; }
            public void Nudge(double dx, double dz) { }
            public void Slow(double factor) { }
            public void AddSquash(double dv) { }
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
            bool me = a == player || b == player;
            double d = DistanceToFocus((a.Pos.X + b.Pos.X) / 2, (a.Pos.Z + b.Pos.Z) / 2);
            if (d < 80) view.Sounds?.Hit(me ? player.Type : a.Type, J * (me ? 1 : 0.6) * Mathx.Clamp(1 - d / 80, 0.2, 1));
            Dust((a.Pos.X + b.Pos.X) / 2, (a.Pos.Y + b.Pos.Y) / 2 + 1, (a.Pos.Z + b.Pos.Z) / 2, J);
            if (me) view.Bump(Mathx.Clamp(J / 30, 0, 0.6));
            double share = Share(a.Pos, a.Vel, a.Mass, b.Pos, b.Vel, b.Mass, J);
            TakeCrashKnock(a, b, true, share, J);
            TakeCrashKnock(b, a, true, 1 - share, J);
        }

        // vehicles.js collideCars for two traffic cars, as the loose ones bowl into the rest: the bump of CollideWithTraffic with both
        // bodies pushed apart in proportion to their masses and bounced along the normal. Returns the impulse, 0 if they did not meet.
        double CollideTraffic(TrafficCar a, TrafficCar b)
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

        // main.js crash between two traffic cars: neither takes a hit, so only the dust is made, and the hit's sound, in the default voice (a
        // traffic car has no type, as in main.js).
        void CrashTraffic(TrafficCar a, TrafficCar b, double J)
        {
            double d = DistanceToFocus((a.Pos.X + b.Pos.X) / 2, (a.Pos.Z + b.Pos.Z) / 2);
            if (d < 80) view.Sounds?.Hit(null, J * 0.6 * Mathx.Clamp(1 - d / 80, 0.2, 1));
            Dust((a.Pos.X + b.Pos.X) / 2, (a.Pos.Y + b.Pos.Y) / 2 + 1, (a.Pos.Z + b.Pos.Z) / 2, J);
        }

        // main.js crash between a car and a traffic car: traffic does not take hits, so only the car does.
        void Crash(Car c, TrafficCar t, double J)
        {
            bool me = c == player;
            double d = DistanceToFocus((c.Pos.X + t.Pos.X) / 2, (c.Pos.Z + t.Pos.Z) / 2);
            if (d < 80) view.Sounds?.Hit(me ? player.Type : c.Type, J * (me ? 1 : 0.6) * Mathx.Clamp(1 - d / 80, 0.2, 1));
            Dust((c.Pos.X + t.Pos.X) / 2, (c.Pos.Y + t.Pos.Y) / 2 + 1, (c.Pos.Z + t.Pos.Z) / 2, J);
            if (me) view.Bump(Mathx.Clamp(J / 30, 0, 0.6));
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
                double near = Near(c);
                for (int k = 0; k < c.Events.Count; k++)
                {
                    CarEvent e = c.Events[k];
                    if (e.T == "hit")
                    {
                        if (me || near > 0) view.Sounds?.Hit(c.Type, e.S * (me ? 1 : near * 0.6));
                        c.TakeHit(e.S);
                        if (e.S > 6) view.Stuffing(e.X, c.Pos.Y + 1, e.Z, Math.Min(8, Math.Floor(e.S / 3 + 0.5)), 0.6);
                        if (me) view.Bump(Mathx.Clamp(e.S / 35, 0, 0.5));
                    }
                    else if (e.T == "land")
                    {
                        if (e.S > 4 && (me || near > 0)) view.Sounds?.Land(c.Type, e.S * (me ? 1 : near));
                        if (e.S > 15) c.TakeHit(Damage.Min + (e.S - 15) * 1.5);
                        if (e.S > 6) view.Stuffing(c.Pos.X, c.Pos.Y + 0.3, c.Pos.Z, 6, 0.6, "#e8e4dc");
                        if (me) view.Bump(Mathx.Clamp(e.S / 40, 0, 0.4));
                        if (me && mode != null) mode.OnLand(c, e.Air);
                    }
                    else if (e.T == "rip")
                    {
                        if (me || near > 0) view.Sounds?.Rip(me ? 1 : near);
                        view.Stuffing(c.Pos.X, c.Pos.Y + 1, c.Pos.Z, 6, 0.5); // a seam splits: stuffing puffs out
                    }
                    else if (e.T == "wreck")
                    {
                        Wrecked(c, me, near);
                    }
                    else if (e.T == "ability")
                    {
                        AbilityFx(c, e, me);
                    }
                    else if (e.T == "splash")
                    {
                        if (e.Small)
                        {
                            view.Splash(c.Pos.X, c.Pos.Y + .08, c.Pos.Z, 3, .3);
                            continue;
                        }
                        if (c.SinkT <= 0)
                        {
                            c.SinkT = SinkTime;
                            view.Splash(c.Pos.X, -1.3, c.Pos.Z, 30, 1.2);
                            if (me || near > 0) view.Sounds?.Splash();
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

        // main.js wrecked: a car that took one knock too many bursts into stuffing and scraps (the view hides it while its wreck timer runs). The
        // player is told, and the wreck is credited to whoever last knocked the car about, if that was only a moment ago.
        void Wrecked(Car c, bool me, double near)
        {
            view.Stuffing(c.Pos.X, c.Pos.Y + 1, c.Pos.Z, 34, 1.5);
            view.Wreck(c);
            if (me || near > 0) view.Sounds?.Wreck(me ? 1 : near);
            if (me)
            {
                view.Big("Wrecked!", "bad");
                view.Bump(0.8);
            }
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
            // modes.js unwreck: a rival in a race is unstuck where it is, and every other car goes back to its last safe spot
            TownRacer racer = race != null ? race.Racers.Find(r => r.Car == c) : null;
            if (racer != null && race.Course.PassDirection != 0) race.RecoverPass(racer);
            else if (!me && racer != null && racer.Driver != null) racer.Driver.Unstick();
            else c.Respawn();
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
        public ITownSound Sounds { get { return view.Sounds; } }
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

        // modes.js addCar for a rival: a car of that type, with its garage upgrades, kept among the cars and seen by the traffic.
        public Car AddCar(string type, CarSpec spec)
        {
            var car = new Car(type, spec, RoofHeight, random);
            car.Bind(town, builder);
            cars.Add(car);
            SyncStopFor();
            return car;
        }

        public void ShowResults(RaceResult result)
        {
            view.ShowResults(result);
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
