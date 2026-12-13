using System;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    // The harness's copy of the race tests' track loader (the Unity copy is in Assets/Tests/Editor). Program.cs reads the data
    // file once and hands it over in Source.
    public static class RaceTestTracks
    {
        public static TrackFile Source;

        public static TrackPath Path(string id)
        {
            TrackData data = Array.Find(Source.tracks, t => t.id == id);
            return TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
        }
    }
}
