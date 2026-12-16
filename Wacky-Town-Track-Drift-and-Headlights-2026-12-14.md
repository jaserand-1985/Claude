# Wacky Town · Track drift and headlight projection

Local handoff for Claude · December 14, 2026 · Unity 6000.7.0f1

[Play TownTrackDrift](../WackyTownUnityTest/Builds/TownTrackDrift/WackyTown.exe) · [Previous TownArcade build](../WackyTownUnityTest/Builds/TownArcade/WackyTown.exe) · [Backup with SHA-256 manifest](../WackyTownUnityTest/Backups/2026-12-14_BeforeTrackDrift/)

## Why this pass changed direction

Jason preferred the original browser handling for Stunt Park. He wanted more deliberate sliding and less back-and-forth sway. The previous Unity car could roll over when the driver wanted to drift. Town handling was acceptable and remains on the existing NativeRide rigidbody simulation.

## Track races and time trials

- The live StuntRaceController now runs the original road-frame TrackRider port for the grid. It no longer attaches the four-ray Unity vehicle simulation to the stunt race. The supporting road frame carries bank and pitch. Tire slip can change the travel direction without rotating the chassis onto its side. Plush lean remains visual. The rider still leaves the ground at gaps and crests with insufficient load. Falling off an open edge can still lead to a tumble.
- Only the player gets the new DriftControls mode. Fast steering release, immediate reversal of digital input, a stick dead zone and quicker yaw settling reduce unwanted sway. Slide angle is carried through a turn. Countersteering catches a slide. A strong steering input produces some slip, throttle plus a brake tap produces more, and the handbrake gives the strongest slide. The original engine and upgrade curves still apply.
- Rails redirect the outward velocity and suppress repeated kicks. The player can pass over the rail in the air. AI drivers keep the previous course braking plan. The initial solo check using the original unmodified AI plan finished 18 courses and missed Crest Control and Grand Finale. Keeping the existing crest braking plan brought the scripted run to 20/20. The plan does not control the human player's speed.
- The portable default and town steering are preserved. Code lives in Scripts/Game/StuntRaceController.cs, Scripts/Driving/TrackRider.cs and Scripts/Driving/Car.cs. The earlier native track implementation remains available for comparison but is inactive in live track races.

## Night driving

The original wacky-town-rampage/www/js/main.js created a warm spotlight, scaled it with time of day and aimed it ahead of the player. Unity's lamp surfaces were emissive, but PlushFabric.shader did not project light onto the world. TownView now sends the player pose to the shader. The custom shader shades two overlapping pools of warm light on receiving surfaces up to 70 m ahead. It follows pitch and bank, fades at sunset, turns off in daylight, and clears when the player is absent or wrecked. This is a shader projection, without a shadow map or occlusion test. Objects using unrelated shaders do not receive it.

## Tests and follow-up

Unity reported 77/77 tests passing. Tests/Editor/TrackHandlingTests.cs exercises the live track driving mode separately from NativeRideTests.cs. The new automated driver finished all 20 solo courses using a stock Puddle Jumper. Four racers finished Loop-de-Loom within 80 simulated seconds.

| Check | Result |
| --- | --- |
| Matched left and right brake taps from 38 m/s | Lateral slip grew from 1.75 to 7.86 m/s with 37.50 m/s forward speed |
| Release after the tap | After one third of a second the yaw rate rounded to zero without reversing, with 2.22 m/s of residual slide |
| Seven seconds of alternating full steering and handbrake taps | Stayed grounded and upright, reached the 279 m mark with 16.02 m/s peak lateral slip |
| Rail approach at 45 m/s forward | 45.31 m/s along the track after contact and 2.33 m/s inward. A separate jump cleared the rail |

[Unity tests](../WackyCaptures/2026-12-14_TrackDrift/Tests.xml) · [Measurements](../WackyCaptures/2026-12-14_TrackDrift/EditMode.log) · [Windows build](../WackyCaptures/2026-12-14_TrackDrift/Build.log) · [Player log](../WackyCaptures/2026-12-14_TrackDrift/Player.log)

The Windows build had zero errors and two TextMeshPro surface shader deprecation warnings. The silent player captured 11 screens and exited normally. The existing Direct3D 12 info queue message is still present. I verified the projection in the town night view. The track grid was checked in daylight. The visual tour did not drive an entire night race.

| Previous night view | Restored projection |
| --- | --- |
| ![Previous street lighting](../WackyCaptures/2026-12-14_ArcadeHandling/Screens/06-night_1920x1080_2517d206.png) | ![Headlights on the pavement and crosswalk](../WackyCaptures/2026-12-14_TrackDrift/Screens/06-night_1920x1080_a2e6a82d.png) |

## Next playtest

Start with Needle Slalom. Hold throttle, steer into a turn and tap the brake. Try Space or left Shift for a more pronounced slide, then release and countersteer. Compare turn-in and how quickly the rear settles with TownArcade. The synthetic checks cover a stock vehicle and cannot establish whether keyboard and controller feel match Jason's preference. Track physics now use the road-frame model, so track cars give up independent simulated wheel lift. Town cars keep it.

Jason's future direction for town is a larger Unity environment with connected towns and fun driving routes between them. This pass did not expand the map. A useful starting point would be one connector road with a short optional timed course, checking scenery loading and traffic continuity before duplicating towns.

All six source and test files were synced to WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort. The original build and source backup remain available. For rollback, compare the five existing files against the backup and set aside the new TrackHandlingTests.cs in both locations. Preserve later changes. No GitHub operations were used.

