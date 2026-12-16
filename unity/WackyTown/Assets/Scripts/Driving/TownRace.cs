using System;
using System.Collections.Generic;
using System.Globalization;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // What the town race asks of the game (modes.js RaceMode's g): the rivals' cars, the input, the chase camera, the banners, the sparks and
    // the results. The game makes and removes the cars.
    public interface ITownRaceGame
    {
        Car AddCar(string type, CarSpec spec);
        void RemoveCar(Car car);
        void SetInputEnabled(bool on);
        void ResetChase(Car car);
        void Big(string text, string tone);
        void Sparkle(double x, double y, double z, int n, string colour);
        void ShowResults(RaceResult result);
        ITownSound Sounds { get; }           // the race's sounds (modes.js's sfx): null where there are none, as in the checks
    }

    // One car in the town race (modes.js's racers): the player's, or a rival's with its driver. The player is always the first.
    public sealed class TownRacer
    {
        public Car Car;
        public Driver Driver;  // a rival's driver; null for the player
        public string Name;    // 'You', or the rival's name
        public double Lane, Stalled;
        public double Base;    // a rival's top speed before the rubber band (0.9 to 0.95)
        public bool Me;
        public int Cp;         // the next checkpoint to reach
        public bool Done;
        public double Time;    // the finishing time, once done
        public double Prog;    // how far along the course (1e6 minus the time, once done)
        public int Place;      // the finishing place, once done (0 before)
        public int Pos;        // the place now (1 for the leader)
    }

    // What the race's HUD shows (modes.js hud): the place out of the racers, the next checkpoint, the time or the clock's time left, and
    // whether the countdown is still running.
    public struct RaceHud
    {
        public RaceKind Kind;
        public int Pos, Of, Cp, Cps;
        public double T;
        public double? Left;
        public bool Counting;
    }

    // modes.js RaceMode: a Checkpoint Race (you against three rivals) or Beat the Clock (you alone) on a town course. The rivals are driven
    // with the nav fields to their next checkpoint, and rubber-banded so that the race stays close. The gates, the balloons and the arrow are
    // the view's, and they read this state. The sounds go to the game's ITownSound, and the minimap's marks come from MapMarks().
    public sealed class TownRace
    {
        public const double CheckpointRadius = 10.5; // CP_R
        public const double CountdownFrom = 3.6;     // the countdown before GO, in seconds

        public readonly TownCourse Course;
        public readonly RaceKind Kind;
        public readonly List<TownCheckpoint> Checkpoints = new List<TownCheckpoint>();
        public readonly List<TownRacer> Racers = new List<TownRacer>(); // the player first, then the rivals
        public readonly double Length;      // the course's length along the roads
        public TownCheckpoint StartGate;    // the start gate, a little ahead of the grid (set by Start)
        public double T;                    // the time since GO
        public double Count = CountdownFrom;
        public bool Started, Over, Failed;

        readonly Car player;
        readonly TownLayout layout;
        readonly Nav nav;
        readonly IList<IDanger> obstacles;
        readonly ITownRaceGame game;
        readonly IGameStore store;
        readonly NavField[] fields;         // F: the nav field to each checkpoint
        readonly double[] cum;              // the length from the start to each checkpoint (cum[0] is 0)
        int lastCount = 4;
        int finished;
        double endT;
        bool shown;

        public int Finished { get { return finished; } }

        // Signed westing keeps both routes in one controller. Preserve the
        // original spline through Mill Bend for eastbound and returning drivers.
        double RouteCenter(double u) => u>=0 ? WestRoute.Center(u) :
            layout.EastRoad!=null ? layout.EastRoad((float)-u) : CanyonRoute.Z(-u);
        double RouteGrade(double u) => u>=0 ? WestRoute.Grade(u) :
            -u>=CanyonRoute.Start ? CanyonRoute.Y(-u) : layout.GroundAt(-u,RouteCenter(u)).H;
        double RouteHeading(double u) => Math.Atan2(-2,RouteCenter(u+1)-RouteCenter(u-1));

        // modes.js's constructor and setup(): the checkpoints, the nav field to each one, and the length of the course leg by leg.
        public TownRace(TownCourse course, RaceKind kind, Car player, TownLayout layout, Nav nav, IList<IDanger> obstacles,
                        ITownRaceGame game, IGameStore store)
        {
            Course = course;
            Kind = kind;
            this.player = player;
            this.layout = layout;
            this.nav = nav;
            this.obstacles = obstacles;
            this.game = game;
            this.store = store;

            foreach (double[] point in course.Checkpoints)
            {
                TownCheckpoint cp = CheckpointAt(layout, point[0], point[1]);
                if(course.FestivalGates!=null)
                    cp.Yaw=FestivalRoute.Heading(course.FestivalGates[Checkpoints.Count+1])+(course.PassDirection<0?Math.PI:0);
                else if (course.PassDirection != 0) cp.Yaw = RouteHeading(-cp.X);
                Checkpoints.Add(cp);
            }
            fields = new NavField[Checkpoints.Count];
            if (course.PassDirection == 0)
                for (int k = 0; k < Checkpoints.Count; k++) fields[k] = nav.Field(Checkpoints[k].X, Checkpoints[k].Z);
            cum = new double[Checkpoints.Count + 1];
            double acc = 0, px = TownLayout.LX(course.StartI), pz = TownLayout.LX(course.StartJ);
            for (int k = 0; k < Checkpoints.Count; k++)
            {
                if(course.FestivalGates!=null) acc+=Math.Abs(course.FestivalGates[k+1]-course.FestivalGates[k]);
                else if (course.PassDirection == 0) acc += nav.Dist(fields[k], px, pz);
                else
                {
                    // Integrate along the pass, which is outside the original Nav graph.
                    double end = -Checkpoints[k].X;
                    for (double u = -px; Math.Abs(end-u) > .00001;)
                    {
                        double v = u + Mathx.Clamp(end-u, -1, 1);
                        double dy = RouteGrade(v)-RouteGrade(u);
                        double dz = RouteCenter(v)-RouteCenter(u);
                        acc += Math.Sqrt((v-u)*(v-u)+dy*dy+dz*dz);
                        u = v;
                    }
                }
                cum[k + 1] = acc;
                px = Checkpoints[k].X;
                pz = Checkpoints[k].Z;
            }
            Length = acc;
        }

        // The nav field to checkpoint k, which the view can show as the arrow's target.
        public NavField FieldAt(int k)
        {
            return fields[k];
        }

        // modes.js cpFrom: the checkpoint at grid point (i, j). A point with a half in i has its road running along x, so it turns a quarter.
        static TownCheckpoint CheckpointAt(TownLayout layout, double i, double j)
        {
            double x = TownLayout.LX(i), z = TownLayout.LX(j);
            bool alongX = i != Math.Floor(i);
            return new TownCheckpoint { X = x, Y = layout.GroundAt(x, z).H, Z = z, Yaw = alongX ? Math.PI / 2 : 0 };
        }

        // modes.js start(): the grid, with the player and the rivals on it (the rivals as tuned as the player's car), the input off until GO,
        // and the chase camera on the player's car. A checkpoint race puts the player third on the grid, and a clock race puts the player at
        // the front.
        public void Start()
        {
            double h = Course.StartH;
            double fx = Math.Sin(h), fz = Math.Cos(h), rx = -fz, rz = fx;
            double x0 = TownLayout.LX(Course.StartI), z0 = TownLayout.LX(Course.StartJ);
            // modes.js start(): the start gate, seven metres ahead of the grid's front, turned to the road
            double gx = x0 + fx * 7, gz = z0 + fz * 7;
            StartGate = new TownCheckpoint { X = gx, Y = layout.GroundAt(gx, gz).H, Z = gz, Yaw = Math.Abs(fx) > 0.5 ? Math.PI / 2 : 0 };
            double[][] slots = { new[] { 0.0, -2.9 }, new[] { 0.0, 2.9 }, new[] { -9.0, -2.9 }, new[] { -9.0, 2.9 } };
            Action<Car, int> put = (car, k) =>
            {
                double a = slots[k][0], l = slots[k][1];
                car.Place(x0 + fx * a + rx * l, z0 + fz * a + rz * l, h);
            };
            put(player, Kind == RaceKind.Race ? 2 : 0);
            if (Kind == RaceKind.Clock) player.Place(x0 - fx * 4, z0 - fz * 4, h);
            Racers.Add(new TownRacer { Car = player, Name = "You", Cp = 0, Done = false, Time = 0, Prog = 0, Me = true });
            if (Kind == RaceKind.Race)
            {
                string[] types = RivalTypes(player.Type);
                double[] skills = { 0.93, 0.97, 0.9 }, bases = { 0.92, 0.95, 0.9 };
                int[] grid = { 0, 1, 3 };
                for (int k = 0; k < types.Length; k++)
                {
                    CarSpec spec = Garage.Tuned(types[k], Garage.RivalLevels(Garage.Levels(store, player.Type)));
                    Car car = game.AddCar(types[k], spec);
                    put(car, grid[k]);
                    Racers.Add(new TownRacer
                    {
                        Car = car, Driver = new Driver(car, nav, skills[k]), Name = RivalName(types[k]),
                        Cp = 0, Done = false, Time = 0, Prog = 0, Base = bases[k], Lane = slots[grid[k]][1] * (Course.FestivalGates!=null ? Course.PassDirection*.73 : Math.Sign(fx)*.82),
                    });
                }
            }
            game.SetInputEnabled(false);
            game.ResetChase(player);
        }

        // modes.js update(dt): the countdown, and then the race. Each frame: the checkpoints the cars have reached, the finish, the rubber
        // band on the rivals, the order, and the clock. The results come 2.2 s after the clock runs out, or 2.6 s after the player finishes.
        public void Update(double dt)
        {
            TownRacer me = Racers[0];
            if (!Started)
            {
                Count -= dt;
                int n = (int)Math.Ceiling(Count);
                if (n != lastCount && n <= 3 && n >= 1)
                {
                    game.Big(n.ToString(CultureInfo.InvariantCulture), "count");
                    game.Sounds?.Beep(false);
                }
                lastCount = n;
                foreach (TownRacer r in Racers)
                {
                    if (r.Driver == null) continue;
                    r.Car.Throttle = 0;
                    r.Car.Brake = 0;
                    r.Car.Steer = 0;
                }
                if (Count <= 0)
                {
                    Started = true;
                    game.SetInputEnabled(true);
                    game.Big("GO!", "go");
                    game.Sounds?.Beep(true);
                    foreach (TownRacer r in Racers) Passed(r);
                }
                return;
            }
            if (!Over) T += dt;
            foreach (TownRacer r in Racers)
            {
                if (r.Done) continue;
                TownCheckpoint cp = Checkpoints[r.Cp];
                if (Reached(r.Car, cp))
                {
                    r.Cp++;
                    if (r.Cp >= Checkpoints.Count)
                    {
                        r.Done = true;
                        r.Time = T;
                        r.Place = ++finished;
                        if (r.Me) FinishMe();
                        else if (r.Driver != null) r.Driver.F = null;
                    }
                    else
                    {
                        Passed(r);
                        if (r.Me)
                        {
                            int left = Checkpoints.Count - r.Cp;
                            game.Sounds?.Chime();
                            game.Big(left == 1 ? "Last one!" : "Checkpoint " + r.Cp + "/" + Checkpoints.Count, "cp");
                        }
                    }
                }
                r.Prog = r.Done ? 1e6 - r.Time : Progress(r);
            }
            // rubber band the rivals a little, so the races stay close
            foreach (TownRacer r in Racers)
            {
                if (r.Driver == null) continue;
                if (r.Done)
                {
                    r.Car.Throttle = 0;
                    r.Car.Brake = r.Car.Speed > 0.5 ? 0.6 : 0;
                    r.Car.Steer = 0;
                    continue;
                }
                double diff = r.Prog - me.Prog;
                r.Car.TopMul = Mathx.Clamp(r.Base - diff * 0.0011, 0.7, 1.06);
                Drive(r, dt);
            }
            List<TownRacer> order = Ranked(Racers, OrderCompare);
            for (int k = 0; k < order.Count; k++) order[k].Pos = k + 1;
            if (Kind == RaceKind.Clock && !Over && Course.Clock - T <= 0)
            {
                Over = true;
                Failed = true;
                game.Big("Time's up!", "bad");
                game.Sounds?.Fail();
                endT = 2.2;
            }
            if (Over)
            {
                endT -= dt;
                if (endT <= 0 && !shown)
                {
                    shown = true;
                    game.ShowResults(Results());
                }
            }
        }

        // modes.js finishMe: the player is over the line. The banner gives the place, and the rivals race on to the end.
        void FinishMe()
        {
            TownRacer me = Racers[0];
            Over = true;
            endT = 2.6;
            game.SetInputEnabled(false);
            bool won = Kind == RaceKind.Clock || me.Place == 1;
            game.Big(Kind == RaceKind.Race ? PlaceBanner(me.Place) : "Made it!", won ? "go" : "cp");
            game.Sounds?.Fanfare(won);
            game.Sparkle(me.Car.Pos.X, me.Car.Pos.Y + 2, me.Car.Pos.Z, 24, "#ffd23f");
        }

        // modes.js results(): the rows of a race, the payout (with the first-win bonus, and the clock's extra for a best time), the best time
        // so far, and the words for the banner. The best time and the win are kept in the store.
        public RaceResult Results()
        {
            TownRacer me = Racers[0];
            string key = "best." + Course.Id + "." + (Kind == RaceKind.Race ? "race" : "clock");
            double? previous = store.GetBest(key);
            bool isBest = false;
            if (!Failed && me.Done && (previous == null || me.Time < previous.Value))
            {
                store.SetBest(key, me.Time);
                isBest = true;
            }
            List<RaceRow> rows = null;
            if (Kind == RaceKind.Race)
            {
                rows = new List<RaceRow>();
                List<TownRacer> sorted = Ranked(Racers, RowCompare);
                for (int k = 0; k < sorted.Count; k++)
                {
                    TownRacer r = sorted[k];
                    rows.Add(new RaceRow { Pos = k + 1, Name = r.Name, Time = r.Done ? (double?)r.Time : null, Me = r.Me });
                }
            }
            // the points for the garage: by the finishing place (or for beating the clock), and a bonus for a first ever win
            int tier = Course.Tier;
            bool ok = !Failed && me.Done;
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
            return new RaceResult
            {
                Earned = earned,
                Bonus = bonus,
                Title = Failed ? "Time's up!"
                    : Kind == RaceKind.Race ? (me.Place == 1 ? "You won!" : "You came " + PlaceWord(me.Place))
                    : "Beat the clock!",
                Sub = Course.Name,
                Time = me.Done ? (double?)me.Time : null,
                Best = store.GetBest(key),
                IsBest = isBest,
                Rows = rows,
                Left = Kind == RaceKind.Clock && !Failed ? (double?)(Course.Clock - me.Time) : null,
            };
        }

        // modes.js hud(): the place (the racers' count until the order is known, as it is during the countdown), the next checkpoint (the last
        // one once the player has finished), the time, and the clock's time left.
        public RaceHud Hud()
        {
            TownRacer me = Racers[0];
            return new RaceHud
            {
                Kind = Kind,
                Pos = me.Pos > 0 ? me.Pos : Racers.Count,
                Of = Racers.Count,
                Cp = Math.Min(me.Cp + (me.Done ? 0 : 1), Checkpoints.Count),
                Cps = Checkpoints.Count,
                T = T,
                Left = Kind == RaceKind.Clock ? (double?)Math.Max(0, Course.Clock - T) : null,
                Counting = !Started,
            };
        }

        // modes.js mapMarks(): the next checkpoint and the one after it while the player has not finished, and every rival in its car's
        // colour (the rivals stay on the map after they finish, as they do in modes.js).
        public List<MapMark> MapMarks()
        {
            var marks = new List<MapMark>();
            TownRacer me = Racers[0];
            if (!me.Done)
            {
                TownCheckpoint c = Checkpoints[me.Cp];
                marks.Add(new MapMark { X = c.X, Z = c.Z, Kind = "cp" });
                if (me.Cp + 1 < Checkpoints.Count)
                {
                    TownCheckpoint n = Checkpoints[me.Cp + 1];
                    marks.Add(new MapMark { X = n.X, Z = n.Z, Kind = "cp2" });
                }
            }
            foreach (TownRacer r in Racers)
            {
                if (r.Me) continue;
                marks.Add(new MapMark { X = r.Car.Pos.X, Z = r.Car.Pos.Z, Kind = "rival", Colour = RivalColour(r.Car.Type) });
            }
            return marks;
        }

        // The rivals' car colours (CARS in vehicles.js), which the minimap draws them in. CarModels.DefaultColour has the same colours.
        public static string RivalColour(string type)
        {
            switch (type)
            {
                case "jumper": return "#3fb8af";
                case "zippy": return "#e84a5f";
                case "sundae": return "#f7a1c4";
                case "hotdog": return "#f2a541";
                default: return "#ffffff";
            }
        }

        // modes.js cleanup(): the rivals' cars leave the streets.
        public void Cleanup()
        {
            foreach (TownRacer r in Racers)
            {
                if (!r.Me) game.RemoveCar(r.Car);
            }
        }

        // modes.js passed(r): a rival is pointed at its next checkpoint's field.
        void Passed(TownRacer r)
        {
            if (r.Driver != null && Course.PassDirection == 0) r.Driver.SetField(fields[r.Cp]);
        }

        // modes.js reached(c, cp): the car is inside the checkpoint's radius, and near its height.
        static bool Reached(Car c, TownCheckpoint cp)
        {
            double dx = c.Pos.X - cp.X, dz = c.Pos.Z - cp.Z;
            return dx * dx + dz * dz < CheckpointRadius * CheckpointRadius && Math.Abs(c.Pos.Y - cp.Y) < 7;
        }

        // modes.js progress(r): how far along the course the racer is, from the last checkpoint it passed.
        double Progress(TownRacer r)
        {
            if(Course.FestivalGates!=null)
            {
                double advance=(FestivalRoute.Position(r,Course)-Course.FestivalGates[r.Cp])*Course.PassDirection;
                return Mathx.Clamp(cum[r.Cp]+advance,cum[r.Cp]-20,cum[r.Cp+1]);
            }
            if (Course.PassDirection != 0)
            {
                double start = r.Cp == 0 ? TownLayout.LX(Course.StartI) : Checkpoints[r.Cp-1].X;
                double fraction = Mathx.Clamp((r.Car.Pos.X-start)/(Checkpoints[r.Cp].X-start), -.2, 1);
                return cum[r.Cp] + (cum[r.Cp+1]-cum[r.Cp])*fraction;
            }
            return cum[r.Cp] + (cum[r.Cp + 1] - cum[r.Cp]) - nav.Dist(fields[r.Cp], r.Car.Pos.X, r.Car.Pos.Z);
        }

        // modes.js drive(r, dt): a rival's driver steers its car, and unsticks it when it is stuck.
        void Drive(TownRacer r, double dt)
        {
            if (Course.PassDirection != 0)
            {
                if(Course.FestivalGates!=null) FestivalRoute.Steer(r,Course,dt,Racers);
                else DrivePass(r, dt);
                return;
            }
            r.Driver.Update(dt, obstacles);
            if (r.Driver.Hopeless) r.Driver.Unstick();
        }

        // Aim at the curved road, not the straight chord between two checkpoints.
        // The same suspension, tyres and collision solver drive all four cars.
        void DrivePass(TownRacer r, double dt)
        {
            Car c = r.Car;
            int dir = Course.PassDirection;
            double u = -c.Pos.X, look = Mathx.Clamp(c.Speed*.57, 11, 17);
            double dz = RouteCenter(u+dir*look) + r.Lane - c.Pos.Z;
            double error = Mathx.WrapAngle(Math.Atan2(-dir*look, dz) - c.Heading);
            c.Steer = Mathx.Clamp(2.75*error, -1, 1);
            double bend = Math.Abs(RouteHeading(u+dir*32)-RouteHeading(u));
            double target = (32 - 17*Math.Min(.72, bend)) * c.TopMul;
            if (Math.Abs(error)>.5) target = 13;
            c.Throttle = Mathx.Clamp((target-c.Speed)*.35, 0, 1);
            c.Brake = c.Speed > target+2 ? Math.Min(.7, (c.Speed-target)*.07) : 0;
            bool stuck = c.Speed < 2 || Math.Abs(error)>1.5 || (u+Checkpoints[r.Cp].X)*dir > 11;
            r.Stalled = stuck ? r.Stalled+dt : 0;
            if (r.Stalled > 2.5 && c.WreckT <= 0) RecoverPass(r);
        }

        public void RecoverPass(TownRacer r)
        {
            if(Course.FestivalGates!=null)
            {
                FestivalRoute.Recover(r,Course,Racers);
                return;
            }
            double u = r.Cp == 0 ? -TownLayout.LX(Course.StartI) : -Checkpoints[r.Cp-1].X;
            int dir = Course.PassDirection;
            for (int i=0; i<5; i++)
            {
                double z = RouteCenter(u)+r.Lane;
                if (!Racers.Exists(o => o != r && Math.Abs(o.Car.Pos.X+u)<7 && Math.Abs(o.Car.Pos.Z-z)<3)) break;
                u -= dir*8;
            }
            r.Car.Place(-u, RouteCenter(u)+r.Lane, RouteHeading(u)+(dir<0 ? Math.PI : 0));
            r.Stalled = 0;
        }

        // The order of the race (modes.js update): finished racers by their times, and the rest by how far they have got.
        static double OrderCompare(TownRacer a, TownRacer b)
        {
            return a.Done && b.Done ? a.Time - b.Time : b.Prog - a.Prog;
        }

        // The order of the results table (modes.js results): the same, with the finished racers first.
        static double RowCompare(TownRacer a, TownRacer b)
        {
            if (a.Done && b.Done) return a.Time - b.Time;
            if (a.Done) return -1;
            if (b.Done) return 1;
            return b.Prog - a.Prog;
        }

        // JavaScript's sort is stable, and an insertion sort gives the same order for four racers.
        static List<TownRacer> Ranked(List<TownRacer> racers, Func<TownRacer, TownRacer, double> compare)
        {
            var sorted = new List<TownRacer>(racers);
            for (int i = 1; i < sorted.Count; i++)
            {
                TownRacer x = sorted[i];
                int j = i - 1;
                while (j >= 0 && compare(sorted[j], x) > 0)
                {
                    sorted[j + 1] = sorted[j];
                    j--;
                }
                sorted[j + 1] = x;
            }
            return sorted;
        }

        // PLAYER_CARS in vehicles.js, without the player's own type: the rivals, in that order.
        static string[] RivalTypes(string playerType)
        {
            var rivals = new List<string>();
            foreach (string type in new[] { "jumper", "zippy", "sundae", "hotdog" })
            {
                if (type != playerType) rivals.Add(type);
            }
            return rivals.ToArray();
        }

        // RIVAL_NAMES in modes.js.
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

        // The banner for a finishing place in a checkpoint race.
        static string PlaceBanner(int place)
        {
            switch (place)
            {
                case 1: return "1st!";
                case 2: return "2nd!";
                case 3: return "3rd!";
                default: return "4th";
            }
        }

        // The place in words, for the results' title.
        static string PlaceWord(int place)
        {
            switch (place)
            {
                case 1: return "1st";
                case 2: return "2nd";
                case 3: return "3rd";
                default: return "4th";
            }
        }
    }
}
