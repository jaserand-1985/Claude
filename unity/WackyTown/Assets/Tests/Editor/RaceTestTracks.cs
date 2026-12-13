using System;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    // The stunt tracks for the race tests, built from the data the game ships with (StreamingAssets). The harness has its own
    // copy (tools/TrackCheck/RaceTestTracks.cs) that reads the same file.
    public static class RaceTestTracks
    {
        public static TrackPath Path(string id)
        {
            TrackFile file = TrackLibrary.LoadTracks();
            TrackData data = Array.Find(file.tracks, t => t.id == id);
            return TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
        }
    }
}
