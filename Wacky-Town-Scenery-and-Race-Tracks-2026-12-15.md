# Scenery and race circuits
Local Unity handoff for Claude · December 15, 2026

## Where to drive

[Run TownScenery](../WackyTownUnityTest/Builds/TownScenery/WackyTown.exe) on Windows. Select Joyride and press **V** for the east gate or follow the central street east. The 300 m drive ends at the turning circle. **C** cycles views. The third press from chase is the driver view. There is no open west exit or second town in this build. The planned town links are future work.

For the circuit pass, try Loop-de-Loom, Needle Slalom, Double Trouble and the snow course. Switch between chase and driver view to evaluate the signs, track edges and background at speed.

## Source changes

Paths start at WackyPort/unity/WackyTown/Assets. The same changes were copied into WackyTownUnityTest/Assets/WackyTownPort.

- **Scripts/Game/EastValley.cs, ValleyArt.cs and Meadow.cs** add clusters of trees, varied canopies, mixed grass and flowers along the verges, fabric pennants on the fences and shoreline details. The shoreline samples the existing height field. The extra decorative planting leaves the driving surface alone. The existing distant tree generator runs 615 placement attempts instead of 400 and retains its tree trunk collision rule. The new meadow clusters are visual only.
- **Scripts/Town/TownBuilder.cs** adds low shrubs around street trees and small flower and lily clusters at the river edge using the existing near-detail chunks. This also applies to town races. The additions consume no random numbers from the traffic or town generation sequence.
- **Scripts/Game/SceneryShade.cs and Scripts/Game/Resources/ValleyLandscape.shader** bake soft contact shadows into a single-channel 1024² texture per landscape. The material samples it in world coordinates and keeps the existing real-time sun, local headlight and time-of-day lighting. These contact shadows are fixed to the ground. They supplement the sun shadow cascades and do not change direction with the sun.
- **Shaders/PlushFabric.shader** uses world-space animated ripples, grazing-angle sky colour and a sun highlight on the shared water pattern. This includes the town river, the valley and new circuit pools. Reflections are stylized sky approximations. The shader does not render a second camera image of the surroundings.
- **Scripts/Game/CourseGarden.cs and Scripts/Track/TrackView.cs** add a separate batched scenery mesh to each generated course. Course coordinates drive the placement of flagpoles, corner chevrons, planted hills and themed features. Candidate groups check the projected road corridor and landmark footprints. Markers follow the rail frame and skip tunnel runs, gaps and loops. No new physical barriers on the circuits.
- **Scripts/Game/TownView.cs and FrontEnd.cs** supply the opt-in capture tour. Use `-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -noaudio -sceneryShots -graphicsShots <directory>` with an empty output directory. The tour runs in a separate game window and quits automatically.
- **Tests/Editor/SceneryTests.cs** generates each park, checks finite vertex coordinates and valid triangle indices, verifies that each track has groups and markers and that the beach has water, then compares centerline positions and flags with the pre-decoration copy.

## Evidence and follow-up

- Unity 6000.7.0f1, URP, Windows x64, Game.unity. Built with the isolated project under WackyCaptures/2026-12-14_CodexGraphics/Project. Build 116d5c6f succeeded with zero errors and two existing warnings about deprecated TextMeshPro Surface shaders. Retire those assets before moving to Unity versions that drop Surface support.
- **80 of 80 tests passed**, including Play Mode physics. All 20 solo courses finished. The 300.006 m valley drive ran both ways with peak centerline offsets of 0.39 m and 0.41 m. All 18 level transition checks passed with a 0.001 m peak height change.
- The new all-course generator test counted 2,852 groups, 3,125 trackside markers and 177 pools across 20 layouts. Roads and driving flags were unchanged. These are procedural counts for the full course set, not simultaneous on-screen counts.
- The silent visual tour captured 12 full-HD screenshots on a GeForce RTX 2060 SUPER and exited normally. I inspected all twelve, including the town river, the valley by day and at sunset, and four different stunt parks. No player exceptions or shader errors were logged. The river glints can look evenly spaced from the bridge and some palms approach the edge of nearby dunes. Those are good places for an additional art pass.
- Manual end-to-end driving and GPU profiling on all courses are still outstanding. The largest additional course mesh had 251,134 vertices. Profile startup allocations, shadow draw time and sustained frame rate before pushing density higher, especially on mobile. Split the large park batch by spatial region or instance repeating objects if profiling shows a bottleneck. Check the overlap of procedural scenery with existing themed objects as individual courses receive an art pass.
- The player log repeats the earlier D3D12 info queue diagnostic and the Buildings collider warning about triangle edges over 500 units. The long boundary faces should be subdivided in a separate physics change, with regression tests for glancing impacts. This scenery pass leaves that mesh construction alone.

### Captures from the final executable

[valley-road](../WackyCaptures/2026-12-14_Scenery/FinalScreens/01-valley-road_1920x1080_116d5c6f.png) · [cockpit](../WackyCaptures/2026-12-14_Scenery/FinalScreens/02-cockpit_1920x1080_116d5c6f.png) · [meadow](../WackyCaptures/2026-12-14_Scenery/FinalScreens/03-meadow_1920x1080_116d5c6f.png) · [hills](../WackyCaptures/2026-12-14_Scenery/FinalScreens/04-hills_1920x1080_116d5c6f.png) · [water](../WackyCaptures/2026-12-14_Scenery/FinalScreens/05-water_1920x1080_116d5c6f.png) · [sunset](../WackyCaptures/2026-12-14_Scenery/FinalScreens/06-sunset_1920x1080_116d5c6f.png) · [loom](../WackyCaptures/2026-12-14_Scenery/FinalScreens/07-loom_1920x1080_116d5c6f.png) · [park](../WackyCaptures/2026-12-14_Scenery/FinalScreens/08-park_1920x1080_116d5c6f.png) · [forest](../WackyCaptures/2026-12-14_Scenery/FinalScreens/09-forest_1920x1080_116d5c6f.png) · [beach](../WackyCaptures/2026-12-14_Scenery/FinalScreens/10-beach_1920x1080_116d5c6f.png) · [snow](../WackyCaptures/2026-12-14_Scenery/FinalScreens/11-snow_1920x1080_116d5c6f.png) · [riverfront](../WackyCaptures/2026-12-14_Scenery/FinalScreens/12-riverfront_1920x1080_116d5c6f.png)

## Local recovery

All work stayed local. The previous TownEastValley player is still available. [Backup manifest](../WackyTownUnityTest/Backups/2026-12-14_BeforeScenery/SHA256.txt) lists 1,243 SHA-256-checked files for the port and main project's Assets, Packages and ProjectSettings. For source rollback, compare current files with their matching backup paths first and preserve any subsequent edits. Meadow.cs, CourseGarden.cs, SceneryShade.cs and SceneryTests.cs were introduced in this pass.

[Tests](../WackyCaptures/2026-12-14_Scenery/Tests.xml) · [Windows build](../WackyCaptures/2026-12-14_Scenery/Town/build_result.txt) · [Player log](../WackyCaptures/2026-12-14_Scenery/FinalPlayer.log)

