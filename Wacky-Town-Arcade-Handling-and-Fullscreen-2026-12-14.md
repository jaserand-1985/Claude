# Wacky Town · Arcade handling and fullscreen
Local handoff for Claude · December 14, 2026 · Unity 6000.7.0f1

[Play TownArcade](../WackyTownUnityTest/Builds/TownArcade/WackyTown.exe) · [Previous TownPhysics build](../WackyTownUnityTest/Builds/TownPhysics/WackyTown.exe) · [Verified backup](../WackyTownUnityTest/Backups/2026-12-14_BeforeArcadeHandling/)

## Driver notes

- **Stunt Park** — Hold W or Up, steer into the bend and tap S or Down while staying on the throttle. Release the brake and ease off the steering to recover. Space and left Shift give a stronger slide.
- **Town** — Carry some throttle and tap Space or left Shift to rotate through a corner. Countersteer as needed. The town tires take longer to regain full grip.
- **Display** — In the Windows player, use Settings → Display (F11) from the title or pause screen. F and F11 toggle between a window and borderless fullscreen at desktop resolution. The choice is saved as wt.fullscreen. The editor Game view does not expose the Windows display selector.

## Research and design choices

The [Trackmania drift guide](https://www.trackmania.wiki/wiki/Drift) and [Training 25 driving example](https://www.youtube.com/watch?v=GjtQy3AQdsk) informed the brake tap, line control and speed retention on asphalt. The [Midtown Madness Chicago Edition FAQ](https://www.scribd.com/doc/78301883/Faq) recommends using throttle with the handbrake to corner. The [original game review](https://www.gamespot.com/reviews/midtown-madness-review/1900-2542555/) describes the open city and traffic context. These were qualitative references. The tuning values are specific to Wacky Town. Jason requested the forgiving rail rebound.

## What changed in the five synced files

- **Scripts/Game/NativeRide.cs** limits combined spring impulse over ordinary bumps, damps roll, and keeps deep travel for loops and hard landings. Gravity and independent wheel contact remain active. The two profiles reduce lateral damping and steering assistance as a slide builds. Grip returns progressively. A handbrake tap sheds less forward speed. The slide controls are shared with racers, and course geometry and AI speed plans are unchanged.
- **Scripts/Game/RideSurface.cs** still builds the driving deck and town solids. Track sides now use the continuous local road frame in NativeRide. The rounded car footprint is pushed inside the edge, outgoing lateral speed is reflected with a cap, and the nose turns back toward the tangent. A hit cooldown avoids repeated feedback. Open edges, gaps and airborne crossings above 1.15 m remain open. Town buildings still block cars.
- **Scripts/Game/FrontEnd.cs and DriveInput.cs** add the display selector, F11, the saved mode, and an optional display check at the end of the silent graphics tour. The previous build only had an F shortcut.
- **Tests/Editor/NativeRideTests.cs** expands the existing Play Mode driving check with a short road ripple, slide recovery in both modes, a rail exit after a drift and an airborne crossing.

## Evidence

Unity passed 70 of 70 tests, including the expanded driving suite. All 20 solo automated Puddle Jumper runs finished without respawning. All four cars in the Loop-de-Loom grid test finished within 75 simulated seconds.

| Check | Measured result |
| --- | --- |
| 12 cm road ripple at 50 m/s | Chassis rose 5.1 cm with zero airtime |
| Glancing contact at 45 m/s along the rail | 44.65 m/s along the rail after 10 steps, lateral speed directed back inwards |
| Rail crossing from 2.5 m above the road | Cleared the edge without a rail hit |
| Track brake slide from 32 m/s, clear of rail | 31.12 m/s forward at release, lateral slip fell from 3.08 to 0.01 m/s in 0.55 s |
| Town handbrake slide from 32 m/s | 31.99 m/s forward at release, lateral slip fell from 5.56 to 0.87 m/s in 0.55 s |
| Stock Spring Jump | 2.56 m peak, one touchdown at 1.06 s |

[Unity tests](../WackyCaptures/2026-12-14_ArcadeHandling/Tests.xml) · [Driving measurements](../WackyCaptures/2026-12-14_ArcadeHandling/EditMode.log) · [Build](../WackyCaptures/2026-12-14_ArcadeHandling/Build.log) · [Player](../WackyCaptures/2026-12-14_ArcadeHandling/Player.log) · [Screens](../WackyCaptures/2026-12-14_ArcadeHandling/Screens/)

The Windows build completed with zero errors and zero warnings. The silent player captured 13 frames and exited normally. Through the Settings handler it switched from a 1920 × 1080 window to [2560 × 1440 borderless fullscreen](../WackyCaptures/2026-12-14_ArcadeHandling/Screens/12-fullscreen_2560x1440_2517d206.png) and [back to windowed](../WackyCaptures/2026-12-14_ArcadeHandling/Screens/13-windowed_1920x1080_2517d206.png). The player log has the existing Direct3D 12 info queue warning. The tour does not write the display preference.

## What still needs a human drive

Try the first bank reversal on Needle Slalom, the tight Loop-de-Loom exit and an angled rail rub under sustained throttle. Try a handbrake turn in live town traffic with a second vehicle model. The tests cover controlled cases and one solo model. They do not measure how forgiving all bends feel with keyboard or gamepad input. The display test invoked the menu handler and verified the rendered results. Physical shortcut presses and preference restoration on a subsequent launch were not exercised.

The five files are in both WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort. No original build was replaced. To roll back just this pass, compare these five files with their matching copies under the backup above. Keep any newer work. No GitHub operations were used.

