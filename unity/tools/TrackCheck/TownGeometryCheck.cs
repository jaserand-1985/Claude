using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Plush;
using WackyTown.Town;

// --town-geometry <stage>... prints a digest of the town's chunk geometry (TownBuilder.RunStage, TownChunks.cs) for the stages
// named, in the order town.js's build runs them: roads, cells, river, outskirts, countryside, signals, ramps, wheels; or all of them.
// The lines are the ones tools/town/dump_town_geometry_js.mjs prints from town.js, so compare the two with diff. It needs no data
// files. Each chunk line ends with the chunk sewn into one mesh (TownSewn.cs): its digest, then the index counts at the end of its
// LOD0 run, its shadow run and the whole. Then comes the chunk's instanced copies (TownPieces.cs): their number and a digest. The
// countryside touches no chunk, so it is one more line, after the chunks. The wheels stage (TownAnimated.cs) prints each ferris
// wheel's shapes, its gondola and its gondolas' matrices after a turn, then the models stage prints the instanced models
// (TownModels.cs), one line each, at the end.
public static class TownGeometryCheck
{
    static string[] AllStages()
    {
        return new[] { "roads", "cells", "river", "outskirts", "countryside", "signals", "ramps", "wheels", "models" };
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
        foreach (string stage in stages)
        {
            if (stage != "models") town.RunStage(stage);   // the models are not part of the town's build
        }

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
            // DUMP_PIECES=<key> prints every instanced copy of that chunk to stderr, for finding the first copy that differs from the JS dump
            if (Environment.GetEnvironmentVariable("DUMP_PIECES") == c.Key.ToString())
            {
                foreach (TownPiece p in c.Pieces) Console.Error.WriteLine(PieceLine(p));
            }
            // the chunk sewn into one mesh, then its instanced copies
            output.WriteLine("chunk " + c.Key + " ext " + F(all.HalfExtent()) + " " + string.Join(" | ", cells)
                + " | mesh " + Digest(all) + " " + sewn.S0 + " " + sewn.S1 + " " + sewn.End
                + " | pieces " + PieceDigest(c.Pieces));
        }
        output.WriteLine("chunks " + chunks.Count);
        if (stages.Contains("countryside")) output.WriteLine("countryside " + Digest(town.Countryside));
        if (stages.Contains("wheels"))
        {
            for (int i = 0; i < town.Wheels.Count; i++)
            {
                TownWheel w = town.Wheels[i];
                string k = i.ToString(CultureInfo.InvariantCulture);
                // DUMP_WHEEL=<index> prints every vertex of that wheel's near and far shapes to stderr, for finding the first value that differs from the JS dump
                if (Environment.GetEnvironmentVariable("DUMP_WHEEL") == k)
                {
                    PlushMesh nearMesh = PlushMesh.From(w.Near);
                    for (int v = 0; v < nearMesh.VertexCount; v++) Console.Error.WriteLine("near " + VertexLine(nearMesh, v));
                    PlushMesh farMesh = PlushMesh.From(w.Far);
                    for (int v = 0; v < farMesh.VertexCount; v++) Console.Error.WriteLine("far " + VertexLine(farMesh, v));
                }
                output.WriteLine("wheel " + k + " near " + Digest(w.Near));
                output.WriteLine("wheel " + k + " far " + Digest(w.Far));
                output.WriteLine("gondola " + k + " " + Digest(w.Gondola));
                output.WriteLine("gondola-colours " + k + " " + FloatHash(GondolaColourValues()));
                var matrices = new List<double>();
                for (int g = 0; g < TownAnimated.Gondolas; g++) matrices.AddRange(TownAnimated.GondolaMatrix(w, g, 2.5));
                output.WriteLine("wheel " + k + " turn 2.5 " + F(TownAnimated.WheelTurn(2.5)) + " " + FloatHash(matrices));
            }
        }
        if (stages.Contains("models"))
        {
            foreach (TownModel model in TownModels.Build()) output.WriteLine("model " + model.Name + " " + Digest(model.Geometry));
        }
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

    // The number of instanced copies, then a FNV-1a hash of every copy's line, in order.
    static string PieceDigest(List<TownPiece> pieces)
    {
        uint h = 2166136261;
        foreach (TownPiece p in pieces) h = Fnv(h, PieceLine(p) + "\n");
        return pieces.Count + " " + h.ToString("x8", CultureInfo.InvariantCulture);
    }

    // One copy as a line: "p", its model, its sixteen matrix elements, then its colour or "-".
    static string PieceLine(TownPiece p)
    {
        var parts = new List<string> { "p", p.Model };
        foreach (double x in p.M) parts.Add(F(x));
        parts.Add(p.C == null ? "-" : F(p.C[0]) + " " + F(p.C[1]) + " " + F(p.C[2]));
        return string.Join(" ", parts);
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

    // The gondolas' colours as the instance colour buffer holds them: twelve linear RGB triples, colour k % 6 for gondola k.
    static List<double> GondolaColourValues()
    {
        var values = new List<double>();
        string[] colours = TownAnimated.GondolaColours();
        for (int k = 0; k < TownAnimated.Gondolas; k++) values.AddRange(PlushMath.LinearFromHex(colours[k % colours.Length]));
        return values;
    }

    // The FNV-1a hash of the values, each written as a float32 (as a Float32Array holds it) to six decimals, with a space after
    // each. The JS dump hashes the same way.
    static string FloatHash(List<double> values)
    {
        uint h = 2166136261;
        foreach (double v in values) h = Fnv(h, F((float)v) + " ");
        return h.ToString("x8", CultureInfo.InvariantCulture);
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

    // Numbers under half a micro-unit are written as zero, as in tools/plush and tools/town. Any other number is rounded to six
    // decimals as JavaScript's toFixed rounds it: from its exact value, a tie going up in magnitude. ("F6" rounds a tie to even,
    // which differs for the few values that are exact ties, such as -259.4140625, one of a chunk's copies' positions.)
    static string F(double v)
    {
        if (Math.Abs(v) < 5e-7) return "0.000000";
        // "F80" writes every digit of a double of this size exactly, so the seventh decimal decides the rounding alone
        string exact = Math.Abs(v).ToString("F80", CultureInfo.InvariantCulture);
        int dot = exact.IndexOf('.');
        char[] digits = (exact.Substring(0, dot) + exact.Substring(dot + 1, 6)).ToCharArray();
        if (exact[dot + 7] >= '5')
        {
            int i = digits.Length - 1;
            while (i >= 0 && digits[i] == '9') digits[i--] = '0';
            if (i >= 0) digits[i]++;
            else digits = ("1" + new string(digits)).ToCharArray();
        }
        string s = new string(digits);
        string text = s.Substring(0, s.Length - 6) + "." + s.Substring(s.Length - 6);
        return v < 0 ? "-" + text : text;
    }

    static string I(double v)
    {
        return ((long)v).ToString(CultureInfo.InvariantCulture);
    }
}
