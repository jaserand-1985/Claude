# Wacky Town Rampage | Unity visual review

14 December 2026 · Unity 6000.7.0f1 · URP 17.7.0 · Windows DX12 · WackyPort at 3704b1f

**Scope**  Review of existing Windows builds and local files. No source, scene or build changes. The companion PDF contains the three captured frames and proposed garage layout.

## Wacky Town Rampage

The fabric and silhouettes give this game a clear identity. The Windows build still needs a pass on lighting, depth and interface design before I would call its visuals ready for release.

### Keep the handmade details

The stitched rear window, padded rails and turquoise body are easy to recognize. The ribbed road competes with the car, the wheels have little visible contact shadow, and the distant course fades into a grey band. Judge this demo separately from the Town scene.

### What changed since December 13

Thirteen commits followed 4c6630d. Game.unity now starts the Town player and the three custom shaders are included. I saw the title and garage in the player. Special abilities and pause/camera buttons are wired in code. I could not launch Joyride from the visible controls.

**RECOMMENDED ORDER**  Fix the garage and save the lighting effects correctly. Repair the town mesh ranges, then compare lighting on the same car and street before adding effects or rebuilding art.

## Make the garage usable

Open Town and select Joyride. The opaque panel covers the car, the selector overlaps the colour swatches, and both Back and Let’s go! are outside the visible window.

On the 1920 × 1080 design canvas, the bottom edge is y = -540. The buttons are centred at -600 and are 110 units high. Even their top edge is at -545. The whole row misses the screen at 16:9. See `MenuView.cs 201-203`.

### Give the car its own space

Use two columns in landscape. Frame the selected car in an unobstructed three-quarter view on the left. Put controls on the right with a fixed action row inside the safe area. Let long descriptions scroll independently. Give stats, swatches and arrows separate rows and a visible focus state.

`Scripts/Game/MenuView.cs 136-203, 309-335   /   UiKit.cs 20-29, 129-144`

**ACCEPT WHEN**  Both actions work with the mouse. Every player car and paint choice stays visible. Check 1280 × 720, 1920 × 1080, 2560 × 1440, 16:10, ultrawide and a phone safe area. Test both garage tabs.

## Bring the stitching into the menus

The town has quilted towers, awnings and a clock landmark. The plain rectangular menu hides much of that character. The title itself is missing its first line.

### Restore the full title and protect its contrast

MenuView creates the first logo text but never assigns “Wacky Town”. UiKit initializes it to an empty string. Restore the name, put the tagline on a cream fabric patch and move the footer clear of the lower edge. Use a side-by-side title and menu on wide screens to reveal more of the clock tower.

`Scripts/Game/MenuView.cs 109-122   /   UiKit.cs 57-70   /   www/index.html`

### Reuse the original typography and fabric language

The web version uses Luckiest Guy for display text and Fredoka for body copy. Build TextMesh Pro assets from suitable licensed font files and keep the notices. Use rounded felt buttons, an inset stitched edge and a short pressed state. Make keyboard focus visible without changing the chosen paint colour.

`www/style.css 15-48, 54-58   /   www/fonts/LICENSES.md   /   UiKit.cs 129-144`

**ART CHECK**  At thumbnail size the full game name and the main action should read first. At full size, seams and yarn should reward a closer look. Keep the animated skyline visible while text stays legible.

## Repair the saved lighting setup

The Game camera enables post-processing and its global Look volume points to GameLook.asset. The saved asset has four null component references. A successful build did not catch this.

The missing overrides are Tonemapping (ACES), Bloom (0.25 intensity), ColorAdjustments and Vignette (0.18 intensity).

### Persist all four overrides and repair existing profiles

LookSetup adds components in memory. The editor must also attach each new component to the saved profile with AssetDatabase.AddObjectToAsset. On repeat runs, remove null slots, add only missing types and preserve valid custom settings. Mark changed assets dirty, save and reload. Setup currently skips repairs if the asset exists.

`Scripts/Editor/LookSetup.cs 32-41, 65-90   /   Assets/Settings/GameLook.asset 15-19`

### Test the actual saved result

After a fresh editor restart, load the profile and verify four persistent, active overrides with the intended parameters and no duplicates. Run setup twice. Compare a fresh Town build with grading off and on from the same camera. Compare Neutral and ACES before picking a grade. The web renderer uses Neutral. Check cream highlights, turquoise paint and red rails.

`Unity Core RP: VolumeProfile.cs 49-56, 120   /   VolumeProfileFactory.cs 70-74, 109`

### Fix 49 overlapping submesh warnings

During Town startup, Unity logged 49 warnings about submesh 2 overlapping submesh 1. Both LOD1 and Shadow start at sewn.S0. Keep the shared vertices, append a separate copy of the shadow indices and point the shadow descriptor there. Update tests to compare triangle content and require disjoint ranges. This warning alone does not establish the cause of the faint car shadow.

`Scripts/Game/TownChunkMesh.cs 22-25   /   Tests/Editor/TownChunkMeshTests.cs 77-88`

Use half-open ranges LOD0 [0, S0), LOD1 [S0, End), Shadow [End, End + S1 - S0). Verify all 49 chunks and require zero overlap warnings.

### Unity references

[Saving sub-assets](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AssetDatabase.AddObjectToAsset.html)

[Submesh index ranges](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Mesh.SetSubMesh.html)

[Custom URP shadows](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/use-built-in-shader-methods-shadows.html)

## Give the car weight and depth

Keep the current URP renderer. A stronger sense of scale can come from better light direction, contact shadows and a clearer route through the landscape.

### 01   Match fabric lighting to the sky

The main light reaches the plush shader, but its ambient RGB is fixed at (0.28, 0.28, 0.31) and uNight stays zero. Feed the shader linear sky and ground colours, blend by surface normal, and send the active night factor from SkyView. Test soft warm window lights at dusk. Restore the pattern 10 sign atlas so shopfronts help navigation.

`Shaders/PlushFabric.shader 67, 261, 471, 490, 522, 567-590   /   Scripts/Game/SkyView.cs 54-136`

### 02   Check the tire shadows in the full game

Use the Frame Debugger to confirm the car casts into the main shadow map and the road receives it. Check shadow attenuation at the tire, cascade coverage and bias. Only if grounding is still weak, try a subtle road-aligned contact patch that fades as the car lifts. Avoid a second dark shadow under jumps or on loops.

`PlushFabric.shader 567-575, 595-645   /   TownView.cs 968-976, 1044-1046`

### 03   Separate the road from the horizon

In LoopDemo12 the next bend and backdrop dissolve together. Compare against the same place in Game first. The demo uses exponential-squared fog while Game sets linear distances. If the problem persists, retain a darker middle-distance silhouette, blend the horizon into the fog and ease distant rib contrast. Check for shimmer in motion.

`SampleScene.unity 17-20   /   SkyView.cs 86-149   /   FabricTextures.cs 20-31`

### 04   Make the materials distinct at driving distance

Keep felt broad and matte. Let the bumper and vinyl window catch a narrower moving highlight as the car turns. Test all four cars against sun and shade. Keep the stitches legible without turning every seam into a bright outline.

`PlushFabric.shader 54-64, 577-585   /   FabricTextures.cs 20-31`

### What to return for sign-off

Send matched before/after frames of the title, garage, a daylight intersection, the same street at sunset and night, and Loop-de-Loom at the start and crest. Include a short driving clip, a clean startup log and CPU/GPU frame times on the same hardware. Measure the mobile profile separately.

`PC asset: 4x MSAA, 120 m shadows   /   Mobile asset: 1x, 50 m   /   DX12: RTX 2060 SUPER`

### Evidence and limits

All 120 port assets matched the test project after normalizing line endings. The saved EditMode report shows 55/55 passes. Town built with zero warnings and LoopDemo12 with two. I opened both existing builds. I did not rebuild, rerun the suite, drive a full race, profile frame times or test mobile, night lighting or the Three.js build live.

### Path guide

Code paths start under WackyPort/unity/WackyTown/Assets. In WackyTownUnityTest, the copied scripts and shaders live under Assets/WackyTownPort. Scene and profile references are relative to WackyTownUnityTest/Assets. Web paths start under WackyPort/wacky-town-rampage.

The Town capture came from Builds/Town/WackyTown.exe. The driving view came from Builds/LoopDemo12/WackyTown.exe. Keep the two scene baselines separate.
