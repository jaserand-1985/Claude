using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Town;

// --joyride runs the joyride mode (Driving/JoyrideMode.cs) through the same scripted drive as tools/town/dump_joyride_js.mjs, which runs
// modes.js's JoyrideMode with a fake game. Both print the same lines, so compare them with diff. It needs no data files, so Program.cs
// handles it first.
public static class JoyrideCheck
{
    const int Steps = 1800;
    const double Dt = 1.0 / 60.0;

    // The game as the joyride sees it: the car, the town, a store in memory, and a log of what it was asked to show and to do.
    sealed class FakeGame : IJoyrideGame
    {
        readonly List<string> log;
        readonly TownLayout layout;
        readonly MemoryGameStore store = new MemoryGameStore();
        public readonly List<Action> Waiting = new List<Action>();
        public double Now;

        public FakeGame(List<string> log, TownLayout layout, Car car)
        {
            this.log = log;
            this.layout = layout;
            Player = car;
        }

        public Car Player { get; private set; }
        public TownLayout Town { get { return layout; } }
        public IGameStore Store { get { return store; } }
        public double Time { get { return Now; } }
        public double JoyrideBest { get; set; }
        public int[] JoyrideButtons { get; set; }
        public bool CopsEnabled { get; set; }

        public void CopsAddHeat(double heat) { log.Add("heat " + (long)heat); }
        public int CopsLevel() { return 0; }
        public void CopsClear() { log.Add("cops clear"); }
        public bool IsCop(Car car) { return false; }
        public IEnumerable<Car> CopCars() { return new Car[0]; }
        public void SetInputEnabled(bool on) { }
        public void ResetChase(Car car) { log.Add("chase reset " + B(car == Player)); }
        public void Big(string text, string kind) { log.Add("big " + text + " " + kind); }
        public void Popup(string text, string colour) { log.Add("popup " + text + " " + colour); }
        public void Toast(string text) { log.Add("toast " + text); }
        public void Later(double seconds, Action action) { Waiting.Add(action); }
        public void Sparkle(double x, double y, double z, int n, string colour) { log.Add("sparkle " + N(x) + " " + N(y) + " " + N(z) + " " + n + " " + colour); }
        public void Coin() { log.Add("coin"); }
        public void ShowButtons(IList<JoyButton> buttons, double time) { }
        public void HideMarks() { log.Add("hide marks"); }
    }

    public static int Run(TextWriter o)
    {
        var log = new List<string>();
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var car = new Car("jumper", CarSpec.Stock("jumper"), 1.2, () => 0.5);
        car.Bind(layout, builder);
        var game = new FakeGame(log, layout, car);
        var mode = new JoyrideMode(game);
        log.Add("start buttons " + mode.Buttons.Count);
        mode.Start();

        for (int step = 1; step <= Steps; step++)
        {
            double time = step * Dt;
            game.Now = time;
            // the car goes round the middle of the town at 40 m, with its speed, its slip and its air by the time (the order matters:
            // the height uses the last step's ground contact, as the JavaScript does)
            car.Pos.X = 40 * JsMath.Cos(time * 0.2);
            car.Pos.Z = 40 * JsMath.Sin(time * 0.2);
            car.Pos.Y = 0.3 + (car.OnGround ? 0 : 0.6 * JsMath.Sin(time * 5));
            car.Speed = 10 + 5 * JsMath.Sin(time / 3);
            car.Slip = JsMath.Sin(time * 1.7) > 0.6 ? 6 : 1;
            car.OnGround = step % 90 < 80;

            if (step % 37 == 0) mode.OnSmash(Prop(step), car);
            if (step % 53 == 0) mode.OnKnock(car);
            if (step % 61 == 0) mode.OnBonk(step % 2 == 0, car);
            if (step % 71 == 0) mode.OnLand(car, 1.2 + (step % 5) * 0.3);
            if (step % 97 == 0) log.Add("wreck self " + B(mode.OnWreck(car, null)));
            if (step % 113 == 0) log.Add("wreck other " + B(mode.OnWreck(null, car)));
            if (step % 150 == 0) mode.OnEscaped(1 + step % 3);
            if (step % 300 == 0) mode.OnBusted();
            if (step == 96)
            {
                log.Add("timers " + game.Waiting.Count);
                Action[] due = game.Waiting.ToArray();
                game.Waiting.Clear();
                foreach (Action a in due) a();
            }
            if (step % 400 == 0)
            {
                JoyButton b = mode.Buttons[(step / 400) % mode.Buttons.Count];
                car.Pos.X = b.X;
                car.Pos.Z = b.Z;
                car.Pos.Y = b.Y - 1;
                log.Add("teleport " + b.I);
            }

            mode.Update(Dt);

            if (step % 300 == 0)
            {
                JoyHud h = mode.Hud();
                log.Add("hud " + step + " score " + (long)mode.Score + " best " + (long)mode.Best + " combo " + N(mode.Combo)
                    + " buttons " + h.Buttons + " of " + h.Of + " heat " + h.Heat + " comboT " + N(mode.ComboT)
                    + " driftT " + N(mode.DriftT) + " driftPts " + N(mode.DriftPts) + " smashed " + mode.Smashed + " t " + N(mode.T));
                List<MapMark> marks = mode.MapMarks();
                log.Add("map " + step + " " + marks.Count);
                foreach (MapMark m in marks) log.Add("mark " + N(m.X) + " " + N(m.Z) + " " + m.Kind);
                log.Add("bank " + step + " " + Garage.Bank(game.Store));
            }
        }

        foreach (JoyButton b in mode.Buttons)
        {
            log.Add("button " + b.I + " " + N(b.X) + " " + N(b.Z) + " " + N(b.Y) + " " + (b.Got ? 1 : 0));
        }
        log.Add("end best " + (long)game.JoyrideBest + " buttons [" + Join(game.JoyrideButtons) + "] bank " + Garage.Bank(game.Store));
        foreach (string line in log) o.WriteLine(line);
        return 0;
    }

    // the prop the scene smashes at this step (the JavaScript's { def: { pts }, type })
    static PropInstance Prop(int step)
    {
        return new PropInstance { Type = step % 2 == 1 ? "lamp" : "hydrant", Def = new PropKind { Pts = 10 + step % 7 } };
    }

    // a boolean as the JavaScript writes it
    static string B(bool v)
    {
        return v ? "true" : "false";
    }

    // A number as the JavaScript check writes it: nine decimals, and no minus sign on a zero.
    static string N(double v)
    {
        return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
    }

    // the numbers as the JavaScript array's join(',') writes them
    static string Join(int[] values)
    {
        if (values == null) return "";
        var parts = new string[values.Length];
        for (int i = 0; i < values.Length; i++) parts[i] = values[i].ToString(CultureInfo.InvariantCulture);
        return string.Join(",", parts);
    }
}
