using System;
using System.Globalization;
using System.IO;
using WackyTown.Driving;

// --controls runs scripted frames of keys and gamepad through the game's controls (DriveKeys, GamepadMap and SteerSmoothing.FromInput) and
// prints the steer, throttle, brake and handbrake of each frame. tools/town/dump_controls_js.mjs runs the same frames (the same table, below)
// through input.js's update, so the two can be compared with diff. It needs no data files.
public static class ControlsCheck
{
    sealed class Seg
    {
        public int Frames;
        public string[] Keys;   // the keys held in these frames
        public double[] Pad;    // the gamepad: stick x, left trigger, right trigger, A, B, X and right bumper; null when there is no gamepad
    }

    static Seg S(int frames, string keys, double[] pad)
    {
        return new Seg { Frames = frames, Keys = keys == null ? new string[0] : keys.Split(','), Pad = pad };
    }

    // the frames, in order; dt is 1/60 s for each
    static readonly Seg[] Segments =
    {
        S(30, "ArrowLeft", null),
        S(30, "KeyD", null),
        S(20, "KeyA,KeyD", null),
        S(40, null, null),
        S(20, null, new double[] { 0.6, 0, 0, 0, 0, 0, 0 }),
        S(10, null, new double[] { 0.05, 0, 0, 0, 0, 0, 0 }),
        S(20, "ArrowLeft", new double[] { -0.9, 0, 0, 0, 0, 0, 0 }),
        S(20, null, new double[] { 0, 0, 0.4, 0, 0, 0, 0 }),
        S(20, "ArrowUp", new double[] { 0, 0.7, 0, 0, 0, 0, 0 }),
        S(20, "Space", new double[] { 0, 0, 0, 1, 0, 0, 0 }),
        S(20, null, new double[] { 0, 0, 0, 0, 0, 1, 0 }),
        S(20, "ShiftLeft", new double[] { 0.3, 0, 0, 0, 0.3, 0, 1 }),
        S(10, null, new double[] { -0.12, 0, 0, 0, 0, 0, 0 }),
        S(10, "KeyD", new double[] { -0.5, 0, 0, 0, 0, 0, 0 }),
        S(30, null, null),
    };

    static bool Held(Seg s, string key)
    {
        return Array.IndexOf(s.Keys, key) >= 0;
    }

    public static int Run(TextWriter o)
    {
        const double dt = 1.0 / 60;
        double steer = 0;
        int frame = 0;
        foreach (Seg s in Segments)
        {
            for (int n = 0; n < s.Frames; n++, frame++)
            {
                var k = new DriveKeys();
                k.Left = Held(s, "ArrowLeft") || Held(s, "KeyA");
                k.Right = Held(s, "ArrowRight") || Held(s, "KeyD");
                k.Gas = Held(s, "ArrowUp") || Held(s, "KeyW");
                k.Brake = Held(s, "ArrowDown") || Held(s, "KeyS");
                k.Handbrake = Held(s, "Space") || Held(s, "ShiftLeft");
                if (s.Pad != null) GamepadMap.Apply(ref k, s.Pad[0], s.Pad[1], s.Pad[2], s.Pad[3], s.Pad[4], s.Pad[5], s.Pad[6]);
                steer = SteerSmoothing.FromInput(steer, k.Left, k.Right, k.PadSteer, dt);
                o.WriteLine("frame " + frame + " " + F(steer) + " " + F(k.GasAmount) + " " + F(k.BrakeAmount) + " " + (k.Handbrake ? 1 : 0));
            }
        }
        return 0;
    }

    // Numbers as the dump writes them: six decimals, and no minus sign on a zero, as toFixed writes it.
    static string F(double v)
    {
        if (Math.Abs(v) < 5e-7) v = 0;
        return v.ToString("F6", CultureInfo.InvariantCulture);
    }
}
