using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using WackyTown.Driving;
using WackyTown.Tests;
using WackyTown.Tracks;

// Checks the C# port of trackgeo.js against the numbers the three.js code gives (track_reference.json).
// Exit code 0 when every track matches, 1 when anything differs.
// --car <model> <out.json> writes one car's plush geometry for compare_car.mjs (CarCheck.cs). It needs no data files, so it
// is handled before they are read.
if (args.Length == 3 && args[0] == "--car")
{
    return CarCheck.Run(args[1], args[2], Console.Out);
}

// --camera <data folder> <track id> <out.csv> writes the stunt-track camera's frames for compare_camera.mjs (CameraCheck.cs).
if (args.Length == 4 && args[0] == "--camera")
{
    return CameraCheck.Run(args[1], args[2], args[3], Console.Out);
}

// --camera-town <out.csv> writes the town's chase camera's frames for compare_camera.mjs (CameraCheck.cs RunTown).
if (args.Length == 2 && args[0] == "--camera-town")
{
    return CameraCheck.RunTown(args[1], Console.Out);
}

// --octahedron <out.csv> writes the star's octahedron for check_octahedron.mjs (OctahedronCheck.cs).
if (args.Length == 2 && args[0] == "--octahedron")
{
    return OctahedronCheck.Run(args[1], Console.Out);
}

// --sfx <out.log> writes the sound scenario's calls to the audio context, for diff against dump_sfx_js.mjs (SfxCheck.cs).
if (args.Length == 2 && args[0] == "--sfx")
{
    return SfxCheck.Run(args[1], Console.Out);
}

// --sfx-render <out.wav> renders the same scenario through the mini Web Audio graph: levels, the cost, and a WAV to listen to.
if (args.Length == 2 && args[0] == "--sfx-render")
{
    return SfxCheck.Render(args[1], Console.Out);
}

// --chevrons <data folder> <track id> <out.csv> writes the speed pad and gap warning chevrons for compare_chevrons.mjs
// (ChevronCheck.cs).
if (args.Length == 4 && args[0] == "--chevrons")
{
    return ChevronCheck.Run(args[1], args[2], args[3], Console.Out);
}

// --pillars <data folder> <track id> <out.csv> writes the reel pillars and the finish cushion for compare_pillars.mjs
// (PillarCheck.cs). --pillars-fixed <out.csv> writes three reels built from fixed numbers, for the same script.
if (args.Length == 4 && args[0] == "--pillars")
{
    return PillarCheck.Run(args[1], args[2], args[3], Console.Out);
}
if (args.Length == 2 && args[0] == "--pillars-fixed")
{
    return PillarCheck.RunFixed(args[1], Console.Out);
}

// --fabric writes a SHA-256 of each layer of the fabric texture array (FabricTexture.cs), for tools/fabric/dump_fabric_js.mjs.
if (args.Length == 1 && args[0] == "--fabric")
{
    return FabricCheck.Run(Console.Out);
}

// --town prints the town's layout and ground (TownCheck.cs) for diff against tools/town/dump_town_js.mjs. It needs no data files,
// so it is handled before they are read.
if (args.Length == 1 && args[0] == "--town")
{
    return TownCheck.Run(Console.Out);
}

// --garage prints the garage's numbers (GarageCheck.cs) for diff against tools/garage/dump_garage_js.mjs. It needs no data files,
// so it is handled before they are read.
if (args.Length == 1 && args[0] == "--garage")
{
    return GarageCheck.Run(Console.Out);
}

// --primitives prints the town's plush primitives (PrimitivesCheck.cs) for diff against tools/plush/dump_primitives_js.mjs. It
// needs no data files, so it is handled before they are read.
if (args.Length == 1 && args[0] == "--primitives")
{
    return PrimitivesCheck.Run(Console.Out);
}

// --species prints the townsfolk's plush bodies (SpeciesCheck.cs) for diff against tools/plush/dump_species_js.mjs, which prints
// them from peds.js. It needs no data files, so it is handled before they are read.
if (args.Length == 1 && args[0] == "--species")
{
    return SpeciesCheck.Run(Console.Out);
}

// --props prints the town's breakable props, their cars and their particles (PropsCheck.cs), for diff against
// tools/town/dump_props_js.mjs (props.js). It needs no data files, so it is handled before they are read.
if (args.Length == 1 && args[0] == "--props")
{
    return PropsCheck.Run(Console.Out);
}

// --prop-models prints the breakable props' models (PropModelsCheck.cs) for diff against tools/town/dump_prop_models_js.mjs, which
// prints them from props.js. It needs no data files, so it is handled before they are read.
if (args.Length == 1 && args[0] == "--prop-models")
{
    return PropModelsCheck.Run(Console.Out);
}

// --race-models prints the town race's marks as models (RaceModelsCheck.cs), for diff against tools/town/dump_race_models_js.mjs.
if (args.Length == 1 && args[0] == "--race-models")
{
    return RaceModelsCheck.Run(Console.Out);
}

// --joyride runs the joyride mode (JoyrideCheck.cs) through a scripted drive, for diff against tools/town/dump_joyride_js.mjs
// (modes.js). It needs no data files, so it is handled before they are read.
if (args.Length == 1 && args[0] == "--joyride")
{
    return JoyrideCheck.Run(Console.Out);
}

// --town-game runs TownGame (Driving/TownGame.cs) on the real town with scripted keys: a smoke run for exceptions and stalls, not a parity
// check (TownGameCheck.cs). It needs no data files, so it is handled before they are read.
if (args.Length == 1 && args[0] == "--town-game")
{
    return TownGameCheck.Run(Console.Out);
}

// --town-game-abilities runs the same game with the Sprinkle Blast, and presses Q on a timer (TownGameCheck.RunAbilities). A smoke run only.
if (args.Length == 1 && args[0] == "--town-game-abilities")
{
    return TownGameCheck.RunAbilities(Console.Out);
}

// --town-game-race runs the town race through TownGame (StartRace, the frame, the rivals and the results): a smoke run (TownGameCheck.RunRace).
if (args.Length == 1 && args[0] == "--town-game-race")
{
    return TownGameCheck.RunRace(Console.Out);
}

// --town-race and --town-clock run the town race (Driving/TownRace.cs) on Button Dash and on Riverside Rumble, and print what
// tools/town/dump_race_js.mjs prints for modes.js's RaceMode (TownRaceCheck.cs). They need no data files.
if (args.Length == 1 && args[0] == "--town-race")
{
    return TownRaceCheck.Race(Console.Out);
}
if (args.Length == 1 && args[0] == "--town-clock")
{
    return TownRaceCheck.Clock(Console.Out);
}
if (args.Length == 1 && args[0] == "--town-timeout")
{
    return TownRaceCheck.Timeout(Console.Out);
}

// --minimap prints the minimap's base picture and its frames (MinimapCheck.cs, Town/Minimap.cs) for diff against
// tools/town/dump_minimap_js.mjs, which prints the same canvas paints from minimap.js. It needs no data files, so it is handled before they are read.
if (args.Length == 1 && args[0] == "--minimap")
{
    return MinimapCheck.Run(Console.Out);
}

// --town-geometry <stage>... prints a digest of the town's chunk geometry (TownGeometryCheck.cs) for diff against
// tools/town/dump_town_geometry_js.mjs. It needs no data files, so it is handled before they are read.
if (args.Length >= 1 && args[0] == "--town-geometry")
{
    var stages = new string[args.Length - 1];
    Array.Copy(args, 1, stages, 0, stages.Length);
    return TownGeometryCheck.Run(stages, Console.Out);
}

// --town-ao <out.raw> bakes the town's contact-shadow map (TownAoCheck.cs) for tools/town/compare_ao.mjs. It needs no data files.
if (args.Length == 2 && args[0] == "--town-ao")
{
    return TownAoCheck.Run(args[1], Console.Out);
}

// --town-lod prints the town's level-of-detail decisions along a walk of cameras (TownLodCheck.cs), for diff against
// tools/town/dump_lod_js.mjs. It needs no data files.
if (args.Length == 1 && args[0] == "--town-lod")
{
    return TownLodCheck.Run(Console.Out);
}

// --town-traffic prints the town's traffic through a seeded drive, with cars shoved loose (TrafficCheck.cs), for diff against
// tools/town/dump_traffic_js.mjs (traffic.js). It needs no data files.
if (args.Length == 1 && args[0] == "--town-traffic")
{
    return TrafficCheck.Run(Console.Out);
}

// --town-people prints the townsfolk and the traffic through a seeded drive (PeopleCheck.cs), for diff against
// tools/town/dump_people_js.mjs (peds.js). It needs no data files.
if (args.Length == 1 && args[0] == "--town-people")
{
    return PeopleCheck.Run(Console.Out);
}

// --town-car prints one car's drive on the town's streets (TownCarCheck.cs), for diff against
// tools/town/dump_town_car_js.mjs (vehicles.js). It needs no data files.
if (args.Length == 1 && args[0] == "--town-car")
{
    return TownCarCheck.Run(Console.Out);
}

// --controls prints the steer, throttle, brake and handbrake of scripted keys and gamepad frames (ControlsCheck.cs), for diff against
// tools/town/dump_controls_js.mjs (input.js). It needs no data files.
if (args.Length == 1 && args[0] == "--controls")
{
    return ControlsCheck.Run(Console.Out);
}

// --touch runs the events of tools/town/touch_script.txt through the touch controls (TouchCheck.cs, Driving/TouchPads.cs), for diff against
// tools/town/dump_touch_js.mjs (input.js's bindTouch). It needs no data files.
if (args.Length == 1 && args[0] == "--touch")
{
    return TouchCheck.Run(Console.Out);
}

// --town-nav prints the town's junctions, road distances, routes, lines of sight and a drive past a parked car (TownNavCheck.cs),
// for diff against tools/town/dump_nav_js.mjs (nav.js). It needs no data files.
if (args.Length == 1 && args[0] == "--town-nav")
{
    return TownNavCheck.Run(Console.Out);
}

// --town-cops runs the police chase (CopsCheck.cs) against a fake game, for diff against tools/town/dump_cops_js.mjs (cops.js).
// It needs no data files.
if (args.Length == 1 && args[0] == "--town-cops")
{
    return CopsCheck.Run(Console.Out);
}

bool drive = args.Length > 0 && args[0] == "--drive"; // --drive prints the driving trace (DriveTrace.cs) instead of checking
bool pose = args.Length > 0 && args[0] == "--pose";   // --pose prints the wheel-on-the-road loop clearance (PoseCheck.cs)
bool mesh = args.Length > 0 && args[0] == "--mesh";   // --mesh builds the road geometry (RoadMesh.cs) and prints its size
bool roadColours = args.Length > 0 && args[0] == "--road-colours"; // --road-colours counts the road's vertices by colour (MeshCheck.Colours)
bool roadAttributes = args.Length > 0 && args[0] == "--road-attributes"; // --road-attributes sums the road's panel data (MeshCheck.Attributes)
bool tests = args.Length > 0 && args[0] == "--tests";           // --tests runs the race and garage tests (UnitTestRunner.cs)
bool race = args.Length > 0 && args[0] == "--race";             // --race <data> <track id> <race|clock> [seconds] runs one race (RaceCheck.cs)
bool gates = args.Length > 0 && args[0] == "--stunt-gates"; // --stunt-gates <data> <track id> prints the gate poses (GatesCheck.cs)
bool place = args.Length > 0 && args[0] == "--stunt-place"; // --stunt-place <data> [track ids] prints a themed park's scenery placement (PlaceCheck.cs)
bool flagged = drive || pose || mesh || roadColours || roadAttributes || tests || race || gates || place;
string dataDir = args.Length > (flagged ? 1 : 0) ? args[flagged ? 1 : 0] : "../../WackyTown/Assets/StreamingAssets/Data";
var options = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
TrackFile file = JsonSerializer.Deserialize<TrackFile>(File.ReadAllText(Path.Combine(dataDir, "stunt_tracks.json")), options);
ReferenceFile reference = JsonSerializer.Deserialize<ReferenceFile>(File.ReadAllText(Path.Combine(dataDir, "track_reference.json")), options);

if (tests)
{
    RaceTestTracks.Source = file;
    return UnitTestRunner.Run(Console.Out) == 0 ? 0 : 1;
}

if (gates)
{
    return GatesCheck.Run(file, args[2], Console.Out);
}

if (place)
{
    return PlaceCheck.Run(file, args.Length > 2 ? args[2..] : null, Console.Out);
}

if (race)
{
    UpgradeLevels upgrades = null;
    if (args.Length > 5)
    {
        string[] parts = args[5].Split(',');
        upgrades = new UpgradeLevels { Engine = int.Parse(parts[0]), Accel = int.Parse(parts[1]), Handling = int.Parse(parts[2]), Special = int.Parse(parts[3]) };
    }
    return RaceCheck.Run(file, args[2], args[3] == "clock" ? RaceKind.Clock : RaceKind.Race,
        args.Length > 4 ? double.Parse(args[4]) : 0, upgrades, Console.Out);
}

if (drive)
{
    DriveTrace.Run(file, Console.Out);
    return 0;
}

if (pose)
{
    PoseCheck.Run(file, Console.Out);
    return 0;
}

if (mesh)
{
    MeshCheck.Run(file, Console.Out);
    return 0;
}

if (roadColours)
{
    MeshCheck.Colours(file, Console.Out);
    return 0;
}

// --road-attributes [data dir] [track id] prints the road's panel data: a sum line per track, or every vertex of one track
if (roadAttributes)
{
    MeshCheck.Attributes(file, Console.Out, args.Length > 2 ? args[2] : null);
    return 0;
}

const double PosTol = 0.01;   // metres
const double VecTol = 0.001;  // unit vectors, half widths, curvature
int failedTracks = 0;

foreach (ReferenceTrack exp in reference.tracks)
{
    var problems = new List<string>();
    void Check(string what, double expected, double actual, double tol)
    {
        if (double.IsNaN(actual) || Math.Abs(expected - actual) > tol)
            problems.Add($"{what}: expected {expected}, got {actual}");
    }

    TrackData data = Array.Find(file.tracks, t => t.id == exp.id);
    if (data == null)
    {
        Console.WriteLine($"{exp.id}: missing from stunt_tracks.json");
        failedTracks++;
        continue;
    }

    TrackPath path = TrackBuilder.Build(data, reference.gravity);
    int last = path.Count - 1;

    Check("samples", exp.samples, path.Count, 0);
    Check("length", exp.length, path.Length, PosTol);
    Check("finish", exp.finish, path.Finish, PosTol);

    Check("checkpoint count", exp.checkpoints.Length, path.Checkpoints.Count, 0);
    for (int i = 0; i < Math.Min(exp.checkpoints.Length, path.Checkpoints.Count); i++)
        Check($"checkpoint {i}", exp.checkpoints[i], path.Checkpoints[i], PosTol);

    Check("gap count", exp.gaps.Length, path.Gaps.Count, 0);
    for (int i = 0; i < Math.Min(exp.gaps.Length, path.Gaps.Count); i++)
    {
        Check($"gap {i} s", exp.gaps[i].s, path.Gaps[i].S, PosTol);
        Check($"gap {i} len", exp.gaps[i].len, path.Gaps[i].Len, PosTol);
        Check($"gap {i} v", exp.gaps[i].v, path.Gaps[i].V, PosTol);
    }

    Check("first x", exp.first.x, path.P[0], PosTol);
    Check("first y", exp.first.y, path.P[1], PosTol);
    Check("first z", exp.first.z, path.P[2], PosTol);
    Check("last x", exp.last.x, path.P[last * 3], PosTol);
    Check("last y", exp.last.y, path.P[last * 3 + 1], PosTol);
    Check("last z", exp.last.z, path.P[last * 3 + 2], PosTol);

    double maxHw = 0;
    for (int i = 0; i < path.Count; i++) maxHw = Math.Max(maxHw, path.Hw[i]);
    Check("max half width", exp.maxHw, maxHw, VecTol);

    foreach (ReferenceProbe probe in exp.probes)
    {
        FrameInfo o = TrackBuilder.FrameAt(path, probe.s);
        string at = $"probe at {probe.s:F1} m";
        Check($"{at} x", probe.x, o.X, PosTol);
        Check($"{at} y", probe.y, o.Y, PosTol);
        Check($"{at} z", probe.z, o.Z, PosTol);
        Check($"{at} T.x", probe.Tx, o.Tx, VecTol);
        Check($"{at} T.y", probe.Ty, o.Ty, VecTol);
        Check($"{at} T.z", probe.Tz, o.Tz, VecTol);
        Check($"{at} N.x", probe.Nx, o.Nx, VecTol);
        Check($"{at} N.y", probe.Ny, o.Ny, VecTol);
        Check($"{at} N.z", probe.Nz, o.Nz, VecTol);
        Check($"{at} B.x", probe.Bx, o.Bx, VecTol);
        Check($"{at} B.y", probe.By, o.By, VecTol);
        Check($"{at} B.z", probe.Bz, o.Bz, VecTol);
        Check($"{at} half width", probe.hw, o.Hw, VecTol);
        Check($"{at} kn", probe.kn, o.Kn, VecTol);
        Check($"{at} kg", probe.kg, o.Kg, VecTol);
        Check($"{at} flags", probe.fl, o.Fl, 0);
    }

    if (problems.Count == 0)
    {
        Console.WriteLine($"OK    {exp.id,-11} samples {path.Count,6}  length {path.Length,8:F1} m  checkpoints {path.Checkpoints.Count}  gaps {path.Gaps.Count}");
    }
    else
    {
        failedTracks++;
        Console.WriteLine($"FAIL  {exp.id}");
        foreach (string p in problems) Console.WriteLine($"      {p}");
    }
}

Console.WriteLine($"{reference.tracks.Length} tracks checked, {failedTracks} with differences.");
return failedTracks == 0 ? 0 : 1;
