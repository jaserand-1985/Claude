# Wacky Town • Moving scenery and four driver interiors

Local handoff for Claude | 15 December 2026 | Unity 6000.7.0f1 | Windows x64

[Launch TownBreeze](../WackyTownUnityTest/Builds/TownBreeze/WackyTown.exe) · [Pre-change SHA-256 manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforeBreeze/SHA256.txt) · [Build log](../WackyCaptures/2026-12-15_Breeze/Build.log) · [Unity test results](../WackyCaptures/2026-12-15_Breeze/Tests.xml)

## What to try

Drive east to Sunset Cove in Joyride. Stop near the waterfront and watch a sailboat against the headland. Switch to night and watch the water just beyond the lighthouse for a full 12 seconds. Press C to cycle to the driver camera. Try a different car, steer and use its ability. Check the left dial for speed and the battery dial on the right for charge. The HUD still shows numeric speed. Pause on a waterfront view to check that the animated scene holds still.

## Cabin changes

The previous cabin was common to every car. ChaseCamera now checks car.Type, releases a stale cabin and builds only the selected dashboard and wheel. Both driving modes use DriverCabin. The steering wheel follows SteerVis, the speed needle uses absolute speed up to 65 m/s, and the right needle uses the same normalized Meter as the ability HUD. JoyrideHud moves the temporary message above the road in driver view.

| Playable car | Design cues |
| --- | --- |
| Puddle Jumper | Teal welt, button hub, round vents, navy quilting |
| Zippity | Red grips, bolt hub, gold instrument rings and angled racing trim |
| Sundae Supreme | Pink dots, mint trim, scalloped dials and an ice cream cone |
| Hot Dogger | Toasted orange cloth, mustard piping, ribbed vents and hot dog badge |

The tactile details come from geometry and the existing cord, twill, weave and knit materials. The cabin material enables a soft fill for the driver view. The designs retain a common dash height and gauge positions so changing cars preserves the sight line. These are front dashboards and wheels only. Side panels, mirrors, seats and full passenger compartments are still future work.

## Scenery implementation

- TownView advances one pause-aware clock for the sky, fabric shader and harbor. It clears the scene globals on teardown. Keep the clock in sync if these systems are separated.
- HarborMotion.cs defines two waves shared with PlushFabric.shader in Unity world XZ. Keep the coefficients and the −1.5 m waterline aligned when tuning. A subdivided coastal surface and canyon water carry the waves. The eastern river has smaller motion. Other water surfaces retain their existing styling.
- Twenty-five boats sail along three closed routes and five bob at moorings. The bow samples the wave ahead and astern for pitch. Six reusable meshes, distance checks and draw calls replace static boats. These are scenery with no driving colliders. HarborMotion and Beacon extend the ValleyArt partial class.
- SkyView and Sky.shader add evolving clouds over the towns. Low uses two noise layers and higher settings use four. The existing park sky tint controls coverage.
- PlushBuilder.Wind tags selected plants. The vertex and shadow passes bend them relative to their roots. This includes coastal palms, west-side pines, town tree canopies, meadow plants and selected race-course trees. Untagged scenery remains static.
- At night the Sunset Cove lighthouse sweeps once every 12 seconds. Beacon.cs and Resources/HarborBeam.shader draw a soft additive cone. PlushFabric adds the moving highlight to the water and nearby surfaces. The effect approximates light scattering and has no occlusion shadow map. If the tower moves, update the origin in both the C# and shader code.
- Vehicle physics, tracks, traffic rules, saves and graphics defaults are unchanged.

## Evidence and limits

The isolated Windows build succeeded with zero errors. The build log includes two Unity deprecation warnings for TextMeshPro surface shaders. The player logged a D3D12 info queue diagnostic and the existing large collision triangle warning. All three player runs exited normally with no logged exceptions or shader errors.

**Unity EditMode suite** passed 97/97, with zero skipped. HarborTests checks 600 half-second samples of all 30 boats for water height, lane or mooring bounds and separation, plus beam periodicity, shader availability and vegetation tagging. The sampling covers five simulated minutes. It does not detect every possible intersection with arbitrary scenery.

**Rendered checks** covered 12 scenery views, nine cabin views and three preset views. The repeated bay, sail, palm and lighthouse shots share camera positions. The cabin run covered every playable model on the bridge and in town, plus Hot Dogger at night. The cars were stationary in those shots. Full-speed visibility, moving gauge response under load, pause/resume and race cockpit behavior still merit a manual drive.

[Scenery run](../WackyCaptures/2026-12-15_Breeze/FinalPlayer.log) · [Cabin run](../WackyCaptures/2026-12-15_Breeze/CabinsPlayer.log) · [Preset run](../WackyCaptures/2026-12-15_Breeze/ProfilePlayer.log)

Use one of `-breezeShots`, `-cabinShots` or `-coastProfile` with `-graphicsShots <absolute-output-folder> -noaudio -screen-fullscreen 0 -screen-width 1920 -screen-height 1080`. FrontEnd runs the selected tour and exits automatically. The scenery tour sets a known clock phase for lighthouse comparisons.

| Preset | Internal scale | Frames | Seconds | Mean FPS |
| --- | --- | --- | --- | --- |
| High | 100% | 661 | 3.406 | 194.1 |
| Medium | 85% | 703 | 3.402 | 206.7 |
| Low | 70% | 817 | 3.402 | 240.1 |

One stationary daytime street view toward the lighthouse, windowed 1920 × 1080, Direct3D 12 on the RTX 2060 SUPER. Each sample followed 1.5 seconds of settling. High was restored after the test. Keep High on this machine as a starting point. These short samples cannot predict full races, night harbor frame times or older hardware. The next useful performance test is a moving night route with frame-time percentiles on a lower-end card.

## Local files and rollback

21 files were synchronized and hash-checked between WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort after testing in an isolated project. All 201 copied build files matched. The scoped Git whitespace check passed in WackyPort. No push or commit was made. The previous TownCanyon build remains available.

The pre-change backup is under WackyTownUnityTest/Backups/2026-12-15_BeforeBreeze with 1,273 verified files. For a rollback, compare current edits against the manifest before restoring the corresponding files in each tree. Four additions have no pre-change counterpart. They are Scripts/Game/Beacon.cs, Scripts/Game/HarborMotion.cs, Scripts/Game/Resources/HarborBeam.shader and Tests/Editor/HarborTests.cs. Move these and any associated Unity-generated metadata aside only if reverting the whole change. Keep later edits separate.

## In-game screenshots

- [01-bay](../WackyCaptures/2026-12-15_Breeze/FinalScreens/01-bay_1920x1080_63708605.png)
- [02-bay](../WackyCaptures/2026-12-15_Breeze/FinalScreens/02-bay_1920x1080_63708605.png)
- [03-sail](../WackyCaptures/2026-12-15_Breeze/FinalScreens/03-sail_1920x1080_63708605.png)
- [04-sail](../WackyCaptures/2026-12-15_Breeze/FinalScreens/04-sail_1920x1080_63708605.png)
- [05-palms](../WackyCaptures/2026-12-15_Breeze/FinalScreens/05-palms_1920x1080_63708605.png)
- [06-palms](../WackyCaptures/2026-12-15_Breeze/FinalScreens/06-palms_1920x1080_63708605.png)
- [07-dusk](../WackyCaptures/2026-12-15_Breeze/FinalScreens/07-dusk_1920x1080_63708605.png)
- [08-beacon](../WackyCaptures/2026-12-15_Breeze/FinalScreens/08-beacon_1920x1080_63708605.png)
- [09-beacon](../WackyCaptures/2026-12-15_Breeze/FinalScreens/09-beacon_1920x1080_63708605.png)
- [10-beacon](../WackyCaptures/2026-12-15_Breeze/FinalScreens/10-beacon_1920x1080_63708605.png)
- [11-night](../WackyCaptures/2026-12-15_Breeze/FinalScreens/11-night_1920x1080_63708605.png)
- [12-mill](../WackyCaptures/2026-12-15_Breeze/FinalScreens/12-mill_1920x1080_63708605.png)
- [hotdog-bridge](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/hotdog-bridge_1920x1080_63708605.png)
- [hotdog-driver](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/hotdog-driver_1920x1080_63708605.png)
- [jumper-bridge](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/jumper-bridge_1920x1080_63708605.png)
- [jumper-driver](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/jumper-driver_1920x1080_63708605.png)
- [night-cockpit](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/night-cockpit_1920x1080_63708605.png)
- [sundae-bridge](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/sundae-bridge_1920x1080_63708605.png)
- [sundae-driver](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/sundae-driver_1920x1080_63708605.png)
- [zippy-bridge](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/zippy-bridge_1920x1080_63708605.png)
- [zippy-driver](../WackyCaptures/2026-12-15_Breeze/CabinsScreens/zippy-driver_1920x1080_63708605.png)
- [profile-high](../WackyCaptures/2026-12-15_Breeze/ProfileScreens/profile-high_1920x1080_63708605.png)
- [profile-low](../WackyCaptures/2026-12-15_Breeze/ProfileScreens/profile-low_1920x1080_63708605.png)
- [profile-medium](../WackyCaptures/2026-12-15_Breeze/ProfileScreens/profile-medium_1920x1080_63708605.png)
