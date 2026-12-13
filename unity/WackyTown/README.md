# Wacky Town Rampage: Unity port

This folder is the Unity version of the game. It is being ported from the three.js build in `wacky-town-rampage/`, one step at a time, and each step is tested on the owner's computer through Unity.

## What is here

- `Assets/Scripts/Track/`: the stunt track code.
  - `TrackBuilder.cs`: a C# port of `wacky-town-rampage/www/js/trackgeo.js`, with the same maths and the same 1 m sample spacing. `TrackData.cs` holds the data classes, and `TrackLibrary.cs` loads the JSON.
  - `RoadMesh.cs`: the road as geometry (slab, shoulders, sides, underside, rails and piping), ported from `buildRoad` in `stuntpark.js`. `RoadMesh.Chevrons` makes the speed pads and gap warnings, which are flat chevrons on the road. Each vertex carries its part's colour (the road, the cream shoulders and underside, and the track's side, rail and piping colours from `StuntPalette.cs`), and its panel data for the fabric shader (`St`, `Pan`, `Fab`, `Pat`), set the way `buildRoad`'s sweeps and styles set them.
  - `RoadDecor.cs`: the cotton-reel pillars under the road and the finish cushion at its end, ported from `buildRoad`, `reel()` and the cushion in `stuntpark.js`. `StuntPalette.cs` holds each park's colours (`PALETTES`), and `SeededRandom.cs` is the RNG from `util.js` that picks the reels' thread colours.
  - `TrackView.cs`: a MonoBehaviour that turns a `RoadMesh` into a Unity mesh. It is the place where the game's coordinates become Unity's (see Handedness below). The speed pads (yellow) and gap warnings (red) are child objects, each with its own colour.
- `Assets/Scripts/Driving/`: the car on the track, ported from `trackride.js`, `vehicles.js` and `trackgeo.js`.
  - `Car.cs`, `CarSpec.cs`, `TrackRider.cs`, `TrackDriver.cs` (the rivals' driver), `CarCollisions.cs`, `Mathx.cs` and `Vec3.cs`.
  - `BodyPose.cs`: the body's pose from the springs (pitch, roll, squash and the rattle), as `vehicles.js` `sync()` draws it. `TrackCar.PoseBody` applies it, reversing the roll's sign for the x mirror.
  - `CarPose.cs`: where the car's body sits on the road, with its wheels on the road (`CarPose.Chord`).
  - `TrackChase.cs`: the chase camera for a car on a stunt track, ported from `ChaseCam` in `camera.js`: the place behind the car, the banking, the air, the view of a fall, the speed zoom, the shake and the three modes.
- `Assets/Scripts/Plush/`: the car models, ported from `plushgeo.js` and `vehicles.js` (`buildCarGeometry`, `wheelGeometry`). Pure C#, so `TrackCheck --car` can check it.
  - `PlushBuilder.cs` (boxes, cylinders, balls and the torus, with a style for each vertex), `PlushMath.cs` (three.js's matrix, Euler and colour maths) and `CarModels.cs` (the models: the jumper, zippy, police, sedan, van, bus, sundae and hotdog).
  - `FabricTexture.cs`: the ten fabric layers of `fabric.js` as bytes. `TrackCheck --fabric` prints a SHA-256 per layer, which matches the three.js build.
- `Assets/Scripts/Game/`: the MonoBehaviours that play a stunt track.
  - `TrackCar.cs`: drives one car round one track at a fixed 1/60 s step, and hands its knocks and landings to the camera. A type with a ported model is drawn from the plush geometry; the others keep a placeholder box.
  - `PlushCar.cs`: turns a `PlushMesh` into a Unity mesh, with each vertex's panel data in the UV channels, and gives it the material in `Assets/Shaders/PlushFabric.shader`. The road uses the same material by default. `Assets/Shaders/PlushVertexColour.shader` stays for a road material set in a scene that has no panel data.
  - `FabricTextures.cs`: binds the ten fabric layers from `FabricTexture.cs` as one texture array (`_WackyFabricArray`), which the fabric shader samples.
  - `DriveInput.cs`: the arrow keys or WASD, with Space or Shift for the handbrake, and C for the camera. Works with the new Input System or the old Input Manager.
  - `ChaseCamera.cs`: on a stunt track it follows the car with `TrackChase`, and C cycles the three modes. Any other target keeps a simple follow from behind and above.
- `Assets/StreamingAssets/Data/`: the track data. `stunt_tracks.json` holds all 20 stunt tracks, and `track_reference.json` holds the numbers the three.js code gives for each one. Both are generated. Do not edit them by hand.
- `Assets/Tests/Editor/`: EditMode tests that compare the Unity track code with `track_reference.json`, and the car models with the counts the three.js code gives (`CarModelsTests.cs`), and the body's spring pose (`BodyPoseTests.cs`).
- `tools/export_tracks.mjs`: regenerates the two data files from the three.js source. Run it from the repo root after changing `stunttracks.js` or `trackgeo.js`: `node unity/tools/export_tracks.mjs`
- `tools/drive/`: the three.js side of the checks. `drive_trace.mjs` runs the real `trackride.js` and `vehicles.js` headless and writes a trace, `compare_traces.mjs` compares two traces, and `pose_check.mjs` measures the loop clearance with the wheels on the road.
- `tools/TrackCheck/`: a console program that builds the same C# code without Unity and checks it against the three.js numbers. Run it from that folder with `dotnet run -- ../../WackyTown/Assets/StreamingAssets/Data` (needs the .NET 8 SDK). Other modes: `--drive` prints the driving trace, `--pose` prints the loop clearance, `--mesh` checks the road geometry, `--car jumper out.json` writes a car's plush geometry, `--camera ../../WackyTown/Assets/StreamingAssets/Data loom out.csv` writes the chase camera's frames for a stunt track, and `--chevrons ../../WackyTown/Assets/StreamingAssets/Data loom out.csv` writes its speed pad and gap warning chevrons. `--pillars ../../WackyTown/Assets/StreamingAssets/Data loom out.csv` writes its reel pillars and finish cushion, and `--pillars-fixed out.csv` writes three reels from fixed numbers.
- `tools/plush/`: the three.js side of the car check. `dump_car_js.mjs jumper out.json` writes the game's geometry for a car (it copies the game's modules to a temporary folder first), and `compare_car.mjs js.json cs.json` compares it with the C# output. Run from the repo root: `node unity/tools/plush/dump_car_js.mjs jumper /tmp/js.json`, then `node unity/tools/plush/compare_car.mjs /tmp/js.json /tmp/cs.json`.
- `tools/camera/`: the three.js side of the camera check. `dump_camera_js.mjs loom out.csv` writes the chase camera's frames for a stunt track (it copies the game's modules to a temporary folder first), and `compare_camera.mjs js.csv cs.csv` compares them with the C# frames from `TrackCheck --camera`. Run from the repo root: `node unity/tools/camera/dump_camera_js.mjs loom /tmp/camera_js.csv`, then `node unity/tools/camera/compare_camera.mjs /tmp/camera_js.csv /tmp/camera_cs.csv`.
- `tools/chevrons/`: the three.js side of the chevron check. `dump_chevrons_js.mjs loom out.csv` writes the speed pad and gap warning chevrons for a stunt track, and `compare_chevrons.mjs js.csv cs.csv` compares them with the C# output from `TrackCheck --chevrons`. Run from the repo root: `node unity/tools/chevrons/dump_chevrons_js.mjs loom /tmp/chevrons_js.csv`, then `node unity/tools/chevrons/compare_chevrons.mjs /tmp/chevrons_js.csv /tmp/chevrons_cs.csv`.
- `tools/pillars/`: the three.js side of the reel pillar and finish cushion check. `dump_pillars_js.mjs loom out.csv` writes a stunt track's pillars and cushion (it wraps `reel()` in a copy of the game's modules), `dump_pillars_js.mjs --fixed out.csv` writes three reels from fixed numbers, and `compare_pillars.mjs js.csv cs.csv` compares them with the output of `TrackCheck --pillars` or `--pillars-fixed`. Run from the repo root: `node unity/tools/pillars/dump_pillars_js.mjs loom /tmp/pillars_js.csv`, then `node unity/tools/pillars/compare_pillars.mjs /tmp/pillars_js.csv /tmp/pillars_cs.csv`.

- `tools/roadattrs/`: the three.js side of the road's panel data check. `dump_roadattrs_js.mjs` sums the road's panel data for each stunt track (or, with a track id, writes every vertex of that track), and `compare_roadattrs.mjs js.txt cs.txt` compares it with `TrackCheck --road-attributes`. Run from the repo root: `node unity/tools/roadattrs/dump_roadattrs_js.mjs /tmp/roadattrs_js.txt`, then `(cd unity/tools/TrackCheck && dotnet run --no-build -- --road-attributes > /tmp/roadattrs_cs.txt)`, then `node unity/tools/roadattrs/compare_roadattrs.mjs /tmp/roadattrs_js.txt /tmp/roadattrs_cs.txt`. For one track, add its id to both commands (for example `loom`) and pass the data folder to the C# check first: `dotnet run --no-build -- --road-attributes ../../WackyTown/Assets/StreamingAssets/Data loom`.

## Handedness

The three.js game is right-handed and Unity is left-handed. `TrackView.ToUnity` negates z, and the track mesh uses it. The car and the camera must use it too: `TrackCar` does this, and the car's orientation is `Quaternion.LookRotation(ToUnity(forward), ToUnity(up))`. Triangles are reversed when the mesh is mirrored, so their front faces still point out. The reel pillars and the finish cushion are mirrored the same way, with `PlushMesh.MirrorZ`. Without the mirror the track would look mirrored: left turns would appear as right turns.

The car models are different: they are drawn in the car's own frame, so the car's mesh is mirrored in x instead (`PlushMesh.InUnityFrame(true)`). Its nose stays on +z, and the same `LookRotation(ToUnity(forward), ToUnity(up))` turns it. The game's wheels with `sx > 0` (its +x is the car's left) then sit on the negative x side, and `TrackCar.BuildPlushBody` places them that way. Mirroring the mesh this way is equivalent to mirroring the world with `ToUnity` and turning the car by 180 degrees about y.

## Opening the project

- Unity 6000.7.0f1 with the Universal Render Pipeline, the same version as the test project.
- Unity writes `.meta` files on first open. Commit them with the scripts, so asset links survive.
- Run the tests in Window > General > Test Runner > EditMode.

## Known limits

- `TrackLibrary` reads StreamingAssets with `File.ReadAllText`. That works in the editor and on Windows. Android and WebGL need `UnityWebRequest`, which is not written yet.
- Not written yet: the plush fabric (seams, patterns, sheen: the shader draws base colours only), the car's spinning and steering wheels, the dents and tufts, driving on the town streets (`Car.Step` throws `NotSupportedException` there), the town part of the camera (`camera.js` pulls the view in towards the buildings, and needs the town's boxes), the interface, audio, the modes (checkpoints, clocks, races), the town, traffic, pedestrians, cops, props, Android and WebGL.
- The chase camera's mode names only go to the Console (for example "Camera: Far cam"). The game shows them as a toast, which is not drawn yet.
- The fabric textures and patterns are not drawn, so the road, the pillars and the cushion show plain colours. The speed pads, gap warnings, reel pillars, finish cushion and road colours are new, and their first Unity compile is still to come.
- The track code, the road geometry and the car models compile in Unity and pass their EditMode tests. The car has been run on the loom track in Play Mode, and the chase camera follows it there. Its far and bumper modes, the knock shakes and the loop view have not been checked in Unity yet.
- The wheels sit about 1.2 cm above the road, because the 14-sided wheel's flat faces are 0.4485 m from its centre, not 0.46 m. The three.js game has the same gap.
- The game's loops are not circles. Their tightest part, at the top, is about 9.7 m on the 14 m loom loop. A plain circle in a test scene is gentler than the real track.
