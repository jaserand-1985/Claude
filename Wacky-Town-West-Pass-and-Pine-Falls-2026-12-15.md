# West Pass to Pine Falls
Unity handoff for Claude · December 15, 2026

[Launch TownPineFalls](../WackyTownUnityTest/Builds/TownPineFalls/WackyTown.exe). The earlier TownScenery build is still separate and intact.

## Player route

From Joyride, follow the central east–west road to the west edge of Wacky Town. Press **B** to place the car at the west approach or **V** for the existing East Valley exit. The B shortcut faces the road and does not skip the drive. **C** cycles the camera. Both directions are open and the trip uses a single continuous scene.

The climb goes through Summit Tunnel and over the high trestle. The winding descent passes through Cedar Tunnel and crosses the lower falls into Pine Falls. Turn at a cross street before the clock tower and take either outer street back to the pass. The map includes the original town and East Valley as well as the new road and town.

## Implementation

Source files are under WackyPort/unity/WackyTown/Assets and mirrored to WackyTownUnityTest/Assets/WackyTownPort.

- **Scripts/Town/WestRoute.cs** is the shared metric profile. Westing u increases as world X decreases. The west junction is at u 300. The ridge is 38 m high and the village streets are at 4 m. The first and last cross streets are at u 1056 and 1248.
- **Scripts/Town/TownLayout.cs, TownBuilder.cs, Minimap.cs** open the hedge and verge for both visuals and collision, extend ground queries and shift the map origin to include both ends. The off-line layout still works without either extension.
- **Scripts/Game/WestPass.cs** creates a Unity Terrain tile covering 1,024 m per side with a 1,025 × 1,025 heightmap. It carves the road and two ravines. **WestArt.cs and PineFalls.cs** build the tunnel shells, timber rails, water curtains, trestles, evergreen slopes, chalet blocks, crosswalks, lamps, planters, a fountain and a clock tower. The tunnel interiors use mesh shells under mountain scenery.
- **Scripts/Game/RideSurface.cs and NativeRide.cs** give the car's private physics scene its own terrain collider. Bridge decks at u 612–676 and 922–982 support suspension. Guardrails and tunnel liners block the chassis. Chalets and lamps use the existing town solid system. Existing driving settings and stunt courses are unchanged.
- **Scripts/Game/Resources/ValleyLandscape.shader and Shaders/PlushFabric.shader** add alpine slopes and animated vertical water on the shared satin material. **TownView.cs, DriveInput.cs and FrontEnd.cs** manage terrain and sign visibility, shortcuts and opt-in capture cameras.

## Checks and limitations

- Unity 6000.7.0f1, URP, Windows x64. Final executable bdf9aff2, built locally using the separate WackyCaptures/2026-12-14_CodexGraphics/Project copy. The final incremental build reported zero errors and zero warnings. Earlier shader compilation also reported two existing TextMeshPro Surface shader deprecations.
- **81/81 Unity tests passed.** Tests/Editor/WestTests.cs measured 791.35 m along the new centerline from the original junction to the first Pine Falls intersection. The automated Jumper drove through to the far cross street and back at a target of 17 m/s, with no damage or airborne time and peak lateral offsets of 0.59 m and 0.58 m. All four village cross streets passed the independent straight-through test.
- **90/90 join traversals** at the hedge and the four ends of the two bridges. Tests ran each direction at 20, 40 and 55 m/s with offsets of −3, 0 and +3 m. Peak airborne time was zero. An early test found the approach terrain below the road and another found loss of contact at the end of the lower bridge. The terrain now rises with the road. The lower bridge was reduced to 7 m, leaving only 3 m of descent before town.
- East Valley retained its 300.006 m route and passed all 18 existing crossing checks. The existing 20 solo stunt courses finished. No changes to handling, suspension, tracks or race rules.
- The silent player tour uses `-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -noaudio -westShots -graphicsShots <empty-folder>`. It places the car and cameras for visual checks. It is separate from the continuous driving tests. Reviewed all 15 full-HD captures on an RTX 2060 SUPER. The game closed with exit code 0. No exceptions or shader errors were logged. Two existing player messages remain, a D3D12 info-queue query failure and the PhysX warning about triangles wider than 500 units on the Buildings collider. Subdivide the old boundary faces in a separate change if investigating collisions.
- Unverified areas include manual play on every car, all off-road jumps and reversals, and performance on other GPUs. Check near the tunnel ceiling in far view if raising the camera. The approaches use decorative signs and timber rails, with gameplay collisions provided by simpler shapes.

Pine Falls is a drivable free-roam town. Its buildings are exterior scenery. It has no new racing events, AI traffic network or pedestrian routes. Existing Joyride objectives still belong to Wacky Town. The new bridge water and contact shadows are stylized effects. Water flow is visual and the village buildings and clock are static. For a follow-up, connect the road graph for traffic, add local objectives and profile loading and draw time before expanding the world again.

## Local files

The [backup manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforePineFalls/SHA256.txt) covers 1,251 files including the port and the main project's Assets, Packages and ProjectSettings. Preserve any later changes when restoring. WestRoute.cs, WestPass.cs, WestArt.cs, PineFalls.cs and WestTests.cs are new. No GitHub operations were performed.

[Tests](../WackyCaptures/2026-12-15_PineFalls/Tests.xml) · [Build](../WackyCaptures/2026-12-15_PineFalls/Town/build_result.txt) · [Player log](../WackyCaptures/2026-12-15_PineFalls/ReleasePlayer.log)

[west](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/01-west_1920x1080_bdf9aff2.png) · [summit](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/02-summit_1920x1080_bdf9aff2.png) · [tunnel](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/03-tunnel_1920x1080_bdf9aff2.png) · [trestle](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/04-trestle_1920x1080_bdf9aff2.png) · [cascade](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/05-cascade_1920x1080_bdf9aff2.png) · [falls](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/06-falls_1920x1080_bdf9aff2.png) · [descent](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/07-descent_1920x1080_bdf9aff2.png) · [lower](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/08-lower_1920x1080_bdf9aff2.png) · [arrival](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/09-arrival_1920x1080_bdf9aff2.png) · [street](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/10-street_1920x1080_bdf9aff2.png) · [town](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/11-town_1920x1080_bdf9aff2.png) · [clock](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/12-clock_1920x1080_bdf9aff2.png) · [night](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/13-night_1920x1080_bdf9aff2.png) · [return](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/14-return_1920x1080_bdf9aff2.png) · [east](../WackyCaptures/2026-12-15_PineFalls/ReleaseScreens/15-east_1920x1080_bdf9aff2.png)

