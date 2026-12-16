# Wacky Town Rampage | Christmas Market and Ribbon Rush
## Windows build handoff for Claude · December 16, 2026

[Play the build](../WackyTownUnityTest/Builds/TownChristmas-RibbonRush/WackyTown.exe) · [Local backup manifest](../WackyTownUnityTest/Backups/2026-12-16_BeforeRibbon/SHA256.txt) · [Expansion plan](Wacky-Town-Long-Way-Home-Expansion-Plan.html)

### Find the new content

- Start Joyride and press **J**. Continue through North Star Tunnel, cross the red suspension bridge and descend to the Christmas Town gateway. Follow the right-hand turn at the presents and the candy-striped lampposts to the market. Drive the loop around the decorated evergreen. Follow the Summit City sign to head back. The longer route from Wacky Town via **M** is still available.
- Try Night with Clear weather for the lights or Storm for snowfall. The rotating tree, Ferris wheel, hanging lantern gondolas and flying sleigh use the same pause-aware scenery clock as the mail train. These attractions are scenery. They cannot be boarded.
- Open **Checkpoint Race** or **Beat the Clock**, choose **Stunt Park** and scroll down to **21 · Ribbon Rush**. The course has a red banked descent, rolling gold trim, a speed pad into a vertical loop, one jump, three checkpoints and the finish. Timed mode allows 76 seconds.

### Implementation

The new market connector runs roughly half a mile from the upper plaza into the village and rejoins the market circuit. MarketRoad.cs defines centerline samples shared by FestivalArt.cs, HighRoute.cs, the minimap and the native driving test. HighPass.cs shapes a level shelf along the branch. ChristmasArt.cs filters trees and lamps away from the driving line. HighArt.cs owns and releases moving meshes. FestivalArt draws the wheel and upright cars independently. The sleigh and its reindeer orbit the square. These are local mesh transforms, with no changes to vehicle handling, weather or the existing traffic system. The village does not have its own traffic or pedestrian routes yet.

RibbonRush.cs defines the Unity course and gift scenery. TrackLibrary.ImportedTracks still reads the 20 exported courses and the existing reference checks still apply to all 20. LoadTracks appends the Unity course under the stable ID **ribbonrush**. StuntCourses, StuntLandmarks, RoadMesh and StuntPalette integrate the new entry with the regular menu and race pipeline. RibbonTrim.cs reveals gold bands by changing how many mesh indices are drawn. Two rotating reels stay outside the road. Track collision geometry is fixed. StopStunt and Release free the extra meshes.

### Evidence

[Unity tests](../WackyCaptures/2026-12-16_RibbonFinal/Tests.xml) · [Driving logs](../WackyCaptures/2026-12-16_RibbonFinal/EditMode.log) · [Build result](../WackyCaptures/2026-12-16_RibbonFinal/Town/build_result.txt) · [Market player](../WackyCaptures/2026-12-16_RibbonFinal/MarketPlayer.log) · [Stunt player](../WackyCaptures/2026-12-16_RibbonFinal/RibbonPlayer.log)

Unity 6000.7.0f1 passed all 124 tests with no skips. The automated drive covered the entire market path in each direction at a target of about 20 mph. Both passes recorded zero damage, with a maximum distance of 4.1 feet to the nearest centerline sample. The highway and Valley Lookout tests also passed. Native solo runs used the standard AI with the four playable cars.

| Car | Time | Respawns |
| --- | ---: | ---: |
| Zippity | 36.8 s | 0 |
| Hot Dogger | 38.4 s | 0 |
| Puddle Jumper | 38.9 s | 0 |
| Sundae Supreme | 40.5 s | 0 |

The final Windows x64 player build reported zero errors and zero warnings. Both silent tours ran at 1920 × 1080 on the RTX 2060 SUPER and exited normally. The first capture candidate checked controls before the countdown ended. The final version waits longer and logs active controls with full charge. Both player logs have a Direct3D diagnostic about the optional info queue. No game exceptions were recorded. Player checks covered course selection, the opening of a four-car race, a timed start and controlled camera shots. The full-course times above come from automated native physics runs. No human playthrough, older GPU benchmark or new installer was done in this pass.

The backup preceded edits and covers local scripts, tests, shaders, resource and streaming asset folders and the isolated build helper. Both local projects match the 21 tested source and test files, including four new C# files. All 201 files in the saved Windows build matched the tested build. The scoped diff whitespace check passed. The original preview and Highland installer are preserved. No remote changes.

Repeat the visual checks with -graphicsShots followed by a fresh folder path and either -marketShots or -ribbonShots. Both run silently and close automatically. Some frames use free cameras to show the scenery. Compare the two Ferris wheel frames to check animation.

### Market screenshots

- [01-junction](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/01-junction_1920x1080_80ee9d44.png)
- [02-connector](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/02-connector_1920x1080_80ee9d44.png)
- [03-approach](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/03-approach_1920x1080_80ee9d44.png)
- [04-street](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/04-street_1920x1080_80ee9d44.png)
- [05-lane](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/05-lane_1920x1080_80ee9d44.png)
- [06-festival](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/06-festival_1920x1080_80ee9d44.png)
- [07-wheel](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/07-wheel_1920x1080_80ee9d44.png)
- [08-wheel-turn](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/08-wheel-turn_1920x1080_80ee9d44.png)
- [09-market](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/09-market_1920x1080_80ee9d44.png)
- [10-return](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/10-return_1920x1080_80ee9d44.png)
- [11-snow](../WackyCaptures/2026-12-16_RibbonFinal/MarketScreens/11-snow_1920x1080_80ee9d44.png)

### Ribbon screenshots

- [01-course](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/01-course_1920x1080_80ee9d44.png)
- [02-grid](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/02-grid_1920x1080_80ee9d44.png)
- [03-run](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/03-run_1920x1080_80ee9d44.png)
- [04-bow](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/04-bow_1920x1080_80ee9d44.png)
- [05-descent](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/05-descent_1920x1080_80ee9d44.png)
- [06-loop](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/06-loop_1920x1080_80ee9d44.png)
- [07-gap](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/07-gap_1920x1080_80ee9d44.png)
- [08-clock](../WackyCaptures/2026-12-16_RibbonFinal/RibbonScreens/08-clock_1920x1080_80ee9d44.png)

