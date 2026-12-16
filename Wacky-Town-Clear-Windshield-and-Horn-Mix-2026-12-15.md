# TownClearView • Driver visibility and Hot Dogger audio

15 December 2026 · Windows x64 · Unity 6000.7.0f1

[Build folder](../WackyTownUnityTest/Builds/TownClearView) · [Listen to the drive](../WackyCaptures/2026-12-15_ClearView/DriveMixScreens/Hot-Dogger-Drive.wav) · [Pre-change manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforeClearView/SHA256.txt)

## What changed

The town and track particle batches now use the current driver camera pose. The previous build could place a full-size felt puff or star close enough to cover the roadway. Check the old [Super Grip view](../WackyCaptures/2026-12-15_Diner/DriveScreens/hotdog-special_1920x1080_bc5ca8a2.png) and [Sprinkle Blast view](../WackyCaptures/2026-12-15_Diner/DriveScreens/sundae-special_1920x1080_bc5ca8a2.png) against the new views below.

- Scripts/Game/ChaseCamera.cs finishes the seat pose before TownView.LateUpdate. PropsView.cs advances the same particle simulation in Update and draws the batches once per frame after the camera moves. Standing and flying props use their existing path.
- Scripts/Game/Windshield.cs uses camera-local coordinates, the field of view, aspect and particle radius. It hides nearby particles in the central driving area for the first 10 m and brings them back gradually. Peripheral cues can return sooner. The near size limit is about 3% of screen height, with full size restored by 24 m. A small rear-view limit also keeps oversized particles out of the mirrors.
- Visibility changes apply to stuffing, scraps and stars in driver view, including rival and collision particles. Gameplay, physics, particle lifetimes and spawning are unchanged. Chase view uses original scale. Switching cameras requires no particle respawn.
- The first audio run captured four horn sounds from three button presses. The garage scheduled a demonstration honk 1.9 seconds after car selection. Scripts/Game/FrontEnd.cs and TownView.cs now end that preview on Launch or Back. Scripts/Audio/Sfx.cs cancels the pending timer and clears the demo. A preview sound that has already begun may finish.
- Under full throttle the engine masked the last sputter. Hot Dogger now briefly reduces its own engine gain by up to 40% (about 4.4 dB) during the squeeze. Normal gain returns by 0.97 s. The adjustment scales with throttle. Idle, other engines, music gain and the horn synthesis are unchanged.

## In-game audio check

[Audio player log](../WackyCaptures/2026-12-15_ClearView/DriveMixPlayer.log) · [Hot Dogger accelerating](../WackyCaptures/2026-12-15_ClearView/DriveMixScreens/accelerating_1920x1080_85a0e94f.png)

The final 6.165-second mono 48 kHz WAV came from SfxPlayer.OnAudioFilterRead in the Windows player while the car was in Joyride. It contains the game’s own synthesized mix with music at the normal Joyride level. Recording starts before the first horn. The dashboard was pressed while idling, when acceleration began and at full throttle. The final squeeze was distinct over the engine. Peak amplitude was 0.4403 of full scale (about −7.1 dBFS), with no clipped or invalid samples.

| Horn onset in recording | Speed at input | Callbacks with both engine and music during the squeeze |
| --- | --- | --- |
| 0.875 s | Idle | 30 |
| 2.304 s | Pulling away from rest | 24 |
| 4.672 s | 34.5 m/s, about 77 mph | 29 |

Scripts/Audio/WebAudio.cs exposes the last rendered block’s peak without rendering extra samples. Scripts/Game/MixCapture.cs records ready samples and checks overlapping activity on the engine and music outputs during each squeeze. Scripts/Game/SfxPlayer.cs activates capture only in the explicit mix tour. The game clears that test’s output buffer after capture. No desktop or microphone input is used. System volume, mute settings and saved game preferences are unchanged. This checks the game signal before speaker playback. The initial development recordings MixScreens and AudioScreens contain the extra garage honk. Use DriveMixScreens for the final result.

## Verification

[Build log](../WackyCaptures/2026-12-15_ClearView/Build.log) · [Unity results](../WackyCaptures/2026-12-15_ClearView/Tests.xml) · [Joyride player](../WackyCaptures/2026-12-15_ClearView/TownPlayer.log) · [Track player](../WackyCaptures/2026-12-15_ClearView/TrackPlayer.log)

The final Windows build completed with zero errors and zero warnings. All 114 Unity EditMode tests passed, with no skips. Tests/Editor/WindshieldTests.cs covers the center and edges of the field of view, banked orientation, 4:3 through 21:9 projection math, gradual size recovery, mirror limits, garage timer cancellation and the engine gain envelope.

Three final automatic player runs produced 20 screenshots at 1920 × 1080 on an RTX 2060 SUPER. Reviewed all 20. All four Joyride abilities spent charge and left the roadway visible. On the race start straight the first Super Grip sample hid 10 particles and reduced 64. Sprinkle Blast hid 24 and reduced 39. In the chase samples the filter hid and reduced zero particles for both racers. In the logs, reductions are counted before instance capacity limits. Drawn counts include any reduced particles submitted for rendering.

To repeat the tests, use one tour flag at a time with `-graphicsShots <absolute-output-folder> -screen-fullscreen 0 -screen-width 1920 -screen-height 1080`. The FrontEnd.cs tours close the player automatically.

- `-dashboardShots -noaudio` checks four cars in Joyride and the night lighting controls.
- `-clearShots -noaudio` checks Super Grip and Sprinkle Blast in a race and switches to chase.
- `-mixShots` requires Unity audio processing. Leave off `-noaudio`. Sound and music are enabled for this test in memory.

The final logs had no test failures, exceptions or shader errors. Existing D3D12 info-queue and large collision triangle diagnostics remain. These were short scripted drives. Long races, speaker-specific playback and other GPUs were not tested. Narrow and ultrawide aspects were checked mathematically only.

## Local handoff

The verified backup contains 1,324 files. All 162 scripts and shaders matched across the two source trees and the isolated build project before changes. Verified all 201 copied player files and synchronized the ten tested source and test files to WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort. The scoped whitespace check passed. No commits or remote changes.

The previous TownDiner build remains available. For a source rollback, preserve any later work first. Restore the seven changed files from the corresponding trees under WackyTownUnityTest/Backups/2026-12-15_BeforeClearView. They are Scripts/Audio/Sfx.cs and WebAudio.cs plus Scripts/Game/ChaseCamera.cs, FrontEnd.cs, PropsView.cs, SfxPlayer.cs and TownView.cs. Set aside the three additions Scripts/Game/Windshield.cs, Scripts/Game/MixCapture.cs and Tests/Editor/WindshieldTests.cs along with their generated metadata only when reverting this change.

## In-game screenshots

- [hotdog-seat 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/hotdog-seat_1920x1080_85a0e94f.png)
- [hotdog-special 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/hotdog-special_1920x1080_85a0e94f.png)
- [jumper-seat 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/jumper-seat_1920x1080_85a0e94f.png)
- [jumper-special 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/jumper-special_1920x1080_85a0e94f.png)
- [lights-auto 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/lights-auto_1920x1080_85a0e94f.png)
- [lights-off 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/lights-off_1920x1080_85a0e94f.png)
- [lights-on 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/lights-on_1920x1080_85a0e94f.png)
- [squeeze 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/squeeze_1920x1080_85a0e94f.png)
- [sundae-seat 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/sundae-seat_1920x1080_85a0e94f.png)
- [sundae-special 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/sundae-special_1920x1080_85a0e94f.png)
- [zippy-seat 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/zippy-seat_1920x1080_85a0e94f.png)
- [zippy-special 1920x1080](../WackyCaptures/2026-12-15_ClearView/TownScreens/zippy-special_1920x1080_85a0e94f.png)
- [hotdog-burst 1920x1080](../WackyCaptures/2026-12-15_ClearView/TrackScreens/hotdog-burst_1920x1080_85a0e94f.png)
- [hotdog-chase 1920x1080](../WackyCaptures/2026-12-15_ClearView/TrackScreens/hotdog-chase_1920x1080_85a0e94f.png)
- [hotdog-moving 1920x1080](../WackyCaptures/2026-12-15_ClearView/TrackScreens/hotdog-moving_1920x1080_85a0e94f.png)
- [sundae-burst 1920x1080](../WackyCaptures/2026-12-15_ClearView/TrackScreens/sundae-burst_1920x1080_85a0e94f.png)
- [sundae-chase 1920x1080](../WackyCaptures/2026-12-15_ClearView/TrackScreens/sundae-chase_1920x1080_85a0e94f.png)
- [sundae-moving 1920x1080](../WackyCaptures/2026-12-15_ClearView/TrackScreens/sundae-moving_1920x1080_85a0e94f.png)
- [accelerating 1920x1080](../WackyCaptures/2026-12-15_ClearView/DriveMixScreens/accelerating_1920x1080_85a0e94f.png)
- [idle 1920x1080](../WackyCaptures/2026-12-15_ClearView/DriveMixScreens/idle_1920x1080_85a0e94f.png)
