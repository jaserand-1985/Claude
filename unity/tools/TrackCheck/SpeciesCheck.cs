using System.IO;
using WackyTown.Plush;
using WackyTown.Town;

// --species prints the townsfolk's plush bodies (TownsfolkModels.cs, from peds.js SPECIES), one scene each, and three cylinders
// that test the cone and cylinder generator on their own: both caps, no caps, and a cone with its uvs scaled. The lines are the
// same as tools/plush/dump_species_js.mjs prints from peds.js and three.js; compare the two outputs with diff.
// It needs no data files, so Program.cs handles it first.
public static class SpeciesCheck
{
    public static int Run(TextWriter o)
    {
        for (int s = 0; s < 5; s++)
        {
            var b = new PlushBuilder();
            TownsfolkModels.Build(s, b);
            PrimitivesCheck.Write(o, TownsfolkModels.NameOf(s), b);
        }

        var style = PlushStyle.Make("#3d7fd9", FabKind.Knit, PatKind.None, null, SeamKind.Crease);
        var m = PlushMath.TRS(0.5, 1, -0.25, 0.4, 0.2, -0.1);

        var capped = new PlushBuilder();
        capped.Geometry(PlushBuilder.Cylinder(0.5, 0.3, 1.2, 7, 3, false), style, m, 1);
        PrimitivesCheck.Write(o, "cylinder-capped", capped);

        var open = new PlushBuilder();
        open.Geometry(PlushBuilder.Cylinder(0.5, 0.5, 1, 5, 2, true), style, m, 0.5);
        PrimitivesCheck.Write(o, "cylinder-open", open);

        var cone = new PlushBuilder();
        cone.Geometry(PlushBuilder.Cylinder(0, 0.4, 0.9, 9, 2, false), style, null, 2);
        PrimitivesCheck.Write(o, "cone-plain", cone);

        return 0;
    }
}
