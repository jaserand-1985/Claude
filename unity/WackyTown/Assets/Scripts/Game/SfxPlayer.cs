using System;
using System.Collections.Generic;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Sound;
using WackyTown.WebAudio;
using AudioContext = WackyTown.WebAudio.AudioContext; // named outright, so that no Unity type of the same name can make it ambiguous

namespace WackyTown.Game
{
    // The game's sound: audio.js's Sfx (Sfx.cs), played through the Web Audio graph of WebAudio.cs. It sits on its own GameObject with an
    // AudioSource that plays a silent clip, so that Unity calls OnAudioFilterRead on the audio thread, and the graph is rendered there.
    // The game's calls to the Sfx, and the rendering, both take the context's Sync lock, because the audio thread renders while the
    // game makes sounds. The browser's timers, and its 40 ms scheduler for the music, are run here on the main thread.
    [RequireComponent(typeof(AudioSource))]
    public sealed class SfxPlayer : MonoBehaviour
    {
        // audio.js schedules the music every 40 ms (its setInterval)
        const double ScheduleEvery = 0.04;

        sealed class PendingTimer
        {
            public int Id;
            public double Due;   // on the context's clock, in seconds
            public Action Run;
        }

        AudioContext ctx;
        internal bool MixTour { get; private set; }
        MixCapture capture;

        internal void BeginCapture()
        {
            if(!MixTour) return;
            var buffer=new MixCapture(ctx.SampleRate);
            lock(ctx.Sync) capture=buffer;
        }

        internal void SaveCapture(string folder)
        {
            MixCapture finished;
            lock(ctx.Sync) { finished=capture; capture=null; }
            if(finished==null) { Debug.LogError("Mix test failed, no capture"); return; }
            finished.Save(folder);
        }

        Sfx sfx;
        readonly List<PendingTimer> timers = new List<PendingTimer>();
        readonly System.Random random = new System.Random();
        int timerId;
        double scheduleIn;

        // true once the sound is set up
        public bool Ready { get { return sfx != null; } }

        void Awake()
        {
            int rate = AudioSettings.outputSampleRate;
            ctx = new AudioContext(rate);
            sfx = new Sfx { Rand = () => random.NextDouble() };
            sfx.SetTimeout = (ms, run) =>
            {
                timerId++;
                timers.Add(new PendingTimer { Id = timerId, Due = ctx.CurrentTime + ms / 1000.0, Run = run });
                return timerId;
            };
            sfx.ClearTimeout = id => timers.RemoveAll(t => t.Id == id);
            AudioSource source = GetComponent<AudioSource>();
            MixTour=FrontEnd.GraphicsTourFolder()!=null && Array.IndexOf(Environment.GetCommandLineArgs(),"-mixShots")>=0;
            source.ignoreListenerPause=MixTour;
            source.clip = AudioClip.Create("Sound silence", rate, 1, rate, false);
            source.loop = true;
            source.Play();
            Do(s => s.Init(ctx));
        }

        // Runs a call on the sound, holding the lock the audio thread needs. The calls are made on the main thread only.
        public void Do(Action<Sfx> call)
        {
            if (sfx == null) return;
            lock (ctx.Sync) call(sfx);
        }

        // Unity's audio thread asks for the next samples: the graph renders them into the buffer (interleaved, the same on each channel).
        void OnAudioFilterRead(float[] data, int channels)
        {
            if (ctx == null) return;
            lock (ctx.Sync)
            {
                ctx.Render(data,channels,data.Length/channels);
                if(MixTour)
                {
                    capture?.Append(data,channels,sfx);
                    // This explicit tour records our own synth only and stays silent.
                    Array.Clear(data,0,data.Length);
                }
            }
        }

        void Update()
        {
            if (sfx == null) return;
            scheduleIn += Time.unscaledDeltaTime;
            while (scheduleIn >= ScheduleEvery)
            {
                scheduleIn -= ScheduleEvery;
                Do(s => s.Schedule());
            }
            RunDueTimers();
        }

        // The browser's suspend: main.js suspends the sound when the page is hidden.
        void OnApplicationPause(bool paused)
        {
            Do(s => s.Suspend(paused));
        }

        // Runs the timers the clock has reached, in order of their time (and of their creation for equal times). Each runs once.
        void RunDueTimers()
        {
            for (;;)
            {
                PendingTimer due = null;
                foreach (PendingTimer t in timers)
                {
                    if (t.Due > ctx.CurrentTime) continue;
                    if (due == null || t.Due < due.Due || (t.Due == due.Due && t.Id < due.Id)) due = t;
                }
                if (due == null) return;
                timers.Remove(due);
                Do(s => due.Run());
            }
        }
    }

    // The joyride's sounds (ITownSound) played by the SfxPlayer: each call is one of audio.js's sounds.
    public sealed class SfxTownSound : ITownSound
    {
        readonly SfxPlayer player;

        public SfxTownSound(SfxPlayer player)
        {
            this.player = player;
        }

        public void Hit(string type, double amount) { player.Do(s => s.Hit(type, amount)); }
        public void Land(string type, double amount) { player.Do(s => s.Land(type, amount)); }
        public void Rip(double amount) { player.Do(s => s.Rip(amount)); }
        public void Smash(bool big) { player.Do(s => s.Smash(big)); }
        public void Wreck(double amount) { player.Do(s => s.Wreck(amount)); }
        public void Ability(string kind, double amount) { player.Do(s => s.Ability(kind, amount)); }
        public void Splash() { player.Do(s => s.Splash()); }
        public void Thump(double amount) { player.Do(s => s.Thump(amount)); }
        public void Eek(double voice) { player.Do(s => s.Eek(voice)); }
        public void Squeak(double voice) { player.Do(s => s.Squeak(voice)); }
        public void Honk(double distance, int kind) { player.Do(s => s.Honk(distance, kind)); }
        public void Coin() { player.Do(s => s.Coin()); }
        public void Beep(bool go) { player.Do(s => s.Beep(go)); }
        public void Chime() { player.Do(s => s.Chime()); }
        public void Fail() { player.Do(s => s.Fail()); }
        public void Fanfare(bool won) { player.Do(s => s.Fanfare(won)); }
        public void Fall() { player.Do(s => s.Fall()); }
        public void Horn(string type) { player.Do(s => s.Horn(type)); }
        public void Showcase(string type) { player.Do(s => s.Showcase(type)); }
        public void Click() { player.Do(s => s.Click()); }
    }
}
