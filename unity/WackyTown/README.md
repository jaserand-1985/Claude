# Wacky Town Rampage: Unity port

This folder is the Unity version of the game. It is being ported from the three.js build in `wacky-town-rampage/`, one step at a time, and each step is tested on the owner's computer through Unity.

## What is here

- `Assets/Scripts/Track/`: the stunt track code. `TrackBuilder.cs` is a C# port of `wacky-town-rampage/www/js/trackgeo.js`, with the same maths and the same 1 m sample spacing. `TrackData.cs` holds the data classes, and `TrackLibrary.cs` loads the JSON.
- `Assets/StreamingAssets/Data/`: the track data. `stunt_tracks.json` holds all 20 stunt tracks, and `track_reference.json` holds the numbers the three.js code gives for each one. Both are generated. Do not edit them by hand.
- `Assets/Tests/Editor/`: EditMode tests that compare the Unity track code with `track_reference.json`.
- `tools/export_tracks.mjs`: regenerates the two data files from the three.js source. Run it from the repo root after changing `stunttracks.js` or `trackgeo.js`: `node unity/tools/export_tracks.mjs`
- `tools/TrackCheck/`: a console program that builds the same C# track code without Unity and checks it against the reference. Run it from that folder: `dotnet run -- ../../WackyTown/Assets/StreamingAssets/Data` (needs the .NET 8 SDK).

## Opening the project

- Unity 6000.7.0f1 with the Universal Render Pipeline, the same version as the test project.
- Unity writes `.meta` files on first open. Commit them with the scripts, so asset links survive.
- Run the tests in Window > General > Test Runner > EditMode.

## Known limits

- `TrackLibrary` reads StreamingAssets with `File.ReadAllText`. That works in the editor and on Windows. Android and WebGL need `UnityWebRequest`, which is not written yet.
- Only the track geometry is ported so far. The driving on tracks (`trackride.js`), the cars, modes, town, audio and interface are still to come.
