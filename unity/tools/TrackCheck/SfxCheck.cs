using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using WackyTown.Sound;
using WackyTown.WebAudio;

// The sound scenario of dump_sfx_js.mjs, through Sfx.cs. --sfx <out.log> writes each call the context gets as a line, for diff
// against the JavaScript log (the same format, the same seeded random numbers, the same clock and timers).
// --sfx-render <out.wav> runs the same scenario through the renderer as well, reports levels and the cost of rendering, and
// writes what it made as a WAV, so the sounds can be listened to.
public static class SfxCheck
{
    const double DT = 0.02;
    const int Frames = 900;
    const int Rate = 48000;

    sealed class TimerEntry
    {
        public int Id;
        public double Due;
        public Action Fn;
    }

    // mulberry32, the same generator as the mock's in dump_sfx_js.mjs
    sealed class Mulberry32
    {
        uint a;

        public Mulberry32(uint seed)
        {
            a = seed;
        }

        public double Next()
        {
            unchecked
            {
                a += 0x6D2B79F5u;
                uint t = (a ^ (a >> 15)) * (1u | a);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }

    // The clock and the timers of the scenario: a timer runs when the clock reaches it (ties in order of creation).
    sealed class Clock
    {
        public readonly List<TimerEntry> Timers = new List<TimerEntry>();
        public int TimerId;
        public Action<string> Log;
        public AudioContext Ctx;

        public void Hook(Sfx sfx)
        {
            sfx.SetTimeout = (ms, fn) =>
            {
                TimerId++;
                Timers.Add(new TimerEntry { Id = TimerId, Due = Ctx.CurrentTime + ms / 1000.0, Fn = fn });
                Log("timeout " + TimerId.ToString(CultureInfo.InvariantCulture) + " " + ms.ToString(CultureInfo.InvariantCulture));
                return TimerId;
            };
            sfx.ClearTimeout = id =>
            {
                int k = Timers.FindIndex(t => t.Id == id);
                if (k >= 0)
                {
                    Timers.RemoveAt(k);
                    Log("clear " + id.ToString(CultureInfo.InvariantCulture));
                }
            };
        }

        public void FireDue()
        {
            for (;;)
            {
                int best = -1;
                for (int k = 0; k < Timers.Count; k++)
                {
                    TimerEntry t = Timers[k];
                    if (t.Due > Ctx.CurrentTime) continue;
                    if (best < 0 || t.Due < Timers[best].Due || (t.Due == Timers[best].Due && t.Id < Timers[best].Id)) best = k;
                }
                if (best < 0) return;
                TimerEntry due = Timers[best];
                Timers.RemoveAt(best);
                Log("fire " + due.Id.ToString(CultureInfo.InvariantCulture));
                due.Fn();
            }
        }
    }

    // the scenario's cars: arithmetic only, so the numbers are the same in both languages
    static SfxCar CarAt(int f)
    {
        if (f < 150)
            return new SfxCar { Type = "jumper", SpecTop = 35, Speed = 2 + f * 0.2, Throttle = 1, Brake = 0, OnGround = true, Slip = 2, FreeRev = 0, Dmg = 0 };
        if (f < 300)
            return new SfxCar { Type = "zippy", SpecTop = 60, Speed = 30 + (f - 150) * 0.1, Throttle = f < 200 ? 0.9 : 0.3, Brake = 0, OnGround = f % 7 != 0, Slip = (f % 5) * 2.5, FreeRev = 0, Dmg = 0 };
        if (f < 400)
            return new SfxCar { Type = "sundae", SpecTop = 40, Speed = f < 330 ? 12 : f < 360 ? -2 : 8, Throttle = 0.4, Brake = f >= 300 && f < 320 ? 0.8 : 0, OnGround = true, Slip = 1, FreeRev = 0, Dmg = 0 };
        if (f < 500)
            return new SfxCar { Type = "hotdog", SpecTop = 45, Speed = 20, Throttle = f < 420 ? 0.95 : f < 430 ? 0.05 : 0.5, Brake = 0, OnGround = f < 470, Slip = 7, FreeRev = 0, Dmg = f >= 445 && f < 460 ? 0.9 : 0 };
        return null;
    }

    static void Events(Sfx sfx, int f, AudioContext ctx)
    {
        if (f == 100) sfx.Hit("jumper", 9);
        if (f == 160) sfx.Land("zippy", 9);
        if (f == 220) sfx.Hit("zippy", 12);
        if (f == 340) sfx.Land("sundae", 12);
        if (f == 490) sfx.Hit("hotdog", 6);
        if (f == 560) sfx.Showcase("police");
        if (f == 600) sfx.SirenLevel(0.8);
        if (f == 610) { sfx.Coin(); sfx.Beep(true); sfx.Fanfare(true); }
        if (f == 612) { sfx.Fanfare(false); sfx.Fail(); sfx.Chime(); sfx.Click(); }
        if (f == 614) { sfx.Splash(); sfx.Pop(); sfx.Bell(0.8); sfx.Honk(20, 2); sfx.Honk(80, 3); }
        if (f == 616) { sfx.Rip(0.7); sfx.Fall(); sfx.Wreck(0.9); sfx.Squeak(1.2); sfx.Eek(0.9); sfx.Smash(true); sfx.Smash(false); sfx.Thump(20); }
        if (f == 618) { sfx.Boing(10); sfx.Land("jumper", 9); sfx.Land("zippy", 9); sfx.Land("sundae", 9); sfx.Land("hotdog", 9); sfx.Land("other", 9); }
        if (f == 620) { sfx.Hit("jumper", 9); sfx.Hit("zippy", 3); sfx.Hit("sundae", 9); sfx.Hit("hotdog", 6); sfx.Hit("other", 4); }
        if (f == 622) { sfx.Ability("jump", 1); sfx.Ability("nitro", 0.8); sfx.Ability("grip", 1); sfx.Ability("shock", 0.5); }
        if (f == 624) { foreach (string t in new[] { "sundae", "jumper", "zippy", "hotdog", "police", "other" }) sfx.Horn(t); }
        if (f == 630) sfx.SirenLevel(0);
        if (f == 700) sfx.SetMusic(false);
        if (f == 720) sfx.SetMusic(true);
        if (f == 740) sfx.MusicVolume(0.2);
        if (f == 760) sfx.SetEnabled(false);
        if (f == 780) sfx.SetEnabled(true);
        if (f == 800) sfx.Suspend(true);
        if (f == 820) sfx.Suspend(false);
        if (f == 850) sfx.Init(ctx);
        if (f == 870) { sfx.Noise(0.1, 0.2, "lowpass", 500, 100); sfx.Osc("sine", 300, 300, 0.2, 0.1); }
    }

    // the scenario, from the start: init, the settings, then the frames (the clock is set by the caller through step)
    static Sfx Start(AudioContext ctx, Clock clock, Mulberry32 rng)
    {
        clock.Ctx = ctx;
        var sfx = new Sfx { Rand = rng.Next };
        clock.Hook(sfx);
        sfx.Init(ctx);
        sfx.SetEnabled(true);
        sfx.SetMusic(true);
        sfx.MusicVolume(0.4);
        return sfx;
    }

    public static int Run(string outFile, TextWriter console)
    {
        var lines = new List<string>();
        var ctx = new AudioContext(Rate) { Log = lines.Add };
        var clock = new Clock { Log = lines.Add };
        var sfx = Start(ctx, clock, new Mulberry32(12345));
        for (int f = 0; f < Frames; f++)
        {
            ctx.CurrentTime = f * DT;
            clock.FireDue();
            if (f % 2 == 0) sfx.Schedule();
            SfxCar car = CarAt(f);
            sfx.Drive(car, car != null, DT);
            Events(sfx, f, ctx);
        }
        File.WriteAllText(outFile, string.Join("\n", lines) + "\n");
        console.WriteLine("wrote " + lines.Count.ToString(CultureInfo.InvariantCulture) + " lines to " + outFile);
        return 0;
    }

    // the same scenario through the renderer: each frame is 20 ms of audio, rendered after the frame's calls
    public static int Render(string wavFile, TextWriter console)
    {
        var ctx = new AudioContext(Rate);
        var clock = new Clock { Log = line => { } };
        var sfx = Start(ctx, clock, new Mulberry32(12345));
        const int perFrame = Rate / 50;
        var buf = new float[perFrame];
        var all = new List<float>(Frames * perFrame);
        var segRms = new double[7];
        var segPeak = new double[7];
        var segCount = new int[7];
        int nan = 0;
        double peak = 0;
        var clockWatch = new Stopwatch();
        for (int f = 0; f < Frames; f++)
        {
            clock.FireDue();
            if (f % 2 == 0) sfx.Schedule();
            SfxCar car = CarAt(f);
            sfx.Drive(car, car != null, DT);
            Events(sfx, f, ctx);
            clockWatch.Start();
            ctx.Render(buf, 1, perFrame);
            clockWatch.Stop();
            int seg = f < 150 ? 0 : f < 300 ? 1 : f < 400 ? 2 : f < 500 ? 3 : f < 560 ? 4 : f < 700 ? 5 : 6;
            for (int i = 0; i < perFrame; i++)
            {
                float v = buf[i];
                if (float.IsNaN(v) || float.IsInfinity(v)) { nan++; continue; }
                double a = Math.Abs(v);
                all.Add(v);
                segRms[seg] += v * (double)v;
                segCount[seg]++;
                if (a > segPeak[seg]) segPeak[seg] = a;
                if (a > peak) peak = a;
            }
        }
        string[] names = { "jumper, 0 to 3 s", "zippy", "sundae", "hotdog", "drive off", "showcase (police)", "music and the rest" };
        for (int s = 0; s < 7; s++)
        {
            double rms = segCount[s] > 0 ? Math.Sqrt(segRms[s] / segCount[s]) : 0;
            console.WriteLine(names[s] + ": rms " + rms.ToString("F4", CultureInfo.InvariantCulture) + ", peak " + segPeak[s].ToString("F3", CultureInfo.InvariantCulture));
        }
        double seconds = Frames * DT;
        console.WriteLine("samples " + all.Count.ToString(CultureInfo.InvariantCulture) + ", nan or infinite " + nan.ToString(CultureInfo.InvariantCulture) + ", peak " + peak.ToString("F3", CultureInfo.InvariantCulture));
        console.WriteLine("render time " + clockWatch.Elapsed.TotalMilliseconds.ToString("F0", CultureInfo.InvariantCulture) + " ms for " + seconds.ToString("F1", CultureInfo.InvariantCulture) + " s of sound");
        WriteWav(wavFile, all, Rate);
        console.WriteLine("wrote " + wavFile);
        return nan == 0 ? 0 : 1;
    }

    static void WriteWav(string path, List<float> samples, int rate)
    {
        using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var w = new BinaryWriter(fs))
        {
            int dataBytes = samples.Count * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataBytes);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(dataBytes);
            foreach (float v in samples)
            {
                double c = Math.Max(-1, Math.Min(1, v));
                w.Write((short)Math.Round(c * 32767));
            }
        }
    }
}
