# Wacky Town and Pine Falls | Traffic, races and car specials

Local handoff to Claude · 15 December 2026 · Unity 6000.7.0f1 · Windows x64

## Try the build

Open [WackyTown.exe](../WackyTownUnityTest/Builds/TownLink/WackyTown.exe). The previous TownPineFalls build remains available. In Joyride, press **B** for the west approach and drive through the pass into Pine Falls. Traffic moves both ways. Check the sidewalks beside the planters near the clock tower. For either **Checkpoint Race** or **Beat the Clock**, choose **Town** and scroll down to cards 4 and 5.

| Event | Direction | Gates | Clock | Automated drive | Rival finishes |
| --- | --- | --- | --- | --- | --- |
| Pine Falls Express | Wacky Town to Pine Falls | 9 | 53 s | 40.42 s solo | 36.17–37.28 s |
| Summit Return | Pine Falls to Wacky Town | 9 | 56 s | 42.38 s solo | 38.63–39.75 s |

These are two directions over the same mountain pass, with distinct starts, gate sequences, and finish lines. Each supports the normal three rivals, individual records, win flags and tier 1 payouts. Both events close civilian traffic for the race, including the timed version. Pedestrians remain. The driving times use scripted steering and a 23 m/s target. They are a baseline for playtesting.

## What changed

- **Traffic and walkers** — Scripts/Driving/Traffic.cs adds 18 through vehicles to the 34-car local pool. A continuous circuit joins a block in Wacky Town to a Pine Falls loop via two lanes along WestRoute. It samples road height, slows at the ends, and uses existing queue, avoidance, honk, collision and loose-car behavior. Scripts/Town/Townsfolk.cs reuses the existing population and reactions, with ten walkers assigned per Pine Falls block once the village is populated. They follow the raised sidewalks. The mountain road has no pedestrian spawns.
- **Races** — Scripts/Driving/TownCourses.cs, TownRace.cs and TownGame.cs add pine-express and summit-return. The street navigation graph ends at Wacky Town. Pass races instead sample WestRoute, estimate progress between consecutive gates, and aim ahead along the curves with separate lane targets. NativeRide still handles car movement. Race reset and wreck recovery return cars to a cleared spot near the last gate. Other courses keep the original navigation.
- **Stunt Park** — The race was collecting ability events without drawing their effects. TownView.cs and PropsView.cs now update and render just the particle batches in the park, clear them at transitions, and handle activation audio and popups. JoyrideFx.cs places Grip sparks outside both rear tires. StuntRace.cs adds the missing Sprinkle Blast impulse with range, distance falloff and a short road-normal hop. The stock rival loadout still follows the garage rules.
- **Meter** — Car.cs exposes remaining charge using the upgraded full duration. JoyrideHud.cs and TouchControls.cs share that value. Nitro and Super Grip spend gradually from the charge actually activated, then refill. Spring Jump and Sprinkle Blast spend instantly and start recovering. The original partial-use threshold remains. Press **Q** or **N**, left bumper, or the touch button after GO.
- **Regression coverage** — Tests/Editor/LinkTests.cs covers the through circuit and walker allocation on approach, both directions with and without opponents, the four special events, cooldowns, and a partial upgraded Nitro. TownFrameTests.cs counts both pools. The tests use a memory store.
- **Screenshots** — FrontEnd.cs, MenuView.cs, StuntRaceController.cs and TownView.cs support optional local tours. Use -graphicsShots with a fresh absolute output folder and either -trafficShots or -abilityShots, plus -noaudio. The ability tour advances the countdown, triggers the real race action, and applies throttle for captures. Neither runs in normal play.

## Verification and remaining work

- All 88 Unity tests passed, including play-mode physics checks. No test skipped. In both race runs all four cars passed all nine gates with no damage or additional placements. Both solo runs recorded a best time and earned points. Both visual tours exited automatically.
- The Windows build reported zero errors and zero warnings. The player still logs the existing D3D12 info-queue diagnostic and large triangle mesh warning. Review collider subdivision separately.
- The new through circuit is a scripted route. It does not extend the full street graph, police navigation, traffic light logic or Joyride objectives into Pine Falls. Check congestion at Wacky Town intersections and intentional pileups on repeated laps. The pedestrian paths cover sidewalks, not crosswalks. No handling retune was included.
- The captures demonstrate the visual states in the actual Windows player. Physical gamepad and touchscreen presses, every car upgrade combination, long-session performance, and race balance against human drivers remain unverified.

## Local files

The tested source is mirrored under WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort. The isolated build helper is outside the game sources. No remote changes were made.

[Backup manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforeLink/SHA256.txt) · [Test XML](../WackyCaptures/2026-12-15_Link/Tests.xml) · [Test log](../WackyCaptures/2026-12-15_Link/EditMode.log) · [Build summary](../WackyTownUnityTest/Builds/TownLink/build_result.txt) · [Road screenshots](../WackyCaptures/2026-12-15_Link/FinalScreens/) · [Special screenshots](../WackyCaptures/2026-12-15_Link/SkillsScreens/)

## Player captures

- [01-traffic](../WackyCaptures/2026-12-15_Link/FinalScreens/01-traffic_1920x1080_279b54ba.png)
- [02-bridge](../WackyCaptures/2026-12-15_Link/FinalScreens/02-bridge_1920x1080_279b54ba.png)
- [03-promenade](../WackyCaptures/2026-12-15_Link/FinalScreens/03-promenade_1920x1080_279b54ba.png)
- [04-pine](../WackyCaptures/2026-12-15_Link/FinalScreens/04-pine_1920x1080_279b54ba.png)
- [05-main](../WackyCaptures/2026-12-15_Link/FinalScreens/05-main_1920x1080_279b54ba.png)
- [06-courses](../WackyCaptures/2026-12-15_Link/FinalScreens/06-courses_1920x1080_279b54ba.png)
- [07-express](../WackyCaptures/2026-12-15_Link/FinalScreens/07-express_1920x1080_279b54ba.png)
- [08-start](../WackyCaptures/2026-12-15_Link/FinalScreens/08-start_1920x1080_279b54ba.png)
- [09-return](../WackyCaptures/2026-12-15_Link/FinalScreens/09-return_1920x1080_279b54ba.png)
- [10-summit](../WackyCaptures/2026-12-15_Link/FinalScreens/10-summit_1920x1080_279b54ba.png)
- [hotdog-burst](../WackyCaptures/2026-12-15_Link/SkillsScreens/hotdog-burst_1920x1080_279b54ba.png)
- [hotdog-meter](../WackyCaptures/2026-12-15_Link/SkillsScreens/hotdog-meter_1920x1080_279b54ba.png)
- [jumper-burst](../WackyCaptures/2026-12-15_Link/SkillsScreens/jumper-burst_1920x1080_279b54ba.png)
- [jumper-meter](../WackyCaptures/2026-12-15_Link/SkillsScreens/jumper-meter_1920x1080_279b54ba.png)
- [sundae-burst](../WackyCaptures/2026-12-15_Link/SkillsScreens/sundae-burst_1920x1080_279b54ba.png)
- [sundae-meter](../WackyCaptures/2026-12-15_Link/SkillsScreens/sundae-meter_1920x1080_279b54ba.png)
- [zippy-burst](../WackyCaptures/2026-12-15_Link/SkillsScreens/zippy-burst_1920x1080_279b54ba.png)
- [zippy-meter](../WackyCaptures/2026-12-15_Link/SkillsScreens/zippy-meter_1920x1080_279b54ba.png)
