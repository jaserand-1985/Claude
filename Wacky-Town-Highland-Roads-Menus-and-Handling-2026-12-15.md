# Skyline Pass, open shoulders, gravity and menu fixes
Local Windows handoff for Claude, 15 December 2026

## Where to play

Open [TownHighland](../WackyTownUnityTest/Builds/TownHighland/WackyTown.exe), choose Joyride and press **M** at the wheel. You can also drive north through the opening opposite the centre street. B and V still lead to Pine Falls and Sunset Cove. The previous TownClearView player remains in Builds.

Skyline Pass runs about **4.22 km** from the northernmost cross street to the far end of Summit City. It climbs through Juniper Ridge to a lookout at 422 m and ends on a 454 m plateau. There are four tunnels, three bridges and two new drivable street grids. At VALLEY LOOKOUT take the left spur and turn toward the row of marked spaces facing downhill. In an exterior chase view, stop facing downhill within the marked spaces for about 1.5 seconds. ChaseCamera glides toward the rail and returns when you move. Cockpit view stays in the seat. High graphics provides the longest view. Medium and Low shorten the horizon.

## What changed

- HighRoute supplies the centreline, elevations, city blocks, bridges and tunnel intervals in town coordinates. North is negative game Z. HighPass builds two adjoining Unity Terrain tiles with matching physics colliders. HighArt builds the streets, viaducts, tunnel shells, signs, trees and districts. TownBuilder and TownLayout open the north exit. Minimap accounts for the new vertical extent. TownView and DriveInput connect the new region to Joyride. SkyView extends visibility during the climb. ValleyLandscape changes the snowline for this region.
- WestRoute and CanyonRoute now share their barrier decisions with the visible art and RideSurface. WestArt, RibbonCanyon and ValleyArt open shoulders and gaps in the pasture fence. Grass uses the existing tyre behaviour. NativeRide restores the last safe position beyond the supported world. Bridge edges, tunnel walls, the remaining hedges and real obstacles still stop cars.
- NativeRide increases town gravity from 18 to 20 m/s². TrackBuilder.DefaultGravity increases from 12 to 13 m/s² so track jump calculations and vehicle forces use the same value. The project-wide gravity setting stays intact. No drift or steering retune in this pass.
- CanyonLand blends the old terraces back toward continuous terrain. RibbonCanyon replaces the stacks of five rectangular blocks with tapered, irregular sandstone bands. The alternating ochre layers are intentional. The rocky formations are scenery and the terrain is the main off-road driving surface.
- MenuView provides more room for course text and upgrade descriptions and adds a contrasting footer and resizes mode titles and special descriptions. JoyrideHud separates the four race rows, points and buttons into dedicated areas. FrontEnd adds silent screenshot tours for both menu and route review.

## Verification

Unity 6000.7.0f1 built the Windows player with zero errors and zero warnings in its build summary. The Unity suite passed 116 of 116 tests, with none skipped. The new HighlandTests cover the centre and two lanes at metre intervals, bridge clearances, an automated round trip, leaving the pavement on each of the three routes, the minimap and airborne gravity. The test driver targeted 18 m/s, with 0.32 m peak lateral error on each leg, zero recorded airtime and no damage. The existing automated stunt-course driver completed all 20 tracks. These are controlled tests. High-speed collisions and hand-driven cornering still need a feel check.

The silent Windows player on the RTX 2060 SUPER captured 14 route screens plus 19 screens at each of 1920×1080 and 1024×768 for the menus. The garage and upgrades include all four cars. The tour checks active TextMesh Pro text bounds, with no overflow diagnostics. It uses sample data to exercise the race and clock results panels. Pictures 07, 07b and 07c show the pullout, the automatic vista and the return to normal driving. Pictures 09 through 11 use fixed inspection cameras. The player logs include the same D3D12 info queue interface message as the earlier build. No player exception or shader error appeared. No separate older-GPU or frame-rate benchmark was run.

## Scope and follow-up

The two new districts are first-pass destinations. They have streets, buildings, signs, trees and collisions. Traffic, pedestrians, race definitions and event rewards for these northern towns remain future work. Off-road travel is supported on the authored terrain. The world is finite and stunt courses retain their track rules. Check the handling by hand, especially when returning to pavement at speed. Try the lookout in different lighting and profile the long view on an older GPU before adjusting quality defaults.

## Local files

- Both local Assets trees contain the same 24 changed or added files. Keep WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort in sync.
- [Pre-change backup manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforeHighland/SHA256.txt) covers the local backup. Restore the matching source paths from the backup and account for new files HighRoute.cs, HighPass.cs, HighArt.cs and HighlandTests.cs when rolling back.
- [Windows build summary](../WackyCaptures/2026-12-15_Highland/Town/build_result.txt) and [Unity test results](../WackyCaptures/2026-12-15_Highland/Tests.xml) are local. For another screenshot pass supply -noaudio -graphicsShots with an empty output folder and either -mountainShots or -menuShots. These tours close automatically.

## In-game screenshots

- [01-gateway 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/01-gateway_1920x1080_022ab69f.png)
- [02-bore 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/02-bore_1920x1080_022ab69f.png)
- [03-crossing 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/03-crossing_1920x1080_022ab69f.png)
- [04-juniper 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/04-juniper_1920x1080_022ab69f.png)
- [05-viaduct 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/05-viaduct_1920x1080_022ab69f.png)
- [06-offroad 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/06-offroad_1920x1080_022ab69f.png)
- [07-lookout 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/07-lookout_1920x1080_022ab69f.png)
- [07b-parked-view 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/07b-parked-view_1920x1080_022ab69f.png)
- [07c-return 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/07c-return_1920x1080_022ab69f.png)
- [08-summit 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/08-summit_1920x1080_022ab69f.png)
- [09-bridge 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/09-bridge_1920x1080_022ab69f.png)
- [10-valley 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/10-valley_1920x1080_022ab69f.png)
- [11-city 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/11-city_1920x1080_022ab69f.png)
- [12-canyon 1920x1080](../WackyCaptures/2026-12-15_Highland/PassScreens/12-canyon_1920x1080_022ab69f.png)
- [01-title 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/01-title_1920x1080_022ab69f.png)
- [02-races 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/02-races_1920x1080_022ab69f.png)
- [03-races-end 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/03-races-end_1920x1080_022ab69f.png)
- [04-parks 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/04-parks_1920x1080_022ab69f.png)
- [05-parks-end 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/05-parks-end_1920x1080_022ab69f.png)
- [06-garage 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/06-garage_1920x1080_022ab69f.png)
- [06b-zippy 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/06b-zippy_1920x1080_022ab69f.png)
- [06c-sundae 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/06c-sundae_1920x1080_022ab69f.png)
- [06d-hotdog 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/06d-hotdog_1920x1080_022ab69f.png)
- [07-upgrades 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/07-upgrades_1920x1080_022ab69f.png)
- [07b-zippy 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/07b-zippy_1920x1080_022ab69f.png)
- [07c-sundae 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/07c-sundae_1920x1080_022ab69f.png)
- [07d-hotdog 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/07d-hotdog_1920x1080_022ab69f.png)
- [08-clock 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/08-clock_1920x1080_022ab69f.png)
- [09-settings 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/09-settings_1920x1080_022ab69f.png)
- [10-graphics 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/10-graphics_1920x1080_022ab69f.png)
- [11-pause 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/11-pause_1920x1080_022ab69f.png)
- [12-results 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/12-results_1920x1080_022ab69f.png)
- [13-clock-results 1920x1080](../WackyCaptures/2026-12-15_Highland/WideScreens/13-clock-results_1920x1080_022ab69f.png)
- [01-title 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/01-title_1024x768_022ab69f.png)
- [02-races 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/02-races_1024x768_022ab69f.png)
- [03-races-end 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/03-races-end_1024x768_022ab69f.png)
- [04-parks 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/04-parks_1024x768_022ab69f.png)
- [05-parks-end 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/05-parks-end_1024x768_022ab69f.png)
- [06-garage 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/06-garage_1024x768_022ab69f.png)
- [06b-zippy 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/06b-zippy_1024x768_022ab69f.png)
- [06c-sundae 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/06c-sundae_1024x768_022ab69f.png)
- [06d-hotdog 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/06d-hotdog_1024x768_022ab69f.png)
- [07-upgrades 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/07-upgrades_1024x768_022ab69f.png)
- [07b-zippy 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/07b-zippy_1024x768_022ab69f.png)
- [07c-sundae 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/07c-sundae_1024x768_022ab69f.png)
- [07d-hotdog 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/07d-hotdog_1024x768_022ab69f.png)
- [08-clock 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/08-clock_1024x768_022ab69f.png)
- [09-settings 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/09-settings_1024x768_022ab69f.png)
- [10-graphics 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/10-graphics_1024x768_022ab69f.png)
- [11-pause 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/11-pause_1024x768_022ab69f.png)
- [12-results 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/12-results_1024x768_022ab69f.png)
- [13-clock-results 1024x768](../WackyCaptures/2026-12-15_Highland/ClassicScreens/13-clock-results_1024x768_022ab69f.png)
