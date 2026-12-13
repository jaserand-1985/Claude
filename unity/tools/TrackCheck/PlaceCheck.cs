using System;
using System.Collections.Generic;
using System.IO;
using WackyTown.Driving;
using WackyTown.Tracks;

// --stunt-place <data folder> [track ids] prints where a themed stunt park puts its scenery, as stuntpark.js's buildThemeGround does: the
// landmarks' footprints (StuntLandmarks, buildDecor), the tunnels (TunnelRuns), the hills (PlaceHills), the props (PlaceProps) and the
// stadium dressing (PlaceArena). The lines are the same as tools/stunt/dump_place_js.mjs prints, so the two can be compared with diff.
// Numbers are written with JsNumber.ToFixed, as the JS writes them. With no track ids, every stunt track in the file is printed, in the
// file's order. Returns 1 when an id names no stunt track.
// The track's pieces are read as 32-bit floats (see GatesCheck.cs), so a position can differ from the JS by a few tens of micrometres. That
// can move the last printed digit of a number, and nothing else: a decision that changed would shift every later prop, so a diff that is
// confined to a last digit is the float limit, not a different layout.
public static class PlaceCheck
{
    // The park's ground is a square 1500 m each way from the park's middle (stuntpark.js's R); the props keep 50 m inside it.
    const double Reach = 1500;
    const double Inset = 50;

    public static int Run(TrackFile file, string[] trackIds, TextWriter output)
    {
        var ids = new List<string>();
        if (trackIds == null || trackIds.Length == 0)
        {
            foreach (TrackData t in file.tracks) ids.Add(t.id);
        }
        else
        {
            ids.AddRange(trackIds);
        }

        int status = 0;
        foreach (string id in ids)
        {
            output.WriteLine(id);
            TrackData data = Array.Find(file.tracks, t => t.id == id);
            if (data == null)
            {
                output.WriteLine("no stunt track called " + id);
                status = 1;
                continue;
            }
            // only a themed park has this scenery: stuntpark.js builds the quilted mat for the others
            if (string.IsNullOrEmpty(data.theme) || StuntPlace.ThemeProps(data.theme) == null)
            {
                output.WriteLine("unthemed");
                continue;
            }
            Print(file, data, id, output);
        }
        return status;
    }

    static void Print(TrackFile file, TrackData data, string id, TextWriter output)
    {
        TrackPath path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
        List<double[]> decor = StuntLandmarks.Build(path, data, StuntPalette.For(id)).Footprints;
        uint seed = StuntPlace.SeedOf(id);
        List<StuntPlace.Tunnel> tunnels = StuntPlace.TunnelRuns(path, data);
        List<StuntPlace.Hill> hills = StuntPlace.PlaceHills(path, seed, tunnels);
        double px = file.park.x, pz = file.park.z;
        double[] box = { px - Reach + Inset, pz - Reach + Inset, px + Reach - Inset, pz + Reach - Inset };
        List<StuntPlace.Prop> props = StuntPlace.PlaceProps(path, data.theme, seed + 1u, hills, decor, tunnels, box);
        List<StuntPlace.Prop> arena = StuntPlace.PlaceArena(path, seed + 2u, hills, decor, tunnels, box, props);

        int clashing = 0;
        foreach (StuntPlace.Hill h in hills)
        {
            if (h.Clash) clashing++;
        }

        output.WriteLine("theme " + data.theme);
        output.WriteLine("counts decor " + decor.Count + " tunnels " + tunnels.Count + " hills " + hills.Count + " clash " + clashing
                         + " props " + props.Count + " arena " + arena.Count);
        for (int k = 0; k < decor.Count; k++)
        {
            output.WriteLine("decor " + k + " " + Num(decor[k][0], 2) + " " + Num(decor[k][1], 2) + " " + Num(decor[k][2], 2));
        }
        for (int k = 0; k < tunnels.Count; k++)
        {
            output.WriteLine("tunnel " + k + " " + tunnels[k].I0 + " " + tunnels[k].I1 + " " + tunnels[k].Kind);
        }
        for (int k = 0; k < hills.Count; k++)
        {
            StuntPlace.Hill h = hills[k];
            output.WriteLine("hill " + k + " " + Num(h.X, 2) + " " + Num(h.Z, 2) + " " + Num(h.R, 2) + " " + Num(h.Sy, 4) + " " + (h.Clash ? 1 : 0));
        }
        for (int k = 0; k < props.Count; k++)
        {
            output.WriteLine("prop " + k + " " + Line(props[k]));
        }
        for (int k = 0; k < arena.Count; k++)
        {
            output.WriteLine("arena " + k + " " + Line(arena[k]));
        }
    }

    // A prop's kind, middle, reach, size and turn.
    static string Line(StuntPlace.Prop p)
    {
        return p.Kind + " " + Num(p.X, 2) + " " + Num(p.Z, 2) + " " + Num(p.Foot, 2) + " " + Num(p.S, 4) + " " + Num(p.Ry, 4);
    }

    static string Num(double x, int digits)
    {
        return JsNumber.ToFixed(x, digits);
    }
}
