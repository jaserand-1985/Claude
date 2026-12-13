using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // One golden button of the joyride (modes.js BUTTON_SPOTS): its number, where it is, how high it is, and whether it has been found.
    public sealed class JoyButton
    {
        public int I;
        public double X, Z, Y;
        public bool Got;
    }

    // A mark on the map (modes.js mapMarks): where it is, and what it is.
    public struct MapMark
    {
        public double X, Z;
        public string Kind;
        public string Colour;   // a rival's car colour in a race; null for the kind's own colour
    }

    // What the joyride's screen shows (modes.js hud).
    public struct JoyHud
    {
        public double Score, Best, Combo;
        public int Buttons, Of, Heat;
    }

    // What the joyride asks of the game (modes.js's g): the player's car, the town, the store, the cops, the screen, the sound, the
    // particles and the marks on the map. The game supplies them; the check supplies fakes.
    public interface IJoyrideGame
    {
        Car Player { get; }
        TownLayout Town { get; }
        IGameStore Store { get; }
        double Time { get; }

        // store 'best.joyride' and store 'buttons': the best score, and the numbers of the golden buttons found
        double JoyrideBest { get; set; }
        int[] JoyrideButtons { get; set; }

        bool CopsEnabled { get; set; }
        void CopsAddHeat(double heat);
        int CopsLevel();
        void CopsClear();
        // g.cops.list.some(k => k.car === car), and the cars of the cops in order (for the map)
        bool IsCop(Car car);
        IEnumerable<Car> CopCars();

        void SetInputEnabled(bool on);
        void ResetChase(Car car);
        void Big(string text, string kind);
        void Popup(string text, string colour);
        void Toast(string text);
        // setTimeout(action, seconds * 1000)
        void Later(double seconds, Action action);
        void Sparkle(double x, double y, double z, int n, string colour);
        void Coin();
        void ShowButtons(IList<JoyButton> buttons, double time);
        void HideMarks();
    }

    // modes.js's JoyrideMode: the joyride, where the player smashes things for points, finds the golden buttons and keeps away from the
    // cops. Its numbers are doubles, as the JavaScript's are. Math.round is written as floor(x + 0.5), which is what it does for these.
    public sealed class JoyrideMode
    {
        readonly IJoyrideGame g;

        public double Score;
        public double Best;
        public double Combo = 1;
        public double ComboT;
        public double DriftT;
        public double DriftPts;
        public int Smashed;
        public readonly List<JoyButton> Buttons = new List<JoyButton>();
        public double T;

        public JoyrideMode(IJoyrideGame game)
        {
            g = game;
            Best = game.JoyrideBest;
            var got = new HashSet<int>(game.JoyrideButtons ?? new int[0]);
            double[][] spots = ButtonSpots();
            for (int i = 0; i < spots.Length; i++)
            {
                double[] s = spots[i];
                double y = s.Length > 2 ? s[2] : game.Town.GroundAt(s[0], s[1]).H + 1.4;
                Buttons.Add(new JoyButton { I = i, X = s[0], Z = s[1], Y = y, Got = got.Contains(i) });
            }
        }

        // modes.js's title and kind
        public string Title { get { return "Joyride"; } }
        public string Kind { get { return "joyride"; } }

        // start(): the car is put on the road, the chase camera follows it, the cops come after it, and the welcome shows, with its
        // tips a moment later.
        public void Start()
        {
            Car p = g.Player;
            p.Place(-30, 3, Math.PI / 2);
            g.ResetChase(p);
            g.SetInputEnabled(true);
            g.CopsEnabled = true;
            g.Big("Joyride!", "go");
            g.Later(1.6, () => g.Toast("Smash stuff for points, find the golden buttons, and keep away from the Fuzz!"));
        }

        // add(pts, label, colour): the points, with the combo, go to the score, to the garage's bank, and to the best.
        void Add(double pts, string label, string colour = "#ffd23f")
        {
            double p = Math.Floor(pts * Combo + 0.5);
            Score += p;
            Garage.Earn(g.Store, (int)p);
            g.Popup("+" + (long)p + " " + label, colour);
            ComboT = 3.2;
            Combo = Math.Min(5, Combo + 0.25);
            if (Score > Best)
            {
                Best = Score;
                g.JoyrideBest = Best;
            }
        }

        // onSmash(prop, car): a prop the player knocked over is worth its points, and the cops hear about it.
        public void OnSmash(PropInstance prop, Car car)
        {
            if (car != g.Player) return;
            Smashed++;
            Add(prop.Def.Pts, prop.Type == "lamp" ? "LAMP" : prop.Type.ToUpperInvariant());
            g.CopsAddHeat(3);
        }

        // onKnock(tc, car): a traffic car the player knocked loose.
        public void OnKnock(Car car)
        {
            if (car != g.Player) return;
            Add(20, "BUMP!", "#7fc8f0");
            g.CopsAddHeat(8);
        }

        // onBonk(p, car): a townsperson the player bonked. blast is the bonk's blast flag (main.js: a bonk from a car's blast).
        public void OnBonk(bool blast, Car car)
        {
            if (car != g.Player) return;
            g.Popup("Oops! Sorry!", "#f7a1c4");
            g.CopsAddHeat(blast ? 5 : 14);
        }

        // onLand(car, e): a landing after at least 0.9 s in the air.
        public void OnLand(Car car, double air)
        {
            if (car != g.Player || air < 0.9) return;
            Add(Math.Floor(air * 45 + 0.5), air > 2 ? "HUGE AIR!" : "BIG AIR", "#8fd6b4");
        }

        // onBusted(): the cops catch the player, who pays a fine of a fifth of the score (at least 50 points).
        public void OnBusted()
        {
            double lose = Math.Max(50, Math.Floor(Score * 0.2 + 0.5));
            Score = Math.Max(0, Score - lose);
            Combo = 1;
            g.Big("BUSTED!", "bad");
            g.Popup("-" + (long)lose + " fine", "#e84a5f");
        }

        // onWreck(car, by): a car burst (by: the car that knocked it to bits, or null). Wrecking yourself costs the combo; wrecking a cop
        // pays, and brings more of them. It returns whether the joyride counted the wreck.
        public bool OnWreck(Car car, Car by)
        {
            if (car == g.Player)
            {
                Combo = 1;
                ComboT = 0;
                return true;
            }
            if (by == g.Player && g.IsCop(car))
            {
                Add(250, "COP WRECKED!", "#ff8a3d");
                g.CopsAddHeat(20);
                return true;
            }
            return false;
        }

        // onEscaped(level): the player gets away from the cops.
        public void OnEscaped(int level)
        {
            g.Big("Got away!", "go");
            Add(150 * level, "ESCAPE", "#8fd6b4");
        }

        // update(dt): the combo runs down, the drifts pay, the golden buttons are found, and the buttons go to the map.
        public void Update(double dt)
        {
            Car p = g.Player;
            T += dt;
            if (ComboT > 0)
            {
                ComboT -= dt;
                if (ComboT <= 0) Combo = 1;
            }

            // drifting
            if (p.OnGround && p.Slip > 4.5 && Math.Abs(p.Speed) > 9)
            {
                DriftT += dt;
                DriftPts += dt * Math.Abs(p.Speed) * 1.2;
            }
            else
            {
                if (DriftT > 0.9) Add(Math.Floor(DriftPts + 0.5), "DRIFT", "#c3aed6");
                DriftT = 0;
                DriftPts = 0;
            }

            // golden buttons
            foreach (JoyButton b in Buttons)
            {
                if (b.Got) continue;
                double dx = p.Pos.X - b.X, dz = p.Pos.Z - b.Z;
                if (dx * dx + dz * dz < 3.6 * 3.6 && Math.Abs(p.Pos.Y + 1 - b.Y) < 3.2)
                {
                    b.Got = true;
                    g.JoyrideButtons = FoundNumbers();
                    g.Sparkle(b.X, b.Y, b.Z, 30, "#ffd23f");
                    g.Coin();
                    int n = FoundCount();
                    g.Big(n == Buttons.Count ? "All the buttons!" : "Golden button " + n + "/" + Buttons.Count, "cp");
                    Add(n == Buttons.Count ? 2000 : 100, "BUTTON", "#ffd23f");
                }
            }
            g.ShowButtons(Buttons, g.Time);
        }

        // hud(): the score, the best, the combo, the buttons found out of all, and the cops' level.
        public JoyHud Hud()
        {
            return new JoyHud
            {
                Score = Score, Best = Best, Combo = Combo,
                Buttons = FoundCount(), Of = Buttons.Count, Heat = g.CopsLevel(),
            };
        }

        // mapMarks(): the golden buttons not found yet, then the cops.
        public List<MapMark> MapMarks()
        {
            var o = new List<MapMark>();
            foreach (JoyButton b in Buttons)
            {
                if (!b.Got) o.Add(new MapMark { X = b.X, Z = b.Z, Kind = "button" });
            }
            foreach (Car c in g.CopCars())
            {
                o.Add(new MapMark { X = c.Pos.X, Z = c.Pos.Z, Kind = "cop" });
            }
            return o;
        }

        // cleanup(): the cops go, and the marks come off the map.
        public void Cleanup()
        {
            g.CopsClear();
            g.CopsEnabled = false;
            g.HideMarks();
        }

        int FoundCount()
        {
            int n = 0;
            foreach (JoyButton b in Buttons)
            {
                if (b.Got) n++;
            }
            return n;
        }

        // the numbers of the buttons found, in order (store 'buttons')
        int[] FoundNumbers()
        {
            var o = new List<int>();
            foreach (JoyButton b in Buttons)
            {
                if (b.Got) o.Add(b.I);
            }
            return o.ToArray();
        }

        // How many golden buttons there are to find.
        public static int ButtonCount { get { return ButtonSpots().Length; } }

        // modes.js BUTTON_SPOTS: x and z, and a height for some of them (the others sit 1.4 m above the ground)
        static double[][] ButtonSpots()
        {
            return new double[][]
            {
                new double[] { 0, 90 }, new double[] { -60, 96, 6.2 }, new double[] { 120, -120 }, new double[] { -240, 212 },
                new double[] { 240, 150 }, new double[] { 300, -300 }, new double[] { -300, 300 }, new double[] { -300, -300 },
                new double[] { 300, 300 }, new double[] { 0, -326 }, new double[] { 328, 0 }, new double[] { -303, -138, 5.2 },
                new double[] { 303, 132, 5.2 }, new double[] { 60, -60 }, new double[] { -120, -90 }, new double[] { -150, -60 },
                new double[] { 90, 240 }, new double[] { 180, 90 }, new double[] { -180, 90 }, new double[] { 0, 0 },
            };
        }
    }
}
