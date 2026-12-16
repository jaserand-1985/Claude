using System;
using System.IO;
using System.Text;
using UnityEngine;
using WackyTown.Sound;

namespace WackyTown.Game
{
    // Allocated only by -mixShots with -graphicsShots. The audio thread appends mono
    // samples without allocating. Only the main thread writes the detached buffer.
    internal sealed class MixCapture
    {
        readonly int rate;
        readonly float[] frames;
        readonly int[] starts=new int[8],overlaps=new int[8];
        int used,horns;
        double last=-1,peak;
        bool bad;

        internal MixCapture(int sampleRate)
        {
            rate=sampleRate;
            frames=new float[rate*12];
        }

        internal void Append(float[] data,int channels,Sfx sfx)
        {
            double onset=sfx.LastSqueeze;
            if(onset>=0 && onset>last && horns<starts.Length)
            {
                starts[horns++]=used;
                last=onset;
            }
            if(horns>0 && sfx.Ctx.CurrentTime-last<.77 && sfx.Ctx.CurrentTime-last>.045 &&
                sfx.Enabled && sfx.MusicOn && sfx.MBus.LastPeak()>.0001 &&
                sfx.EngType=="hotdog" && sfx.Voice!=null && sfx.Voice.LastPeak()>.0001)
                overlaps[horns-1]++;
            for(int i=0;i<data.Length;i+=channels)
            {
                if(used==frames.Length) { bad=true; break; }
                float f=data[i];
                if(float.IsNaN(f)||float.IsInfinity(f)) { bad=true; f=0; }
                peak=Math.Max(peak,Math.Abs(f));
                frames[used++]=f;
            }
        }

        internal void Save(string folder)
        {
            Debug.Log($"[Mix] rate={rate} frames={used} seconds={(double)used/rate:F3} peak={peak:F4} horns={horns}");
            for(int i=0;i<horns;i++)
            {
                Debug.Log($"[Mix] squeeze {i+1} at {(double)starts[i]/rate:F3} seconds, engine and music overlap blocks={overlaps[i]}");
                if(overlaps[i]==0) bad=true;
            }
            if(bad || horns!=3 || used<rate*5 || peak>=1 || peak<.02)
                Debug.LogError("Mix test failed, inspect horn timing, levels and audio callbacks");
            Directory.CreateDirectory(folder);
            using(var w=new BinaryWriter(File.Create(Path.Combine(folder,"Hot-Dogger-Drive.wav"))))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36+2*used);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate*2);
                w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(used*2);
                for(int i=0;i<used;i++)
                {
                    float taper=Mathf.Clamp01(Mathf.Min(i,used-1-i)/(rate*.012f));
                    w.Write((short)Mathf.RoundToInt(32767*taper*Mathf.Clamp(frames[i],-1,1)));
                }
            }
        }
    }
}
