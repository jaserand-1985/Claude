using System;
using System.Globalization;
using System.IO;
using WackyTown.Driving;

// --touch runs the events of tools/town/touch_script.txt through the touch controls (Driving/TouchPads.cs: the two steering pads, the brake and
// gas pedals, the drift, the horn and the special, placed as style.css places them) and prints the state of each frame. The script is the one
// that tools/town/dump_touch_js.mjs reads, which runs the same events through input.js's bindTouch, so the two can be compared with diff. The
// script is found from the current folder upwards, so the check runs from the repository root or from this project's folder. It needs no data
// files.
public static class TouchCheck
{
    public static int Run(TextWriter o)
    {
        string path = FindScript();
        if (path == null)
        {
            Console.Error.WriteLine("touch_script.txt not found: run from the repository, or from unity/tools/TrackCheck.");
            return 1;
        }

        TouchPads touch = null;
        int frame = 0;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
            string[] p = line.Split(' ');
            if (touch == null && p[0] != "v") throw new InvalidDataException("touch script: " + line + " comes before the view");
            switch (p[0])
            {
                case "v":
                    touch = new TouchPads(TouchPads.Layout(Num(p[1]), Num(p[2]), Num(p[3]), Num(p[4]), Num(p[5])));
                    break;
                case "d":
                    touch.Down(Id(p[1]), Num(p[2]), Num(p[3]));
                    break;
                case "m":
                    touch.Move(Id(p[1]), Num(p[2]), Num(p[3]));
                    break;
                case "u":
                    touch.Up(Id(p[1]));
                    break;
                case "f":
                    // the state of the frame, then the presses are cleared, as input.js's take() clears its actions
                    o.WriteLine("frame " + frame + " " + Bit(touch.Left) + " " + Bit(touch.Right) + " " + Bit(touch.Gas) + " " + Bit(touch.Brake)
                        + " " + Bit(touch.Drift) + " " + Bit(touch.Horn) + " " + Bit(touch.Ability) + " " + Bit(touch.HornPressed)
                        + " " + Bit(touch.AbilityPressed));
                    touch.BeginFrame();
                    frame++;
                    break;
                default:
                    throw new InvalidDataException("touch script: unknown line " + line);
            }
        }
        return 0;
    }

    // unity/tools/town/touch_script.txt, looked for in the current folder and then in the folder the program runs from, and each folder above them
    static string FindScript()
    {
        foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (DirectoryInfo dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "unity", "tools", "town", "touch_script.txt");
                if (File.Exists(candidate)) return candidate;
            }
        }
        return null;
    }

    static double Num(string s)
    {
        return double.Parse(s, CultureInfo.InvariantCulture);
    }

    static int Id(string s)
    {
        return int.Parse(s, CultureInfo.InvariantCulture);
    }

    static int Bit(bool b)
    {
        return b ? 1 : 0;
    }
}
