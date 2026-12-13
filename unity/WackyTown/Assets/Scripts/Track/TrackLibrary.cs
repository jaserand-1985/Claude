using System.IO;
using UnityEngine;

namespace WackyTown.Tracks
{
    public static class TrackLibrary
    {
        public const string TrackFilePath = "Data/stunt_tracks.json";
        public const string ReferenceFilePath = "Data/track_reference.json";

        // Reads a file from StreamingAssets. The editor and Windows can read the file directly. Android and WebGL
        // need UnityWebRequest instead, which is not written yet (see README.md).
        public static string ReadStreamingAsset(string relativePath) =>
            File.ReadAllText(Path.Combine(Application.streamingAssetsPath, relativePath));

        public static TrackFile LoadTracks() => JsonUtility.FromJson<TrackFile>(ReadStreamingAsset(TrackFilePath));
    }
}
