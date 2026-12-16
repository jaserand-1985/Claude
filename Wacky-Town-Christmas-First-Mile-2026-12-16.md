# Wacky Town Rampage | Christmas Town first mile
## Local Windows preview 1 · December 16, 2026

[Open the Windows player](../WackyTownUnityTest/Builds/TownChristmas-Preview1/WackyTown.exe) · [Backup](../WackyTownUnityTest/Backups/2026-12-16_BeforeNoel/SHA256.txt) · [Expansion plan](Wacky-Town-Long-Way-Home-Expansion-Plan.html)

### Try the route
Choose Joyride and press J to start just beyond Summit City. Alternatively take M to Skyline Pass and continue north past Summit City. The new pavement covers 1.14 mi along the road. The North Star tunnel opens onto a roughly 945 ft suspension bridge at 1,608 ft elevation, about 338 ft over the ice. Stop near the middle in an exterior camera and wait a couple seconds. The camera should clear the rail to show the village. Drive away to return to normal, or use the driver's seat to stay inside the car. Try Night with Clear first, then Storm. The road ends in a paved turnaround by the Christmas Town gate.

### Changes for Claude
- HighRoute.cs defines the new route, grade, protected spans and turnaround. HighPass.cs joins a third native Unity terrain tile to the existing pair. The road simulation, bridge deck, tunnel, weather shelter and minimap use the same route data. Existing native vehicle handling and stunt track definitions are unchanged.
- HighArt.cs and ChristmasArt.cs build the snowy woodland, market village, trestle, illuminated evergreen, lodge roofs, warm windows, gifts and bridge lights. The six-car mail train crosses under the road on the scenery clock, which pauses with the game. The train and railway are scenic. The ice is a shaded surface with no real-time reflections.
- DriveInput.cs and TownView.cs add the Joyride J shortcut and location prompt. ChaseCamera.cs reuses the existing exterior parked view, leaving cockpit operation separate. FrontEnd.cs supports the silent -graphicsShots folder -noelShots capture tour. HighlandTests.cs extends the two-way drive, checks terrain seams, bridge grade, tunnel weather and the turning area.
- The backup includes scripts, tests and shaders of both local source trees and the isolated capture project. ChristmasArt.cs is new. The original 0.1.2 build and installer are unchanged. This preview has no installer.

### Scope and next work
This is the approach and first village vista. The current highway reaches the entry plaza. A drivable street connection down to the market, village traffic and races, the rest of the longer planned approach, and Ribbon Rush remain for later builds. The new terrain is resident at startup. There is distance culling of meshes, but no regional terrain streaming yet. Test streaming and memory recovery before adding the next large region. Check turns at boost speeds and perform a hands-on drive with other cars, controller and an older GPU.

### Test evidence and limits

Unity 6000.7.0f1 Edit Mode passed 123/123, none skipped. The Windows player build reported zero errors and zero warnings. The editor log contains Unity lifecycle analyzer warnings. Both copies of the ten changed or new files and all 201 local build files matched the tested versions. The scoped Git whitespace check passed. No remote push.

The Jumper drove automatically from Wacky Town through Summit City to the Christmas plaza and back in two separate runs at a target near 40 mph. Both reached their destinations with no damage or airborne intervals. Peak lateral errors were about 2.1 ft outbound and 2.0 ft on return. The old Valley Lookout edge test also passed in both directions. The new visual tour used controlled placements through the same PlaceNorth function as J. Physical keyboard input, manual braking at the viewpoint and a continuous U-turn were not individually tested.

Matching silent mountain tours on this PC sampled peak process working set at 2,053 MiB on 0.1.2 and 2,169 MiB on this build. The new Christmas tour peaked at 2,181 MiB. These are single runs that include capture work, not GPU memory or a frame-rate measurement. Both test players exited normally.

[Tests](../WackyCaptures/2026-12-16_NoelView/Tests.xml) · [Build](../WackyCaptures/2026-12-16_NoelView/Town/build_result.txt) · [Christmas player log](../WackyCaptures/2026-12-16_NoelView/NoelPlayer.log) · [Baseline](../WackyCaptures/2026-12-16_Noel/BaselineStats.txt) · [Comparison](../WackyCaptures/2026-12-16_NoelView/ComparisonStats.txt)

### Player captures

- [01-gate](../WackyCaptures/2026-12-16_NoelView/NoelScreens/01-gate_1920x1080_4bfe19f5.png)
- [02-forest](../WackyCaptures/2026-12-16_NoelView/NoelScreens/02-forest_1920x1080_4bfe19f5.png)
- [03-tunnel](../WackyCaptures/2026-12-16_NoelView/NoelScreens/03-tunnel_1920x1080_4bfe19f5.png)
- [04-reveal](../WackyCaptures/2026-12-16_NoelView/NoelScreens/04-reveal_1920x1080_4bfe19f5.png)
- [05-bridge](../WackyCaptures/2026-12-16_NoelView/NoelScreens/05-bridge_1920x1080_4bfe19f5.png)
- [05a-parked](../WackyCaptures/2026-12-16_NoelView/NoelScreens/05a-parked_1920x1080_4bfe19f5.png)
- [05b-driver](../WackyCaptures/2026-12-16_NoelView/NoelScreens/05b-driver_1920x1080_4bfe19f5.png)
- [06-descent](../WackyCaptures/2026-12-16_NoelView/NoelScreens/06-descent_1920x1080_4bfe19f5.png)
- [07-arrival](../WackyCaptures/2026-12-16_NoelView/NoelScreens/07-arrival_1920x1080_4bfe19f5.png)
- [08-return](../WackyCaptures/2026-12-16_NoelView/NoelScreens/08-return_1920x1080_4bfe19f5.png)
- [09-south](../WackyCaptures/2026-12-16_NoelView/NoelScreens/09-south_1920x1080_4bfe19f5.png)
- [10-valley](../WackyCaptures/2026-12-16_NoelView/NoelScreens/10-valley_1920x1080_4bfe19f5.png)
- [11-train](../WackyCaptures/2026-12-16_NoelView/NoelScreens/11-train_1920x1080_4bfe19f5.png)
- [12-lights](../WackyCaptures/2026-12-16_NoelView/NoelScreens/12-lights_1920x1080_4bfe19f5.png)
- [13-night](../WackyCaptures/2026-12-16_NoelView/NoelScreens/13-night_1920x1080_4bfe19f5.png)
- [14-square](../WackyCaptures/2026-12-16_NoelView/NoelScreens/14-square_1920x1080_4bfe19f5.png)
- [15-snow](../WackyCaptures/2026-12-16_NoelView/NoelScreens/15-snow_1920x1080_4bfe19f5.png)
