using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Plush;
using WackyTown.Town;

// --town-geometry <stage>... prints a digest of the town's chunk geometry (TownBuilder.RunStage, TownChunks.cs) for the stages
// named, in the order town.js's build runs them: roads, cells, river, outskirts, countryside, signals, ramps; or all of them.
// The lines are the ones tools/town/dump_town_geometry_js.mjs prints from town.js, so compare the two with diff. It needs no data
// files. Each chunk line ends with the chunk sewn into one mesh (TownSewn.cs): its digest, then the index counts at the end of
// its LOD0 run, its shadow run and the whole. The countryside touches no chunk, so it is one more line, after the chunks:
// "countryside" and its digest.
public static class TownGeometryCheck
{
    static string[] AllStages()
    {
        return new[] { "roads", "cells", "river", "outskirts", "countryside", "signals", "ramps" };
    }

    public static int Run(string[] requested, TextWriter output)
    {
        var stages = new List<string>();
        foreach (string s in requested)
        {
            if (s == "all") stages.AddRange(AllStages());
            else stages.Add(s);
        }

        var layout = new TownLayout();
        var town = new TownBuilder(layout, 7);
        foreach (string stage in stages) town.RunStage(stage);

        var chunks = new List<TownChunk>(town.Chunks.All);
        chunks.Sort((a, b) => a.Key.CompareTo(b.Key));
        string[] names = { "g0", "s0", "s1", "g1" };
        foreach (TownChunk c in chunks)
        {
            // The four parts in the order Town.build joins them: ground LOD0, solid LOD0, solid LOD1, ground LOD1.
            PlushBuilder[] parts = { c.Ground.Lod0, c.Solid.Lod0, c.Solid.Lod1, c.Ground.Lod1 };
            TownSewn sewn = c.Sew();
            PlushBuilder all = sewn.All;
            var cells = new List<string>();
            for (int i = 0; i < parts.Length; i++) cells.Add(names[i] + " " + Digest(parts[i]));
            // DUMP_CHUNK=<key> prints every vertex of that chunk to stderr, for finding the first value that differs from the JS dump
            if (Environment.GetEnvironmentVariable("DUMP_CHUNK") == c.Key.ToString())
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    PlushMesh dm = PlushMesh.From(parts[i]);
                    for (int v = 0; v < dm.VertexCount; v++) Console.Error.WriteLine(names[i] + " " + VertexLine(dm, v));
                }
            }
            // then the chunk sewn into one mesh: its digest, and the index counts at the end of the LOD0 run, the shadow run and the whole
            output.WriteLine("chunk " + c.Key + " ext " + F(all.HalfExtent()) + " " + string.Join(" | ", cells)
                + " | mesh " + Digest(all) + " " + sewn.S0 + " " + sewn.S1 + " " + sewn.End);
        }
        output.WriteLine("chunks " + chunks.Count);
        if (stages.Contains("countryside")) output.WriteLine("countryside " + Digest(town.Countryside));
        return 0;
    }

    // The vertex and triangle counts, then a FNV-1a hash of every vertex line and triangle line, in order.
    static string Digest(PlushBuilder b)
    {
        PlushMesh m = PlushMesh.From(b);
        uint h = 2166136261;
        for (int v = 0; v < m.VertexCount; v++) h = Fnv(h, VertexLine(m, v) + "\n");
        for (int t = 0; t < m.TriangleCount; t++)
            h = Fnv(h, "t " + I(m.Idx[t * 3]) + " " + I(m.Idx[t * 3 + 1]) + " " + I(m.Idx[t * 3 + 2]) + "\n");
        return m.VertexCount + " " + m.TriangleCount + " " + h.ToString("x8", CultureInfo.InvariantCulture);
    }

    static uint Fnv(uint h, string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            h ^= s[i];
            h *= 16777619u;
        }
        return h;
    }

    // One vertex as a line: the same fields and order as PrimitivesCheck's lines.
    static string VertexLine(PlushMesh m, int v)
    {
        string[] parts =
        {
            "v", I(v),
            F(m.Pos[v * 3]), F(m.Pos[v * 3 + 1]), F(m.Pos[v * 3 + 2]),
            F(m.Nrm[v * 3]), F(m.Nrm[v * 3 + 1]), F(m.Nrm[v * 3 + 2]),
            F(m.Col[v * 3]), F(m.Col[v * 3 + 1]), F(m.Col[v * 3 + 2]),
            F(m.St[v * 2]), F(m.St[v * 2 + 1]),
            F(m.Pan[v * 2]), F(m.Pan[v * 2 + 1]),
            I(m.Fab[v * 4]), I(m.Fab[v * 4 + 1]), I(m.Fab[v * 4 + 2]), I(m.Fab[v * 4 + 3]),
            F(m.Pat[v * 4]), F(m.Pat[v * 4 + 1]), F(m.Pat[v * 4 + 2]), F(m.Pat[v * 4 + 3]),
            I(m.Tint[v]),
        };
        return string.Join(" ", parts);
    }

    // Numbers under half a micro-unit are written as zero, as in tools/plush and tools/town.
    static string F(double v)
    {
        if (Math.Abs(v) < 5e-7) v = 0;
        return v.ToString("F6", CultureInfo.InvariantCulture);
    }

    static string I(double v)
    {
        return ((long)v).ToString(CultureInfo.InvariantCulture);
    }
}
