using System;

namespace WackyTown.Tracks
{
    // The JSON written by unity/tools/export_tracks.mjs from wacky-town-rampage/www/js/stunttracks.js.
    // Every piece has explicit presence flags, because trackgeo.js treats a missing pitch or half width
    // differently from a zero one. Field initialisers are the defaults trackgeo.js uses.
    [Serializable]
    public class PieceData
    {
        public string t = "S";      // S straight, T turn, L loop, G gap, CP checkpoint, FIN finish
        public float len;
        public float ang;
        public float r;
        public float bank;
        public float shift;
        public float a = 0.55f;     // loop shape
        public float v;             // gap: speed to leave at
        public bool hasPitch;
        public float pitch;         // degrees
        public bool hasHw;
        public float hw;
        public bool pad;
        public bool hasRails;
        public bool rails;
        public string deco = "";
        public string tunnel = "";
    }

    [Serializable]
    public class TrackData
    {
        public string id = "";
        public string name = "";
        public string theme = "";
        public float[] at = new float[3];
        public float yaw;           // degrees
        public float hw = 7f;       // default half width
        public bool rails = true;   // default: rails on
        public PieceData[] pieces = Array.Empty<PieceData>();
    }

    [Serializable]
    public class ParkData
    {
        public float x;
        public float y;
        public float z;
    }

    [Serializable]
    public class TrackFile
    {
        public int version;
        public string source = "";
        public ParkData park = new ParkData();
        public TrackData[] tracks = Array.Empty<TrackData>();
    }

    // The numbers trackgeo.js gives for each track, written by the same export script. Tests compare against these.
    [Serializable]
    public class ReferenceFile
    {
        public int version;
        public string source = "";
        public float gravity = 15f;
        public ReferenceTrack[] tracks = Array.Empty<ReferenceTrack>();
    }

    [Serializable]
    public class ReferenceTrack
    {
        public string id = "";
        public int samples;
        public float length;
        public float finish;
        public float[] checkpoints = Array.Empty<float>();
        public ReferenceGap[] gaps = Array.Empty<ReferenceGap>();
        public ReferencePoint first = new ReferencePoint();
        public ReferencePoint last = new ReferencePoint();
        public float maxHw;
        public ReferenceProbe[] probes = Array.Empty<ReferenceProbe>();
    }

    [Serializable]
    public class ReferenceGap
    {
        public float s;
        public float len;
        public float v;
    }

    [Serializable]
    public class ReferencePoint
    {
        public float x;
        public float y;
        public float z;
    }

    [Serializable]
    public class ReferenceProbe
    {
        public float s;
        public float x, y, z;
        public float Tx, Ty, Tz;
        public float Nx, Ny, Nz;
        public float Bx, By, Bz;
        public float hw;
        public float kn, kg;
        public int fl;
    }
}
