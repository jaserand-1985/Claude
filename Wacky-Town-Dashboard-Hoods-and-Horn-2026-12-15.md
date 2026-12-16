# TownDiner • Working cockpit switches, new hoods and Hot Dogger’s horn

Local Windows build · Unity 6000.7.0f1 · 15 December 2026

[Build folder](../WackyTownUnityTest/Builds/TownDiner) · [Ketchup horn WAV](../WackyCaptures/2026-12-15_Diner/Hot-Dogger-Ketchup.wav) · [Pre-change manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforeDiner/SHA256.txt)

## What the player gets

Press C to cycle into the cockpit. Click the controls at the lower right, including the captions. The first cycles headlights through Auto, On, Off and back to Auto. The second sounds the car’s horn. The third triggers the existing special. L works in chase view as well. H or E and Q or N retain their previous meanings. The horn and ability also follow the existing gamepad bindings.

| Car | Hood from the seat | Horn | Special |
| --- | --- | --- | --- |
| Hot Dogger | Rounded sausage, raised mustard, toasted bun halves and sesame seeds | Squeezed ketchup bottle | Super Grip |
| Puddle Jumper | Short dome with two raised button housings | Rubber double honk | Jump |
| Sundae Supreme | Scalloped scoops with sprinkles, cherry and stem | Ice cream tune | Sprinkle Blast |
| Zippity | Low center scoop, stripes and vented wheel arches | Sporty two-tone | Nitro |

The hoods are driver-view models. Exterior body geometry, vehicle colliders and handling are unchanged. Hot Dogger uses red for the sausage so it stays recognizable across garage paint choices. The selected paint appears on the outer edges and mirrors. The dashboard switch caps move with inputs. Amber captions acknowledge presses. The special label turns mint at full charge, and the existing ability HUD and battery gauge still report the meter.

## Implementation map

- Scripts/Game/CabinTrim.cs and DriverCabin.cs contain the hood geometry and separately animated switch meshes. The back halves of the hood domes stop behind the windshield seal so they cannot overlap the instruments. ChaseCamera.cs passes the switch state into the driver view.
- Scripts/Game/DashboardControls.cs owns the one-frame click flags, switch travel and the three uGUI targets. The targets use the same 64-degree vertical field of view and aspect compensation as the cockpit. Update both if changing the camera or switch position. JoyrideHud.cs creates the panel and DriveInput.cs maps L for the current input system.
- TownView.cs handles town and stunt inputs. The panel discards pending clicks while paused or outside the cockpit. Keyboard and dashboard requests are merged in town. For races, the controller already handles hardware input, so only a separate panel request goes to StuntRace.PressAbility. The normal start gate, charge, partial activation and grounded checks still apply.
- The projection setting resets to Auto on each new drive. TownView writes the mode to _WackyHeadlight.w. A value of 1 retains the time-of-day fade, 2 forces the beam on, and 0 disables projection. Shaders/PlushFabric.shader and Scripts/Game/Resources/ValleyLandscape.shader handle receivers. This controls road and terrain illumination. Decorative lamp materials retain their existing behavior.
- Scripts/Audio/Sfx.cs replaces Hot Dogger’s old klaxon with a synthesized squeak, fluttering filtered bursts, an air hiss and a late pop. Repeated squeezes are limited to one onset per 0.47 seconds. The preview was rendered directly from the game’s Sfx.Horn("hotdog") and WebAudio engine with a fixed seed, mono 48 kHz PCM. In-game pitch varies slightly. The Three.js copy is unchanged, so an exact audio trace comparison against the old klaxon in TrackCheck will differ intentionally.
- Scripts/Game/FrontEnd.cs adds optional screenshot tours. Tests/Editor/DashboardTests.cs covers input merging, light cycling, reset, pause, camera changes, all four abilities and an offline horn render.

## Verification and remaining work

[Windows build](../WackyCaptures/2026-12-15_Diner/Build.log) · [Test results](../WackyCaptures/2026-12-15_Diner/Tests.xml) · [Joyride log](../WackyCaptures/2026-12-15_Diner/DrivePlayer.log) · [Race log](../WackyCaptures/2026-12-15_Diner/GridPlayer.log)

The final Windows build reported zero errors and zero warnings. Unity passed 107 of 107 tests with no skips. The first visual pass exposed dashboard clipping from the back of two curved hoods. The final geometry keeps those surfaces behind the glass seal. Hot Dogger’s wheel sits slightly lower to keep the mustard visible. The early test folders FinalScreens, DinerScreens and RaceScreens are development captures. Use DriveScreens and GridScreens for the released images.

- The final two silent players ran at 1920 × 1080 and exited normally. Both checked the center of each switch through a UI raycast and dispatched the normal button click callback. The Joyride tour exercised the horn and ability on each model. It also checked that the night projection cycled through Auto, On, Off and Auto. The racing tour checked Zippity on the grid, in motion with Nitro, with headlights on and after returning to chase view.
- An early scripted press near the start signal did not spend charge. The final race test checks both sides of the countdown explicitly. Pressing during the countdown left charge at 1.00. After the start it fell to 0.00 and the active meter drained. The test used normal race eligibility checks.
- Reproduce the visual checks with either `-dashboardShots` or `-dashRaceShots` alongside `-graphicsShots <absolute-output-folder> -noaudio -screen-fullscreen 0 -screen-width 1920 -screen-height 1080`. Both flags run short automatic tours.
- The keyboard, touch hardware and controller were not hand-tested. The WAV and automated audio test check the horn offline. Live mixing against the engine and music was not auditioned. The WAV peak measured 0.352 full scale. The existing D3D12 info-queue and large-triangle player diagnostics remain. The final players reported no exceptions or shader errors.
- Next visual improvement to consider is keeping nearby Super Grip and Sprinkle Blast particles out of the center of the windshield in cockpit mode. The game currently draws them close enough to momentarily cross the view. Keep their external-camera appearance and gameplay effects intact.

## Local files and rollback

Pre-change backup WackyTownUnityTest/Backups/2026-12-15_BeforeDiner includes 1,314 hash-verified files. All 160 pre-change scripts and shaders matched across the two source trees and the isolated build project. After the final tests, 201 build files were verified and 12 source or test files synchronized to WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort. The scoped Git whitespace check passed. No uploads, commits or remote changes.

TownVista remains available for comparison. For a complete source rollback, compare any later work first. Restore the ten pre-existing files listed above from their matching backup trees. Set aside the two additions Scripts/Game/DashboardControls.cs and Tests/Editor/DashboardTests.cs and any associated Unity-generated metadata.

## In-game screenshots

- [hotdog-seat 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/hotdog-seat_1920x1080_bc5ca8a2.png)
- [hotdog-special 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/hotdog-special_1920x1080_bc5ca8a2.png)
- [jumper-seat 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/jumper-seat_1920x1080_bc5ca8a2.png)
- [jumper-special 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/jumper-special_1920x1080_bc5ca8a2.png)
- [lights-auto 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/lights-auto_1920x1080_bc5ca8a2.png)
- [lights-off 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/lights-off_1920x1080_bc5ca8a2.png)
- [lights-on 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/lights-on_1920x1080_bc5ca8a2.png)
- [squeeze 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/squeeze_1920x1080_bc5ca8a2.png)
- [sundae-seat 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/sundae-seat_1920x1080_bc5ca8a2.png)
- [sundae-special 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/sundae-special_1920x1080_bc5ca8a2.png)
- [zippy-seat 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/zippy-seat_1920x1080_bc5ca8a2.png)
- [zippy-special 1920x1080](../WackyCaptures/2026-12-15_Diner/DriveScreens/zippy-special_1920x1080_bc5ca8a2.png)
- [race-beam 1920x1080](../WackyCaptures/2026-12-15_Diner/GridScreens/race-beam_1920x1080_bc5ca8a2.png)
- [race-chase 1920x1080](../WackyCaptures/2026-12-15_Diner/GridScreens/race-chase_1920x1080_bc5ca8a2.png)
- [race-nitro 1920x1080](../WackyCaptures/2026-12-15_Diner/GridScreens/race-nitro_1920x1080_bc5ca8a2.png)
- [race-seat 1920x1080](../WackyCaptures/2026-12-15_Diner/GridScreens/race-seat_1920x1080_bc5ca8a2.png)
