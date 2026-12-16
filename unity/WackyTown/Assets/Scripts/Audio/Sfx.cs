using System;
using System.Collections.Generic;
using WackyTown.WebAudio;

namespace WackyTown.Sound
{
    // The sound effects and music of audio.js, ported call for call: the same nodes are made, connected and scheduled in the same
    // order, with the same numbers, so the calls this makes can be compared with the ones audio.js makes (see
    // unity/tools/audio/dump_sfx_js.mjs and TrackCheck's SfxCheck). What the browser does for audio.js is done by the host:
    //   Rand           Math.random
    //   SetTimeout     setTimeout (milliseconds in, an id out); ClearTimeout is clearTimeout
    //   Schedule()     is called about every 40 ms, as audio.js's setInterval does
    //   Ctx.CurrentTime is ctx.currentTime
    // The host calls the context under its Sync lock, because the audio thread renders while the game makes sounds.
    public sealed class Sfx
    {
        internal const double EngineTrim = 0.85;   // every engine is trimmed by this (1 was the old level)

        // the host's hooks
        public Func<double> Rand = () => 0.5;
        public Func<double, Action, int> SetTimeout = (ms, fn) => 0;
        public Action<int> ClearTimeout = id => { };

        public AudioContext Ctx;
        public bool Enabled = true, MusicOn = true;
        public double Vol = 0.85;
        public double? MusicLevel;   // set by musicVolume; the music sits at 0.3 until then

        // the graph, as init makes it
        internal GainNode Master, Bus, MBus;
        internal AudioBuffer NoiseBuf;
        internal OscillatorNode TOsc;   // Zippity's turbo whistle
        internal GainNode TG;
        internal NoiseLoop Sq, Wind, Siz;   // tyre squeal, wind and the Hot Dogger's sizzle
        internal GainNode SizM;
        internal OscillatorNode SOsc, SLfo;   // the siren
        internal GainNode SG;

        // the state audio.js keeps on the Sfx object
        internal readonly EngineState St = new EngineState();   // engineNote's state: this.gearIdx, this.m, this.shiftT and the rest
        internal EngineVoice Voice;
        internal string EngType;
        internal double LastThr, LastBrk, BeepT;
        internal DemoState Demo;
        internal int HornTimer;   // 0: none
        internal int Step;
        internal double NextT;
        public double F, Rev;   // the engine's pitch (Hz) and revs (0 to 1) last sounded, and its gear
        public int Gear;

        readonly Dictionary<string, WaveEntry> waves = new Dictionary<string, WaveEntry>();
        readonly Dictionary<string, EngineKind> engines;
        readonly Dictionary<string, VoiceKind> voices;
        readonly EngineNote note = new EngineNote();
        readonly int[][] melody;
        readonly int[][] chords = {
            new[] { 48, 52, 55 }, new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 43, 47, 50 },
            new[] { 48, 52, 55 }, new[] { 45, 48, 52 }, new[] { 41, 45, 48, 43, 47, 50 }, new[] { 48, 52, 55 }
        };

        public Sfx()
        {
            melody = BuildMelody();
            engines = new Dictionary<string, EngineKind>
            {
                // each kind of engine is built differently, not just tuned: see the comments in audio.js
                ["jumper"] = new EngineKind { Voice = "scooter", Gears = 7, Idle = 92, Red = 300, PuttDiv = 6 },
                ["zippy"] = new EngineKind { Voice = "race", Gears = 10, Idle = 78, Red = 370, PuttDiv = 6, Turbo = true },
                ["sundae"] = new EngineKind { Voice = "diesel", Gears = 6, Idle = 30, Red = 108, PuttDiv = 2, Airbrake = true, Beeper = true },
                ["hotdog"] = new EngineKind { Voice = "v8", Gears = 8, Idle = 38, Red = 178, PuttDiv = 4, Lope = true, Pops = true, Sizzle = true },
                ["police"] = new EngineKind { Voice = "v8", Gears = 6, Idle = 52, Red = 205, PuttDiv = 4 },
            };
            voices = new Dictionary<string, VoiceKind>
            {
                ["scooter"] = new VoiceKind
                {
                    Tones = new[] { new Tone("pulse", 1, 1, 0), new Tone("square", 0.5, 0.25, 0) },
                    Drive = 1.6, Formant = new double[] { 1150, 2.4, 10 }, Lp = new double[] { 900, 2600, 900 }, Q = 1.5,
                    Am = "pulse35", AmDepth0 = 0.75, AmDepth1 = 0.4,
                    NoiseFilter = "highpass", NoiseHz = 2600, NoiseQ = 0.7, NoiseLevel = 0.35, NoiseGate = 0.9, Level = 1.3,
                },
                ["race"] = new VoiceKind
                {
                    Tones = new[] { new Tone("sawtooth", 1, 0.42, -3), new Tone("sawtooth", 1, 0.42, 3), new Tone("sawtooth", 2, 0.12, 0) },
                    Drive = 1.1, Formant = new double[] { -3.4, 4.5, 4 }, Lp = new double[] { 900, 1200, 400 }, Q = 0.9,
                    Am = "sine", AmDepth0 = 0.35, AmDepth1 = 0.06,
                    NoiseFilter = "highpass", NoiseHz = 5200, NoiseQ = 0.5, NoiseLevel = 0.05, NoiseGate = 0.3, Level = 0.85,
                },
                ["diesel"] = new VoiceKind
                {
                    Tones = new[] { new Tone("square", 1, 0.75, 0), new Tone("triangle", 0.5, 0.7, 0), new Tone("sawtooth", 2, 0.4, 0) },
                    Drive = 3, Formant = new double[] { 430, 1.3, 10 }, Lp = new double[] { 560, 1300, 600 }, Q = 1.2,
                    Am = "pulse15", AmDepth0 = 0.7, AmDepth1 = 0.4,
                    NoiseFilter = "bandpass", NoiseHz = 2300, NoiseQ = 1.4, NoiseLevel = 1.35, NoiseGate = 1, Level = 1.25,
                },
                ["v8"] = new VoiceKind
                {
                    Tones = new[] { new Tone("sawtooth", 1, 0.85, 0), new Tone("square", 0.5, 0.6, 0) },
                    Drive = 3.5, Formant = new double[] { 540, 1.6, 8 }, Lp = new double[] { 520, 2100, 900 }, Q = 2.5,
                    Am = "burble", AmDepth0 = 0.85, AmDepth1 = 0.35,
                    NoiseFilter = "lowpass", NoiseHz = 1100, NoiseQ = 0.8, NoiseLevel = 0.45, NoiseGate = 1, Level = 0.95,
                },
            };
        }

        // ---- set-up

        // ctx: the audio context to play into (the game makes its own, the sound checks pass one that they run)
        public void Init(AudioContext ctx)
        {
            if (Ctx != null)
            {
                if (Ctx.State == "suspended") Ctx.Resume();
                return;
            }
            if (ctx == null) return;
            AudioContext c = Ctx = ctx;
            Master = c.CreateGain(); Master.Gain.Value = Enabled ? Vol : 0;
            DynamicsCompressorNode comp = c.CreateDynamicsCompressor();
            comp.Threshold.Value = -16; comp.Ratio.Value = 5; comp.Attack.Value = 0.004; comp.Release.Value = 0.2;
            Master.Connect(comp); comp.Connect(c.Destination);
            Bus = c.CreateGain(); Bus.Connect(Master);
            MBus = c.CreateGain(); MBus.Gain.Value = MusicOn ? 0.3 : 0; MBus.Connect(Master);
            AudioBuffer nb = c.CreateBuffer(1, c.SampleRate * 2, c.SampleRate);
            float[] d = nb.GetChannelData(0);
            for (int i = 0; i < d.Length; i++) d[i] = (float)(Rand() * 2 - 1);
            NoiseBuf = nb;
            // the engine itself is an EngineVoice, made for whichever car is driving (see Drive)
            // Zippity's turbo: a breathy whistle that rises with boost
            TOsc = c.CreateOscillator(); TOsc.Type = "sine"; TOsc.Frequency.Value = 1800;
            TG = c.CreateGain(); TG.Gain.Value = 0; TOsc.Connect(TG); TG.Connect(Bus); TOsc.Start();
            // tyre squeal, wind and the Hot Dogger's sizzle: filtered noise loops
            Sq = Loop("bandpass", 1900, 7, 1);
            Wind = Loop("lowpass", 420, 0.7, 1);
            // sizzle: hissy noise that crackles, its level shaken by a very slow noise
            Siz = Loop("highpass", 3200, 0.8, 1);
            AudioBufferSourceNode shake = c.CreateBufferSource(); shake.Buffer = nb; shake.Loop = true; shake.PlaybackRate.Value = 0.012;
            SizM = c.CreateGain(); SizM.Gain.Value = 0; shake.Connect(SizM); SizM.Connect(Siz.G.Gain); shake.Start();
            // siren: nee-naw
            SOsc = c.CreateOscillator(); SOsc.Type = "triangle"; SOsc.Frequency.Value = 760;
            SLfo = c.CreateOscillator(); SLfo.Type = "square"; SLfo.Frequency.Value = 1.15;
            GainNode sl = c.CreateGain(); sl.Gain.Value = 150; SLfo.Connect(sl); sl.Connect(SOsc.Frequency);
            SG = c.CreateGain(); SG.Gain.Value = 0; SOsc.Connect(SG); SG.Connect(Bus);
            SOsc.Start(); SLfo.Start();
            Step = 0; NextT = c.CurrentTime + 0.1;
        }

        NoiseLoop Loop(string type, double f, double q, double rate)
        {
            AudioBufferSourceNode s = Ctx.CreateBufferSource(); s.Buffer = NoiseBuf; s.Loop = true; s.PlaybackRate.Value = rate;
            BiquadFilterNode fl = Ctx.CreateBiquadFilter(); fl.Type = type; fl.Frequency.Value = f; fl.Q.Value = q;
            GainNode g = Ctx.CreateGain(); g.Gain.Value = 0;
            s.Connect(fl); fl.Connect(g); g.Connect(Bus); s.Start();
            return new NoiseLoop { G = g, Fl = fl, S = s };
        }

        // a PeriodicWave for one of the patterns: raw keeps its true size (for the firing patterns, with its average returned too,
        // since a PeriodicWave has none); otherwise it is scaled to full size (for tones)
        internal WaveEntry WaveFor(string name, bool raw)
        {
            string key = name + (raw ? ":raw" : "");
            WaveEntry w;
            if (!waves.TryGetValue(key, out w))
            {
                float[] re, im;
                double mean;
                Series(name, out re, out im, out mean);
                w = new WaveEntry { Wave = Ctx.CreatePeriodicWave(re, im, raw), Mean = mean };
                waves[key] = w;
            }
            return w;
        }

        public void SetEnabled(bool on)
        {
            Enabled = on;
            if (Master != null) Master.Gain.SetTargetAtTime(on ? Vol : 0, Ctx.CurrentTime, 0.05);
        }

        public void SetMusic(bool on)
        {
            MusicOn = on;
            if (MBus != null) MBus.Gain.SetTargetAtTime(on ? (MusicLevel ?? 0.3) : 0, Ctx.CurrentTime, 0.2);
        }

        public void MusicVolume(double v)
        {
            MusicLevel = v;
            if (MBus != null && MusicOn) MBus.Gain.SetTargetAtTime(v, Ctx.CurrentTime, 0.4);
        }

        public void Suspend(bool s)
        {
            if (Ctx == null) return;
            if (s) Ctx.Suspend(); else Ctx.Resume();
        }

        public void SirenLevel(double v)
        {
            if (Ctx != null) SG.Gain.SetTargetAtTime(v * 0.09, Ctx.CurrentTime, 0.1);
        }

        // ---- continuous sounds: called every frame. car is null when the engine is off.
        public void Drive(SfxCar car, bool on, double dt)
        {
            if (Ctx == null) return;
            double t = Ctx.CurrentTime;
            // in the garage, a car picked from the line-up revs for you
            if ((!on || car == null) && Demo != null)
            {
                car = DemoTick(dt);
                on = car != null;
            }
            if (!on || car == null)
            {
                if (Voice != null) Voice.Set(null, t, false);
                TG.Gain.SetTargetAtTime(0, t, 0.05); Sq.G.Gain.SetTargetAtTime(0, t, 0.05); Siz.G.Gain.SetTargetAtTime(0, t, 0.05);
                SizM.Gain.SetTargetAtTime(0, t, 0.05); Wind.G.Gain.SetTargetAtTime(0, t, 0.2);
                return;
            }
            if (car.Type != EngType || Voice == null)
            {
                if (Voice != null) Voice.Stop(t);
                Voice = new EngineVoice(this, car.Type);
                EngType = car.Type; St.GearIdx = 0; St.M = null;
            }
            EngineNote e = EngineNoteFor(car, St, dt);
            F = e.F; Rev = e.Rpm; Gear = e.Gear;
            Voice.Set(e, t, true);
            TOsc.Frequency.SetTargetAtTime(1500 + 2600 * e.Rpm, t, 0.08);
            TG.Gain.SetTargetAtTime(e.Turbo * 0.012, t, 0.08);
            // quirks: a turbo blow-off on upshifts, crackles and pops when a V8 comes off the throttle, air brakes and a
            // reversing beeper on a big truck
            EngineKind E = KindOf(car.Type) ?? new EngineKind();
            double thr = car.Throttle;
            if (St.Upshifted)
            {
                St.Upshifted = false;
                if (E.Turbo && thr > 0.5 && e.Gear > 2) Noise(0.22, 0.03, "highpass", 4200, 2600);
            }
            if (E.Pops && LastThr > 0.7 && thr < 0.1 && e.Rpm > 0.4)
            {
                int n = 4 + (int)Math.Floor(Rand() * 4);
                for (int k = 0; k < n; k++) Noise(0.035, 0.1, "bandpass", 450 + Rand() * 600, 280, 0.04 + k * (0.05 + Rand() * 0.07), 2);
                if (Rand() < 0.5) { Osc("sine", 110, 50, 0.16, 0.22, 0.12); Noise(0.12, 0.12, "lowpass", 1600, 300, 0.12); }   // a bang
            }
            if (E.Airbrake && !(LastBrk > 0.5) && car.Brake > 0.5 && Math.Abs(car.Speed) > 12) Noise(0.55, 0.06, "highpass", 3800, 3000, 0.08);
            if (E.Beeper && car.Speed < -0.6)
            {
                BeepT = BeepT - dt;
                if (BeepT <= 0) { BeepT = 0.75; Osc("square", 1160, 1160, 0.32, 0.045); Osc("sine", 2320, 2320, 0.32, 0.02); }
            }
            else BeepT = 0;
            if (car.Dmg > 0.5 && Rand() < dt * (car.Dmg - 0.5) * 5)
            {
                Voice.Cough(t);
                Noise(0.05, 0.09, "bandpass", 650, 300, 0.01, 2);
            }
            LastThr = thr; LastBrk = car.Brake;
            double sp = Math.Abs(car.Speed);
            double slip = car.OnGround ? Clamp((car.Slip - 3.2) / 6, 0, 1) : 0;
            double[] Q = Squeal(car.Type);
            Sq.G.Gain.SetTargetAtTime(slip * Q[2], t, 0.04);
            Sq.Fl.Q.SetTargetAtTime(Q[1], t, 0.1);
            Sq.Fl.Frequency.SetTargetAtTime(Q[0] * 0.85 + sp * 12, t, 0.1);
            double siz = E.Sizzle ? slip : 0;
            Siz.G.Gain.SetTargetAtTime(siz * 0.06, t, 0.05); SizM.Gain.SetTargetAtTime(siz * 0.25, t, 0.05);
            Wind.G.Gain.SetTargetAtTime(Clamp(sp / 45, 0, 1) * 0.1 + (car.OnGround ? 0 : 0.05), t, 0.2);
        }

        // the garage line-up: the picked car revs twice (vroom vroom), then sounds its horn
        public void Showcase(string type)
        {
            if (Ctx == null) return;
            Demo = new DemoState
            {
                Car = new SfxCar { Type = type, SpecTop = 50, Speed = 0, Throttle = 0, Brake = 0, OnGround = true, Slip = 0, FreeRev = 0 },
                T = 0, End = 2.6,
                PlanAt = new double[] { 0, 0.3, 0.55, 0.95, 1.5 }, PlanV = new double[] { 0, 1, 0, 1, 0 },
            };
            if (HornTimer != 0) ClearTimeout(HornTimer);
            HornTimer = SetTimeout(1900, () => { HornTimer=0; Horn(type); });
        }

        public void EndShowcase()
        {
            Demo=null;
            if(HornTimer!=0) ClearTimeout(HornTimer);
            HornTimer=0;
        }

        // Leave room for the last sputter under load, then restore engine gain.
        // EngineVoice already smooths gain over 40 ms. Music and other cars are unchanged.
        public double HornEngineGain(double now, double throttle)
        {
            double elapsed=now-LastSqueeze;
            if(EngType!="hotdog" || elapsed<0 || elapsed>=.97) return 1;
            return 1-.4*Clamp(throttle,0,1)*Clamp((.97-elapsed)/.2,0,1);
        }

        SfxCar DemoTick(double dt)
        {
            DemoState D = Demo;
            SfxCar c = D.Car;
            D.T += dt;
            if (D.T > D.End) { Demo = null; return null; }
            double thr = 0;
            for (int i = 0; i < D.PlanAt.Length; i++) if (D.T >= D.PlanAt[i]) thr = D.PlanV[i];
            c.Throttle = thr;
            c.FreeRev = Clamp(c.FreeRev + (thr > 0 ? 2.6 : -1.7) * dt, 0, 0.8);
            return c;
        }

        // ---- one-shots

        // a gain that sits on a node: its level rises to peak over a, and falls away by dur
        GainNode Env(AudioNode node, double t, double a, double peak, double dur)
        {
            GainNode g = Ctx.CreateGain();
            g.Gain.SetValueAtTime(0.0001, t); g.Gain.ExponentialRampToValueAtTime(peak, t + a); g.Gain.ExponentialRampToValueAtTime(0.0001, t + dur);
            node.Connect(g); g.Connect(Bus);
            return g;
        }

        public OscillatorNode Osc(string type, double f0, double f1, double dur, double peak, double delay = 0, double a = 0.005)
        {
            if (Ctx == null) return null;
            double t = Ctx.CurrentTime + delay;
            OscillatorNode o = Ctx.CreateOscillator();
            o.Type = type; o.Frequency.SetValueAtTime(f0, t);
            if (f1 != f0) o.Frequency.ExponentialRampToValueAtTime(f1, t + dur * 0.9);
            Env(o, t, a, peak, dur); o.Start(t); o.Stop(t + dur + 0.05);
            return o;
        }

        public void Noise(double dur, double peak, string type, double f0, double f1, double delay = 0, double q = 1)
        {
            if (Ctx == null) return;
            double t = Ctx.CurrentTime + delay;
            AudioBufferSourceNode s = Ctx.CreateBufferSource();
            s.Buffer = NoiseBuf; s.PlaybackRate.Value = 0.7 + Rand() * 0.6;
            BiquadFilterNode fl = Ctx.CreateBiquadFilter();
            fl.Type = type; fl.Q.Value = q; fl.Frequency.SetValueAtTime(f0, t); fl.Frequency.ExponentialRampToValueAtTime(f1, t + dur);
            s.Connect(fl); Env(fl, t, 0.004, peak, dur);
            s.Start(t, Rand() * 1.5); s.Stop(t + dur + 0.05);
        }

        public void Thump(double s)
        {
            double k = Clamp(s / 18, 0.15, 1);
            Osc("sine", 120, 42, 0.22, 0.5 * k); Noise(0.14, 0.25 * k, "lowpass", 900, 200);
        }

        public void Smash(bool big)
        {
            Osc("sine", 160, 60, 0.2, 0.35); Noise(0.2, 0.22, "bandpass", 1400, 600, 0, 2);
            Osc("triangle", 500 + Rand() * 300, 1200, 0.12, 0.08, 0.03);
            if (big) Noise(0.35, 0.12, "highpass", 3000, 1500, 0.05);
        }

        // the Puddle Jumper's springs boing: the pitch springs about with a fast wobble
        public void Boing(double s)
        {
            double k = Clamp(s / 14, 0.2, 1);
            OscillatorNode o = Osc("sine", 140, 330, 0.36, 0.28 * k);
            if (o != null)
            {
                OscillatorNode l = Ctx.CreateOscillator();
                GainNode g = Ctx.CreateGain();
                l.Frequency.Value = 22; g.Gain.Value = 40;
                l.Connect(g); g.Connect(o.Frequency);
                l.Start(); l.Stop(Ctx.CurrentTime + 0.4);
            }
            Thump(s * 0.6);
        }

        public void Eek(double v = 1)
        {
            Osc("sine", 950 * v, 1600 * v, 0.16, 0.08);
            Osc("sine", 1600 * v, 1100 * v, 0.12, 0.06, 0.14);
        }

        public void Squeak(double v = 1)
        {
            Osc("square", 700 * v, 1500 * v, 0.1, 0.05);
            Osc("square", 1400 * v, 800 * v, 0.14, 0.05, 0.1);
            Thump(6);
        }

        // a horn, by car: a sputtering ketchup bottle for the Hot Dogger, a two-tone chord for Zippity, a tune for the Sundae Supreme
        public void Horn(string type)
        {
            if (type == "sundae")
            {
                double[] ns = { Note.E5, Note.G5, Note.C6, Note.G5, Note.A5, Note.G5 };
                for (int k = 0; k < ns.Length; k++) Osc("triangle", Midi(ns[k]), Midi(ns[k]), 0.2, 0.16, k * 0.14);
                return;
            }
            if (type == "police")
            {
                Osc("square", 520, 520, 0.18, 0.1);
                Osc("square", 390, 390, 0.22, 0.1, 0.2);
                return;
            }
            if (type == "jumper")
            {   // a squeeze-bulb clown horn: HONK-honk, rubbery and wobbly
                double[] ds = { 0, 0.24 }, fs = { 430, 470 }, ls = { 0.2, 0.14 };
                for (int i = 0; i < 2; i++)
                {
                    double d = ds[i], f = fs[i], l = ls[i];
                    OscillatorNode o = Osc("sawtooth", f * 1.12, f * 0.92, l, 0.17, d, 0.012);
                    if (o != null) Wobble(o, 28, 18, d, l);
                    Osc("square", f * 2.02, f * 1.84, l, 0.05, d);
                }
                return;
            }
            if (type == "zippy")
            {   // a sharp sporty two-tone chord, beep-BEEP
                double[] ds = { 0, 0.14 }, ls = { 0.1, 0.24 };
                for (int i = 0; i < 2; i++)
                {
                    Osc("square", 660, 660, ls[i], 0.07, ds[i]);
                    Osc("square", 830, 830, ls[i], 0.06, ds[i]);
                    Osc("sawtooth", 990, 990, ls[i], 0.025, ds[i]);
                }
                return;
            }
            if (type == "hotdog")
            {
                if (Ctx != null) SqueezeBottle();
                return;
            }
            double f0 = 400;
            Osc("square", f0, f0 * 0.94, 0.22, 0.13); Osc("sawtooth", f0 * 1.26, f0 * 1.2, 0.22, 0.06);
            Osc("square", f0, f0 * 0.94, 0.22, 0.13, 0.26); Osc("sawtooth", f0 * 1.26, f0 * 1.2, 0.22, 0.06, 0.26);
        }

        // Hot Dogger. A plastic crease, then the nozzle flutters in short bursts as
        // pressure drops. A late, much smaller pop finishes the squeeze.
        internal double LastSqueeze => nextSqueeze>0 ? nextSqueeze-.47 : double.NegativeInfinity;
        double nextSqueeze;
        void SqueezeBottle()
        {
            if (Ctx.CurrentTime < nextSqueeze) return;
            nextSqueeze=Ctx.CurrentTime+.47;
            double pitch=.94+.12*Rand();
            var crease=Osc("triangle",470*pitch,1260*pitch,.168,.087,0,.021);
            Wobble(crease,31,76,0,.168);
            Noise(.146,.16,"bandpass",1870,850,0,2);
            void Puff(double delay,double length,double hz,double level)
            {
                double t=Ctx.CurrentTime+delay;
                var valve=Ctx.CreateOscillator();
                valve.Type="sawtooth";
                valve.Frequency.SetValueAtTime(hz*pitch,t);
                valve.Frequency.ExponentialRampToValueAtTime(hz*.43*pitch,t+length);
                Wobble(valve,33+Rand()*17,hz*.26,delay,length);
                var plastic=Ctx.CreateBiquadFilter();
                plastic.Type="bandpass";
                plastic.Frequency.SetValueAtTime(970*pitch,t);
                plastic.Frequency.ExponentialRampToValueAtTime(350*pitch,t+length);
                plastic.Q.Value=1.4;
                valve.Connect(plastic);
                var g=Ctx.CreateGain();
                plastic.Connect(g);
                g.Connect(Bus);
                g.Gain.SetValueAtTime(0,t);
                g.Gain.LinearRampToValueAtTime(level,t+.006);
                g.Gain.LinearRampToValueAtTime(level*.63,t+.61*length);
                g.Gain.LinearRampToValueAtTime(0,t+length);
                valve.Start(t);
                valve.Stop(t+length+.008);
                Noise(length*1.95,level*.68,"bandpass",2820,510,delay,1.4);
                Osc("sine",hz*2.2,61,length*1.7,level*.35,delay);
            }
            Puff(.058,.128,161,.53);
            Puff(.174,.069,125,.44);
            Puff(.248,.166,115,.63);
            Puff(.453,.081,153,.36);
            Noise(.36,.185,"bandpass",990,1960,.515,2.1);
            Puff(.709,.059,213,.31);
            Osc("sine",435*pitch,136,.107,.12,.716);
        }

        // a fast vibrato on an oscillator's pitch (Hz rate, Hz depth) for the length of a one-shot
        void Wobble(OscillatorNode o, double rate, double depth, double delay, double dur)
        {
            double t = Ctx.CurrentTime + delay;
            OscillatorNode l = Ctx.CreateOscillator();
            GainNode g = Ctx.CreateGain();
            l.Frequency.Value = rate; g.Gain.Value = depth;
            l.Connect(g); g.Connect(o.Frequency);
            l.Start(t); l.Stop(t + dur + 0.05);
        }

        // bumps, by car: s is how hard. The Puddle Jumper boings on its springs, Zippity thunks, the Sundae Supreme lands
        // with a heavy clunk and a jingle of its ice-cream bell, the Hot Dogger squelches.
        public void Hit(string type, double s)
        {
            double k = Clamp(s / 18, 0.15, 1);
            if (type == "jumper") { Thump(s * 0.8); Osc("square", 520, 900, 0.07, 0.03 * k, 0.02); }
            else if (type == "zippy") { Osc("sine", 170, 70, 0.12, 0.42 * k); Noise(0.08, 0.2 * k, "bandpass", 2200, 900, 0, 1.5); }
            else if (type == "sundae") { Osc("sine", 80, 34, 0.32, 0.55 * k); Noise(0.18, 0.22 * k, "lowpass", 700, 150); if (s > 5) Bell(k * 0.7); }
            else if (type == "hotdog") { Thump(s * 0.9); Noise(0.16, 0.12 * k, "bandpass", 420, 160, 0.02, 3); }
            else Thump(s);
        }

        public void Land(string type, double s)
        {
            double k = Clamp(s / 14, 0.2, 1);
            if (type == "jumper") Boing(s * 1.2);
            else if (type == "zippy") { Osc("sine", 150, 60, 0.15, 0.4 * k); Noise(0.06, 0.12 * k, "highpass", 2500, 1500); }
            else if (type == "sundae") { Osc("sine", 75, 30, 0.38, 0.6 * k); Noise(0.2, 0.25 * k, "lowpass", 600, 120); Bell(k); }
            else if (type == "hotdog") { Osc("sine", 120, 210, 0.28, 0.2 * k); Noise(0.2, 0.16 * k, "bandpass", 380, 140, 0, 3); Thump(s * 0.5); }
            else Boing(s);
        }

        // a seam splitting: a quick crackly tear
        public void Rip(double v = 1)
        {
            Noise(0.22, 0.2 * v, "bandpass", 3200, 900, 0, 3);
            Noise(0.12, 0.12 * v, "highpass", 2500, 1800, 0.06, 1);
        }

        // off the edge of a stunt track: a slide whistle all the way down
        public void Fall()
        {
            OscillatorNode o = Osc("sine", 1600, 330, 1.2, 0.08, 0, 0.03);
            if (o != null) Wobble(o, 6.5, 22, 0, 1.2);
            Osc("triangle", 800, 165, 1.2, 0.025, 0, 0.03);
        }

        // a car bursting apart: a big soft whump, a long tear, and a cartoon pop of stuffing
        public void Wreck(double v = 1)
        {
            Osc("sine", 95, 32, 0.55, 0.6 * v); Noise(0.6, 0.35 * v, "lowpass", 2200, 140);
            Noise(0.45, 0.18 * v, "bandpass", 3600, 700, 0.04, 3);
            Osc("sine", 300, 1300, 0.12, 0.12 * v, 0.1); Boing(10 * v);
        }

        public void Bell(double v = 1)
        {
            double[] fs = { 2093, 2637, 2093 };
            for (int i = 0; i < fs.Length; i++) Osc("triangle", fs[i], fs[i], 0.25, 0.05 * v, i * 0.07);
        }

        // a car's horn honk for the traffic: d is how far away it is (m), kind is the kind of traffic
        public void Honk(double d, int kind)
        {
            double v = Clamp(1 - d / 70, 0, 1) * 0.08;
            if (v < 0.005) return;
            double f = kind == 3 ? 260 : kind == 2 ? 340 : 470;
            Osc("square", f, f, 0.12, v);
            Osc("square", f, f, 0.16, v, 0.17);
        }

        public void Chime()
        {
            double[] ns = { Note.C5, Note.E5, Note.G5, Note.C6 };
            for (int k = 0; k < ns.Length; k++) Osc("triangle", Midi(ns[k] + 12), Midi(ns[k] + 12), 0.3, 0.12, k * 0.06);
        }

        public void Coin()
        {
            Osc("square", Midi(Note.B5), Midi(Note.B5), 0.08, 0.08);
            Osc("square", Midi(Note.E5 + 12), Midi(Note.E5 + 12), 0.35, 0.08, 0.08);
            Osc("triangle", Midi(Note.C6 + 12), Midi(Note.C6 + 12), 0.4, 0.05, 0.12);
        }

        public void Beep(bool go)
        {
            double f = go ? 880 : 440;
            Osc("square", f, f, go ? 0.5 : 0.18, 0.1);
            Osc("sine", f * 2, f * 2, go ? 0.5 : 0.18, 0.05);
        }

        public void Fanfare(bool win)
        {
            double[] ns = win ? new double[] { Note.C5, Note.E5, Note.G5, Note.C6, Note.G5, Note.C6 } : new double[] { Note.C5, Note.E5, Note.G5 };
            for (int k = 0; k < ns.Length; k++)
            {
                bool last = k == ns.Length - 1;
                Osc("square", Midi(ns[k]), Midi(ns[k]), last ? 0.6 : 0.15, 0.07, k * 0.13);
                Osc("triangle", Midi(ns[k]), Midi(ns[k]), last ? 0.6 : 0.15, 0.1, k * 0.13);
            }
        }

        public void Fail()
        {
            double[] ns = { Note.G4, Note.F4 + 0, Note.E4, Note.D4 + 1 };
            for (int k = 0; k < ns.Length; k++)
                Osc("sawtooth", Midi(ns[k]), Midi(ns[k]) * (k == 3 ? 0.9 : 1), k == 3 ? 0.8 : 0.28, 0.07, k * 0.3);
        }

        public void Splash()
        {
            Noise(0.6, 0.3, "lowpass", 2400, 250);
            Osc("sine", 700, 180, 0.25, 0.15);
        }

        public void Pop()
        {
            Osc("sine", 600, 1400, 0.08, 0.1);
            Noise(0.08, 0.1, "highpass", 2000, 4000);
        }

        public void Click()
        {
            Osc("triangle", 900, 700, 0.05, 0.06);
        }

        // the specials going off (v: loudness by distance)
        public void Ability(string kind, double v = 1)
        {
            if (kind == "jump") { Boing(14 * v); Osc("square", 220, 660, 0.25, 0.06 * v); }
            else if (kind == "nitro") { Noise(0.9, 0.22 * v, "bandpass", 380, 2400, 0, 1.5); Osc("sawtooth", 90, 180, 0.6, 0.08 * v); }
            else if (kind == "grip") { Osc("sine", 420, 140, 0.18, 0.18 * v); Noise(0.15, 0.08 * v, "lowpass", 1400, 300); Chime(); }
            else if (kind == "shock")
            {
                Osc("sine", 90, 28, 0.7, 0.55 * v); Noise(0.7, 0.3 * v, "lowpass", 1800, 120);
                double[] ns = { Note.C5, Note.G5, Note.E5 + 12 };
                for (int k = 0; k < ns.Length; k++) Osc("triangle", Midi(ns[k]), Midi(ns[k]), 0.25, 0.08 * v, 0.1 + k * 0.07);
            }
        }

        // ---- the engine

        // the engine's sound for a car: the gear and the pitch follow its speed (engineNote in audio.js)
        internal EngineNote EngineNoteFor(SfxCar car, EngineState st, double dt)
        {
            EngineKind E = KindOrJumper(car.Type);
            double top = Or(car.SpecTop, 35) * Or(car.TopMul, 1);
            int N = E.Gears;
            double q = Math.Pow(1.7 / (N + 1), 1.0 / (N - 1));   // gear ratios step by q; first gear tops out at 1.7/(N+1)
            double sp = Math.Abs(car.Speed), thr = car.Throttle, x = sp / top;
            int g = st.GearIdx;
            if (g >= N) g = N - 1;
            while (g < N - 1 && x > RedAt(q, N, g) * 0.97) g++;
            while (g > 0 && x < RedAt(q, N, g - 1) * 0.72) g--;
            if (g > st.GearIdx) { st.ShiftT = 0.15; st.Upshifted = true; }
            st.GearIdx = g;
            st.ShiftT = Math.Max(0, st.ShiftT - dt);
            double rpm = x / RedAt(q, N, g);
            if (!car.OnGround) st.Air = Clamp((st.Air ?? rpm) + (thr - 0.4) * dt * 1.6, rpm * 0.8, 1.05);
            else st.Air = null;
            if (st.Air.HasValue) rpm = Math.Max(rpm, st.Air.Value);
            rpm = Math.Max(Math.Max(rpm, thr * (1 - Math.Min(x * 5, 1)) * 0.5),
                Math.Max(car.OnGround ? Clamp((car.Slip - 4) / 10, 0, 0.35) : 0, car.FreeRev));
            rpm = Clamp(rpm, 0, 1.08);
            double red = E.Red * (0.8 + 0.2 * g / (N - 1));
            double want = (E.Idle + (red - E.Idle) * rpm) * (st.ShiftT > 0 ? 0.94 : 1);
            double f = st.M.HasValue ? st.M.Value + (want - st.M.Value) * Math.Min(1, dt * (want < st.M.Value ? 14 : 9)) : want;
            st.M = f;
            double r = Clamp((f - E.Idle) / (E.Red - E.Idle), 0, 1);   // 0 at idle, 1 at the redline
            double lope = 1;
            if (E.Lope)
            {
                st.Lt = st.Lt + dt;
                lope = 1 + 0.4 * Math.Sin(st.Lt * 2.6) * (1 - r);
            }
            EngineNote o = note;
            o.F = f; o.Rpm = r; o.Gear = g + 1; o.Thr = thr;
            o.Shifting = st.ShiftT > 0;
            o.PuttHz = (f / E.PuttDiv) * lope;
            o.Turbo = E.Turbo ? Clamp(r * 1.4 - 0.4, 0, 1) * thr : 0;
            return o;
        }

        static double RedAt(double q, int N, int k)
        {
            return Math.Pow(q, N - 1 - k);   // fraction of top speed where gear k hits the redline
        }

        // ENGINES[type] in audio.js, or null
        internal EngineKind KindOf(string type)
        {
            EngineKind e;
            return type != null && engines.TryGetValue(type, out e) ? e : null;
        }

        internal EngineKind KindOrJumper(string type)
        {
            return KindOf(type) ?? engines["jumper"];
        }

        internal VoiceKind VoiceOf(string name)
        {
            return voices[name];
        }

        // SQUEAL in audio.js: [filter Hz, Q, level] of the tyre noise by car; the Zippity's when the car is not one it knows
        static double[] Squeal(string type)
        {
            switch (type)
            {
                case "jumper": return new[] { 2500.0, 9, 0.16 };
                case "sundae": return new[] { 1150.0, 5, 0.2 };
                case "hotdog": return new[] { 1700.0, 6, 0.06 };
                case "police": return new[] { 1800.0, 7, 0.18 };
                default: return new[] { 1900.0, 7, 0.12 };
            }
        }

        // ---- music: a tiny look-ahead sequencer, called about every 40 ms by the host
        public void Schedule()
        {
            AudioContext c = Ctx;
            if (c == null || c.State != "running") return;
            double spb = 60.0 / 128 / 2;   // seconds per eighth note
            while (NextT < c.CurrentTime + 0.15)
            {
                int st = Step % 64, bar = st / 8, k = st % 8;
                double t = NextT;
                if (MusicOn)
                {
                    int[] ch = chords[bar];
                    bool low = k < 4 || ch.Length == 3;
                    int root = low ? ch[0] : ch[3];
                    int off = low ? 0 : 3;
                    int[] chord = { ch[off], ch[off + 1], ch[off + 2] };
                    if (k % 4 == 0) MNote("triangle", Midi(root - 12), t, spb * 1.8, 0.32);
                    if (k % 4 == 3) MNote("triangle", Midi(root), t, spb * 0.8, 0.18);
                    if (k % 2 == 1) foreach (int n in chord) MNote("square", Midi(n + 12), t, spb * 0.5, 0.035);
                    if (k % 2 == 0) MHat(t);
                    foreach (int[] m in melody)
                    {
                        if (m[0] != st) continue;
                        MNote("triangle", Midi(m[1]), t, spb * m[2] * 0.95, 0.16);
                        MNote("sine", Midi(m[1] + 12), t, spb * 0.6, 0.05);
                    }
                }
                Step++; NextT += spb;
            }
        }

        void MNote(string type, double f, double t, double dur, double peak)
        {
            OscillatorNode o = Ctx.CreateOscillator();
            GainNode g = Ctx.CreateGain();
            o.Type = type; o.Frequency.Value = f;
            g.Gain.SetValueAtTime(0.0001, t); g.Gain.ExponentialRampToValueAtTime(peak, t + 0.01); g.Gain.ExponentialRampToValueAtTime(0.0001, t + dur);
            o.Connect(g); g.Connect(MBus); o.Start(t); o.Stop(t + dur + 0.05);
        }

        void MHat(double t)
        {
            AudioBufferSourceNode s = Ctx.CreateBufferSource(); s.Buffer = NoiseBuf;
            BiquadFilterNode f = Ctx.CreateBiquadFilter(); f.Type = "highpass"; f.Frequency.Value = 7000;
            GainNode g = Ctx.CreateGain(); g.Gain.SetValueAtTime(0.03, t); g.Gain.ExponentialRampToValueAtTime(0.0001, t + 0.04);
            s.Connect(f); f.Connect(g); g.Connect(MBus); s.Start(t, Rand()); s.Stop(t + 0.06);
        }

        // ---- helpers

        internal static double Midi(double n)
        {
            return 440 * Math.Pow(2, (n - 69) / 12);
        }

        internal static double Clamp(double v, double lo, double hi)
        {
            return v < lo ? lo : v > hi ? hi : v;
        }

        // a || fallback in JavaScript: 0 and a missing value both fall back
        static double Or(double? v, double fallback)
        {
            return v.HasValue && v.Value != 0 && !double.IsNaN(v.Value) ? v.Value : fallback;
        }

        static int[][] BuildMelody()
        {
            // an original bouncy tune: [eighth-note step, note, length in eighths]
            string[][] bars = {
                new[] { "E5", "G5", "A5", "G5", "E5", "-", "C5", "D5" },
                new[] { "E5", "-", "-", "C5", "A4", "-", "-", "-" },
                new[] { "F5", "A5", "C6", "A5", "F5", "-", "G5", "A5" },
                new[] { "G5", "-", "-", "-", "D5", "E5", "F5", "D5" },
                new[] { "E5", "G5", "A5", "G5", "E5", "-", "C6", "B5" },
                new[] { "A5", "-", "G5", "E5", "C5", "-", "D5", "E5" },
                new[] { "F5", "E5", "D5", "C5", "B4", "-", "D5", "-" },
                new[] { "C5", "-", "G4", "-", "C5", "-", "-", "-" },
            };
            var outList = new List<int[]>();
            for (int bi = 0; bi < bars.Length; bi++)
            {
                for (int k = 0; k < bars[bi].Length; k++)
                {
                    string n = bars[bi][k];
                    if (n == "-")
                    {
                        if (outList.Count > 0) outList[outList.Count - 1][2]++;
                        continue;
                    }
                    outList.Add(new[] { bi * 8 + k, NoteNumber(n), 1 });
                }
            }
            return outList.ToArray();
        }

        static int NoteNumber(string name)
        {
            switch (name)
            {
                case "G4": return Note.G4;
                case "A4": return Note.A4;
                case "B4": return Note.B4;
                case "C5": return Note.C5;
                case "D5": return Note.D5;
                case "E5": return Note.E5;
                case "F5": return Note.F5;
                case "G5": return Note.G5;
                case "A5": return Note.A5;
                case "B5": return Note.B5;
                case "C6": return Note.C6;
                default: throw new ArgumentException(name);
            }
        }

        // The Fourier series of a pattern (its average left out), as the Float32 arrays a PeriodicWave takes, and its mean.
        static void Series(string name, out float[] re, out float[] im, out double mean)
        {
            const int H = 48, M = 1024;
            re = new float[H + 1];
            im = new float[H + 1];
            mean = 0;
            var v = new float[M];
            for (int k = 0; k < M; k++)
            {
                v[k] = (float)Pattern(name, (double)k / M);
                mean += v[k] / (double)M;
            }
            for (int n = 1; n <= H; n++)
            {
                double a = 0, b = 0;
                for (int k = 0; k < M; k++)
                {
                    double ph = (2 * Math.PI * n * k) / M;
                    a += v[k] * Math.Cos(ph);
                    b += v[k] * Math.Sin(ph);
                }
                re[n] = (float)((2 * a) / M);
                im[n] = (float)((2 * b) / M);
            }
        }

        // SHAPES of the firing patterns, as one cycle of values from 0 to 1 (PATTERNS in audio.js)
        static double Pattern(string name, double x)
        {
            switch (name)
            {
                case "sine": return 0.5 - 0.5 * Math.Cos(2 * Math.PI * x);
                case "pulse35": return Hann(x, 0, 0.35);
                case "pulse15": return Hann(x, 0, 0.15);
                // a V8's uneven beat: four firings a cycle, unevenly spaced and of different strengths
                case "burble": return Hann(x, 0, 0.17) + 0.5 * Hann(x, 0.24, 0.17) + 0.8 * Hann(x, 0.5, 0.17) + 0.38 * Hann(x, 0.74, 0.17);
                // the scooter's tone: a narrow pulse (nasal, reedy)
                case "pulse": return x < 0.22 ? 1 : 0;
                default: throw new ArgumentException(name);
            }
        }

        static double Hann(double x, double at, double w)
        {
            double d = ((x - at) % 1 + 1) % 1;
            return d < w ? 0.5 - 0.5 * Math.Cos((2 * Math.PI * d) / w) : 0;
        }

        // the curve of a soft clip (the drive of an engine's tones), as the wave shaper takes it
        internal static float[] SoftClip(double k)
        {
            const int n = 1024;
            var c = new float[n];
            double d = Math.Tanh(k);
            for (int i = 0; i < n; i++)
            {
                double x = ((double)i / (n - 1)) * 2 - 1;
                c[i] = (float)(Math.Tanh(k * x) / d);
            }
            return c;
        }

        internal static bool IsPattern(string name)
        {
            return name == "sine" || name == "pulse35" || name == "pulse15" || name == "burble" || name == "pulse";
        }

        internal static void StartNode(AudioNode n)
        {
            if (n is OscillatorNode o) o.Start();
            else if (n is AudioBufferSourceNode b) b.Start();
        }

        internal static void StopNode(AudioNode n, double t)
        {
            if (n is OscillatorNode o) o.Stop(t);
            else if (n is AudioBufferSourceNode b) b.Stop(t);
        }

        // the note numbers audio.js names
        internal static class Note
        {
            public const int C4 = 60, D4 = 62, E4 = 64, F4 = 65, G4 = 67, A4 = 69, B4 = 71;
            public const int C5 = 72, D5 = 74, E5 = 76, F5 = 77, G5 = 79, A5 = 81, B5 = 83, C6 = 84;
        }
    }

    // ---- the parts of a sound, as data

    // a car as the sound sees it: what drive() reads from a car
    public sealed class SfxCar
    {
        public string Type;
        public double? SpecTop;     // car.spec.top, the top speed the engine's gears are cut for
        public double TopMul = 1;   // car.topMul
        public double Speed, Throttle, Brake, Slip, FreeRev, Dmg;
        public bool OnGround;
    }

    internal sealed class EngineState
    {
        public int GearIdx;
        public double ShiftT;
        public bool Upshifted;
        public double? Air;   // the revs held in the air (null on the ground)
        public double? M;     // the smoothed pitch (null before the first note)
        public double Lt;     // the lope's clock
    }

    internal sealed class EngineNote
    {
        public double F, Rpm, Thr, PuttHz, Turbo;
        public int Gear;
        public bool Shifting;
    }

    internal sealed class EngineKind
    {
        public string Voice;
        public int Gears;
        public double Idle, Red, PuttDiv;
        public bool Turbo, Lope, Pops, Sizzle, Airbrake, Beeper;
    }

    internal sealed class Tone
    {
        public readonly string Wave;
        public readonly double Ratio, Level, Detune;   // detune in cents; 0: none
        public Tone(string wave, double ratio, double level, double detune)
        {
            Wave = wave; Ratio = ratio; Level = level; Detune = detune;
        }
    }

    internal sealed class VoiceKind
    {
        public Tone[] Tones;
        public double Drive;
        public double[] Formant;    // [Hz (negative: that many times the pitch), Q, dB]
        public double[] Lp;         // [cutoff at idle, added at the redline, added on full throttle]
        public double Q;
        public string Am;           // the firing pattern
        public double AmDepth0, AmDepth1;   // its depth at idle and at the redline
        public string NoiseFilter;
        public double NoiseHz, NoiseQ, NoiseLevel, NoiseGate;
        public double Level;
    }

    internal sealed class WaveEntry
    {
        public PeriodicWave Wave;
        public double Mean;
    }

    internal sealed class NoiseLoop
    {
        public GainNode G;
        public BiquadFilterNode Fl;
        public AudioBufferSourceNode S;
    }

    internal sealed class DemoState
    {
        public SfxCar Car;
        public double T, End;
        public double[] PlanAt, PlanV;
    }

    // One car's engine sound, built from its kind: tones -> soft clip -> formant -> low-pass -> amp, and a filtered noise,
    // both pumped by one firing-pattern oscillator.
    internal sealed class EngineVoice
    {
        struct ToneNode { public OscillatorNode O; public double R; }

        readonly Sfx sfx;
        readonly EngineKind e;
        readonly VoiceKind v;
        readonly List<AudioNode> srcs = new List<AudioNode>();
        readonly List<ToneNode> tones = new List<ToneNode>();
        readonly GainNode out_, mA, nAmp, mN, amp;
        readonly BiquadFilterNode fo, lp;
        readonly OscillatorNode mod;
        readonly double amMean;
        bool on;

        internal double LastPeak() => out_.LastPeak();

        internal EngineVoice(Sfx sfx, string type)
        {
            this.sfx = sfx;
            AudioContext c = sfx.Ctx;
            e = sfx.KindOrJumper(type);
            v = sfx.VoiceOf(e.Voice);
            out_ = c.CreateGain(); out_.Gain.Value = 0; out_.Connect(sfx.Bus);
            GainNode mix = c.CreateGain();
            foreach (Tone t in v.Tones)
            {
                OscillatorNode o = c.CreateOscillator();
                if (Sfx.IsPattern(t.Wave)) o.SetPeriodicWave(sfx.WaveFor(t.Wave, false).Wave);
                else o.Type = t.Wave;
                if (t.Detune != 0) o.Detune.Value = t.Detune;
                o.Frequency.Value = e.Idle * t.Ratio;
                GainNode gn = c.CreateGain(); gn.Gain.Value = t.Level; o.Connect(gn); gn.Connect(mix);
                srcs.Add(o);
                tones.Add(new ToneNode { O = o, R = t.Ratio });
            }
            WaveShaperNode sh = c.CreateWaveShaper(); sh.Curve = Sfx.SoftClip(v.Drive);
            fo = c.CreateBiquadFilter(); fo.Type = "peaking"; fo.Q.Value = v.Formant[1]; fo.Gain.Value = v.Formant[2];
            fo.Frequency.Value = v.Formant[0] < 0 ? -v.Formant[0] * e.Idle : v.Formant[0];
            lp = c.CreateBiquadFilter(); lp.Type = "lowpass"; lp.Q.Value = v.Q; lp.Frequency.Value = v.Lp[0];
            amp = c.CreateGain(); amp.Gain.Value = 0;
            mix.Connect(sh); sh.Connect(fo); fo.Connect(lp); lp.Connect(amp); amp.Connect(out_);
            // the firing pattern pumps the tone and the noise together
            WaveEntry W = sfx.WaveFor(v.Am, true);
            amMean = W.Mean;
            mod = c.CreateOscillator(); mod.SetPeriodicWave(W.Wave); mod.Frequency.Value = e.Idle / e.PuttDiv;
            mA = c.CreateGain(); mA.Gain.Value = 0; mod.Connect(mA); mA.Connect(amp.Gain);
            AudioBufferSourceNode ns = c.CreateBufferSource(); ns.Buffer = sfx.NoiseBuf; ns.Loop = true;
            BiquadFilterNode nf = c.CreateBiquadFilter(); nf.Type = v.NoiseFilter; nf.Frequency.Value = v.NoiseHz; nf.Q.Value = v.NoiseQ;
            nAmp = c.CreateGain(); nAmp.Gain.Value = 0;
            ns.Connect(nf); nf.Connect(nAmp); nAmp.Connect(out_);
            mN = c.CreateGain(); mN.Gain.Value = 0; mod.Connect(mN); mN.Connect(nAmp.Gain);
            srcs.Add(mod); srcs.Add(ns);
            foreach (AudioNode s in srcs) Sfx.StartNode(s);
            on = false;
        }

        // e: the engine note (null when the engine is off); t: the audio time
        internal void Set(EngineNote e, double t, bool isOn)
        {
            if (isOn != on)
            {
                on = isOn;
                out_.Gain.SetTargetAtTime(isOn ? 1 : 0, t, isOn ? 0.03 : 0.1);
            }
            if (!isOn) return;
            double r = e.Rpm, thr = e.Thr;
            foreach (ToneNode tn in tones) tn.O.Frequency.SetTargetAtTime(e.F * tn.R, t, 0.03);
            if (v.Formant[0] < 0) fo.Frequency.SetTargetAtTime(-v.Formant[0] * e.F, t, 0.04);
            lp.Frequency.SetTargetAtTime(v.Lp[0] + v.Lp[1] * r + v.Lp[2] * thr, t, 0.05);
            mod.Frequency.SetTargetAtTime(e.PuttHz, t, 0.05);
            // loudness: g, of which a share (depth) rides on the firing pattern: gain = g (1 - depth) + g depth pattern
            double g = (0.07 + 0.06 * r + 0.07 * thr) * (e.Shifting ? 0.5 : 1) * v.Level * Sfx.EngineTrim;
            g*=sfx.HornEngineGain(t,thr);
            double depth = v.AmDepth0 + (v.AmDepth1 - v.AmDepth0) * r, mu = amMean;
            amp.Gain.SetTargetAtTime(g * (1 - depth + depth * mu), t, 0.04);
            mA.Gain.SetTargetAtTime(g * depth, t, 0.04);
            double ng = g * v.NoiseLevel * (0.45 + 0.4 * thr + 0.3 * r), gate = v.NoiseGate;
            nAmp.Gain.SetTargetAtTime(ng * (1 - gate + gate * mu), t, 0.05);
            mN.Gain.SetTargetAtTime(ng * gate, t, 0.05);
        }

        // a battered engine missing a beat
        internal void Cough(double t)
        {
            if (!on) return;
            GainNode g = out_;
            g.Gain.CancelScheduledValues(t);
            g.Gain.SetValueAtTime(0.15, t);
            g.Gain.SetTargetAtTime(1, t + 0.07, 0.03);
        }

        internal void Stop(double t)
        {
            out_.Gain.SetTargetAtTime(0, t, 0.05);
            foreach (AudioNode s in srcs) Sfx.StopNode(s, t + 0.4);
            sfx.SetTimeout(600, () => out_.Disconnect());
        }
    }
}
