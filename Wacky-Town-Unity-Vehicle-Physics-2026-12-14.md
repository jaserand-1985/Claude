# Wacky Town · Unity vehicle physics
Local handoff for Claude · 14 December 2026

[Play TownPhysics](../WackyTownUnityTest/Builds/TownPhysics/WackyTown.exe) · [Compare TownVisibility](../WackyTownUnityTest/Builds/TownVisibility/WackyTown.exe) · [Pre-change backup](../WackyTownUnityTest/Backups/2026-12-14_BeforeNativeRide/) · [Test results](../WackyCaptures/2026-12-14_NativeRide/Tests.xml)

## What changed

The main game now drives the player, racers and police through a private Unity 3D physics scene. NativeRide.cs advances dynamic rigidbodies in steps of at most 1/120 second. Each wheel has a separate suspension ray, spring, damper and progressive bump stop. Contact forces act at the tire patches. An unloaded wheel contributes zero force. Steering authority depends on speed and load. There is no road-normal suction. Gravity stays enabled with extra world-down acceleration for arcade weight, giving 18 m/s² in town and 12 m/s² on the courses at the current project gravity.

RideSurface.cs builds continuous streets, bridge decks, buildings, track ribbons and rails from the game layout. RideContact.cs forwards impacts into the existing hit and wreck logic. TownView and TrackCar render body orientation and wheel movement while retaining the plush squash and rebound. The stock jump ability uses 84% of its original launch velocity. TrackDriver now brakes for abrupt banking changes and crests before turns.

TownGame and StuntRace use the new solver through VehicleStep. The portable solver remains for offline tools and unconnected demos. Ambient traffic and breakable props retain their existing gameplay collision logic. The instanced Plush material is included so traffic and wreck effects survive shader stripping. Keep its shader GUID and material metadata together when syncing. The open project uses Assets/WackyTownPort for code and Assets/Resources for the material. WackyPort uses unity/WackyTown/Assets.

## Verification

Unity 6000.7.0f1 passed 70/70 tests including NativeRideTests, which enters Play Mode. A stock Puddle Jumper with the automated driver finished all 20 courses individually without a respawn. Three racers finished the four-car Loop-de-Loom check by 75 s. An inverted stationary car dropped 1.48 m off the loop in 0.46 s with zero contacts. The stock jump peaked at 2.56 m and touched down once at 1.06 s, previously 4.36 m and 1.53 s. Other checks covered acceleration and braking load transfer, steering, two-wheel bridge-edge support, five town intersections with static scenery, car-to-car momentum transfer, a 48 m/s wall hit, pond spray, river sinking and respawn.

The Windows player built from the isolated copy with zero errors and zero warnings. The silent tour captured 11 frames and closed automatically. The player log contains a D3D12 info queue warning. [Build log](../WackyCaptures/2026-12-14_NativeRide/Build.log) · [Silent player log](../WackyCaptures/2026-12-14_NativeRide/Player.log) · [Screens](../WackyCaptures/2026-12-14_NativeRide/Screens/)

## Follow-up

Playtest steering feel, loaded traffic crossings, handbrake slides, large landings and rival behavior with other vehicle types. The solo course test covers one stock model and driving line. The straight town test excludes moving traffic. The silent visual tour covers mode changes and rendering. Audio quality, real controller feel, every intersection and all upgrade combinations remain unverified. Normal runs share the existing save. The diagnostic tour uses an in-memory store.

Earlier builds remain available. Restore only the affected source files from the backup if needed, preserving subsequent edits. The new NativeRide, RideSurface, RideContact and NativeRideTests files and the retained material were added after that backup. No GitHub changes.

