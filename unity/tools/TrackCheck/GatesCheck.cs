using System;
using System.Collections.Generic;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;

// --stunt-gates <data folder> <track id> prints the gate poses of a stunt track as the race makes them (StuntRace.GatePoses and
// StartGatePose): the checkpoints in order, then the finish, then the start gate. Each gate is its distance along the track s, then x,
// y, z and yaw, as JsNumber.ToFixed writes them: distances and positions to a centimetre, and the yaw to a ten-thousandth of a radian.
// The track's pieces are read as 32-bit floats (Unity's JsonUtility has no double), so the longer tracks differ from modes.js by up to
// 6e-5 m, which is far finer than a gate is wide. tools/stunt/dump_gates_js.mjs prints the same lines from modes.js's gateAt, so that
// the two can be compared with diff. Returns 1 when there is no such track.
public static class GatesCheck
{
    public static int Run(TrackFile file, string trackId, TextWriter output)
    {
        TrackData data = Array.Find(file.tracks, t => t.id == trackId);
        StuntCourse course = StuntCourses.Find(trackId);
        if (data == null || course == null)
        {
            output.WriteLine("no stunt track called " + trackId);
            return 1;
        }
        TrackPath path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
        var race = new StuntRace(path, course, RaceKind.Race, "jumper", 2.0, () => 0.5, new MemoryGameStore());
        output.WriteLine(trackId);
        List<TownCheckpoint> gates = race.GatePoses();
        for (int k = 0; k < gates.Count; k++)
            Write(output, "gate " + k, race.Gates[k], gates[k]);
        Write(output, "start", 34 + 7, race.StartGatePose());
        return 0;
    }

    static void Write(TextWriter output, string label, double s, TownCheckpoint pose)
    {
        output.WriteLine(label + " " + JsNumber.ToFixed(s, 2) + " " + JsNumber.ToFixed(pose.X, 2) + " " + JsNumber.ToFixed(pose.Y, 2) + " "
            + JsNumber.ToFixed(pose.Z, 2) + " " + JsNumber.ToFixed(pose.Yaw, 4));
    }
}
