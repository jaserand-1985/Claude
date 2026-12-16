# East Valley and driver view
Local Unity handoff for Claude · December 14, 2026

## Play the build

Open [WackyTown.exe](../WackyTownUnityTest/Builds/TownEastValley/WackyTown.exe). The previous TownTrackDrift build is still in place.

- In Joyride, take the center eastbound road through the striped East Valley gateway. **V** in Joyride places the car facing the exit for a quick visit. Drive through the bend, past the windmill, turn on the circular apron and return the same way.
- While driving, press **C** or tap **CAM** three times from default. The order is chase, far, bumper, driver, then back to chase. Both town drives and stunt races use the new view. Turn left and right to see the stitched wheel and its yellow index move with the front tires. The left dial responds to speed and the right to steering.
- Use the time-of-day setting to try the route at sunset or at night.

## What changed

| Files under unity/WackyTown/Assets | Purpose |
| --- | --- |
| Scripts/Game/EastValley.cs | Runtime Unity spline, grade and center samples, 513 × 513 heightmap on a 512 m square TerrainData tile. The 300 m measurement starts at the last town junction (x 300, z 0) and ends at the center of the turnaround. The gate is partway along the drive. |
| Scripts/Game/ValleyArt.cs, Scripts/Game/Resources/ValleyLandscape.shader | Batched plush road and scenery, river, split rails, signs, trees, flowers, farm buildings and a turning windmill. Custom URP field material for the terrain. Keep the shader in Resources for the player build. |
| Scripts/Town/TownLayout.cs, TownBuilder.cs, Minimap.cs | Optional ground and map data, east opening in the verge and boundary colliders, exterior landscape and a wider town minimap. No changes to the town traffic graph. |
| Scripts/Game/RideSurface.cs, NativeRide.cs | Street mesh meets the TerrainCollider in the vehicle's private physics scene. Both the visual terrain and the collider use the same TerrainData. No changes to spring, drift or tire settings. |
| Scripts/Driving/TownChase.cs, TrackChase.cs, Scripts/Game/ChaseCamera.cs, DriverCabin.cs | Fourth camera mode follows the player's chassis and track orientation. Draws a shared three-dimensional cockpit in camera space and hides the player's exterior. The exterior camera continues to update for the switch back. |
| Scripts/Game/TownView.cs, DriveInput.cs, FrontEnd.cs | Scene lifecycle, V in Joyride, driver view and an opt-in visual tour. |
| Tests/Editor/ValleyTests.cs | Camera cycle regression, profile checks, suspension crossings and full drives in both directions using throttle and steering in Play Mode. |

## Validation

Unity 6000.7.0f1, Windows x64, Game.unity, URP. Built and tested in the isolated project at WackyCaptures/2026-12-14_CodexGraphics/Project. The main editor was left alone.

- Final Edit Mode suite including Play Mode physics checks passed **79/79** with no skips, including the existing 20/20 solo course run. A previous full-course run timed out under heavy system load. The unmodified timeout passed on rerun.
- The profile test measured **300.006 m**. It initially found a 1.6 cm riverbank intrusion near x 416.5. The corrected grading passes the 1.5 cm tolerance at center and ±5 m, sampled every half meter.
- **18/18 seam passes** with the Jumper across x 300 to x 344 at 20, 40 and 55 m/s, both ways and at z −3, 0 and +3. Peak absolute car height on the level join was 0.001 m with no damage. Scripted drives with regular throttle and steering from one end to the other stayed within 0.39 m outbound and 0.41 m inbound of center. The turnaround was checked for surface coverage and visually. A human U-turn and a complete vehicle-by-vehicle handling review remain untested.
- Final build ff1ee9ed succeeded with zero build errors and zero build warnings. The player rendered on the GeForce RTX 2060 SUPER and closed with exit code 0. No runtime exceptions or shader errors. The player log repeats two entries from TownTrackDrift, a D3D12 info-queue query failure and a PhysX warning for edges over 500 units in the Buildings collision mesh. For the next physics pass, split the long outer hedge boxes into shorter collision faces and check for snags. The new 300 m connector is within the tested area. Earlier cold compilation also warned about deprecated TextMeshPro surface shaders. Keep that in mind when moving off 6.7.
- The timed silent tour saved eleven 1920 × 1080 game captures. It checked day and night, moving the wheel under left steering, sunset, starting a stunt race in driver view, and switching back to chase. The tour uses scripted input and camera poses. Manual keyboard, controller and touch navigation are still worth checking. Repeat with `-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -noaudio -valleyShots -graphicsShots <empty-folder>` and an existing writable folder. The visual tour leaves the game automatically.
- The first review showed short trunks, disconnected gate details and an ability prompt over the horn. Corrected cylinder placement and moved the ability and damage bars above the driving view in cockpit mode only.

**Final build captures**

[gate](../WackyCaptures/2026-12-14_EastValley/FinalScreens/01-gate_1920x1080_ff1ee9ed.png) · [approach](../WackyCaptures/2026-12-14_EastValley/FinalScreens/02-approach_1920x1080_ff1ee9ed.png) · [mill](../WackyCaptures/2026-12-14_EastValley/FinalScreens/03-mill_1920x1080_ff1ee9ed.png) · [turnaround](../WackyCaptures/2026-12-14_EastValley/FinalScreens/04-turnaround_1920x1080_ff1ee9ed.png) · [driver](../WackyCaptures/2026-12-14_EastValley/FinalScreens/05-driver_1920x1080_ff1ee9ed.png) · [steering](../WackyCaptures/2026-12-14_EastValley/FinalScreens/06-steering_1920x1080_ff1ee9ed.png) · [night](../WackyCaptures/2026-12-14_EastValley/FinalScreens/07-night_1920x1080_ff1ee9ed.png) · [valley](../WackyCaptures/2026-12-14_EastValley/FinalScreens/08-valley_1920x1080_ff1ee9ed.png) · [river](../WackyCaptures/2026-12-14_EastValley/FinalScreens/09-river_1920x1080_ff1ee9ed.png) · [track](../WackyCaptures/2026-12-14_EastValley/FinalScreens/10-track_1920x1080_ff1ee9ed.png) · [chase](../WackyCaptures/2026-12-14_EastValley/FinalScreens/11-chase_1920x1080_ff1ee9ed.png)

## Limits and next steps

This is the first connector segment. The turnaround is temporary. There is no second town, inter-town routing or rural AI traffic yet. The terrain and spline are created at runtime. Edit the knots and surface parameters in EastValley.cs for now. If taking this into a longer production route, make the spline and terrain editable assets and stream the next terrain tile at the apron. Keep collision, road paint, ground queries and the minimap derived from the same profile.

The cockpit is a shared plush design. It has no car-specific interior, mirrors or hands. Try the sightline over a crest and on banked courses before tuning the camera across the fleet.

## Local files

- Both the WackyPort source and WackyTownUnityTest/Assets/WackyTownPort received the verified changes. All project work stayed local.
- [Backup and SHA-256 manifest](../WackyTownUnityTest/Backups/2026-12-14_BeforeEastValley/SHA256.txt) covers the pre-edit port and the main project's Assets, Packages and ProjectSettings. Keep the backup separate. To revert, compare against the matching paths, preserve newer work, and remove only the new valley files, cockpit, shader and test introduced by this pass.
- [Unity test results](../WackyCaptures/2026-12-14_EastValley/Tests.xml) · [Build summary](../WackyCaptures/2026-12-14_EastValley/Town/build_result.txt) · [Player log](../WackyCaptures/2026-12-14_EastValley/FinalPlayer.log)

