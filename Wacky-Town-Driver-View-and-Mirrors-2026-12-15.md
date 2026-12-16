# Wacky Town driver view and live mirrors

15 December 2026 · TownVista · Windows x64 · Unity 6000.7.0f1

[Build folder](../WackyTownUnityTest/Builds/TownVista) · [Pre-change file manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforeVista/SHA256.txt) · [Build log](../WackyCaptures/2026-12-15_Vista/Build.log) · [Unity test results](../WackyCaptures/2026-12-15_Vista/Tests.xml)

TownVista extends TownBreeze. Press C to cycle to driver view in Joyride or a race. The exterior paint selection carries through to the hood and mirror shells. The dashboard switches are illuminated visual details with no new input bindings. The steering wheel, speed needle and ability gauge retain their previous behavior. No handling, race rules, saves or control mappings changed.

## Car designs

| Car | Windshield, hood and controls |
| --- | --- |
| Puddle Jumper | Teal trim, round mirrors, stitched button patches and three rotary dials |
| Zippity | Swept pillars, red mirror trim, twin cream racing stripes, vents and rectangular rockers |
| Sundae Supreme | More upright pillars, scalloped mirror caps, sprinkle stripes and candy buttons |
| Hot Dogger | Amber piping, gold mirror caps, raised bun rails, mustard zigzag and toggle levers |

The 3D hood section and pillars are aligned to the driving camera. They have no colliders. The hood is a separate driver-view mesh because the exterior vehicle is hidden while driving from the seat. CabinTrim.cs builds the additional geometry once per cabin. DriverCabin.cs continues to draw the animated wheel and instruments. ChaseCamera.cs gets the selected paint from TownView.cs for town driving or TrackCar for track racing. Leaving the seat or disabling the chase camera releases the cabin and mirror resources.

## How the mirrors work

RearMirrors.cs places one camera at seat height looking backward with a small downward tilt. It renders the world to a shared texture with shadows, MSAA and post-processing disabled on that camera. Each glass pane gets a reversed portion of the panorama. The middle 12% overlaps to keep a following car visible in both mirrors. The two views have a common origin, so they approximate side mirrors without fully separate left/right parallax. Cabin meshes draw only for the driving camera to avoid rendering the glass into itself.

Resources/RearGlass.shader adds rounded corners, a slight cool tint and edge highlights. ScenicGraphics.ActiveTier lets the texture resize on preset changes. Off-camera updates stop when leaving the seat. The mirror refresh limits are independent of the main rendering frame rate.

| Preset | Rear texture | Maximum refresh | Main render sample | Mean |
| --- | --- | --- | --- | --- |
| High | 672 × 192 | 30 Hz | 497 frames in 2.534 s | 196.1 FPS |
| Medium | 504 × 144 | 20 Hz | 564 frames in 2.531 s | 222.8 FPS |
| Low | 336 × 96 | 12 Hz | 669 frames in 2.530 s | 264.5 FPS |

These samples came from a stationary daytime cockpit facing Sunset Cove on an RTX 2060 SUPER at 1920 × 1080 after the editor tests ended. High was restored. Treat the measurements as a quick check. They cannot predict a busy race, frame-time spikes or an older GPU. Low may look less fluid in the mirrors.

## Verification

- The final incremental Windows build completed with zero errors and zero warnings. The final EditMode run passed 100 of 100 with none skipped. MirrorTests.cs covers left/right reversal and overlap, banked orientation, shader availability and preset scaling.
- The opt-in FrontEnd.cs tour checked one live rear camera and a created texture at every quality tier, while steering at Mill Bend, on the grid and as the race began. Switching to chase view left zero mirror cameras in both Joyride and a stunt race. The run includes a moving steering shot and a standing race start. No full race or long endurance run was performed.
- Reviewed 35 PNGs from four final player runs. The first pass led to moving mirrors up and inward and separating switches from the trim. All four cars were checked in town and on the bridge, with Hot Dogger also checked at night. The requested 1280 × 960 run produced 2560 × 1440. A separate 1024 × 768 run confirmed the 4:3 layout. The wheel and instruments look narrower at 4:3 because the dashboard compresses horizontally. Consider preserving their proportions separately from the surrounding trim in a later layout pass.
- All test players exited normally. Player logs still contain the D3D12 info queue diagnostic and a large collision triangle warning seen before this change. No runtime exceptions, mirror test failures or shader errors were logged. Custom paint combinations, ultrawide displays and older GPUs remain unverified.

[Race and preset log](../WackyCaptures/2026-12-15_Vista/FinalPlayer.log) · [1080p cars](../WackyCaptures/2026-12-15_Vista/SeatsPlayer.log) · [1440p cars](../WackyCaptures/2026-12-15_Vista/CompactPlayer.log) · [4:3 cars](../WackyCaptures/2026-12-15_Vista/StandardPlayer.log)

For a future visual test, the existing `-cabinShots` flag captures the four models. The new `-vistaShots` flag checks preset changes, steering, race view and camera cleanup. Each works separately with `-graphicsShots <absolute-output-folder> -noaudio -screen-fullscreen 0 -screen-width 1920 -screen-height 1080`. Both exit automatically.

## Local handoff and rollback

The backup contains 1,281 verified files. Both source copies matched the isolated project before editing. After testing, nine files were synchronized and hash-checked in WackyPort/unity/WackyTown/Assets and WackyTownUnityTest/Assets/WackyTownPort. All 201 files copied to the build folder matched. The scoped Git whitespace check passed. No commits or remote changes were made.

TownBreeze remains available for immediate comparison. Before reverting source, compare against the manifest and preserve later work. The five modified files under Scripts/Game are ChaseCamera.cs, DriverCabin.cs, TownView.cs, ScenicGraphics.cs and FrontEnd.cs. Restore those from the corresponding tree in WackyTownUnityTest/Backups/2026-12-15_BeforeVista for a full rollback. The four new files are Scripts/Game/CabinTrim.cs, Scripts/Game/RearMirrors.cs, Scripts/Game/Resources/RearGlass.shader and Tests/Editor/MirrorTests.cs. Set those aside along with any Unity-generated metadata if reverting the entire change.

## In-game screenshots

- [chase 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/chase_1920x1080_de060ed8.png)
- [mirror-high 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/mirror-high_1920x1080_de060ed8.png)
- [mirror-low 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/mirror-low_1920x1080_de060ed8.png)
- [mirror-medium 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/mirror-medium_1920x1080_de060ed8.png)
- [race-chase 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/race-chase_1920x1080_de060ed8.png)
- [racers 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/racers_1920x1080_de060ed8.png)
- [starting-grid 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/starting-grid_1920x1080_de060ed8.png)
- [steer 1920x1080](../WackyCaptures/2026-12-15_Vista/FinalScreens/steer_1920x1080_de060ed8.png)
- [hotdog-bridge 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/hotdog-bridge_1920x1080_de060ed8.png)
- [hotdog-driver 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/hotdog-driver_1920x1080_de060ed8.png)
- [jumper-bridge 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/jumper-bridge_1920x1080_de060ed8.png)
- [jumper-driver 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/jumper-driver_1920x1080_de060ed8.png)
- [night-cockpit 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/night-cockpit_1920x1080_de060ed8.png)
- [sundae-bridge 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/sundae-bridge_1920x1080_de060ed8.png)
- [sundae-driver 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/sundae-driver_1920x1080_de060ed8.png)
- [zippy-bridge 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/zippy-bridge_1920x1080_de060ed8.png)
- [zippy-driver 1920x1080](../WackyCaptures/2026-12-15_Vista/SeatsScreens/zippy-driver_1920x1080_de060ed8.png)
- [hotdog-bridge 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/hotdog-bridge_2560x1440_de060ed8.png)
- [hotdog-driver 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/hotdog-driver_2560x1440_de060ed8.png)
- [jumper-bridge 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/jumper-bridge_2560x1440_de060ed8.png)
- [jumper-driver 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/jumper-driver_2560x1440_de060ed8.png)
- [night-cockpit 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/night-cockpit_2560x1440_de060ed8.png)
- [sundae-bridge 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/sundae-bridge_2560x1440_de060ed8.png)
- [sundae-driver 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/sundae-driver_2560x1440_de060ed8.png)
- [zippy-bridge 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/zippy-bridge_2560x1440_de060ed8.png)
- [zippy-driver 2560x1440](../WackyCaptures/2026-12-15_Vista/CompactScreens/zippy-driver_2560x1440_de060ed8.png)
- [hotdog-bridge 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/hotdog-bridge_1024x768_de060ed8.png)
- [hotdog-driver 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/hotdog-driver_1024x768_de060ed8.png)
- [jumper-bridge 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/jumper-bridge_1024x768_de060ed8.png)
- [jumper-driver 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/jumper-driver_1024x768_de060ed8.png)
- [night-cockpit 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/night-cockpit_1024x768_de060ed8.png)
- [sundae-bridge 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/sundae-bridge_1024x768_de060ed8.png)
- [sundae-driver 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/sundae-driver_1024x768_de060ed8.png)
- [zippy-bridge 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/zippy-bridge_1024x768_de060ed8.png)
- [zippy-driver 1024x768](../WackyCaptures/2026-12-15_Vista/StandardScreens/zippy-driver_1024x768_de060ed8.png)
