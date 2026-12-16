# Wacky Town Rampage | Gameplay, HUD and menu review

**Developer handoff for Claude · 14 December 2026 · Follow-up to the first visual review**

Reference revision **1358afd**, Windows Town player, Unity 6000.7.0f1 / URP. The companion PDF includes live frames and detail views. Use this as a review of that revision. If the branch has advanced, reproduce the issue before editing. Preserve gameplay, physics, save data and the current art direction.

**Paths**  Code references are under WackyPort/unity/WackyTown/Assets. Game files are under Scripts/Game unless a different folder is named. In WackyTownUnityTest, the copied code is under Assets/WackyTownPort. The reviewed executable is Builds/Town/WackyTown.exe.

## Gameplay, HUD and menu review

The stitched menus now feel at home in Fluffington. The next build should make the road easier to read, preserve the chosen car colour and keep every driving prompt clear of the controls.

**Verified progress**  The title, garage, HUD, course picker and pause menu use the new styling. The four GameLook overrides are saved. No SetSubMesh overlap warning appeared in the reviewed player log. The earlier missing launch buttons are visible and Joyride opens.

**P1  Fix two visible defects first**  The minimap covers part of the opening Joyride tip. The Puddle Jumper has a white body beneath a turquoise selection. See pages 2 and 3 for code references and test steps.

**P1  Make the cars and next turn stand out**  Start with the light under the tires, the strong road ribbing and the arrow over the starting grid. Compare changes from the same camera. Keep the distinctive silhouettes, cloth seams and bunting.

**P2  Finish the controls and menu details**  Fit the garage car inside the available space, reserve room for the hovered course row and keep the stitched cards. Add texture only after the controls are easy to read.

**PROGRESS SINCE THE FIRST REVIEW**  Game starts, both garage actions are visible, and Joyride opens. The four lighting effects are present on disk. The latest build record shows zero errors and warnings. The saved EditMode run passed 62 of 62 tests. All 125 C# and shader files match the test project.

## Keep the opening tip clear

I reproduced a collision between the minimap and the Joyride instructions in the latest player. The seven-second driving capture misses it because the message is already gone.

**Reproduce**  Title → Joyride → Let’s go! Leave the car still and capture at 2.5 seconds and again at 7 seconds. The message is scheduled at 1.6 seconds and lasts 3.2 seconds. Capture times should follow gameplay time.

### 01   Reserve a message area beside the map

At 1920 × 1080 the map spans x = 40 to 340. The centred 1500-unit message starts at x = 210. Reserve the map edge plus a 24-unit gap on the left and mirror it on the right. That leaves 1192 units before touch controls. Wrap to two lines and measure the rendered text against actual safe-area bounds.

Code  `JoyrideHud.cs 22, 84, 188-191   /   MinimapView.cs 18-19, 60-70   /   Driving/JoyrideMode.cs 108`

Suggested shorter tip: “Smash props and collect golden buttons. Stay ahead of the Fuzz!” Keep the ability meter above it. If the safe area is tighter, reposition the message instead of shrinking the font.

### 02   Give each mode the space it needs

The score patch is 560 × 200 and the speed patch is 340 × 112. Both leave a lot of empty space at rest. Use fixed widths by mode, sized for a long score, combo and three-digit speed. Keep the readout stable as values change. Show place first in races and time first in Beat the Clock.

Code  `JoyrideHud.cs 67-85, 196-226, 308-325`

### 03   Make the map and special readable at a glance

The 64-pixel disc mask stretches to 300 units and has visible steps. Use a smoother mask, a thin dark rim and a larger high-contrast player arrow. Add a ready symbol alongside colour. Replace the fixed Q label in the HUD and garage with the active binding or a touch cue.

Code  `MinimapView.cs 41-70, 90-94   /   JoyrideHud.cs 248-260   /   FrontEnd.cs 385   /   DriveInput.cs 28-66`

**ACCEPTANCE CHECK**  Capture at 2.5 seconds and 7 seconds after launch. The tip starts at 1.6 seconds and lasts 3.2. Check no overlap with the map, damage meter or pedals. Repeat with gamepad, touch and a long translated string.

## Carry the chosen paint into town

The selected turquoise swatch matches the cabin trim. The Puddle Jumper’s main body and roof appear pale grey in the garage and on the street. Trace the tint before adjusting scene exposure.

### 01   Pass the tint through the town conversion

TownView asks CarModels for a tintable body. TintFleece makes those panels white until they receive a colour. TownFrame converts the mesh without that colour and TownView draws it with the plain plush material. TrackCar already passes the linear colour to PlushMesh.From. This is the likely cause of the mismatch.

Code  `TownView.cs 876-883, 956-968, 992-1001   /   TownFrame.cs 13-16   /   TrackCar.cs 218-225`

Candidate replacement inside TownView.CarPartsOf, after creating built. Use body in the existing CarParts initializer. This is a review suggestion and has not been compiled.

```csharp
var paint = PlushMath.LinearFromHex(colour ?? CarModels.DefaultColour(type));
var mesh = PlushMesh.From(built.Body, paint).MirrorZ(false);
var body = PlushCar.ToMesh(mesh, "Car " + type);
```

### 02   Keep the fix local to the player and rivals

Use body in the cached CarParts entry. Preserve the town mirror and the existing colour cache key. Traffic uses a separate instanced tint. Leave that path alone. Check glass, button wheels, lamps and stripes for accidental recolouring or a second tint.

Code  `Scripts/Plush/CarModels.cs 88-101, 195-206   /   PlushBuilder.cs 864-880   /   TrafficView.cs 47`

**ACCEPTANCE CHECK**  Compare turquoise and red on the same car in the garage, Joyride and Stunt Park. Check all four player cars. Add a town mesh test that checks a tintable panel changes while a fixed-colour part stays constant.

## Give the street depth at speed

The quilted facades, cotton-ball antenna and fabric awnings already establish the scale. The road texture and weak tire contact make the cars feel detached from the street.

### 01   Ground the wheels before adding effects

Compare the player and the ice-cream van at the start gate. Inspect the main light shadow pass, the road receiver, attenuation and bias. If the tires still look detached, try a soft contact patch aligned to the road normal. Fade it with clearance and disable it in the air. Keep the body’s diffuse light broad and the vinyl highlights tighter.

Code  `TownView.cs 956-976, 1044-1046   /   Shaders/PlushFabric.shader 567-590, 595-645`

### 02   Let the time of day reach the fabric

The shader uses constant ambient RGB and fixes uNight at zero. Feed it linear sky and ground colours from SkyView, blend by surface normal and pass the active night factor. Use a few warm windows and clock faces as landmarks. Restore pattern 10 shop signs using the original sign data.

Code  `Shaders/PlushFabric.shader 67, 261, 471, 490, 522, 574   /   SkyView.cs 54-136`

### 03   Keep the route clear through a turn

Reduce the road’s rib contrast with distance. Keep the lane paint sharp. In Button Dash, the translucent orange arrow crosses a rival and the antenna during the countdown. Delay it until GO or move it above the silhouette, then add an ink edge. Keep the open-route choice in town.

Code  `RaceMarks.cs 18-20, 143-151, 180-193   /   FabricTextures.cs 20-31   /   Shaders/PlushFabric.shader 183-195`

**ACCEPTANCE CHECK**  Compare day, sunset and night from the same intersection. Check a straight, turn, jump and bank in motion. Tires should sit on the road, the next gate should stand out and fabric detail should stay stable at speed.

## Keep the felt. Refine the framing.

The two-column garage, animated mode cards, bold headings and rounded controls work well together. Focus the next pass on the spaces where the art and controls compete.

### 01   Keep the car inside its preview area

At different points in the orbit, the index crosses a headlamp or wheel and the swatches cover the bumper. Move the index beside the car name. Fit the full rotating model, including tall roof ornaments, between the arrows and above the swatches. Start with a small camera pullback from the current 6.8 m radius.

Code  `FrontEnd.cs 113-116, 447-469   /   MenuView.cs 198-220`

### 02   Stop the selected course from clipping

The hovered Grand Fluff Tour row loses its rounded sides at the scroll mask. The layout stretches rows to the viewport, then focus adds 5% scale. Give the content horizontal padding or keep the outer row fixed and animate the inner plate. Budget for the shadow and focus ring as well.

Code  `UiKit.cs 92-117   /   MenuView.cs 186-191, 392-404   /   PlushButtonFeel.cs 18-20, 53-61`

### 03   Use the existing artwork to identify modes

The cream badge discs look soft at desktop size. Sharpen the silhouette and add restrained felt grain to the coloured cards. Give each course a small cached route sketch or landmark beside the number. Preserve the checkpoint count, personal best and scroll hint. Avoid decorative detail under text.

Code  `MenuView.cs 367-404, 551-566   /   UiKit.cs 244-328   /   Scripts/Town/StuntMinimap.cs`

### 04   Make the garage copy match the controls

Replace “any time” with “Jump when grounded. More charge means more height.” Show the active binding once beside the ability name.

Code  `FrontEnd.cs 384-385   /   Scripts/Driving/Car.cs 228-245`

**ACCEPTANCE CHECK**  Run one full rotation for every car in both tabs. Check the first and last course rows with mouse and pad focus. Keep the title readable at phone size. The automatic title image was very dark, while the live title was clear.

## What to verify in the next build

Keep the working menus and gameplay intact. Compare small changes with matched captures from a standalone build. Use the checks below to decide when a change is ready.

### Next-build checklist

- [ ] **Capture the moments the tour misses**  Wait for the first fully visible title after startup. Keep the existing seven-second driving image and add an early tip frame, a race countdown, GO, a low-time warning and results. Save each with the build ID and viewport size.

- [ ] **Stress the HUD while inputs change**  Test score plus combo, a chase, low stuffing, a charging special, and a checkpoint with three-digit speed. Check keyboard, controller and touch prompts. Confirm pause, resume, restart and return to title without consuming an ability.

- [ ] **Verify the actual graphics options**  The menu currently routes quality to sky and fog, with Auto defaulting to High. Either describe that scope or tie each choice to measured quality settings. Reapply the active park tint after a time or quality change. Check the same course before and after returning to town.

- [ ] **Return evidence before approving the art**  Compare 1280 × 720, 1920 × 1080, 2560 × 1440, 2560 × 1080 and a phone safe area. Include a short motion clip, test results, startup warnings and matched CPU/GPU frame times. Identify the device, quality mode and any untested target.

Code  `FrontEnd.cs 285-300, 507-535   /   TownView.cs 320-325, 899-909   /   SkyView.cs 86-109, 138-151`

**REVIEW SCOPE    /    14 DEC 2026**  Live Windows checks covered the title, garage, Joyride opening, pause, course list and Button Dash countdown. The build and 62-test results are existing records. I did not rebuild, finish a race, confirm Spring Jump activation, profile performance or test a controller, phone or night scene. Lighting changes are recommendations.

### Reproduction notes

- Existing saved captures: Documents/WackyCaptures/2026-12-14_after_hud. Use 07-driving.png as a settled comparison only. The title screenshot in the standard tour was almost black. The title was readable in the live player, so check screenshot timing before changing exposure.

- The live Windows review used a 2560 × 1440 window capture. The PDF contains the early Joyride message, race countdown, hovered course, title and garage. The layout arithmetic above uses reference-canvas units, not device pixels.

- Current checks: GameLook.asset contains Bloom, Tonemapping, ColorAdjustments and Vignette. Builds/Town/build_result.txt reported success with zero errors or warnings. The player log had no SetSubMesh warnings. It did include a D3D12 info-queue query failure. The player rendered and accepted menu input.

- Scope: do not change controls, handling, gravity, progression, colour choices or save keys as part of UI polish. For input prompts, display the existing binding. Use an isolated save for earned-points and upgrade checks.
