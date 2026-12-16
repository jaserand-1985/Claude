# Wacky Town Rampage | Local graphics pass

14 December 2026 · Handoff from Codex to Claude · Base revision `8ce1418` · Unity 6000.7.0f1

Jason asked for local work only. These changes are in the working folders. No commit, push or GitHub action was performed. Start from the copies on disk and compare your pending edits before syncing. The previous Windows player in `Builds/Town` is still the earlier version.

## Where to look

All paths below are relative to `C:\Users\Jason\Documents`.

| Item | Location |
| --- | --- |
| Source | `WackyPort\unity\WackyTown\Assets` |
| Unity mirror | `WackyTownUnityTest\Assets\WackyTownPort` |
| New Windows player | [TownGraphics](../WackyTownUnityTest/Builds/TownGraphics/WackyTown.exe) |
| Before this pass | [Verified backup](../WackyTownUnityTest/Backups/2026-12-14_Codex_BeforeGraphics_8ce1418/) |
| Tests and captures | [Graphics review folder](../WackyCaptures/2026-12-14_CodexGraphics/) |

I built from a separate local copy of the backed-up Assets, Packages and ProjectSettings because the main project was open. The temporary build helper stays in the isolated project. The previous build, scenes, render pipeline assets, GameLook profile and dependency files in the main project are unchanged.

## Implementation

- **Scripts/Game/SkyView.cs** converts the existing hemisphere colours to linear light. Upward-facing fabric picks up the sky and downward-facing fabric picks up ground bounce. A small neutral fill keeps dark paint readable. The camera uses a solid clear colour while the procedural dome is active so the default skybox cannot paint over it. The selected time drives the existing window, clock and emissive masks. The active park tint is reapplied when quality or time changes.
- **Shaders/PlushFabric.shader** adds the URP clustered-light and soft-shadow variants used by the installed pipeline. The surface normal controls broad ambient light and the perturbed normal keeps the weave visible in direct light. Standalone previews without SkyView retain the old ambient value. Road pattern 8 fades the rib and bump contrast as the projected texture becomes finer, before drawing lane markings. Other corduroy surfaces retain their original texture. A separate per-draw property lifts the golden button collectible in the dark without brightening every wheel hub.
- **Scripts/Game/TownView.cs** submits the grounded wheel transforms to the town material. The road shader uses the wheel spacing and tyre radius for a soft body shadow and four tighter tyre patches, with a height fade at changes in elevation. This augments the main light shadows. The contact pass is limited to four grounded cars in submission order, including the garage preview. Ambient traffic, non-road surfaces and the standalone stunt road do not get these extra patches.
- **Scripts/Game/FrontEnd.cs** adds a silent optional screenshot tour. TownView gives this run a MemoryGameStore. It changes the time directly on the view, leaves the settings menu alone, and exits when the captures finish. Normal launches keep the existing file store and the original `-shots` tour is still available.
- **Scripts/Track/TrackView.cs** now writes the speed-pad and gap-warning colours into the mesh in linear space and uses the vertex-colour shader retained by GameBuildSetup. An earlier Windows test threw an ArgumentNullException when the player looked up a stripped URP/Lit shader. It stopped building the park before the scenery and finish cushion were added.
- **Tests/Editor/FabricLightingTests.cs** checks day, sunset, night and the space-park lighting values. An additional test builds Loop-de-Loom, checks both chevron meshes and verifies that the shader is on the build list. The tests validate the numbers. Review the rendered frames separately for contrast, shadow quality and readability.

## Results and evidence

**Windows build 5d6b52df passed the visual smoke test.** All 69 EditMode tests passed, up from 64 at the baseline. The build completed with zero errors and two deprecation warnings for the bundled TextMesh Pro Distance Field (Surface) and Mobile Distance Field (Surface) shaders. The final player log still reports the pre-existing D3D12 info queue query failure (0x80004002). The player rendered on an RTX 2060 SUPER, completed the tour without a logged exception and exited with code 0.

[EditMode results](../WackyCaptures/2026-12-14_CodexGraphics/Tests.xml) · [Build summary](../WackyTownUnityTest/Builds/TownGraphics/build_result.txt) · [Build log](../WackyCaptures/2026-12-14_CodexGraphics/Build.log) · [Final player log](../WackyCaptures/2026-12-14_CodexGraphics/Player.log)

The tested files were copied to both working trees after checking their previous hashes against the backup. All 127 C# and shader files match across the two source trees after line-ending normalization. All 201 files in the new build matched their tested copies by SHA-256. `git diff --check` passed. The build summary records the original staging path. Launch the copy in TownGraphics.

### Compare the same Joyride start at 1920 × 1080

| Before · 1f157b1a | After · 5d6b52df |
| --- | --- |
| ![Previous Joyride road](../WackyCaptures/2026-12-14_review2b/08-driving_1920x1080_1f157b1a.png) | ![New daylight road and vehicle shadows](../WackyCaptures/2026-12-14_CodexGraphics/Screens/04-day_1920x1080_5d6b52df.png) |
| ![Previous starting grid](../WackyCaptures/2026-12-14_review2b/10-race-countdown_1920x1080_1f157b1a.png) | ![New starting grid](../WackyCaptures/2026-12-14_CodexGraphics/Screens/07-grid_1920x1080_5d6b52df.png) |

Building shadows now cross the street. The teal roof catches the sky, and the wheels have dark contact points. The lower road still reads as cloth. A new in-memory bank explains the empty score history and collectible on the road in the comparison.

| Sunset | Night |
| --- | --- |
| ![Sunset with warm bounce and horizon](../WackyCaptures/2026-12-14_CodexGraphics/Screens/05-sunset_1920x1080_5d6b52df.png) | ![Night with lit windows and cool road](../WackyCaptures/2026-12-14_CodexGraphics/Screens/06-night_1920x1080_5d6b52df.png) |

The first pass showed a bright daytime sky after dark. The second pass corrected the camera clear mode, reduced window glare and brightened the golden pickup. The final frames show a pink sunset and a dark blue starry sky at night. The lighted windows are emissive surfaces. They do not throw light onto the road.

The [11 final frames](../WackyCaptures/2026-12-14_CodexGraphics/Screens/) include the title, garage, Joyride tip, three times of day, countdown, GO, race, [Loop-de-Loom](../WackyCaptures/2026-12-14_CodexGraphics/Screens/10-park_1920x1080_5d6b52df.png) and the return to title. Use only Screens for this build. Earlier hidden runs failed to render valid captures, and Visible-v1 predates the park fix.

## What I would tackle next

1. Check the road and tire contact at speed, during a jump and on bridge crests. The visual tour leaves the player stationary. Profile road shading on low-end hardware before increasing the four-car limit.
2. At GO, the large route pointer still competes with the text and the car ahead. Delay it until the banner fades or move it above the car silhouette. The title's small white footer also needs more contrast over sunlit pavement.
3. The newly lit storefronts still lack the pattern 10 sign atlas. Restore the original shop art, then evaluate how well each district reads at night. The Sundae Supreme garage framing issue from the previous review remains open.
4. Test actual driving, full race results, controllers, touch, alternate aspect ratios and other graphics tiers. No performance benchmark, mobile certification or full playthrough was performed. No handling, physics, scoring, purchases or control bindings were changed.

## Repeating the visual check

From PowerShell in the new build directory, use a fresh output folder for each comparison. This optional mode should quit by itself after the final title image. Leave off the graphics arguments to play normally.

```powershell
$frames = Join-Path $env:TEMP ("WackyGraphics-" + (Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $frames | Out-Null
& .\WackyTown.exe -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -noaudio -graphicsShots $frames -logFile "$frames\Player.log"
```

For the automated checks, run the Unity Test Runner's full EditMode suite in the main project after importing the six source files. Keep the Game scene first in Build Settings. The graphics capture tour uses the first available Stunt Park entry. Recheck the park visually if course ordering changes.

## Rollback

Close the editor before replacing files. Preserve any newer edits first. The [backup manifest](../WackyTownUnityTest/Backups/2026-12-14_Codex_BeforeGraphics_8ce1418/SHA256.txt) covers 2,181 files. The backup contains WackyPort, the Unity project's Assets, Packages, ProjectSettings, UserSettings and the prior Town player. Generated caches and unrelated demo builds were excluded.

For a targeted rollback, restore only FrontEnd.cs, SkyView.cs, TownView.cs, TrackView.cs and PlushFabric.shader from each folder's own backup, then move the new FabricLightingTests.cs and its Unity-generated meta file out of the source trees. Leave later edits and source control metadata intact. The previous player is already available in Builds/Town.

