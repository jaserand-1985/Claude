using System.IO;
using WackyTown.Plush;
using WackyTown.Town;

// --prop-models prints the breakable props' models (PropModels.cs, from props.js PROP_TYPES), one scene a kind, for diff against
// tools/town/dump_prop_models_js.mjs, which prints them from props.js. It needs no data files, so Program.cs handles it first.
public static class PropModelsCheck
{
    public static int Run(TextWriter o)
    {
        // props.js's order
        string[] kinds = { "lamp", "hydrant", "mailbox", "bin", "news", "bench", "fence", "rail", "planter", "flower", "cone" };
        foreach (string kind in kinds)
        {
            var b = new PlushBuilder();
            PropModels.Build(kind, b);
            PrimitivesCheck.Write(o, kind, b);
        }
        return 0;
    }
}
