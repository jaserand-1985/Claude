using System.IO;
using WackyTown.Plush;

// --race-models prints the town race's marks (Plush/RaceModels.cs: the checkpoint, finish and start gates and the balloon) for diff against
// tools/town/dump_race_models_js.mjs, which prints them from modes.js. The arrow is not printed, as it has no dump (see RaceModels). It needs
// no data files, so Program.cs handles it first.
public static class RaceModelsCheck
{
    public static int Run(TextWriter o)
    {
        PrimitivesCheck.Write(o, "checkpoint", RaceModels.Gate(RaceModels.CheckpointSign, false));
        PrimitivesCheck.Write(o, "finish", RaceModels.Gate(RaceModels.FinishSign, true));
        PrimitivesCheck.Write(o, "start", RaceModels.Gate(RaceModels.StartSign, true));
        PrimitivesCheck.Write(o, "balloon", RaceModels.Balloon());
        return 0;
    }
}
