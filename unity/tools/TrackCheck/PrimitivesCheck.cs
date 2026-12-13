using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using WackyTown.Plush;

// --primitives prints the town's plush primitives (PlushBuilder.Quad, Flat and Roof, the lean and far-detail modes, the ground
// darkening, DualBuilder and Append) in the same lines as tools/plush/dump_primitives_js.mjs, which prints them from plushgeo.js
// and plushchunks.js. Each scene is one builder: a line for each vertex (position, normal, linear colour, panel coordinates,
// fabric, pattern parameters and tint), then a line for each triangle. Compare the two outputs with diff.
// It needs no data files, so Program.cs handles it first. The scenes must match the JavaScript ones call for call.
public static class PrimitivesCheck
{
    public static int Run(TextWriter o)
    {
        var lean = new PlushBuilder { Lean = true };
        LeanScene(lean);
        Write(o, "lean", lean);

        var leanFar = new PlushBuilder { Lean = true, Far = true };
        LeanScene(leanFar);
        Write(o, "lean-far", leanFar);

        var roofsPlain = new PlushBuilder();
        RoofScene(roofsPlain);
        Write(o, "roofs-plain", roofsPlain);

        var roofsLean = new PlushBuilder { Lean = true };
        RoofScene(roofsLean);
        Write(o, "roofs-lean", roofsLean);

        var roofsFar = new PlushBuilder { Lean = true, Far = true };
        RoofScene(roofsFar);
        Write(o, "roofs-far", roofsFar);

        var flatsPlain = new PlushBuilder();
        FlatScene(flatsPlain);
        Write(o, "flats-plain", flatsPlain);

        var flatsLean = new PlushBuilder { Lean = true };
        FlatScene(flatsLean);
        Write(o, "flats-lean", flatsLean);

        var flatsFar = new PlushBuilder { Lean = true, Far = true };
        FlatScene(flatsFar);
        Write(o, "flats-far", flatsFar);

        var quads = new PlushBuilder();
        QuadScene(quads);
        Write(o, "quads", quads);

        var ground = new PlushBuilder();
        GroundScene(ground);
        Write(o, "ground", ground);

        var dual = new DualBuilder(0.25);
        DualScene(dual);
        Write(o, "dual-lod0", dual.Lod0);
        Write(o, "dual-lod1", dual.Lod1);

        var a1 = new PlushBuilder();
        a1.Box(new BoxOpts { W = 2, H = 1, D = 3, R = 0.3, Puff = 0.1, Seg = 2, Style = WallStyle(), M = PlushMath.TRS(1, 1, 1) });
        var a2 = new PlushBuilder();
        a2.Cyl(new CylOpts { R = 0.5, H = 1, RR = 0.1, N = 6, Style = PoleStyle(), M = PlushMath.TRS(-2, 0, 0) });
        a1.Append(a2);
        Write(o, "append", a1);
        o.WriteLine("extent " + F(a1.HalfExtent()));
        return 0;
    }

    // The styles, as the town makes them (town.js and fabric.js constants). Each call makes a new one.
    static PlushStyle WallStyle()
    {
        return PlushStyle.Make("#e8735a", FabKind.Felt, PatKind.Bricks, new double[] { 1.1, 0.55, 0.2, 0 }, SeamKind.Stitched);
    }

    static PlushStyle ShinglesStyle()
    {
        return PlushStyle.Make("#3d5a80", FabKind.Felt, PatKind.Shingles, new double[] { 0.9, 0.55, 0.22, 0 }, SeamKind.Crease);
    }

    static PlushStyle GableStyle()
    {
        return PlushStyle.Make("#fff1d6", FabKind.Felt, PatKind.None, null, SeamKind.None);
    }

    static PlushStyle RidgeStyle()
    {
        return PlushStyle.Make("#3d5a80", FabKind.Knit, PatKind.None, null, SeamKind.None);
    }

    static PlushStyle PoleStyle()
    {
        return PlushStyle.Make("#3a3f55", FabKind.Cord, PatKind.None, null, SeamKind.None);
    }

    static PlushStyle YellowStyle()
    {
        return PlushStyle.Make("#f2c14e", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
    }

    static PlushStyle WaterStyle()
    {
        return PlushStyle.Make("#4fa3d8", FabKind.Satin, PatKind.Water, null, SeamKind.None);
    }

    static PlushStyle SignStyle()
    {
        return PlushStyle.Make("#2a2d43", FabKind.Felt, PatKind.Sign, new double[] { 3, 0, 0, 0 }, SeamKind.None);
    }

    static PlushStyle BulbStyle()
    {
        return PlushStyle.Make("#ffffff", FabKind.Vinyl, PatKind.Signal, new double[] { 0, 1, 0.25, 0 }, SeamKind.None);
    }

    static PlushStyle AsphaltStyle(double[] pp)
    {
        return PlushStyle.Make("#5e5b66", FabKind.Cord, PatKind.Road, pp, SeamKind.None, 1.4);
    }

    // faces: { key: style } with one entry.
    static Dictionary<string, PlushStyle> OneFace(string key, PlushStyle style)
    {
        var faces = new Dictionary<string, PlushStyle>();
        faces[key] = style;
        return faces;
    }

    static void LeanScene(PlushBuilder b)
    {
        b.Box(new BoxOpts { W = 6, H = 4, D = 6, R = 0.35, Puff = 0.2, Seg = 6, Style = WallStyle(), Faces = OneFace("py", PlushStyle.SkipFace()), M = PlushMath.TRS(3, 2, -4, 0.3) });
        b.Box(new BoxOpts { W = 0.5, H = 3, D = 4, R = 0.3, Puff = 0.05, Seg = 3, Style = WallStyle(), M = PlushMath.TRS(0, 1.5, 0) });
        b.Box(new BoxOpts { W = 2, H = 0.4, D = 2, R = 0.1, Puff = 0, Seg = 2, Style = YellowStyle(), Bottom = true });
        b.Box(new BoxOpts { W = 2.5, H = 1, D = 1.5, R = 0.25, Puff = 0.1, Seg = 2, Style = RidgeStyle(), Faces = OneFace("pz", SignStyle()), M = PlushMath.TRS(-4, 0.5, 2, 0.7) });
        b.Cyl(new CylOpts { R = 1.7, H = 2.4, RR = 0.4, N = 14, Style = WallStyle(), Cap = ShinglesStyle(), SeamAround = true, M = PlushMath.TRS(1, 3, 2) });
        b.Cyl(new CylOpts { R = 0.14, H = 6, RR = 0.05, N = 6, Style = PoleStyle(), CapBottom = RidgeStyle(), M = PlushMath.TRS(0, 3, 0) });
        b.Cyl(new CylOpts { R = 0.9, H = 1.6, RR = 0.3, N = 12, Style = WaterStyle(), Seg = 0.5, M = PlushMath.TRS(-8, 0, 8) });
        b.Sphere(new SphereOpts { R = 5.6, Sy = 0.55, W = 20, H = 7, TopOnly = true, Gores = 8, Style = ShinglesStyle(), M = PlushMath.TRS(0, 20.2, 0) });
        b.Sphere(new SphereOpts { R = 0.7, W = 10, H = 7, Style = YellowStyle(), M = PlushMath.TRS(0, 23.5, 0) });
        b.Sphere(new SphereOpts { R = 0.4, Sx = 1.5, Sy = 0.6, Sz = 0.8, W = 7, H = 4, Gores = 3, Style = WallStyle(), M = PlushMath.TRS(5, 1, 5) });
    }

    static void RoofScene(PlushBuilder b)
    {
        b.Roof(new RoofOpts { W = 6, D = 5, H = 2.6, T = 0.45, Over = 0.55, Style = WallStyle(), Gable = GableStyle(), Ridge = RidgeStyle(), M = PlushMath.TRS(10, 2, 3, 0.2) });
        b.Roof(new RoofOpts { W = 27, D = 5.4, H = 2.6, T = 0.4, Over = 0.1, Style = ShinglesStyle(), Gable = GableStyle(), NoRidge = true, M = PlushMath.TRS(0, 5, 0, Math.PI / 2) });
        b.Roof(new RoofOpts { W = 3.6, D = 3.6, H = 2, T = 0.35, Over = 0.3, Style = ShinglesStyle(), Gable = PlushStyle.Make("#e84a5f"), NoRidge = true, M = PlushMath.TRS(20, 4, 20) });
        b.Roof(new RoofOpts { W = 4, D = 4, H = 2.2, Style = ShinglesStyle() });
    }

    static void FlatScene(PlushBuilder b)
    {
        b.Flat(new FlatOpts { X0 = 0, Z0 = 0, X1 = 16, Z1 = 12, Y = 0, Seg = 16, AlongZ = false, FlipAcross = true, Style = AsphaltStyle(new double[] { 1, 0, 1, 0 }) });
        b.Flat(new FlatOpts { X0 = 20, Z0 = -6, X1 = 26, Z1 = 30, Y = 0.3, Seg = 16, AlongZ = true, FlipAcross = true, Style = AsphaltStyle(new double[] { 0, 1, 1, 1 }) });
        b.Flat(new FlatOpts { X0 = -40, Z0 = 70, X1 = 20, Z1 = 110, Y = -1.5, Seg = 15, World = true, Style = WaterStyle() });
        b.Flat(new FlatOpts { X0 = 30, Z0 = 40, X1 = 58, Z1 = 52, Y = 0.1, Seg = 12, NoPanel = true, Style = WallStyle(), Jit = (x, z) => 1 - 0.1 * ((Math.Abs(x) + Math.Abs(z)) % 1) });
        b.Flat(new FlatOpts { X0 = -3, Z0 = -3, X1 = 3, Z1 = 3, Y = 0, Seg = 2, Style = WallStyle() });
        b.Flat(new FlatOpts { X0 = 60, Z0 = 0, X1 = 70, Z1 = 5, Style = YellowStyle() });
    }

    static void QuadScene(PlushBuilder b)
    {
        b.Quad(new QuadOpts
        {
            Pts = new double[][] { new double[] { 6, 0.02, 0 }, new double[] { -6, 0.02, 0 }, new double[] { -6, 0.02, 20 }, new double[] { 6, 0.02, 20 } },
            St = new double[][] { new double[] { 0, 12 }, new double[] { 0, 0 }, new double[] { 20, 0 }, new double[] { 20, 12 } },
            Panel = new double[] { 20, 12 }, N = new double[] { 0, 1, 0 }, Style = AsphaltStyle(new double[] { 0, 0, 0, 0 }),
        });
        b.Quad(new QuadOpts
        {
            Pts = new double[][] { new double[] { 0, 0, 0 }, new double[] { 1, 0, 0 }, new double[] { 1, 1, 0 }, new double[] { 0, 1, 0 } },
            Style = WallStyle(), M = PlushMath.TRS(3, 2, 1, 0.5),
        });
        b.Quad(new QuadOpts
        {
            Pts = new double[][] { new double[] { -0.5, -0.5, 0 }, new double[] { 0.5, -0.5, 0 }, new double[] { 0.5, 0.5, 0 }, new double[] { -0.5, 0.5, 0 } },
            Panel = new double[] { 1, 1 }, N = new double[] { 0, 0, 1 }, Style = SignStyle(), M = PlushMath.TRS(0, 3, 0.4),
        });
        b.Quad(new QuadOpts
        {
            Pts = new double[][] { new double[] { 0.58, -0.26, 0.26 }, new double[] { 0.58, -0.26, -0.26 }, new double[] { 0.58, 0.26, -0.26 }, new double[] { 0.58, 0.26, 0.26 } },
            N = new double[] { 1, 0, 0 }, Panel = new double[] { 0.52, 0.52 }, Style = BulbStyle(),
        });
        b.Quad(new QuadOpts
        {
            Pts = new double[][] { new double[] { 0, 0.2, 0 }, new double[] { 1, 0.3, 0 }, new double[] { 1, 0.3, 1 }, new double[] { 0, 0.2, 1 } },
            Style = WallStyle(), St = new double[][] { new double[] { 0, 0 }, new double[] { 1, 0 }, new double[] { 1, 1 }, new double[] { 0, 1 } },
        });
    }

    static void GroundScene(PlushBuilder b)
    {
        b.GroundY = 0.25;
        b.Cyl(new CylOpts { R = 0.18, H = 4.6, RR = 0.06, N = 8, Style = PoleStyle(), M = PlushMath.TRS(0, 0.25 + 2.3, 0) });
        b.Box(new BoxOpts { W = 1, H = 2.4, D = 1, R = 0.25, Puff = 0.08, Seg = 2, Style = YellowStyle(), M = PlushMath.TRS(0, 0.25 + 5.4, 0) });
        b.Flat(new FlatOpts { X0 = -3, Z0 = -3, X1 = 3, Z1 = 3, Y = 0, Seg = 2, Style = WallStyle() });
        b.Flat(new FlatOpts { X0 = 4, Z0 = -3, X1 = 8, Z1 = 3, Y = 1.5, Seg = 2, Style = WallStyle() });
        b.Quad(new QuadOpts
        {
            Pts = new double[][] { new double[] { 0, 0.2, 0 }, new double[] { 1, 0.3, 0 }, new double[] { 1, 0.3, 1 }, new double[] { 0, 0.2, 1 } },
            Style = WallStyle(), M = PlushMath.TRS(0, 0, 0),
        });
    }

    static void DualScene(DualBuilder d)
    {
        d.Box(new BoxOpts { W = 6, H = 4, D = 6, R = 0.35, Puff = 0.2, Seg = 6, Style = WallStyle(), M = PlushMath.TRS(10, 2, 0) });
        d.Box(new BoxOpts { W = 0.4, H = 0.3, D = 0.4, R = 0.1, Style = YellowStyle(), M = PlushMath.TRS(0, 0.1, 10) });
        d.Cyl(new CylOpts { R = 0.25, H = 0.5, RR = 0.05, N = 8, Style = PoleStyle(), M = PlushMath.TRS(3, 0.5, 3) });
        d.Cyl(new CylOpts { R = 0.5, H = 2, RR = 0.2, N = 10, Style = PoleStyle(), M = PlushMath.TRS(-3, 0.5, 3) });
        d.Sphere(new SphereOpts { R = 0.2, W = 6, H = 4, Style = WallStyle(), M = PlushMath.TRS(0, 3, -6) });
        d.Sphere(new SphereOpts { R = 1.5, W = 10, H = 6, Style = WallStyle(), M = PlushMath.TRS(0, 3, -10) });
        d.Flat(new FlatOpts { X0 = -20, Z0 = -20, X1 = 20, Z1 = 20, Y = 0, Seg = 12, Style = AsphaltStyle(new double[] { 0, 0, 0, 0 }) });
        d.Quad(new QuadOpts
        {
            Pts = new double[][] { new double[] { 0, 0, 0 }, new double[] { 1, 0, 0 }, new double[] { 1, 0, 1 }, new double[] { 0, 0, 1 } },
            Style = SignStyle(), M = PlushMath.TRS(0, 2, 0),
        });
        d.Roof(new RoofOpts { W = 6, D = 5, H = 2.6, Style = ShinglesStyle(), Gable = GableStyle(), M = PlushMath.TRS(0, 4, 4) });
    }

    // One builder's geometry: a header, a line a vertex (index, position, normal, linear colour, panel coordinates, fabric,
    // pattern parameters, tint) and a line a triangle. Numbers are written the way JavaScript's toFixed(6) writes them.
    internal static void Write(TextWriter o, string name, PlushBuilder b)
    {
        PlushMesh m = PlushMesh.From(b);
        o.WriteLine("scene " + name + " vertices " + m.VertexCount + " triangles " + m.TriangleCount);
        for (int v = 0; v < m.VertexCount; v++)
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
            o.WriteLine(string.Join(" ", parts));
        }
        for (int t = 0; t < m.TriangleCount; t++)
            o.WriteLine("t " + I(m.Idx[t * 3]) + " " + I(m.Idx[t * 3 + 1]) + " " + I(m.Idx[t * 3 + 2]));
    }

    // Numbers under half a micro-unit are written as zero, on both sides: a sine of pi or a cosine of pi/2 leaves a noise term
    // whose sign the two maths libraries can disagree on.
    static string F(double v)
    {
        if (Math.Abs(v) < 5e-7) v = 0;   // and no minus sign on a zero, as toFixed writes it
        return v.ToString("F6", CultureInfo.InvariantCulture);
    }

    static string I(double v)
    {
        return ((long)v).ToString(CultureInfo.InvariantCulture);
    }
}
