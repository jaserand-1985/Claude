# Intersection impacts and wreck feedback

Local follow-up for Claude · 14 December 2026 · Windows player 8a540a12

**Correction to the previous review.** The daylight and night lighting in TownGraphics rendered, but the review missed that the player was failing to draw the town's GPU-instanced objects. This includes moving cars that can still hit the player. Treat that build as a baseline only.

## What to run

[Play TownVisibility](../WackyTownUnityTest/Builds/TownVisibility/WackyTown.exe) with no command-line arguments. This is a separate comparison build using the same 127 C# and shader source files as TownGraphics and one additional instanced material. Normal play uses the same save location as the other Town builds. The diagnostic players used an in-memory bank and muted audio. Do not distribute or test gameplay with the instrumented IntersectionCheck or InstanceCheck executables.

| Before | With the instanced material |
| --- | --- |
| ![Original street](../WackyCaptures/2026-12-14_CodexGraphics/Screens/04-day_1920x1080_5d6b52df.png) | ![Traffic and street lights](../WackyCaptures/2026-12-14_CodexGraphics/Visibility/Screens/04-day_1920x1080_8a540a12.png) |
| ![Forced wreck without debris](../WackyCaptures/2026-12-14_CodexGraphics/IntersectionCheck/Screens/02-normal-wreck_1920x1080_1aa7e619.png) | ![Forced wreck with debris](../WackyCaptures/2026-12-14_CodexGraphics/InstanceCheck/Screens/02-normal-wreck_1920x1080_668d7cdd.png) |

## Make the fix survive a rebuild

The main Unity project and WackyPort source files are unchanged by this investigation. The tested [PlushInstanced.mat](../WackyCaptures/2026-12-14_CodexGraphics/Visibility/PlushInstanced.mat) and [its meta file](../WackyCaptures/2026-12-14_CodexGraphics/Visibility/PlushInstanced.mat.meta) are beside the build logs. For this local project, retain that material in Assets/Resources. For a reproducible port, have GameBuildSetup create or validate a material asset there using Shader.Find("WackyTown/Plush Fabric"), enableInstancing = true and the PLUSH_TINT keyword. Resolve the shader by name in other projects because asset GUIDs may differ. Check that the asset exists and the shader, keyword and instancing flag are correct before building. Preserve the existing runtime batches.

The original shader was on the always-included list, but all the instanced materials were created at runtime. A regular individual draw rendered previously invisible props. Adding an instancing-enabled material to Resources restored the normal batched path. A passing Editor test or SystemInfo.supportsInstancing alone does not verify the player. Include a player capture that checks traffic, people, trees, props and visible debris. [Unity graphics settings](https://docs.unity3d.com/6000.0/Documentation/Manual/class-GraphicsSettings.html)

## Evidence and remaining risks

- The shipped car code completed 3,168 straight junction tests with no detected static hit or vertical step larger than 0.19 m. Tests used a Puddle Jumper in lanes at offsets −3, 0 and +3 m at initial speeds of 12, 30 and 52 m/s, both directions where a through road exists. These tests excluded props, traffic, turning and drifting.
- In a separate scripted Joyride simulation, a sedan placed at game coordinates (0, 3) slowed the car from a 30 m/s approach to 18.1 m/s at impact, generated 10 puffs and awarded +20 BUMP! The same crossing with the sedan disabled was clear. Invisible traffic is a strong explanation for repeated impacts. No exact user route was captured.
- In the instrumented player, forced Joyride wreck and reward events produced a banner, a points line and 50 active particles. They were invisible before the material fix. With the fix, white stuffing and coloured scraps were visible. In Joyride, wrecking yourself resets the combo. It gives no automatic points award. Stunt Park still has a separate issue. TownView's stunt wreck handler calls StuntWreckSound without the town debris burst. UpdateStunt does not run the town particle draw path. Add a dedicated effects path there.
- Offline 48 kHz rendering of the shipped smash, impact and wreck routines produced nonzero audio. Output through the player's audio mixer and the timing of live effects remain unverified. Check actual play with sound enabled. Inspect combo changes and popup visibility during consecutive hits.
- The clean comparison build completed [11 silent captures](../WackyCaptures/2026-12-14_CodexGraphics/Visibility/Screens/) and exited with code 0. There were two existing TextMesh Pro shader warnings and the usual D3D12 info queue message. No final player exception appeared. The previous EditMode suite was not rerun for this material-only comparison.

## Handling investigation

The Game scene runs custom car integration. CarConstants.Gravity is 15 m/s² in town. The stunt rider receives TrackBuilder.DefaultGravity of 12 m/s². Unity's project gravity is −9.81 m/s². A full stock Spring Jump on a flat street reached 4.36 m, touched down at 1.533 s and settled at 1.867 s after the rebound. Changing only the project gravity cannot alter the current solver.

TrackRider.Pose reconstructs position and up from the road frame. Ground checks the load for detachment, clamps the drive grip multiplier to at least 0.45 and applies extra loop guidance. A wheel can never independently lift off in this model. Prototype a dynamic Rigidbody with four suspension contacts against a continuous road collider. Use a single motion authority, gravity in flight and force limited by wheel load. Measure takeoff, landing, banks in both directions, unloaded crests, loops and gap clearance before replacing current handling. Preserve checkpoint logic, AI, saved upgrades and the option to compare against the arcade model.

