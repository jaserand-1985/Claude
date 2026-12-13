using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using WackyTown.Plush;
using WackyTown.Tracks;

// Builds the road geometry (RoadMesh.cs) for every stunt track and prints its size and bounds, then checks that it is
// well formed: every position finite, every normal unit length, and no triangle with zero area. The last column counts
// the problems; it should be 0 on every track.
public static class MeshCheck
{
    public static void Run(TrackFile file, TextWriter o)
    {
        var inv = CultureInfo.InvariantCulture;
        o.WriteLine("id\tvertices\ttriangles\tdegenerate\tbad\tminX\tmaxX\tminY\tmaxY\tminZ\tmaxZ");
        foreach (TrackData data in file.tracks)
        {
            TrackPath tr = TrackBuilder.Build(data, 15);
            RoadMesh m = RoadMesh.Build(tr, StuntPalette.For(data.id));
            double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
            int bad = 0;
            for (int v = 0; v < m.VertexCount; v++)
            {
                double x = m.Positions[v * 3], y = m.Positions[v * 3 + 1], z = m.Positions[v * 3 + 2];
                double nx = m.Normals[v * 3], ny = m.Normals[v * 3 + 1], nz = m.Normals[v * 3 + 2];
                if (!(double.IsFinite(x) && double.IsFinite(y) && double.IsFinite(z))) bad++;
                if (Math.Abs(Math.Sqrt(nx * nx + ny * ny + nz * nz) - 1) > 1e-6) bad++;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
            }
            int degenerate = 0;
            for (int t = 0; t < m.TriangleCount; t++)
            {
                int a = m.Triangles[t * 3], b = m.Triangles[t * 3 + 1], c = m.Triangles[t * 3 + 2];
                double e1x = m.Positions[b * 3] - m.Positions[a * 3], e1y = m.Positions[b * 3 + 1] - m.Positions[a * 3 + 1], e1z = m.Positions[b * 3 + 2] - m.Positions[a * 3 + 2];
                double e2x = m.Positions[c * 3] - m.Positions[a * 3], e2y = m.Positions[c * 3 + 1] - m.Positions[a * 3 + 1], e2z = m.Positions[c * 3 + 2] - m.Positions[a * 3 + 2];
                double cx = e1y * e2z - e1z * e2y, cy = e1z * e2x - e1x * e2z, cz = e1x * e2y - e1y * e2x;
                if (Math.Sqrt(cx * cx + cy * cy + cz * cz) < 1e-12) degenerate++;
            }
            string[] cols =
            {
                data.id,
                m.VertexCount.ToString(inv),
                m.TriangleCount.ToString(inv),
                degenerate.ToString(inv),
                bad.ToString(inv),
                minX.ToString("F1", inv), maxX.ToString("F1", inv),
                minY.ToString("F1", inv), maxY.ToString("F1", inv),
                minZ.ToString("F1", inv), maxZ.ToString("F1", inv),
            };
            o.WriteLine(string.Join("\t", cols));
        }
    }

    // Counts the road's vertices by colour for every stunt track (RoadMesh.Colours). dump_roadcolours_js.mjs counts the same
    // vertices in the three.js build, and the two outputs should be identical. A vertex takes the first colour it matches, in
    // the order road, shoulder, side, rail, pipe, as the JS does. "other" should be 0 on every track.
    public static void Colours(TrackFile file, TextWriter o)
    {
        foreach (TrackData data in file.tracks)
        {
            TrackPath tr = TrackBuilder.Build(data, 15);
            StuntPalette pal = StuntPalette.For(data.id);
            RoadMesh m = RoadMesh.Build(tr, pal);
            double[][] want =
            {
                PlushMath.LinearFromHex("#5e5b66"),
                PlushMath.LinearFromHex("#fff3dc"),
                PlushMath.LinearFromHex(pal.Side),
                PlushMath.LinearFromHex(pal.Rail),
                PlushMath.LinearFromHex(pal.Pipe),
            };
            int[] hits = new int[want.Length + 1];
            for (int v = 0; v < m.VertexCount; v++)
            {
                int k = 0;
                while (k < want.Length && !SameColour(m.Colours[v * 3], m.Colours[v * 3 + 1], m.Colours[v * 3 + 2], want[k])) k++;
                hits[k]++;
            }
            o.WriteLine(data.id + " road=" + hits[0] + " shoulder=" + hits[1] + " side=" + hits[2] + " rail=" + hits[3] + " pipe=" + hits[4] + " other=" + hits[5]);
        }
    }

    static bool SameColour(double r, double g, double b, double[] rgb)
    {
        return Math.Abs(r - rgb[0]) < 1e-9 && Math.Abs(g - rgb[1]) < 1e-9 && Math.Abs(b - rgb[2]) < 1e-9;
    }

    // The road's panel data for the fabric shader (RoadMesh.St, Pan, Fab and Pat), for every stunt track in the order of their
    // ids. A line per track gives its vertex count and the sums of the positions and of each panel value, which
    // dump_roadattrs_js.mjs gives from the three.js build. With a track id, that track's vertices are written one a line
    // instead (position, then st, pan, fab and pat), so the two can be compared vertex by vertex.
    public static void Attributes(TrackFile file, TextWriter o, string vertexTrack)
    {
        var tracks = new List<TrackData>(file.tracks);
        tracks.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        foreach (TrackData data in tracks)
        {
            if (vertexTrack != null && data.id != vertexTrack) continue;
            TrackPath tr = TrackBuilder.Build(data, 15);
            RoadMesh m = RoadMesh.Build(tr, StuntPalette.For(data.id));

            if (vertexTrack != null)
            {
                for (int v = 0; v < m.VertexCount; v++)
                {
                    var line = new StringBuilder();
                    for (int k = 0; k < 3; k++) line.Append(Num(m.Positions[v * 3 + k])).Append(' ');
                    for (int k = 0; k < 2; k++) line.Append(Num(m.St[v * 2 + k])).Append(' ');
                    for (int k = 0; k < 2; k++) line.Append(Num(m.Pan[v * 2 + k])).Append(' ');
                    for (int k = 0; k < 4; k++) line.Append(Num(m.Fab[v * 4 + k])).Append(' ');
                    for (int k = 0; k < 4; k++) line.Append(Num(m.Pat[v * 4 + k])).Append(' ');
                    o.WriteLine(line.ToString().TrimEnd());
                }
                return;
            }

            double[] sums = new double[15]; // position x, y, z; st s, t; pan w, h; fab 4; pat 4
            for (int v = 0; v < m.VertexCount; v++)
            {
                int at = 0;
                for (int k = 0; k < 3; k++) sums[at++] += m.Positions[v * 3 + k];
                for (int k = 0; k < 2; k++) sums[at++] += m.St[v * 2 + k];
                for (int k = 0; k < 2; k++) sums[at++] += m.Pan[v * 2 + k];
                for (int k = 0; k < 4; k++) sums[at++] += m.Fab[v * 4 + k];
                for (int k = 0; k < 4; k++) sums[at++] += m.Pat[v * 4 + k];
            }
            var summary = new StringBuilder(data.id + " " + m.VertexCount);
            foreach (double s in sums) summary.Append(' ').Append(Num(s));
            o.WriteLine(summary.ToString());
        }
    }

    static string Num(double x)
    {
        return x.ToString("G10", CultureInfo.InvariantCulture);
    }
}
