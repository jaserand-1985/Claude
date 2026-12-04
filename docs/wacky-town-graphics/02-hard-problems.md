# 2. The six hard visual problems

Each problem has the numbers that make it hard, the techniques that solve it (all required unless the cut list in 07 says otherwise), what it costs, and how we prove it is solved.

Screen numbers below assume the Medium tier: a typical 20:9 phone in landscape is about 915 x 412 CSS pixels, rendered at a pixel ratio of 1.5, so 618 pixels tall, with a vertical field of view near 60 degrees. One rendered pixel then covers about **0.0017 x distance** metres: 1.7 cm at 10 m, 3.4 cm at 20 m, 10 cm at 60 m, 25 cm at 150 m.

---

## 2.1 Fabric that holds up at speed and distance

### Why it is hard

Fabric reads through tiny detail: stitches 1.2 cm long, corduroy wales 2 to 3 cm apart, felt fibres at millimetre scale. At 20 m a stitch is a third of a pixel. Detail smaller than about two pixels does not just disappear: it flickers and crawls as the camera moves, which is the moiré visible on today's corduroy roads. Roads are the worst case, because they are seen at grazing angles where one pixel stretches across metres of surface, beyond what 8x anisotropic filtering can clean up.

### Techniques

1. **Every procedural feature has a minimum size.** Each pattern in the plush shader (stitches, seams, piping, window frames, road markings, quilting, bricks) computes its own width in pixels with `fwidth` and fades to its average color between 1.5 and 0.75 pixels. Today only stitch dashes do this.
2. **Detail fades by distance, per tier.** Full micro-normal detail to 45 m on High, 30 m on Medium, 18 m on Low; fading to flat over the next 50 percent of that distance. Beyond it the fabric is its average color with sheen and fuzz rim only.
3. **Grazing-angle damping.** Where the surface is seen at a grazing angle (dot of normal and view below 0.25), normal strength halves, so felt does not sparkle.
4. **Roughness grows with normal variation.** `roughness = max(roughness, min(1.0, length(fwidth(nT)) * 2.5))` so sheen highlights on puffy panels cannot pop from pixel to pixel.
5. **Roads lose the high-frequency ridge.** Roads move from corduroy to a new TWEED fabric: charcoal felt with soft colored flecks whose smallest feature is 4 cm. Markings become felt strips with a 6 cm stitched border that fades by rule 1 (decision D16).
6. **Texture mips stay correct.** The fabric texture array keeps trilinear filtering and 8x anisotropy; High moves to 512 x 512 layers for crisper detail up close, Medium and Low stay at 256 x 256.
7. **Large-scale variation replaces tiny detail at distance.** A low-frequency "hand-made" variation (hue plus or minus 3 degrees, value plus or minus 4 percent across 6 m) keeps far surfaces from looking flat once micro detail has faded.

### Cost

About 12 extra shader instructions per pixel for the fades, which are mostly paid back on Low and Medium because far pixels skip the detail work.

### Proof

- **Shimmer score.** The shot harness renders 30 frames of a slow dolly (0.1 m per frame) at bookmark B03 and computes the temporal Laplacian energy: the mean of |frame(t) - (frame(t-1) + frame(t+1)) / 2| in luminance, over pixels more than 40 m away. Smooth motion cancels; flicker does not. **Target: at most 50 percent of today's score.** The baseline is recorded in milestone 1.
- The owner drives Patchwork Row on their own phone at top speed and reports any crawling pattern (milestone 2 review).

---

## 2.2 Console-quality light on a phone budget

### Why it is hard

What makes a modern console game look expensive is light: every corner softly occluded, shadows reaching to the horizon, soft penumbras, warm and cool light mixing, depth in the air. Real-time global illumination costs tens of milliseconds even on consoles. Today the game has one 75 m shadow map that follows the car (nothing beyond it is shadowed), a hemisphere fill, and occlusion only from a blurred canvas of footprints and per-vertex darkening near the ground.

### Techniques

1. **Bake sky occlusion once.** At first launch a Web Worker computes how much sky each vertex and each ground texel can see, from a height field of the town (all footprints with their heights, trees as porous discs at 60 percent weight). Eight directions, six steps out to 24 m. Ground: 1024 x 1024 texels over the whole town (0.73 m each). Vertices: one byte each in the new `aBake` attribute. Cached in IndexedDB by seed and bake version. Street canyons darken toward the ground, building bases sit in soft shade, courtyards and the space under trees go dim: the single biggest step toward the look. Details in 05, section 5.6.
2. **Whole-town sun shadows from one static map.** The sun does not move within a time of day, so the whole town's shadow from the sun is rendered once into a 2048 x 2048 depth texture (0.37 m per texel across 748 m) and re-rendered only when the time of day changes. Every tier gets shadows to the horizon. Details in 05, section 5.7.
3. **Near real-time shadows only for what moves.** The near map renders cars, townsfolk, critters, props and (on High) building stand-ins, so its cost no longer scales with the town. Medium and High only; Low uses blob shadows.
4. **Soft filtering.** A rotated Poisson disc of 12 taps (High) or 8 taps (Medium) with a radius of 2.5 texels, rotated per pixel by interleaved gradient noise, gives a 10 to 15 cm penumbra near the car.
5. **Wrap lighting and fuzz rim.** Diffuse light wraps past the terminator by a per-fabric amount (0 for vinyl to 0.3 for fleece), and a fuzz rim adds a soft bright edge. Fabric stops looking like painted plastic.
6. **Atmosphere.** Exponential height fog whose color shifts toward the sun color when looking toward the sun, on every tier. Drifting cloud shadows (a scrolling low-frequency noise multiplying sunlight) on High and Medium.
7. **One grade everywhere.** The same `plushGrade()` (saturation, contrast, split toning) after tone mapping on every tier, so Low looks like the same game.

### What it will not do

No colored light bouncing between surfaces (faked with the hemisphere ground color and a warm bounce term), no moving sun, no reflections of buildings in the river.

### Cost

Bake: estimated 150 to 400 ms on a Medium phone at first launch, then cached (measured in milestone 2; the fallback if it runs over 2.5 s is today's canvas map). Static map: one render of the town at each time-of-day change. Per frame: one extra shadow lookup per pixel (4 taps on Low and Medium, 8 on High beyond the near map).

### Proof

Bookmarks B05 (downtown canyon) and B06 (suburb street) before and after, at all three tiers, scored on rubric item 3 (light quality): at least 4 of 5 at milestone 2.

---

## 2.3 Sixty frames a second in an open town

### Why it is hard

The town is 748 m across with 100 blocks, 688 street lamps, 522 trees, up to 70 townsfolk and 36 traffic cars, seen from street level where the far end of a street is always in view. Today it submits 1.5 million triangles a frame (including shadows) and keeps 71 MB of geometry, and Low builds the same geometry as High.

### Techniques

1. **Geometry diet.** Large flat panels are subdivided by need, not by habit: puff needs about 6 x 4 quads per wall face, not one every few decimetres. Targets per category:

   | Category | Today (vertices) | Target | How |
   |---|---|---|---|
   | House walls, doors, chimneys | 133k | 45k | Subdivide by panel size (one quad per 1.5 m, at least 3 x 2) |
   | House roofs | 187k | 40k | Same rule; ridge roll at 8 sides instead of 14 |
   | Trees | 129k merged | 0 merged, 6 instanced models | Instancing (D13) |
   | Traffic lights | 66k merged | 0 merged, 1 instanced model | Bulbs become a pattern on the signal box faces |
   | Awnings, fringes, signs | 59k | 25k | Fewer segments; fringe pompoms at 5 x 3 |
   | Shops and towers | 85k | 60k | Subdivide by size |
   | Grass verge and outskirts | 46k | 5k | Flat panels, no puff needed |
   | Sidewalk slabs, bridges, river | 64k | 26k | Subdivide by size |
   | New detail (piping, window boxes, rooftop clutter, Spool Tower) | 0 | 80k | |
   | **Merged town, LOD0** | **794k** | **350k at most** | |

2. **A lighter vertex.** 72 bytes become 40 (layout in 05, section 5.5), and every chunk stays under 65,536 vertices so indices are 16-bit. Town memory goes from 71 MB to about 23 MB, including the far LOD.
3. **Two levels of detail per chunk.** LOD1 skips small pieces (pompoms, doors, window boxes, piping, chimneys) and uses a third of the subdivisions. Shown beyond 160 m (High), 130 m (Medium), 100 m (Low).
4. **Instancing for everything that repeats.** Trees, traffic lights, props, critters, townsfolk, traffic, particles, light pools, glow sprites, blob shadows.
5. **One mesh per chunk.** The ground and solid meshes of each chunk merge (they were split only for shadow casting, which the static map now handles). Town draw calls halve.
6. **Static props stop re-uploading.** Props that are standing still live in per-chunk static instance buffers; only flying props are rewritten each frame.
7. **Shadow casters by need** (2.2, technique 3).
8. **Frame cap and dynamic resolution.** 60 fps cap on every phone (D21); the pixel ratio moves in steps of 0.1 inside each tier's range to hold it.

### Frame budget (Medium, 60 fps)

| GPU (12 ms of the 16.7) | ms | CPU main thread (5 ms) | ms |
|---|---|---|---|
| Town, opaque | 5.0 | Driving physics and collisions | 1.5 |
| Instanced things | 1.5 | Traffic, Fuzz and racer AI | 1.0 |
| Near shadow map | 1.0 | Townsfolk, props, effects | 1.0 |
| Sky and fog | 0.3 | Culling and render submission | 1.5 |
| Pools, glows, particles | 1.0 | | |
| MSAA resolve | 0.7 | | |
| Headroom for heat | 2.5 | | |

### Proof

The perf overlay and the bench drive (05, section 5.13) on the three reference phones and the owner's phone: median frame time at most 16.7 ms and 99th percentile at most 25 ms on Medium and High; triangles and draw calls within the tier budgets at every bookmark.

---

## 2.4 Townsfolk that are charming at a glance

### Why it is hard

A 1.75 m townsperson is 104 pixels tall at 10 m, 52 at 20 m, 26 at 40 m and 13 at 80 m. Their eyes are 5 pixels wide at 20 m and 2.5 at 40 m. Up to 70 of them are on screen, and they must read as cute plush animals, tell species apart, and react to you, for a few hundred vertices and almost no CPU each.

### Techniques

1. **Chibi proportions:** the head is 1.1 times as wide as the body and 48 percent of standing height.
2. **One silhouette hook per species:** round ears, tall ears, pointed ears, eye bumps, snout disc, floppy ears, duck bill, cloud head, giant round ears (03, section 3.7).
3. **Eyes built for distance:** black vinyl buttons 0.17 m wide (20 percent of head width) with a white highlight that ignores lighting, so they read even in shade.
4. **A contrasting muzzle** (lighter felt) and pink cheeks frame the face.
5. **Color blocks:** fur, shirt and accessory colors are chosen so fur and outfit always differ (check_look.mjs lists pairs to avoid).
6. **Motion reads before detail:** walk bob and arm swing are visible at 60 m.
7. **They notice you:** within 15 m, heads turn to follow the player car (plus or minus 60 degrees).
8. **Reactions:** wave at a honk, grumble at a near miss, cheer at a golden button, dive, tumble, see stars, get up and dust off.
9. **GPU part animation:** each vertex knows its body part; each part turns about its pivot by angles computed in the vertex shader from four numbers per instance (clip, clip time, phase, speed). One draw call per species.
10. **Outfits by bit mask:** 8 outfit pieces live in each species mesh and are switched per instance.
11. **LOD1 beyond 45 m:** no face detail, no accessories, 350 vertices.
12. **Blob shadows and baked occlusion** keep them on the ground.
13. **Spawn variety:** two neighbors never share species and shirt color.

### Cost

LOD0 at most 1,400 vertices per species including every outfit piece, LOD1 at most 350. 70 townsfolk is under 100k vertices of animated geometry and at most 18 draw calls.

### Proof

Bookmarks B09 (6 m close-up) and B10 (20 m and 40 m). A silhouette sheet renders all 9 species as solid black at 26 pixels tall: the owner names each one. Rubric item 5.

---

## 2.5 Cars that read as plush toys and as cars

### Why it is hard

A toy that is too soft stops reading as a car; a car that is too clean reads as plastic (today's problem). The car is also the thing on screen the whole game: 20 percent of screen height at rest, 15 percent at top speed, seen almost entirely from behind.

### Techniques

1. **Toy proportions:** wheels 0.55 m radius on player cars (today 0.46), short overhangs, bubble cabins with corner radii at least 45 percent of their height, tyres sticking out 0.13 m past the body.
2. **Plush material:** minky fleece with a tight, bright velvet rim (sheen roughness 0.38) and full fuzz.
3. **Piping on every body edge** in a trim color: the line that says "sewn" from any angle, especially from behind.
4. **Car cues kept high-contrast:** pale appliqué windows with a white felt shine stripe, big button lights, dark tyres, cream bumper rolls. The rear view always shows taillights, bumper, the rear window and the streamer.
5. **Character without drivers:** the owner chose closed cabins (question 2), so each player car carries a felt streamer that shows speed and turns from behind, cars hop to cheer, and dizzy stars circle the roof after big crashes.
6. **Alive while still:** idle breathing, wobbling antennas and scoops, horn-bulb squeeze.
7. **Soft body:** dents pushed into the body on impact that overshoot outward and spring back (up to 4 at once on player, rival and Fuzz cars; 1 on traffic), alongside today's squash, pitch and roll springs.
8. **Shell fuzz on High:** the player car gets one extra shell 8 mm out with noise-cut alpha to coverage, softening its silhouette.

### Cost

Player car at most 6,500 vertices including cabin, streamer and wheels (7,100 for the Sundae Supreme's cone), in 2 draws: body and wheels; traffic models at most 2,600. Leaving out drivers saves about 1,200 vertices and one draw per player and rival car. Dents add about 20 vertex-shader instructions.

### Proof

Garage turntables (B02) and chase at speed (B04) before and after. Rubric item 4. Owner question at milestone 2: "Does it look like a toy you would want to squeeze?"

---

## 2.6 Night: dozens of lights for the price of one

### Why it is hard

There are 688 street lamps, and about 150 are within 120 m of the camera. Every real light in three.js adds work to every pixel of every lit material, so more than a handful is not possible on a phone. Night is also where the plush town can look most magical.

### Techniques

1. **Light pools:** each lamp, headlight and shop window places a decal on the ground drawn with multiply-add blending (result = ground + ground x light), so it brightens the felt in its own color the way real light would. One instanced draw for all of them.
2. **Glow sprites:** soft additive halos on lamp heads, headlights, taillights and sirens. One instanced draw.
3. **Baked fixture light on walls:** porch lamps, sign lamps and shop windows are fixed to buildings, so their light on nearby walls is baked into each vertex (one byte, warm color). Street lamps can be knocked over, so they only cast pools, which vanish with them.
4. **One siren light in the shader:** the nearest chasing Fuzz cruiser drives a single analytic point light inside the plush shader, alternating red and blue at 3 Hz, so siren light sweeps across walls and townsfolk.
5. **One real spotlight:** the player's headlights on High and Medium (Low uses a pool).
6. **Windows:** 65 percent lit warm, 25 percent dark, 10 percent cool blue with a slow TV flicker; curtains drawn in front.
7. **Bloom on High** pulls it together; glow sprites do that job on Medium and Low.

### Cost

Two instanced draws, a few hundred quads, and a few instructions per pixel for the siren light.

### Proof

Bookmarks B13 (night Fuzz chase), B14 (night street), B15 (fair at night). Rubric item 7.
