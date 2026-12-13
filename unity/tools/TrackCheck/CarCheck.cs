using System;
using System.Globalization;
using System.IO;
using System.Text;
using WackyTown.Plush;

// Builds one car's plush geometry (Scripts/Plush/CarModels.cs) and writes it as JSON, for compare_car.mjs to check against
// the three.js geometry that dump_car_js.mjs writes. Positions and normals are written as float32, colours as the 8-bit
// sRGB the game uploads, and indices as they are. It also reports the mesh as Unity gets it (InUnityFrame): no triangle
// may face inwards after the turn, and none may be degenerate.
public static class CarCheck
{
    public static int Run(string model, string outFile, TextWriter o)
    {
        string colour = CarModels.DefaultColour(model);
        CarModels.Built car = CarModels.Build(model, colour, true, false);
        PlushMesh body = PlushMesh.From(car.Body);            // the game's frame, base colours
        PlushMesh wheel = PlushMesh.From(CarModels.Wheel());  // the game's frame

        var sb = new StringBuilder();
        sb.Append("{\"model\":\"").Append(model).Append("\",\"body\":");
        AppendMesh(sb, body);
        sb.Append(",\"wheel\":");
        AppendMesh(sb, wheel);
        sb.Append('}');
        File.WriteAllText(outFile, sb.ToString());

        o.WriteLine($"{model}: body {body.VertexCount} vertices, {body.TriangleCount} triangles; wheel {wheel.VertexCount} vertices, {wheel.TriangleCount} triangles");
        o.WriteLine($"  game frame: {body.Inward(false)} inward, {body.Degenerate()} degenerate");
        PlushMesh unity = PlushMesh.From(car.Body, PlushMath.LinearFromHex(colour)).InUnityFrame(true);
        o.WriteLine($"  unity frame (x mirrored): {unity.Inward(false)} inward after turning, {unity.Degenerate()} degenerate");
        o.WriteLine($"  bounds x {Min(unity, 0):F3}..{Max(unity, 0):F3}, y {Min(unity, 1):F3}..{Max(unity, 1):F3}, z {Min(unity, 2):F3}..{Max(unity, 2):F3}");
        o.WriteLine($"  wheel base: wheelX {car.WheelX}, wheelZ {car.WheelZ}, wheel radius {car.Wr}; length {car.L}, width {car.W}");
        return 0;
    }

    static void AppendMesh(StringBuilder sb, PlushMesh m)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.Append("{\"pos\":[");
        for (int i = 0; i < m.Pos.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(((float)m.Pos[i]).ToString("R", inv));
        }
        sb.Append("],\"nrm\":[");
        for (int i = 0; i < m.Nrm.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(((float)m.Nrm[i]).ToString("R", inv));
        }
        sb.Append("],\"col\":[");
        for (int i = 0; i < m.Col.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(PlushMath.Encode8(m.Col[i]));
        }
        sb.Append("],\"idx\":[");
        for (int i = 0; i < m.Idx.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(m.Idx[i]);
        }
        sb.Append(']');
        AppendArray(sb, "st", m.St, false);
        AppendArray(sb, "pan", m.Pan, false);
        AppendArray(sb, "fab", m.Fab, true);
        AppendArray(sb, "pat", m.Pat, false);
        AppendArray(sb, "tint", m.Tint, true);
        sb.Append('}');
    }

    // One per-vertex array as JSON: floats as float32, as the game uploads them; whole numbers as they are.
    static void AppendArray(StringBuilder sb, string name, double[] values, bool whole)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.Append(",\"").Append(name).Append("\":[");
        for (int i = 0; i < values.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(whole ? ((long)values[i]).ToString(inv) : ((float)values[i]).ToString("R", inv));
        }
        sb.Append(']');
    }

    static double Min(PlushMesh m, int axis)
    {
        double lo = double.MaxValue;
        for (int v = 0; v < m.VertexCount; v++) lo = Math.Min(lo, m.Pos[v * 3 + axis]);
        return lo;
    }

    static double Max(PlushMesh m, int axis)
    {
        double hi = double.MinValue;
        for (int v = 0; v < m.VertexCount; v++) hi = Math.Max(hi, m.Pos[v * 3 + axis]);
        return hi;
    }
}
