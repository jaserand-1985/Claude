using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using WackyTown.Plush;
using WackyTown.Tracks;

// Writes the cotton-reel pillars and the finish cushion (RoadDecor.cs) for one stunt track as CSV, for compare_pillars.mjs,
// which checks them against stuntpark.js (dumped by dump_pillars_js.mjs). Rows: palette, reel (one per pillar), cushion, cv
// (each cushion vertex) and ct (each cushion triangle). --pillars-fixed writes three reels built from fixed numbers, for the
// geometry of AddReel alone: reelfixed, rv and rt rows.
public static class PillarCheck
{
    const double Gravity = 15; // GRAV

    public static int Run(string dataDir, string trackId, string outFile, TextWriter o)
    {
        var options = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
        TrackFile file = JsonSerializer.Deserialize<TrackFile>(File.ReadAllText(Path.Combine(dataDir, "stunt_tracks.json")), options);
        TrackData def = Array.Find(file.tracks, t => t.id == trackId);
        if (def == null)
        {
            o.WriteLine($"{trackId}: not in stunt_tracks.json");
            return 1;
        }
        TrackPath path = TrackBuilder.Build(def, Gravity);
        StuntPalette pal = StuntPalette.For(trackId);
        RoadDecor decor = RoadDecor.Build(path, def, pal);

        var sb = new StringBuilder();
        sb.Append("palette,").Append(trackId).Append(',').Append(pal.Side).Append(',').Append(pal.Rail).Append(',')
          .Append(pal.Rail2).Append(',').Append(pal.Pipe);
        foreach (string colour in pal.Thread) sb.Append(',').Append(colour);
        sb.Append('\n');

        for (int k = 0; k < decor.Reels.Count; k++)
        {
            RoadDecor.Reel r = decor.Reels[k];
            sb.Append("reel,").Append(Int(k)).Append(',').Append(Num(r.X)).Append(',').Append(Num(r.Z)).Append(',')
              .Append(Num(r.Top)).Append(',').Append(r.Thread).Append(',').Append(Int(r.Vertices)).Append(',')
              .Append(Int(r.Triangles)).Append('\n');
        }

        PlushBuilder c = decor.CushionBuilder;
        int triangles = c.Idx.Count / 3;
        sb.Append("cushion,").Append(Int(c.VCount)).Append(',').Append(Int(triangles)).Append('\n');
        for (int v = 0; v < c.VCount; v++)
        {
            sb.Append("cv,").Append(Int(v));
            for (int a = 0; a < 3; a++) sb.Append(',').Append(Num(c.Pos[v * 3 + a]));
            for (int a = 0; a < 3; a++) sb.Append(',').Append(Num(c.Nrm[v * 3 + a]));
            for (int a = 0; a < 3; a++) sb.Append(',').Append(Num(c.Col[v * 3 + a]));
            sb.Append('\n');
        }
        for (int t = 0; t < triangles; t++)
        {
            sb.Append("ct,").Append(Int(t)).Append(',').Append(Int(c.Idx[t * 3])).Append(',')
              .Append(Int(c.Idx[t * 3 + 1])).Append(',').Append(Int(c.Idx[t * 3 + 2])).Append('\n');
        }

        File.WriteAllText(outFile, sb.ToString());
        o.WriteLine($"{trackId}: {decor.Reels.Count} reels, cushion {c.VCount} vertices, {triangles} triangles");
        return 0;
    }

    // Three reels from fixed numbers. The same numbers go to reel() in stuntpark.js (dump_pillars_js.mjs --fixed).
    public static int RunFixed(string outFile, TextWriter o)
    {
        double[][] places = { new[] { 10.5, -3.25, 12.75 }, new[] { -40.125, 7.5, 60.0 }, new[] { 0.5, 100.0, 4.2 } };
        string[] threads = { "#2a9d8f", "#e84a5f", "#f2c14e" };
        var sb = new StringBuilder();
        for (int k = 0; k < places.Length; k++)
        {
            var b = new PlushBuilder();
            RoadDecor.AddReel(b, places[k][0], places[k][1], places[k][2], threads[k]);
            sb.Append("reelfixed,").Append(Int(k)).Append(',').Append(Int(b.VCount)).Append(',')
              .Append(Int(b.Idx.Count / 3)).Append('\n');
            for (int v = 0; v < b.VCount; v++)
            {
                sb.Append("rv,").Append(Int(k)).Append(',').Append(Int(v));
                for (int a = 0; a < 3; a++) sb.Append(',').Append(Num(b.Pos[v * 3 + a]));
                for (int a = 0; a < 3; a++) sb.Append(',').Append(Num(b.Nrm[v * 3 + a]));
                for (int a = 0; a < 3; a++) sb.Append(',').Append(Num(b.Col[v * 3 + a]));
                sb.Append('\n');
            }
            for (int t = 0; t < b.Idx.Count / 3; t++)
            {
                sb.Append("rt,").Append(Int(k)).Append(',').Append(Int(t)).Append(',').Append(Int(b.Idx[t * 3])).Append(',')
                  .Append(Int(b.Idx[t * 3 + 1])).Append(',').Append(Int(b.Idx[t * 3 + 2])).Append('\n');
            }
        }
        File.WriteAllText(outFile, sb.ToString());
        o.WriteLine($"fixed reels: {places.Length} written");
        return 0;
    }

    // A number as the round-trip form, and an integer, in the invariant culture, as the JavaScript side writes them.
    static string Num(double v)
    {
        return v.ToString("R", CultureInfo.InvariantCulture);
    }

    static string Int(int v)
    {
        return v.ToString(CultureInfo.InvariantCulture);
    }
}
