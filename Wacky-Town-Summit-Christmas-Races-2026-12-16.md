# Summit City and Christmas Town | Claude handoff
December 16, 2026 · Local Windows build · Unity 6000.7.0f1

[Launch Wacky Town](../WackyTownUnityTest/Builds/TownSummit-Christmas-Races/WackyTown.exe) · [Pre-change SHA-256 inventory](../WackyTownUnityTest/Backups/2026-12-16_BeforeMarketRaces/SHA256.txt) · [Build result](../WackyCaptures/2026-12-16_MarketRaces/Town/build_result.txt)

## How to try it

In Joyride, press **J** to start on the northbound highway just beyond Summit City. Follow the road through North Star Tunnel and over the bridge, then take the right turn toward the Christmas market. Turn around at the start of the shortcut to visit Summit City first.

For a race, open **Checkpoint Race → Town** or **Beat the Clock → Town** and scroll to the last two entries. Each uses the same mountain road in a different direction. Both close the pass to civilian traffic. Pedestrians stay in town.

| Entry | Route | Checkpoints | Solo limit | Automated solo finish |
|---|---|---:|---:|---:|
| 8 · North Star Express | Summit City → Christmas market | 25 | 2:35 | 1:48.93 |
| 9 · Summit Sleigh Run | Christmas market → Summit City | 25 | 2:40 | 1:48.40 |

## Implementation notes

Paths below are relative to `unity/WackyTown/Assets`. The same ten files are in the local Unity mirror under `WackyTownUnityTest/Assets/WackyTownPort`.

- **Driving.** `Scripts/Driving/Traffic.cs` reuses the existing vehicle pool on a right-hand loop between the two towns. The loop turns around blocks at each end. Vehicles follow the grade and slow through the market. The Joyride captures logged 52 vehicles.
- **Walking.** `Scripts/Town/Townsfolk.cs` reuses up to 60 walkers on 16 Summit City paths and 10 Christmas Town paths. `Scripts/Town/MarketRoad.cs` defines the market walks used by both movement and the sidewalk meshes in `Scripts/Game/FestivalArt.cs`. Keep these aligned when moving chalets or stalls. The bridge has no foot traffic.
- **Racing.** `Scripts/Driving/FestivalRoute.cs` samples HighRoute and MarketRoad by distance along the road. It projects each racer onto the current leg so the road doubling back near the market does not confuse progress. Rivals look ahead for tight bends. Recovery uses the previous gate and the correct direction. `Scripts/Driving/TownCourses.cs` and `Scripts/Driving/TownRace.cs` register and run `north-star-express` and `summit-sleigh-run`. The previous seven Town courses retain their order. Ribbon Rush remains a separate Stunt Park course.
- **Visual checks.** `Scripts/Game/FrontEnd.cs` and `Scripts/Game/TownView.cs` add two opt-in tours. Use `-graphicsShots <empty-folder> -holidayShots` for the settlements and pass, or `-graphicsShots <empty-folder> -summitRaceShots` for the menu and starts. Use separate output folders.

## Verification and limits

- Windows standalone built with zero errors and zero warnings. Both silent player tests exited normally. All 18 full-HD captures are linked below. The [Joyride log](../WackyCaptures/2026-12-16_MarketRaces/HolidayPlayer.log) records walkers in both towns and zero on the bridge. The [race log](../WackyCaptures/2026-12-16_MarketRaces/TripPlayer.log) records four racers or one solo driver, 25 gates and the traffic closure for all four starts. Both logs include a Direct3D 12 info-queue query warning. Rendering and screenshots completed.
- All 126 tests passed with zero failures or skips. [Unity test results](../WackyCaptures/2026-12-16_MarketRaces/FullTests.xml) · [Detailed test log](../WackyCaptures/2026-12-16_MarketRaces/FullEdit.log)
- `Tests/Editor/LinkTests.cs` adds `HolidayTrafficAndWalksStayInTheirLanes`. It simulates two minutes of traffic and 80 seconds of walking at each end with a simplified height sampler. It checks pavement, both directions, walk boundaries, bridge exclusion, race closure and return to town.
- `ChristmasRaces` uses native driving physics on the generated mountain terrain. All four cars completed both races. The automated player finished in 1:49.12 outbound and 1:48.57 on the return. Both solo runs beat the clock. The test checks gate placement, finish rewards, recorded bests and recovery.
- The simulated driver used assisted steering and an 85% top-speed multiplier. The Windows tours tested the starts. A human full-distance run would be valuable for judging the difficulty of the market turns and solo limits.

## Local handoff

The previous TownChristmas-RibbonRush build is intact. The backup folder contains separate WackyPort, UnityTest and Capture copies plus the build helper. Match each folder to its original tree when restoring. FestivalRoute.cs is new. The Windows folder and both updated source trees were checked against the tested candidate by SHA-256. No remote changes or installer updates were made.

### Joyride by day and night

- [01 summit](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/01-summit_1920x1080_b4cd2445.png)
- [02 summit traffic](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/02-summit-traffic_1920x1080_b4cd2445.png)
- [03 summit walk](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/03-summit-walk_1920x1080_b4cd2445.png)
- [04 pass](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/04-pass_1920x1080_b4cd2445.png)
- [05 market](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/05-market_1920x1080_b4cd2445.png)
- [06 main street](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/06-main-street_1920x1080_b4cd2445.png)
- [07 shoppers](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/07-shoppers_1920x1080_b4cd2445.png)
- [08 market day](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/08-market-day_1920x1080_b4cd2445.png)
- [09 market night](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/09-market-night_1920x1080_b4cd2445.png)
- [10 night traffic](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/10-night-traffic_1920x1080_b4cd2445.png)
- [11 night walk](../WackyCaptures/2026-12-16_MarketRaces/HolidayScreens/11-night-walk_1920x1080_b4cd2445.png)

### Race menu, grids and starts

- [01 courses](../WackyCaptures/2026-12-16_MarketRaces/TripScreens/01-courses_1920x1080_b4cd2445.png)
- [02 express grid](../WackyCaptures/2026-12-16_MarketRaces/TripScreens/02-express-grid_1920x1080_b4cd2445.png)
- [03 express start](../WackyCaptures/2026-12-16_MarketRaces/TripScreens/03-express-start_1920x1080_b4cd2445.png)
- [04 sleigh grid](../WackyCaptures/2026-12-16_MarketRaces/TripScreens/04-sleigh-grid_1920x1080_b4cd2445.png)
- [05 sleigh start](../WackyCaptures/2026-12-16_MarketRaces/TripScreens/05-sleigh-start_1920x1080_b4cd2445.png)
- [06 express clock](../WackyCaptures/2026-12-16_MarketRaces/TripScreens/06-express-clock_1920x1080_b4cd2445.png)
- [07 sleigh clock](../WackyCaptures/2026-12-16_MarketRaces/TripScreens/07-sleigh-clock_1920x1080_b4cd2445.png)

