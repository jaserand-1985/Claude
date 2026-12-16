using System;
using System.Collections.Generic;
using System.Globalization;

namespace WackyTown.WebAudio
{
    // The part of the Web Audio API that audio.js uses, in plain C# so the sounds can be made outside Unity and checked. It keeps the API's
    // names and call order: an AudioContext makes oscillators, gains, biquad filters, wave shapers, buffer sources and a compressor, whose
    // AudioParams take the automation calls audio.js makes (setValueAtTime, the two ramps, setTargetAtTime, cancelScheduledValues). Every
    // call can be logged as a line (AudioContext.Log), so the calls the sound code makes can be compared with the ones audio.js makes
    // (unity/tools/audio/dump_sfx_js.mjs). The rendering is the port's own: a pull-based graph in blocks of 128 frames, with the
    // automation evaluated per frame. Its filters, compressor and band-limiting are close to Web Audio's but not the same, so the sound
    // is checked by ear, not sample by sample.
    //
    // The host locks AudioContext.Sync around its calls, because the audio thread renders while the game makes sounds.
    public sealed class AudioContext
    {
        public const int Quantum = 128;

        public readonly int SampleRate;
        public double CurrentTime;   // seconds: the time of the block being rendered (a harness may set it)
        public string State = "running";
        public readonly AudioDestinationNode Destination;
        public readonly object Sync = new object();
        public Action<string> Log;   // receives each call as a line, when set

        int nextId;
        long quantumNo;
        internal long LastBlock => quantumNo-1;
        // the sources that have started and not yet finished: a finished one leaves the graph at the start of a block
        readonly List<AudioNode> sources = new List<AudioNode>();
        // rendered samples not yet handed to the host: a block makes Quantum of them, and the host asks for any number
        readonly double[] fifo = new double[Quantum * 4];
        int fifoStart, fifoCount;

        public AudioContext(int sampleRate)
        {
            SampleRate = sampleRate;
            Destination = new AudioDestinationNode(this);
        }

        internal string NewId(string prefix)
        {
            nextId++;
            return prefix + nextId.ToString(CultureInfo.InvariantCulture);
        }

        // a number as a log line shows it: six decimals, with no minus sign on zero
        internal static string F(double x)
        {
            return (x + 0.0).ToString("F6", CultureInfo.InvariantCulture);
        }

        internal void Emit(string line)
        {
            if (Log != null) Log(line);
        }

        public OscillatorNode CreateOscillator()
        {
            var n = new OscillatorNode(this, NewId("o"));
            Emit("create oscillator " + n.Id);
            return n;
        }

        public GainNode CreateGain()
        {
            var n = new GainNode(this, NewId("g"));
            Emit("create gain " + n.Id);
            return n;
        }

        public BiquadFilterNode CreateBiquadFilter()
        {
            var n = new BiquadFilterNode(this, NewId("f"));
            Emit("create biquad " + n.Id);
            return n;
        }

        public WaveShaperNode CreateWaveShaper()
        {
            var n = new WaveShaperNode(this, NewId("w"));
            Emit("create shaper " + n.Id);
            return n;
        }

        public AudioBufferSourceNode CreateBufferSource()
        {
            var n = new AudioBufferSourceNode(this, NewId("s"));
            Emit("create source " + n.Id);
            return n;
        }

        public DynamicsCompressorNode CreateDynamicsCompressor()
        {
            var n = new DynamicsCompressorNode(this, NewId("c"));
            Emit("create compressor " + n.Id);
            return n;
        }

        public AudioBuffer CreateBuffer(int channels, int length, int sampleRate)
        {
            var b = new AudioBuffer(NewId("b"), length, sampleRate);
            Emit("create buffer " + b.Id + " " + length.ToString(CultureInfo.InvariantCulture));
            return b;
        }

        // A PeriodicWave from its Fourier series (real and imaginary parts of harmonics 1 up, as createPeriodicWave takes them).
        public PeriodicWave CreatePeriodicWave(float[] real, float[] imag, bool disableNormalization)
        {
            var p = new PeriodicWave(NewId("p"), real, imag, disableNormalization);
            Emit("create periodic " + p.Id + " " + (real.Length - 1).ToString(CultureInfo.InvariantCulture) + (disableNormalization ? " raw" : ""));
            return p;
        }

        public void Resume()
        {
            State = "running";
            Emit("resume");
        }

        public void Suspend()
        {
            State = "suspended";
            Emit("suspend");
        }

        // Renders frames interleaved samples into output, each channel the same (the destination is mono). The clock moves on with them.
        public void Render(float[] output, int channels, int frames)
        {
            // a suspended context makes silence and its clock stops, as in the browser
            if (State != "running")
            {
                Array.Clear(output, 0, frames * channels);
                return;
            }
            int done = 0;
            while (done < frames)
            {
                if (fifoCount == 0) RenderQuantum();
                int take = Math.Min(fifoCount, frames - done);
                for (int i = 0; i < take; i++)
                {
                    float v = (float)fifo[(fifoStart + i) % fifo.Length];
                    for (int c = 0; c < channels; c++) output[(done + i) * channels + c] = v;
                }
                fifoStart = (fifoStart + take) % fifo.Length;
                fifoCount -= take;
                done += take;
            }
        }

        internal void AddSource(AudioNode n)
        {
            sources.Add(n);
        }

        void RenderQuantum()
        {
            long q = quantumNo++;
            CurrentTime = (double)(q * Quantum) / SampleRate;
            // a source that has finished leaves the graph, and so does whatever only it fed: nothing is pulled from it again
            for (int i = sources.Count - 1; i >= 0; i--)
            {
                AudioNode s = sources[i];
                if (!s.FinishedAt(CurrentTime)) continue;
                sources.RemoveAt(i);
                s.SelfActive = false;
                s.Refresh();
            }
            double[] mix = Destination.Pull(q);
            for (int i = 0; i < Quantum; i++)
            {
                fifo[(fifoStart + fifoCount) % fifo.Length] = mix[i];
                fifoCount++;
            }
        }

        // The time (s) of frame i of block q.
        internal double TimeOf(long q, int i)
        {
            return (double)(q * Quantum + i) / SampleRate;
        }
    }

    // A node of the graph. Each block, a node pulls its inputs once and makes its own block of Quantum frames.
    public abstract class AudioNode
    {
        public readonly AudioContext Ctx;
        public readonly string Id;
        protected readonly double[] Output = new double[AudioContext.Quantum];
        protected readonly double[] Input = new double[AudioContext.Quantum];
        // the inputs that are active now, and only these are pulled: an input is active while it is a source still playing, or has an active input itself
        readonly List<AudioNode> activeIns = new List<AudioNode>();
        readonly List<object> outputs = new List<object>();   // AudioNodes and AudioParams this node feeds
        internal bool SelfActive;   // a source that has started and not finished, or the destination
        bool active;
        long doneBlock = -1;

        protected AudioNode(AudioContext ctx, string id)
        {
            Ctx = ctx;
            Id = id;
        }

        public void Connect(AudioNode to)
        {
            if (!outputs.Contains(to)) outputs.Add(to);
            if (active) to.AddActiveIn(this);
            Ctx.Emit("connect " + Id + " " + to.Id);
        }

        public void Connect(AudioParam to)
        {
            if (!outputs.Contains(to)) outputs.Add(to);
            if (active) to.AddActiveIn(this);
            Ctx.Emit("connect " + Id + " " + to.Name);
        }

        public void Disconnect()
        {
            foreach (object o in outputs)
            {
                if (o is AudioNode n) n.RemoveActiveIn(this);
                else if (o is AudioParam p) p.RemoveActiveIn(this);
            }
            outputs.Clear();
            Ctx.Emit("disconnect " + Id);
        }

        internal void AddActiveIn(AudioNode from)
        {
            if (activeIns.Contains(from)) return;
            activeIns.Add(from);
            Refresh();
        }

        internal void RemoveActiveIn(AudioNode from)
        {
            if (!activeIns.Remove(from)) return;
            Refresh();
        }

        // Works out whether the node is active now; when that changes, the nodes it feeds are told.
        internal void Refresh()
        {
            bool a = SelfActive || activeIns.Count > 0;
            if (a == active) return;
            active = a;
            foreach (object o in outputs)
            {
                if (o is AudioNode n)
                {
                    if (a) n.AddActiveIn(this); else n.RemoveActiveIn(this);
                }
                else if (o is AudioParam p)
                {
                    if (a) p.AddActiveIn(this); else p.RemoveActiveIn(this);
                }
            }
        }

        // A source is finished at time t once its stop time has passed (or its buffer has run out). Other nodes never finish.
        internal virtual bool FinishedAt(double t)
        {
            return false;
        }

        // The block's output, made once a block. Its active inputs are pulled first.
        internal double[] Pull(long block)
        {
            if (doneBlock == block) return Output;
            doneBlock = block;
            Array.Clear(Input, 0, Input.Length);
            for (int k = 0; k < activeIns.Count; k++)
            {
                double[] s = activeIns[k].Pull(block);
                for (int i = 0; i < Input.Length; i++) Input[i] += s[i];
            }
            Process(block);
            return Output;
        }

        // Read-only probe of the last completed audio block. Never pull a node twice
        // or count a disconnected node's stale output. Caller holds the context lock.
        internal double LastPeak()
        {
            if(doneBlock<0 || doneBlock!=Ctx.LastBlock) return 0;
            double peak=0;
            for(int i=0;i<Output.Length;i++) peak=Math.Max(peak,Math.Abs(Output[i]));
            return peak;
        }

        protected abstract void Process(long block);
    }

    // An AudioParam: a value with a timeline of automation events, and the audio-rate signals connected into it (added to the value).
    // The timeline is applied in order of time: a set event holds its value, a ramp runs from the value before it to its own, and an
    // approach (setTargetAtTime) moves exponentially towards its target. Events that have passed are dropped, so a long run of them stays small.
    public sealed class AudioParam
    {
        enum Kind { Set, Linear, Exp, Target }

        sealed class Event
        {
            public Kind Kind;
            public double Time, V, Tc;
            public double At;   // the value at the event's own time (the start of an approach)
        }

        public readonly string Name;
        readonly AudioContext ctx;
        readonly List<AudioNode> activeIns = new List<AudioNode>();   // the active nodes connected into the param (added to its value)
        double value;
        readonly List<Event> future = new List<Event>();   // events not yet reached, in time order
        Event head = new Event { Kind = Kind.Set, Time = 0, V = 0, At = 0 };   // the last event reached; before any, the initial value from time 0
        readonly double[] values = new double[AudioContext.Quantum];
        long valuesBlock = -1;
        readonly double[] mixIn = new double[AudioContext.Quantum];

        internal AudioParam(AudioContext ctx, string name, double initial)
        {
            this.ctx = ctx;
            Name = name;
            value = initial;
            head.V = initial;
            head.At = initial;
        }

        // The .value attribute: sets the value at once (before any automation, it is the value the param has).
        public double Value
        {
            get { return value; }
            set
            {
                this.value = value;
                Add(Kind.Set, value, ctx.CurrentTime, 0);   // as the spec has it: a set at the current time
                if (ctx.Log != null) ctx.Log(Name + ".value=" + AudioContext.F(value));
            }
        }

        public void SetValueAtTime(double v, double t)
        {
            Add(Kind.Set, v, t, 0);
            if (ctx.Log != null) ctx.Log(Name + ".setValueAtTime(" + AudioContext.F(v) + "," + AudioContext.F(t) + ")");
        }

        public void LinearRampToValueAtTime(double v, double t)
        {
            Add(Kind.Linear, v, t, 0);
            if (ctx.Log != null) ctx.Log(Name + ".linearRampToValueAtTime(" + AudioContext.F(v) + "," + AudioContext.F(t) + ")");
        }

        public void ExponentialRampToValueAtTime(double v, double t)
        {
            Add(Kind.Exp, v, t, 0);
            if (ctx.Log != null) ctx.Log(Name + ".exponentialRampToValueAtTime(" + AudioContext.F(v) + "," + AudioContext.F(t) + ")");
        }

        public void SetTargetAtTime(double target, double t, double timeConstant)
        {
            Add(Kind.Target, target, t, timeConstant);
            if (ctx.Log != null) ctx.Log(Name + ".setTargetAtTime(" + AudioContext.F(target) + "," + AudioContext.F(t) + "," + AudioContext.F(timeConstant) + ")");
        }

        // Drops the events at or after t that have not been reached yet.
        public void CancelScheduledValues(double t)
        {
            future.RemoveAll(e => e.Time >= t);
            if (ctx.Log != null) ctx.Log(Name + ".cancelScheduledValues(" + AudioContext.F(t) + ")");
        }

        void Add(Kind kind, double v, double t, double tc)
        {
            // an event in the past takes effect now: the timeline has moved on past it
            if (t < head.Time) t = head.Time;
            var e = new Event { Kind = kind, Time = t, V = v, Tc = tc };
            int at = future.Count;
            while (at > 0 && future[at - 1].Time > t) at--;
            future.Insert(at, e);
        }

        // The value at time t, without the audio-rate inputs. Calls go in time order, as the renderer asks for them.
        double ValueAt(double t)
        {
            while (future.Count > 0 && future[0].Time <= t)
            {
                Event e = future[0];
                future.RemoveAt(0);
                if (e.Kind == Kind.Target) e.At = HeadValueAt(e.Time);
                else e.At = e.V;
                head = e;
            }
            if (future.Count > 0 && future[0].Kind != Kind.Set && future[0].Kind != Kind.Target)
            {
                Event n = future[0];
                double a = head.At;
                if (n.Kind == Kind.Linear)
                {
                    double f = (t - head.Time) / (n.Time - head.Time);
                    return a + (n.V - a) * f;
                }
                // an exponential ramp needs both ends the same sign and not zero; otherwise it holds until its time
                if (a * n.V > 0)
                {
                    double f = (t - head.Time) / (n.Time - head.Time);
                    return a * Math.Pow(n.V / a, f);
                }
                return a;
            }
            return HeadValueAt(t);
        }

        // The value of the last event reached, at time t.
        double HeadValueAt(double t)
        {
            switch (head.Kind)
            {
                case Kind.Target:
                    if (head.Tc <= 0) return head.V;
                    return head.V + (head.At - head.V) * Math.Exp(-(t - head.Time) / head.Tc);
                default:
                    return head.V;
            }
        }

        internal void AddActiveIn(AudioNode n)
        {
            if (!activeIns.Contains(n)) activeIns.Add(n);
        }

        internal void RemoveActiveIn(AudioNode n)
        {
            activeIns.Remove(n);
        }

        // The value for each frame of block q (the value plus the audio-rate inputs), made once a block.
        internal double[] Values(long block)
        {
            if (valuesBlock == block) return values;
            valuesBlock = block;
            Array.Clear(mixIn, 0, mixIn.Length);
            for (int k = 0; k < activeIns.Count; k++)
            {
                double[] s = activeIns[k].Pull(block);
                for (int i = 0; i < mixIn.Length; i++) mixIn[i] += s[i];
            }
            for (int i = 0; i < values.Length; i++) values[i] = ValueAt(ctx.TimeOf(block, i)) + mixIn[i];
            return values;
        }
    }

    public sealed class AudioDestinationNode : AudioNode
    {
        internal AudioDestinationNode(AudioContext ctx) : base(ctx, "destination")
        {
            SelfActive = true;   // the destination is always pulled
            Refresh();
        }

        protected override void Process(long block)
        {
            Array.Copy(Input, Output, Input.Length);
        }
    }

    public sealed class GainNode : AudioNode
    {
        public readonly AudioParam Gain;

        internal GainNode(AudioContext ctx, string id) : base(ctx, id)
        {
            Gain = new AudioParam(ctx, id + ".gain", 1);
        }

        protected override void Process(long block)
        {
            double[] g = Gain.Values(block);
            for (int i = 0; i < Output.Length; i++) Output[i] = Input[i] * g[i];
        }
    }

    public sealed class OscillatorNode : AudioNode
    {
        public readonly AudioParam Frequency, Detune;
        string type = "sine";
        PeriodicWave wave;
        double phase, startAt = double.PositiveInfinity, stopAt = double.PositiveInfinity;

        internal OscillatorNode(AudioContext ctx, string id) : base(ctx, id)
        {
            Frequency = new AudioParam(ctx, id + ".frequency", 440);
            Detune = new AudioParam(ctx, id + ".detune", 0);
        }

        // Either a built-in wave (sine, square, sawtooth, triangle) or a PeriodicWave, set with setPeriodicWave.
        public string Type
        {
            get { return type; }
            set
            {
                type = value;
                wave = null;
                if (Ctx.Log != null) Ctx.Log(Id + ".type=" + value);
            }
        }

        public void SetPeriodicWave(PeriodicWave w)
        {
            wave = w;
            if (Ctx.Log != null) Ctx.Log(Id + ".setPeriodicWave(" + w.Id + ")");
        }

        public void Start(double t = 0)
        {
            startAt = t;
            if (!SelfActive) { SelfActive = true; Ctx.AddSource(this); Refresh(); }   // in the graph from its start, silent until its time
            if (Ctx.Log != null) Ctx.Log(Id + ".start(" + AudioContext.F(t) + ")");
        }

        public void Stop(double t = 0)
        {
            stopAt = t;
            if (Ctx.Log != null) Ctx.Log(Id + ".stop(" + AudioContext.F(t) + ")");
        }

        internal override bool FinishedAt(double t)
        {
            return t >= stopAt;
        }

        protected override void Process(long block)
        {
            double[] f = Frequency.Values(block);
            double[] d = Detune.Values(block);
            double dt = 1.0 / Ctx.SampleRate;
            for (int i = 0; i < Output.Length; i++)
            {
                double now = Ctx.TimeOf(block, i);
                double hz = f[i] * Math.Pow(2, d[i] / 1200);
                double inc = hz * dt;
                if (now < startAt || now >= stopAt) { Output[i] = 0; phase += inc; phase -= Math.Floor(phase); continue; }
                Output[i] = Sample(phase, inc);
                phase += inc;
                phase -= Math.Floor(phase);
            }
        }

        double Sample(double p, double inc)
        {
            if (wave != null) return wave.Lookup(p);
            switch (type)
            {
                case "square":
                    return (p < 0.5 ? 1 : -1) + PolyBlep(p, inc) - PolyBlep(Frac(p + 0.5), inc);
                case "sawtooth":
                    return 2 * p - 1 - PolyBlep(p, inc);
                case "triangle":
                    return p < 0.5 ? 4 * p - 1 : 3 - 4 * p;
                default:
                    return Math.Sin(2 * Math.PI * p);
            }
        }

        static double Frac(double x)
        {
            return x - Math.Floor(x);
        }

        // the correction that takes the edge out of a square or sawtooth (polynomial band-limited step)
        static double PolyBlep(double p, double inc)
        {
            if (p < inc)
            {
                double t = p / inc;
                return t + t - t * t - 1;
            }
            if (p > 1 - inc)
            {
                double t = (p - 1) / inc;
                return t * t + t + t + 1;
            }
            return 0;
        }
    }

    // A periodic wave from its Fourier series, as one cycle of 4096 samples. Its peak is normalised to 1, unless disabled.
    public sealed class PeriodicWave
    {
        public const int Size = 4096;
        public readonly string Id;
        readonly double[] table = new double[Size];

        internal PeriodicWave(string id, float[] real, float[] imag, bool disableNormalization)
        {
            Id = id;
            for (int n = 1; n < real.Length && n < imag.Length; n++)
            {
                for (int i = 0; i < Size; i++)
                {
                    double th = 2 * Math.PI * n * i / Size;
                    table[i] += real[n] * Math.Cos(th) + imag[n] * Math.Sin(th);
                }
            }
            if (!disableNormalization)
            {
                double peak = 0;
                for (int i = 0; i < Size; i++) peak = Math.Max(peak, Math.Abs(table[i]));
                if (peak > 0)
                    for (int i = 0; i < Size; i++) table[i] /= peak;
            }
        }

        // the wave at phase p (0 to 1), by linear interpolation in the table
        internal double Lookup(double p)
        {
            double x = p * Size;
            int i = (int)x;
            double f = x - i;
            int j = (i + 1) % Size;
            i %= Size;
            return table[i] + (table[j] - table[i]) * f;
        }
    }

    public sealed class AudioBuffer
    {
        public readonly string Id;
        public readonly int Length;
        public readonly int SampleRate;
        readonly float[] data;

        internal AudioBuffer(string id, int length, int sampleRate)
        {
            Id = id;
            Length = length;
            SampleRate = sampleRate;
            data = new float[length];
        }

        // the samples of a channel, which the caller fills (channel 0: the buffers here are mono)
        public float[] GetChannelData(int channel)
        {
            return data;
        }
    }

    public sealed class BiquadFilterNode : AudioNode
    {
        public readonly AudioParam Frequency, Q, Gain;
        string type = "lowpass";
        double b0, b1, b2, a1, a2, x1, x2, y1, y2;

        internal BiquadFilterNode(AudioContext ctx, string id) : base(ctx, id)
        {
            Frequency = new AudioParam(ctx, id + ".frequency", 350);
            Q = new AudioParam(ctx, id + ".Q", 1);
            Gain = new AudioParam(ctx, id + ".gain", 0);
        }

        public string Type
        {
            get { return type; }
            set
            {
                type = value;
                if (Ctx.Log != null) Ctx.Log(Id + ".type=" + value);
            }
        }

        protected override void Process(long block)
        {
            // the coefficients follow the parameters frame by frame, as the spec's a-rate parameters do; they are worked out again only when one changes
            double[] f = Frequency.Values(block), q = Q.Values(block), g = Gain.Values(block);
            double lf = double.NaN, lq = double.NaN, lg = double.NaN;
            for (int i = 0; i < Output.Length; i++)
            {
                if (f[i] != lf || q[i] != lq || g[i] != lg)
                {
                    Coefficients(f[i], q[i], g[i]);
                    lf = f[i]; lq = q[i]; lg = g[i];
                }
                double x = Input[i];
                double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                Output[i] = y;
            }
        }

        // the Audio EQ Cookbook's filters, as the Web Audio API defines them
        void Coefficients(double freq, double q, double gainDb)
        {
            double sr = Ctx.SampleRate;
            freq = Math.Min(Math.Max(freq, 1), sr / 2 - 1);
            double w0 = 2 * Math.PI * freq / sr, cw = Math.Cos(w0), sw = Math.Sin(w0);
            double alpha = sw / (2 * Math.Max(q, 0.0001));
            double a0;
            switch (type)
            {
                case "highpass":
                    b0 = (1 + cw) / 2; b1 = -(1 + cw); b2 = (1 + cw) / 2;
                    a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                    break;
                case "bandpass":
                    b0 = alpha; b1 = 0; b2 = -alpha;
                    a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                    break;
                case "peaking":
                    {
                        double A = Math.Pow(10, gainDb / 40);
                        b0 = 1 + alpha * A; b1 = -2 * cw; b2 = 1 - alpha * A;
                        a0 = 1 + alpha / A; a1 = -2 * cw; a2 = 1 - alpha / A;
                        break;
                    }
                default: // lowpass
                    b0 = (1 - cw) / 2; b1 = 1 - cw; b2 = (1 - cw) / 2;
                    a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                    break;
            }
            b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0;
        }
    }

    public sealed class WaveShaperNode : AudioNode
    {
        float[] curve = new float[2] { -1, 1 };

        internal WaveShaperNode(AudioContext ctx, string id) : base(ctx, id) { }

        // the curve maps -1..1 across its points, linearly between them
        public float[] Curve
        {
            get { return curve; }
            set
            {
                curve = value;
                if (Ctx.Log != null) Ctx.Log(Id + ".curve=" + value.Length.ToString(CultureInfo.InvariantCulture));
            }
        }

        protected override void Process(long block)
        {
            int n = curve.Length - 1;
            for (int i = 0; i < Output.Length; i++)
            {
                double x = Math.Min(1, Math.Max(-1, Input[i]));
                double at = (x + 1) / 2 * n;
                int k = (int)Math.Floor(at);
                if (k >= n) { Output[i] = curve[n]; continue; }
                double f = at - k;
                Output[i] = curve[k] + (curve[k + 1] - curve[k]) * f;
            }
        }
    }

    public sealed class AudioBufferSourceNode : AudioNode
    {
        public readonly AudioParam PlaybackRate;
        AudioBuffer buffer;
        bool loop;
        double position, startAt = double.PositiveInfinity, stopAt = double.PositiveInfinity;

        internal AudioBufferSourceNode(AudioContext ctx, string id) : base(ctx, id)
        {
            PlaybackRate = new AudioParam(ctx, id + ".playbackRate", 1);
        }

        public AudioBuffer Buffer
        {
            get { return buffer; }
            set
            {
                buffer = value;
                if (Ctx.Log != null) Ctx.Log(Id + ".buffer=" + value.Id);
            }
        }

        public bool Loop
        {
            get { return loop; }
            set
            {
                loop = value;
                if (Ctx.Log != null) Ctx.Log(Id + ".loop=" + (value ? "true" : "false"));
            }
        }

        public void Start(double t = 0, double offset = 0)
        {
            startAt = t;
            position = offset * (buffer == null ? Ctx.SampleRate : buffer.SampleRate);
            if (!SelfActive) { SelfActive = true; Ctx.AddSource(this); Refresh(); }   // in the graph from its start, silent until its time
            if (Ctx.Log != null) Ctx.Log(Id + ".start(" + AudioContext.F(t) + "," + AudioContext.F(offset) + ")");
        }

        public void Stop(double t = 0)
        {
            stopAt = t;
            if (Ctx.Log != null) Ctx.Log(Id + ".stop(" + AudioContext.F(t) + ")");
        }

        // stopped, or a one-shot whose buffer has run out
        internal override bool FinishedAt(double t)
        {
            if (t >= stopAt) return true;
            return buffer != null && !loop && position >= buffer.Length;
        }

        protected override void Process(long block)
        {
            double[] rate = PlaybackRate.Values(block);
            int len = buffer == null ? 0 : buffer.Length;
            for (int i = 0; i < Output.Length; i++)
            {
                double now = Ctx.TimeOf(block, i);
                if (len == 0 || now < startAt || now >= stopAt) { Output[i] = 0; continue; }
                if (position >= len)
                {
                    if (!loop) { Output[i] = 0; continue; }
                    position -= len * Math.Floor(position / len);
                }
                int k = (int)position;
                double f = position - k;
                int k1 = k + 1 < len ? k + 1 : (loop ? 0 : k);
                float[] d = buffer.GetChannelData(0);
                Output[i] = d[k] + (d[k1] - d[k]) * f;
                position += rate[i] * buffer.SampleRate / Ctx.SampleRate;
            }
        }
    }

    // A compressor with Web Audio's defaults for these settings: a soft knee, the level followed by a peak envelope, and the gain
    // reduction without makeup gain.
    public sealed class DynamicsCompressorNode : AudioNode
    {
        public readonly AudioParam Threshold, Knee, Ratio, Attack, Release;
        double envelope;

        internal DynamicsCompressorNode(AudioContext ctx, string id) : base(ctx, id)
        {
            Threshold = new AudioParam(ctx, id + ".threshold", -24);
            Knee = new AudioParam(ctx, id + ".knee", 30);
            Ratio = new AudioParam(ctx, id + ".ratio", 12);
            Attack = new AudioParam(ctx, id + ".attack", 0.003);
            Release = new AudioParam(ctx, id + ".release", 0.25);
        }

        protected override void Process(long block)
        {
            double[] th = Threshold.Values(block), kn = Knee.Values(block), ra = Ratio.Values(block);
            double[] at = Attack.Values(block), re = Release.Values(block);
            double sr = Ctx.SampleRate;
            for (int i = 0; i < Output.Length; i++)
            {
                double x = Input[i];
                double level = Math.Abs(x);
                double coef = level > envelope ? Math.Exp(-1 / (Math.Max(at[i], 1e-4) * sr)) : Math.Exp(-1 / (Math.Max(re[i], 1e-3) * sr));
                envelope = level + coef * (envelope - level);
                double db = 20 * Math.Log10(Math.Max(envelope, 1e-9));
                double over = db - th[i];
                double w = kn[i];
                double reduction = 0;
                if (2 * over < -w) reduction = 0;
                else if (2 * over <= w) reduction = (1 / ra[i] - 1) * (over + w / 2) * (over + w / 2) / (2 * w);
                else reduction = (1 / ra[i] - 1) * over;
                double gain = Math.Pow(10, reduction / 20);
                Output[i] = x * gain;
            }
        }
    }
}
