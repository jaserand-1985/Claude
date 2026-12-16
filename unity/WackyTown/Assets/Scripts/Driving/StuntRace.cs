using System;
using System.Collections.Generic;
using System.Linq;
using WackyTown.Tracks;

namespace WackyTown.Driving
{
    // The race and the clock on a stunt track: the rules of modes.js (RaceMode and StuntRace). A checkpoint race puts the
    // player against three rivals, and Beat the Clock has the player alone. Each car rides the track with a TrackRider, and
    // a rival is steered by a TrackDriver. A car that falls off goes back to its last checkpoint.
    //
    // Step runs one fixed step in the order main.js runs a frame: the player's keys, the race's rules (with the rivals'
    // drivers), the stunt track's own step, the cars, then the bumps between them. Nothing here touches Unity. The
    // controller calls Advance once a frame, then reads Events, PlayerCarEvents, Racers and Result.
    public sealed class StuntRace
    {
        public const double FixedStep = 1.0 / 60.0; // the step the physics runs at (TrackCar.FixedStep)
        public const double StartS = 34;            // s0: the front of the starting grid, in metres along the track
        public const double CountdownFrom = 3.6;    // seconds of countdown before GO

        public readonly TrackPath Track;
        public readonly StuntCourse Course;
        public readonly RaceKind Kind;
        public readonly List<RaceRacer> Racers = new List<RaceRacer>();        // the player first, then the rivals
        public readonly List<double> Gates = new List<double>();               // the checkpoints along the track, then the finish
        public readonly List<RaceEvent> Events = new List<RaceEvent>();        // what happened in the last frame
        public readonly List<CarEvent> PlayerCarEvents = new List<CarEvent>(); // the player's car events in the last frame
        public readonly List<RaceCarEvent> RivalCarEvents = new List<RaceCarEvent>(); // the rivals' car events in the last frame, each with its car's place
        public RaceResult Result;                                              // set once, when the results are due

        readonly IGameStore store;
        double accumulator;
        double count = CountdownFrom;
        int lastCount = 4;
        bool started, over, failed, shown, inputOn;
        int finished;
        double t, endT;
        RaceInput input;

        // The player's car is tuned by the garage. The rivals' cars take the player's Engine, Acceleration and Handling, but
        // no Special. random: the source of the wobble phases and the rivals' special delays.
        public StuntRace(TrackPath track, StuntCourse course, RaceKind kind, string playerType,
                         double roofHeight, Func<double> random, IGameStore store)
        {
            Track = track;
            Course = course;
            Kind = kind;
            this.store = store;
            Gates.AddRange(track.Checkpoints);
            Gates.Add(track.Finish);

            // setup(): the player on the grid (in the race's third slot, or four metres back for the clock)
            UpgradeLevels playerLevels = Garage.Levels(store, playerType);
            var player = new Car(playerType, Garage.Tuned(playerType, playerLevels), roofHeight, random);
            TrackRider playerRider = kind == RaceKind.Race ? Put(player, StartS - 9, 2.9) : Put(player, StartS - 4, 0);
            Racers.Add(new RaceRacer { Car = player, Rider = playerRider, Name = "You", Me = true });
            if (kind != RaceKind.Race) return;

            // the rivals: each has its own slot, skill, lane and pace, and they drive with the player's upgrades (rivalLevels).
            string[] types = RivalTypes(playerType);
            double[] skills = { 0.93, 0.97, 0.9 };
            double[] bases = { 0.92, 0.95, 0.9 };
            double[] lanes = { -2.2, 0.4, 2.6 };
            double[] slotS = { StartS, StartS, StartS - 9 };
            double[] slotD = { 2.9, -2.9, -2.9 };
            for (int k = 0; k < Math.Min(types.Length, 3); k++)
            {
                var car = new Car(types[k], Garage.Tuned(types[k], Garage.RivalLevels(playerLevels)), roofHeight, random);
                TrackRider rider = Put(car, slotS[k], slotD[k]);
                var driver = new TrackDriver(car, rider, skills[k], lanes[k], random);
                Racers.Add(new RaceRacer { Car = car, Rider = rider, Driver = driver, Name = RivalName(types[k]), Base = bases[k] });
            }
        }

        public RaceRacer Player { get { return Racers[0]; } }
        public bool Started { get { return started; } }
        public bool Over { get { return over; } }
        public bool Failed { get { return failed; } }
        public bool InputOn { get { return inputOn; } }
        // The keys drive the player's car (main.js's input.enabled): from GO until the player finishes, and not once the results show.
        public bool KeysOn { get { return inputOn && !shown; } }

        // seconds since GO, stopped once the race is over
        public double Time { get { return t; } }

        // the clock's seconds left (null for a race)
        public double? TimeLeft { get { return Kind == RaceKind.Clock ? Math.Max(0, Course.Clock - t) : (double?)null; } }

        // modes.js hud() on a stunt track, as TownRace.Hud gives it for a town race: the place, the next checkpoint (the finish is the last
        // gate), the time or the clock's time left, and whether the countdown is still running.
        public RaceHud Hud()
        {
            RaceRacer me = Racers[0];
            return new RaceHud
            {
                Kind = Kind,
                Pos = me.Pos > 0 ? me.Pos : Racers.Count,
                Of = Racers.Count,
                Cp = Math.Min(me.Cp + (me.Done ? 0 : 1), Gates.Count),
                Cps = Gates.Count,
                T = t,
                Left = Kind == RaceKind.Clock ? (double?)Math.Max(0, Course.Clock - t) : null,
                Counting = !started,
            };
        }

        // The gate at a distance along the track, as modes.js gateAt makes it: the point on the road, turned to the road's direction.
        public TownCheckpoint GateAt(double s)
        {
            FrameInfo f = TrackBuilder.FrameAt(Track, s);
            return new TownCheckpoint { X = f.X, Y = f.Y, Z = f.Z, Yaw = Math.Atan2(f.Tx, f.Tz) };
        }

        // The gates in order, the checkpoints and then the finish, for the marks (RaceMarks).
        public List<TownCheckpoint> GatePoses()
        {
            var gates = new List<TownCheckpoint>(Gates.Count);
            foreach (double s in Gates) gates.Add(GateAt(s));
            return gates;
        }

        // The start gate: RaceMode.start puts it seven metres in front of the grid's front (s0 + 7).
        public TownCheckpoint StartGatePose()
        {
            return GateAt(StartS + 7);
        }

        // One frame of the race: the fixed steps that fit in dt (a long frame is cut short, as TrackCar does).
        public void Advance(double dt)
        {
            Events.Clear();
            PlayerCarEvents.Clear();
            RivalCarEvents.Clear();
            accumulator += Math.Min(dt, 0.1);
            while (accumulator >= FixedStep)
            {
                Step(FixedStep);
                accumulator -= FixedStep;
            }
        }

        // main.js's 'ability' action (Q or N, the gamepad's left bumper, the touch special): the player's special goes off if it can,
        // while the keys drive the player's car. Returns true if it went off; its car event reaches PlayerCarEvents with the next step.
        public bool PressAbility()
        {
            return KeysOn && Player.Car.UseAbility();
        }

        // The player's keys for the next steps (input.js: steer +1 is right, throttle and brake from 0 to 1).
        public void SetInput(RaceInput value)
        {
            input = value;
        }

        // The racers in order, first to last: the finished ones by their time, then the rest by how far along they are.
        public List<RaceRacer> Ranked()
        {
            return Racers.OrderByDescending(RankKey).ToList();
        }

        // One fixed step, in the order main.js runs a frame: the player's keys, the race's rules, the stunt track's own
        // step (the pull-up after the line, the falls and the returns), the cars, then the bumps between them.
        public Action<double> VehicleStep;
        public void VehicleImpact(Car a, Car b, double impulse)
        {
            Crash(Racers.FindIndex(r => r.Car == a), Racers.FindIndex(r => r.Car == b), impulse);
        }

        public void Step(double dt)
        {
            ApplyPlayerInput();
            if (started) Running(dt);
            else Countdown(dt);
            if (Player.Done)
            {
                Player.Car.Throttle = 0;
                Player.Car.Brake = Player.Car.Speed > 0.5 ? 0.7 : 0;
            }
            FallsAndReturns();
            for (int i = 0; i < Racers.Count; i++)
            {
                if (Racers[i].Car.WreckT > 0) Wrecked(i, dt);
                else if (VehicleStep == null) Racers[i].Car.Step(dt);
            }
            if (VehicleStep == null) Bumps();
            else VehicleStep(dt);
            TakeCarEvents();
        }

        // The reset button: the player goes back to its last checkpoint (respawnMe in modes.js).
        public void RespawnPlayer()
        {
            if (!over) Player.Rider.Respawn();
        }

        // The results, once the race is over (results() in modes.js): the payout, the first-win bonus, the clock's best time
        // and the race's rows. The best time and the first win are kept in the store, and the money is earned into it.
        public RaceResult BuildResults()
        {
            RaceRacer me = Player;
            string key = "best." + Course.Id + "." + KindName();
            double? previous = store.GetBest(key);
            bool isBest = false;
            if (!failed && me.Done && (previous == null || me.Time < previous.Value))
            {
                store.SetBest(key, me.Time);
                isBest = true;
            }

            List<RaceRow> rows = null;
            if (Kind == RaceKind.Race)
            {
                rows = new List<RaceRow>();
                List<RaceRacer> order = Ranked();
                for (int k = 0; k < order.Count; k++)
                {
                    rows.Add(new RaceRow
                    {
                        Pos = k + 1,
                        Name = order[k].Name,
                        Time = order[k].Done ? order[k].Time : (double?)null,
                        Me = order[k].Me
                    });
                }
            }

            // the points for the garage: by finishing place, or for beating the clock; and a bonus for a first ever win
            int tier = Course.Tier;
            bool ok = !failed && me.Done;
            int earned = RacePayout.Of(Kind, tier, me.Place > 0 ? me.Place : 4, ok);
            int bonus = 0;
            if (Kind == RaceKind.Race && me.Done && me.Place == 1)
            {
                string winKey = "win." + Course.Id;
                if (!store.GetFlag(winKey)) bonus = 1000 * (tier + 1);
                store.SetFlag(winKey, true);
            }
            if (isBest && Kind == RaceKind.Clock) earned += 300;
            earned += bonus;
            Garage.Earn(store, earned);

            string title;
            if (failed) title = "Time's up!";
            else if (Kind == RaceKind.Race) title = me.Place == 1 ? "You won!" : "You came " + Ordinal(me.Place);
            else title = "Beat the clock!";

            return new RaceResult
            {
                Earned = earned,
                Bonus = bonus,
                Title = title,
                Sub = Course.Name,
                Time = me.Done ? me.Time : (double?)null,
                Best = store.GetBest(key),
                IsBest = isBest,
                Rows = rows,
                Left = Kind == RaceKind.Clock && !failed ? Course.Clock - me.Time : (double?)null
            };
        }

        // The rubber band (modes.js): a rival's top speed eases off when it is ahead of the player, and rises when it is behind.
        public static double TopMultiplier(double baseMul, double diff)
        {
            return Mathx.Clamp(baseMul - diff * 0.0011, 0.7, 1.06);
        }

        // main.js: the keys drive the player's car only while the input is on (from GO until the player finishes, and not
        // once the results show). Otherwise the car is let roll, and it is braked gently while the results show.
        void ApplyPlayerInput()
        {
            Car c = Player.Car;
            bool on = inputOn && !shown;
            c.Steer = on ? -input.Steer : 0;
            c.Throttle = on ? input.Throttle : 0;
            c.Brake = on ? input.Brake : (shown && c.Speed > 0.5 ? 0.5 : 0);
            c.Handbrake = on && input.Handbrake;
        }

        // The countdown: 3, 2, 1, then GO. The rivals sit still until then.
        void Countdown(double dt)
        {
            count -= dt;
            int n = (int)Math.Ceiling(count);
            if (n != lastCount && n <= 3 && n >= 1) Emit(RaceEventKind.Count, 0, n, n.ToString());
            lastCount = n;
            foreach (RaceRacer r in Racers)
            {
                if (r.Driver == null) continue;
                r.Car.Throttle = 0;
                r.Car.Brake = 0;
                r.Car.Steer = 0;
            }
            if (count > 0) return;
            started = true;
            inputOn = true;
            Emit(RaceEventKind.Go, 0, 0, "GO!");
            foreach (RaceRacer r in Racers) Passed(r);
        }

        // The race, once it has started: the checkpoints, the rubber band, the places, the clock, and the results when due.
        void Running(double dt)
        {
            RaceRacer me = Player;
            if (!over) t += dt;
            foreach (RaceRacer r in Racers)
            {
                if (r.Done) continue;
                if (Reached(r, Gates[r.Cp]))
                {
                    r.Cp++;
                    if (r.Cp >= Gates.Count)
                    {
                        r.Done = true;
                        r.Time = t;
                        r.Place = ++finished;
                        if (r.Me) FinishMe();
                    }
                    else
                    {
                        Passed(r);
                        if (r.Me)
                        {
                            int left = Gates.Count - r.Cp;
                            Emit(RaceEventKind.Checkpoint, 0, r.Cp, left == 1 ? "Last one!" : "Checkpoint " + r.Cp + "/" + Gates.Count);
                        }
                    }
                }
                r.Prog = r.Done ? 1e6 - r.Time : Progress(r);
            }

            foreach (RaceRacer r in Racers)
            {
                if (r.Driver == null) continue;
                if (r.Done)
                {
                    r.Car.Throttle = 0;
                    r.Car.Brake = r.Car.Speed > 0.5 ? 0.6 : 0;
                    r.Car.Steer = 0;
                    continue;
                }
                r.Car.TopMul = TopMultiplier(r.Base, r.Prog - me.Prog);
                r.Driver.Near = Distance(r.Car, me.Car);
                r.Driver.Update(dt);
            }

            List<RaceRacer> order = Ranked();
            for (int k = 0; k < order.Count; k++) order[k].Pos = k + 1;

            if (Kind == RaceKind.Clock && !over && Course.Clock - t <= 0)
            {
                over = true;
                failed = true;
                Emit(RaceEventKind.TimesUp, 0, 0, "Time's up!");
                endT = 2.2;
            }
            if (!over) return;
            endT -= dt;
            if (endT <= 0 && !shown)
            {
                shown = true;
                Result = BuildResults();
                Emit(RaceEventKind.Results, 0, 0, null);
            }
        }

        // The player has finished: input off, the finish banner and the fanfare. The race goes on for the rivals until the results.
        void FinishMe()
        {
            RaceRacer me = Player;
            over = true;
            endT = 2.6;
            inputOn = false;
            bool won = Kind == RaceKind.Clock || me.Place == 1;
            string banner = Kind == RaceKind.Race ? FinishBanner(me.Place) : "Made it!";
            Emit(new RaceEvent { Kind = RaceEventKind.Finish, Racer = 0, Number = me.Place, Text = banner, Won = won, At = me.Car.Pos });
        }

        // The stunt track's step for the racers (trackride.js reach and fall rules, and StuntRace.update): a car that went off
        // the track, and a car put back on it.
        void FallsAndReturns()
        {
            for (int i = 0; i < Racers.Count; i++)
            {
                RaceRacer r = Racers[i];
                TrackRider R = r.Rider;
                if (R.WentOff)
                {
                    R.WentOff = false;
                    if (r.Me && !r.Done) Emit(RaceEventKind.Off, i, 0, "Off the track!");
                }
                if (!R.Respawned) continue;
                R.Respawned = false;
                Emit(RaceEventKind.BackOn, i, 0, r.Me ? "Back on track!" : null);
            }
        }

        // A wrecked car stands still for its wreck time, then is repaired and put back at its last checkpoint. The player's
        // own return is refused once the race is over (unwreck and respawnMe in main.js).
        void Wrecked(int index, double dt)
        {
            RaceRacer r = Racers[index];
            Car c = r.Car;
            c.WreckT -= dt;
            c.Vel.Set(0, 0, 0);
            if (c.WreckT > 0) return;
            c.WreckT = 0;
            c.Dmg = 0;
            c.DmgMul = 1;
            c.HitT = 99;
            c.TuftAt.Clear();
            if (!(r.Me && over)) r.Rider.Respawn();
            Emit(new RaceEvent { Kind = RaceEventKind.Repaired, Racer = index, At = c.Pos });
        }

        // The bumps between the racers (collideCars in main.js): a bump over 2.5 is a crash.
        void Bumps()
        {
            for (int i = 0; i < Racers.Count; i++)
            {
                for (int j = i + 1; j < Racers.Count; j++)
                {
                    RaceRacer a = Racers[i], b = Racers[j];
                    if (a.Car.WreckT > 0 || b.Car.WreckT > 0) continue;
                    double impulse = CarCollisions.Collide(a.Car, b.Car);
                    if (impulse > 2.5) Crash(i, j, impulse);
                }
            }
        }

        // A crash (crash in main.js): each car takes a knock, and the car that drove in takes the lighter one.
        void Crash(int ia, int ib, double impulse)
        {
            RaceRacer a = Racers[ia], b = Racers[ib];
            Vec3 mid = new Vec3((a.Car.Pos.X + b.Car.Pos.X) / 2, (a.Car.Pos.Y + b.Car.Pos.Y) / 2 + 1, (a.Car.Pos.Z + b.Car.Pos.Z) / 2);
            Emit(new RaceEvent { Kind = RaceEventKind.Crash, Racer = ia, Other = ib, Impulse = impulse, At = mid });

            double nx = a.Car.Pos.X - b.Car.Pos.X, nz = a.Car.Pos.Z - b.Car.Pos.Z;
            double nl = Math.Sqrt(nx * nx + nz * nz);
            if (nl == 0) nl = 1;
            double inA = Math.Max(0, impulse / a.Car.Mass - (a.Car.Vel.X * nx + a.Car.Vel.Z * nz) / nl);
            double inB = Math.Max(0, impulse / b.Car.Mass + (b.Car.Vel.X * nx + b.Car.Vel.Z * nz) / nl);
            double share = inA + inB > 0.5 ? inA / (inA + inB) : 0.5;
            a.Car.TakeHit(impulse / a.Car.Mass, (1.1 - 0.2 * share) * (a.Me ? 0.7 : 1));
            b.Car.TakeHit(impulse / b.Car.Mass, (1.1 - 0.2 * (1 - share)) * (b.Me ? 0.7 : 1));
        }

        // Preserve a banked rider's road frame. Only the short pop is normal
        // to the road. Horizontal impulse falls off with true 3D distance.
        void SprinkleBlast(Car source, CarEvent e)
        {
            double strength = e.K * Math.Max(.3, e.P);
            foreach (RaceRacer rival in Racers)
            {
                Car c = rival.Car;
                if (c == source || rival.Done || rival.Rider.Fell || c.WreckT > 0) continue;
                double dx = c.Pos.X-source.Pos.X, dz = c.Pos.Z-source.Pos.Z, dy = c.Pos.Y-source.Pos.Y;
                double d = Math.Sqrt(dx*dx + dy*dy + dz*dz);
                if (d < .01 || d >= 17*strength) continue;
                double kick = 24*strength*(1-d/(17*strength))/Math.Max(.6,c.Mass);
                c.Vel.X += dx/d*kick;
                c.Vel.Z += dz/d*kick;
                if (rival.Rider.Grounded)
                {
                    c.OnGround = false;
                    c.Vy = Math.Min(7, 2+kick*.3);
                    c.Air = 0;
                }
            }
        }

        // The car events of this frame. The player's go to the camera. A big air time and a wreck are events for the screen.
        void TakeCarEvents()
        {
            for (int i = 0; i < Racers.Count; i++)
            {
                RaceRacer r = Racers[i];
                foreach (CarEvent e in r.Car.Events)
                {
                    if (e.T == "ability" && e.Kind == "shock") SprinkleBlast(r.Car, e);
                    if (r.Me) PlayerCarEvents.Add(e);
                    else RivalCarEvents.Add(new RaceCarEvent { Racer = i, E = e, At = r.Car.Pos });
                    if (e.T == "land" && r.Me && e.Air > 1.1)
                        Emit(new RaceEvent { Kind = RaceEventKind.Air, Racer = i, Text = e.Air > 2 ? "HUGE AIR!" : "BIG AIR!", At = r.Car.Pos });
                    else if (e.T == "wreck")
                        Emit(new RaceEvent { Kind = RaceEventKind.Wreck, Racer = i, At = r.Car.Pos });
                }
                r.Car.Events.Clear();
            }
        }

        // Has the racer got to its next checkpoint? Not if it is off the track or has fallen: it is flying past.
        static bool Reached(RaceRacer r, double gate)
        {
            TrackRider R = r.Rider;
            return R != null && !R.Fell && !R.Off && R.S >= gate;
        }

        // The racer has passed a checkpoint: a fall puts it back at that one.
        void Passed(RaceRacer r)
        {
            if (r.Cp > 0) r.Rider.SafeS = Gates[r.Cp - 1];
        }

        static double Progress(RaceRacer r)
        {
            return r.Rider.S;
        }

        static double RankKey(RaceRacer r)
        {
            return r.Done ? 1e6 - r.Time : r.Prog;
        }

        static double Distance(Car a, Car b)
        {
            return Mathx.Hypot3(a.Pos.X - b.Pos.X, a.Pos.Y - b.Pos.Y, a.Pos.Z - b.Pos.Z);
        }

        TrackRider Put(Car car, double s, double d)
        {
            var rider = new TrackRider(car, Track, TrackBuilder.DefaultGravity);
            rider.Place(s, d);
            rider.SafeS = s;
            return rider;
        }

        string KindName()
        {
            return Kind == RaceKind.Race ? "race" : "clock";
        }

        void Emit(RaceEventKind kind, int racer, int number, string text)
        {
            Events.Add(new RaceEvent { Kind = kind, Racer = racer, Number = number, Text = text });
        }

        void Emit(RaceEvent e)
        {
            Events.Add(e);
        }

        static string[] PlayerCarTypes()
        {
            return new[] { "jumper", "zippy", "sundae", "hotdog" };
        }

        static string[] RivalTypes(string playerType)
        {
            return PlayerCarTypes().Where(type => type != playerType).ToArray();
        }

        static string RivalName(string type)
        {
            switch (type)
            {
                case "jumper": return "Bun Bun";
                case "zippy": return "Whiskers";
                case "sundae": return "Sprinkles";
                case "hotdog": return "Ribbit";
                default: return type;
            }
        }

        static string Ordinal(int place)
        {
            switch (place)
            {
                case 1: return "1st";
                case 2: return "2nd";
                case 3: return "3rd";
                default: return "4th";
            }
        }

        static string FinishBanner(int place)
        {
            switch (place)
            {
                case 1: return "1st!";
                case 2: return "2nd!";
                case 3: return "3rd!";
                default: return "4th";
            }
        }
    }

    public enum RaceKind { Race, Clock }

    public enum RaceEventKind
    {
        Count,      // the countdown: Number is 3, 2 or 1
        Go,         // the start
        Checkpoint, // the player went through a checkpoint: Number is how many gates are done, Text the banner
        Finish,     // the player finished: Number is the place, Won the fanfare, Text the banner
        TimesUp,    // the clock ran out
        Results,    // the results are due (StuntRace.Result is set)
        Off,        // a racer went off the track
        BackOn,     // a racer was put back on the track
        Crash,      // two racers bumped hard: Racer and Other, with the Impulse
        Air,        // the player landed after a big air time: Text is the banner
        Wreck,      // a racer was wrecked
        Repaired,   // a wrecked racer was repaired and put back
    }

    public struct RaceEvent
    {
        public RaceEventKind Kind;
        public int Racer;      // the racer it is about (0 is the player)
        public int Other;      // a Crash: the other car
        public int Number;     // see RaceEventKind
        public string Text;    // the banner the game shows, or null
        public bool Won;       // Finish: the player won
        public double Impulse; // Crash: the size of the bump
        public Vec3 At;        // where it happened
    }

    // A rival's car event, with the car's place when the event was made: main.js hears a car's events by where the car is.
    public sealed class RaceCarEvent
    {
        public int Racer;  // the car's index in Racers
        public CarEvent E; // the car's event, as the car made it
        public Vec3 At;    // the car's position
    }

    // One car in the race. Rider and Driver are the car's own (Car.Trk and the rival's TrackDriver).
    public sealed class RaceRacer
    {
        public Car Car;
        public TrackRider Rider;
        public TrackDriver Driver; // null for the player
        public string Name;        // 'You', or the rival's name
        public double Base;        // a rival's top speed before the rubber band (0.9 to 0.95)
        public bool Me;
        public int Cp;             // the next checkpoint to reach
        public bool Done;
        public double Time;        // the finishing time, once done
        public double Prog;        // how far along the track (1e6 minus the time, once done)
        public int Place;          // the finishing place, once done (0 before)
        public int Pos;            // the place now: 1 for the leader
    }

    // The player's keys for one step, as input.js gives them.
    public struct RaceInput
    {
        public double Steer;    // +1 is right
        public double Throttle; // 0 to 1
        public double Brake;    // 0 to 1
        public bool Handbrake;
    }

    public sealed class RaceRow
    {
        public int Pos;
        public string Name;
        public double? Time;
        public bool Me;
    }

    public sealed class RaceResult
    {
        public int Earned;          // all of it, as paid into the bank
        public int Bonus;           // the first-win bonus, within Earned
        public string Title;
        public string Sub;          // the course's name
        public double? Time;        // the player's time, once finished
        public double? Best;        // the best time so far, when there is one
        public bool IsBest;         // this run set the best time
        public List<RaceRow> Rows;  // a race's rows; null for the clock
        public double? Left;        // the clock: the seconds left, when the clock was beaten
    }

    // The payouts (payout in garage.js): a race pays by place, a clock pays a little for trying and more for beating it,
    // and a longer course (its tier, 0 to 4) pays more.
    public static class RacePayout
    {
        public static int Of(RaceKind kind, int tier, int place, bool ok)
        {
            double fare = Fare(tier);
            if (kind == RaceKind.Race) return ok ? Round(Prize(place) * fare) : 0;
            return ok ? Round(1200 * fare) : Round(150 * fare);
        }

        static double Fare(int tier)
        {
            switch (tier)
            {
                case 1: return 1.4;
                case 2: return 2;
                case 3: return 2.6;
                case 4: return 3.2;
                default: return 1;
            }
        }

        static double Prize(int place)
        {
            switch (place)
            {
                case 1: return 1500;
                case 2: return 900;
                case 3: return 600;
                default: return 300;
            }
        }

        // Math.round in JavaScript: halves round up
        static int Round(double value)
        {
            return (int)Math.Floor(value + 0.5);
        }
    }
}
