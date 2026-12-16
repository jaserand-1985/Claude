using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace WackyTown.Tracks
{
    public static class TrackLibrary
    {
        public const string TrackFilePath = "Data/stunt_tracks.json";
        public const string ReferenceFilePath = "Data/track_reference.json";

        // Reads a file from StreamingAssets. The editor and Windows read it from the disk. On Android the files sit inside the APK,
        // where streamingAssetsPath is a jar: URL, so it goes through UnityWebRequest, waited for here (the read is local and short).
        // WebGL fetches StreamingAssets over HTTP and cannot wait on the main thread, so the tracks would need loading before the
        // scene starts; that is not written yet (see README.md).
        public static string ReadStreamingAsset(string relativePath)
        {
            string path = Path.Combine(Application.streamingAssetsPath, relativePath);
#if UNITY_WEBGL && !UNITY_EDITOR
            throw new System.NotSupportedException("TrackLibrary: WebGL needs the track files loaded before the scene starts, which is not written yet (" + path + ").");
#else
            if (!path.Contains("://")) return File.ReadAllText(path);
            using (UnityWebRequest request = UnityWebRequest.Get(path))
            {
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone) { }
                if (request.result != UnityWebRequest.Result.Success)
                    throw new IOException("TrackLibrary: could not read " + path + ": " + request.error);
                return request.downloadHandler.text;
            }
#endif
        }

        public static TrackFile ImportedTracks() => JsonUtility.FromJson<TrackFile>(ReadStreamingAsset(TrackFilePath));

        public static TrackFile LoadTracks()
        {
            var file=ImportedTracks();
            System.Array.Resize(ref file.tracks,file.tracks.Length+1);
            file.tracks[file.tracks.Length-1]=RibbonRush.Create();
            return file;
        }
    }
}
