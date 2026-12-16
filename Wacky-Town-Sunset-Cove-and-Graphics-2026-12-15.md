# Ribbon Canyon, Sunset Cove and PC graphics

Local Unity handoff for Claude · December 15, 2026 · Unity 6000.7.0f1 · URP 17.7.0 · Windows x64

## Try it

Launch [TownCanyon](../WackyTownUnityTest/Builds/TownCanyon/WackyTown.exe). In Joyride press **V** to reach the east gate, or follow Wacky Town's middle street east. Stay on the road past the windmill. The former turning apron and fence are gone. **B** still takes you to the Pine Falls approach.

The drive changes from meadow to red sandstone. It passes through Honeycomb Tunnel, crosses a suspension bridge high above the water, runs past the mesas through Sunstone Tunnel and crosses an arch bridge before the winding descent to Sunset Cove. The town has six blocks, a palm-lined waterfront, striped awnings, a pier, sailboats and a lighthouse. Take the third camera position for the driver view. Sunset is a good time to drive the waterfront.

**Town** in Checkpoint Race and Beat the Clock now includes two more events. Both are directions on the same road. Each has its own grid, gate sequence, records and rewards. They use the existing closed-road rules for the mountain races.

| Event | Direction | Gates | Clock | Solo test time | Rival test finishes |
| --- | --- | --- | --- | --- | --- |
| Sunset Sprint | Wacky Town to Sunset Cove | 14 | 82 s | 65.38 s | 61.05–62.42 s |
| Ribbon Run | Sunset Cove to Wacky Town | 14 | 85 s | 65.82 s | 61.25–62.53 s |

## Graphics for the player's PC

Open **Settings → Graphics options** from the title or pause menu. The footer identifies the GPU and base preset. The previous quality picker mainly governed fog distance. The desktop player now applies these URP settings as well.

| Preset | Render scale | MSAA | Shadow distance | Ambient occlusion | Bloom |
| --- | --- | --- | --- | --- | --- |
| High | 100% | 4× | 180 m | On | On |
| Medium | 85% | 2× | 120 m | Off | On |
| Low | 70% | Off | 60 m | Off | Off |

The RTX 2060 SUPER selects High on Auto. Other adapters use reported graphics memory as a starting estimate. Below 3000 MB starts on Low, at least 6000 MB starts on High, and the rest including unknown memory starts on Medium. Choosing a graphics preset resets the five image adjustments. The optional FPS counter is independent. Manual resolution scaling includes 115% for extra sampling. Try 85% and 2× MSAA if speed dips. The menu uses existing URP features. No DLSS, ray tracing, NVIDIA SDK, or external upscaler was added. The project runs the Forward+ renderer. The code skips pipeline mutations in the editor to protect serialized assets.

### Local performance sample

One windowed 1920 × 1080 Direct3D 12 run on NVIDIA GeForce RTX 2060 SUPER, at rest facing the lighthouse with the Unity editor tests finished. After 1.5 seconds of settling per preset, the standalone player counted rendered game frames over real elapsed time. High measured 682 frames over 3.407 seconds (200.2 FPS), Medium 706 over 3.400 seconds (207.6 FPS), and Low 695 over 3.401 seconds (204.3 FPS). These readings are close enough that the run does not establish a performance ranking. Use High as a starting point on this system.

These short checks use the same fixed chase position with the normal traffic simulation running. They are not full route averages or 1% lows. Hardware from older generations was unavailable, so Low was exercised on the same GPU. The tests never change the player's saved quality preferences.

## Implementation notes

- **Terrain and physics** — Town/CanyonRoute.cs owns the road profile beyond the mill. Game/EastValley.cs and CanyonLand.cs extend the 512 m valley tile with a 1024 m Unity Terrain at x=856. ValleyLandscape.shader blends the meadow into layered sandstone and coastal sand by world position. TownBuilder.cs skips the old east backdrop. RideSurface.cs and NativeRide.cs add the second terrain collider, upper decks, guards and tunnel shells in the private vehicle physics scene. The two bridge spans are 112 and 96 metres long. Their deck heights are about 52.5 and 35.5 metres above water.
- **Art** — ValleyArt.cs, RibbonCanyon.cs and SunsetCove.cs build static plush mesh batches, bake ground contact shadows and skip distant eastern meshes past the fog range. The new water shares the existing stylized water material. Towers, arches, cliffs, palms and façades are generated geometry. The graphics controls do not change road or collision geometry.
- **Game** — Minimap.cs draws the full route, spans and street grid. Traffic.cs reuses the 18 through cars, switching the active loop beyond the town limits. Townsfolk.cs assigns the pedestrian pool across six sidewalk loops. TownCourses.cs and TownRace.cs share the mountain driver and recovery logic, sampling the mill spline on the east. No changes to vehicle handling or the specials.
- **UI** — ScenicGraphics.cs owns the hardware selection and graphics overrides under wt.scenic.* in PlayerPrefs. FrontEnd.cs, TownView.cs and MenuView.cs handle settings, camera positions, optional FPS and captures. The opt-in -canyonShots and -coastProfile switches each need -graphicsShots with a fresh output folder. Use -noaudio for silent captures.

## Verification and limitations

Unity reported 94 of 94 tests passed with none skipped. The Windows build completed with zero errors and zero warnings. LinkTests checks all three lane samples along the eastern road, the canyon floors below both bridge decks, two-way traffic and five preset choices. The scripted driver targeted 23 m/s. All four racers finished in both directions without damage or respawns. The solo driver beat both clocks. Two silent player runs checked the rendered scenes and settings on the actual RTX card and exited automatically.

The through fleet uses one loop at a time. The original police navigation and collectible locations remain centered on Wacky Town. No new police routes, interiors, separate stunt circuits or moving boats were added. The main route is tested in both directions. Off-road shortcuts, all crashes, physical controller input and every graphics override combination still need manual coverage. The player retains the earlier D3D12 info-queue and large mesh triangle diagnostics. For future optimization, profile scenery batch cost and shadow casters during a full drive and measure frame-time percentiles on a slower PC before promising a minimum specification.

## Local files

The source and tests are synchronized between WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort. The old TownLink build was preserved. No remote changes.

[Pre-change backup](../WackyTownUnityTest/Backups/2026-12-15_BeforeCanyon/SHA256.txt) · [Unity tests](../WackyCaptures/2026-12-15_Canyon/Tests.xml) · [Test log](../WackyCaptures/2026-12-15_Canyon/EditMode.log) · [Build result](../WackyTownUnityTest/Builds/TownCanyon/build_result.txt) · [Player log](../WackyCaptures/2026-12-15_Canyon/FinalPlayer.log) · [Timing log](../WackyCaptures/2026-12-15_Canyon/ProfilePlayer.log)

## In-game screenshots

- [01-options](../WackyCaptures/2026-12-15_Canyon/FinalScreens/01-options_1920x1080_2df8ce5c.png)
- [02-canyon](../WackyCaptures/2026-12-15_Canyon/FinalScreens/02-canyon_1920x1080_2df8ce5c.png)
- [03-tunnel](../WackyCaptures/2026-12-15_Canyon/FinalScreens/03-tunnel_1920x1080_2df8ce5c.png)
- [04-highway](../WackyCaptures/2026-12-15_Canyon/FinalScreens/04-highway_1920x1080_2df8ce5c.png)
- [05-bridge](../WackyCaptures/2026-12-15_Canyon/FinalScreens/05-bridge_1920x1080_2df8ce5c.png)
- [06-gorge](../WackyCaptures/2026-12-15_Canyon/FinalScreens/06-gorge_1920x1080_2df8ce5c.png)
- [07-mesas](../WackyCaptures/2026-12-15_Canyon/FinalScreens/07-mesas_1920x1080_2df8ce5c.png)
- [08-arch](../WackyCaptures/2026-12-15_Canyon/FinalScreens/08-arch_1920x1080_2df8ce5c.png)
- [09-descent](../WackyCaptures/2026-12-15_Canyon/FinalScreens/09-descent_1920x1080_2df8ce5c.png)
- [10-gate](../WackyCaptures/2026-12-15_Canyon/FinalScreens/10-gate_1920x1080_2df8ce5c.png)
- [11-cove](../WackyCaptures/2026-12-15_Canyon/FinalScreens/11-cove_1920x1080_2df8ce5c.png)
- [12-port](../WackyCaptures/2026-12-15_Canyon/FinalScreens/12-port_1920x1080_2df8ce5c.png)
- [13-pier](../WackyCaptures/2026-12-15_Canyon/FinalScreens/13-pier_1920x1080_2df8ce5c.png)
- [14-low](../WackyCaptures/2026-12-15_Canyon/FinalScreens/14-low_1920x1080_2df8ce5c.png)
- [15-events](../WackyCaptures/2026-12-15_Canyon/FinalScreens/15-events_1920x1080_2df8ce5c.png)
- [16-grid](../WackyCaptures/2026-12-15_Canyon/FinalScreens/16-grid_1920x1080_2df8ce5c.png)
- [profile-high](../WackyCaptures/2026-12-15_Canyon/ProfileScreens/profile-high_1920x1080_2df8ce5c.png)
- [profile-low](../WackyCaptures/2026-12-15_Canyon/ProfileScreens/profile-low_1920x1080_2df8ce5c.png)
- [profile-medium](../WackyCaptures/2026-12-15_Canyon/ProfileScreens/profile-medium_1920x1080_2df8ce5c.png)
