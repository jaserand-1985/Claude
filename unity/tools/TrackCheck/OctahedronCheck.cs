using System;
using System.Globalization;
using System.IO;
using System.Text;
using WackyTown.Plush;

// Writes the octahedron that FX_MODELS.star is built from (PlushBuilder.Octahedron, radius 0.5) vertex by vertex, for
// unity/tools/plush/check_octahedron.mjs, which compares it with three.js's OctahedronGeometry(0.5, 0).
// Each line: vertex, px, py, pz, nx, ny, nz, u, v.
public static class OctahedronCheck
{
    public static int Run(string outFile, TextWriter o)
    {
        IndexedGeometry g = PlushBuilder.Octahedron(0.5);
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("vertex,px,py,pz,nx,ny,nz,u,v\n");
        for (int v = 0; v < g.Indices.Length; v++)
        {
            int i = g.Indices[v];
            sb.Append(v.ToString(inv));
            foreach (double x in new[] { g.Pos[i * 3], g.Pos[i * 3 + 1], g.Pos[i * 3 + 2], g.Nrm[i * 3], g.Nrm[i * 3 + 1], g.Nrm[i * 3 + 2], g.Uv[i * 2], g.Uv[i * 2 + 1] })
                sb.Append(',').Append(x.ToString("R", inv));
            sb.Append('\n');
        }
        File.WriteAllText(outFile, sb.ToString());
        o.WriteLine($"octahedron: {g.Indices.Length} vertices -> {outFile}");
        return 0;
    }
}
