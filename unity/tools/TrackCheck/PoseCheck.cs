using System;
using System.Globalization;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;

// For every loop on every stunt track, puts the car's wheels on the road (CarPose.Chord) and measures how far the road
// rises above the car's ground plane at the nose and tail. Prints one line per track: id, the worst rise in metres, and
// the distance along the track where it happens. unity/tools/drive/pose_check.mjs prints the same numbers from the
// three.js code, so the two can be compared.
public static class PoseCheck
{
    const double HalfBase = 1.42;  // wheel contacts this far either side of the car's middle (sedan)
    const double HalfLength = 2.2; // nose and tail

    public static void Run(TrackFile file, TextWriter o)
    {
        var inv = CultureInfo.InvariantCulture;
        foreach (TrackData data in file.tracks)
        {
            TrackPath tr = TrackBuilder.Build(data, 15);
            double worst = double.NegativeInfinity, at = -1;
            for (int i = 1; i < tr.Count - 1; i++)
            {
                if ((tr.Flags[i] & TrackFlags.Loop) == 0) continue;
                double s = i * TrackPath.Ds;
                CarPose pose = CarPose.Chord(tr, s, HalfBase);
                foreach (double d in new[] { -HalfLength, HalfLength })
                {
                    FrameInfo f = TrackBuilder.FrameAt(tr, s + d);
                    double h = pose.Height(f.X, f.Y, f.Z);
                    if (h > worst) { worst = h; at = s; }
                }
            }
            if (double.IsNegativeInfinity(worst)) continue; // no loop on this track
            o.WriteLine(string.Join("\t", data.id, worst.ToString("R", inv), at.ToString("R", inv)));
        }
    }
}
