using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using WackyTown.Tracks;

// Writes the speed pad and gap warning chevrons (RoadMesh.Chevrons) for one track as CSV, for compare_chevrons.mjs, which
// checks them against the three.js chevrons (stuntpark.js, dumped by dump_chevrons_js.mjs). One line per triangle: the kind
// (pad or warn), the chevron's number within its kind, then the triangle's three corners. Each chevron is 20 triangles.
public static class ChevronCheck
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

        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("kind,ordinal,x0,y0,z0,x1,y1,z1,x2,y2,z2\n");
        foreach (bool pads in new[] { true, false })
        {
            RoadMesh m = RoadMesh.Chevrons(path, pads);
            string kind = pads ? "pad" : "warn";
            for (int t = 0; t < m.TriangleCount; t++)
            {
                sb.Append(kind).Append(',').Append((t / 20).ToString(inv));
                for (int c = 0; c < 3; c++)
                {
                    int v = m.Triangles[t * 3 + c];
                    for (int a = 0; a < 3; a++) sb.Append(',').Append(m.Positions[v * 3 + a].ToString("R", inv));
                }
                sb.Append('\n');
            }
            o.WriteLine($"{trackId} {kind}: {m.TriangleCount / 20} chevrons, {m.SkippedChevrons} skipped");
        }
        File.WriteAllText(outFile, sb.ToString());
        return 0;
    }
}
