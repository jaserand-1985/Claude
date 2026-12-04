# 3. The two hard visual problems

The brief names four hard problems. Two are visual and are solved here: **cuteness at tiny size** and **lush visuals at 60 fps on a phone**. The other two (guaranteed-solvable levels, synthesized kitten voices) belong to the later level-pipeline and audio plans; §3.3 says where they plug in.

---

## 3.1 Keeping kittens adorable at three millimeters

### The numbers

The board spans 93% of the screen width, about 1004 ref px: the 24-unit picture area plus a 1.2-unit rim on each side, so **38 ref px per world unit**. On a typical 6.5-inch 1080 × 2400 phone that is about 63 mm, so 1 ref px ≈ 0.063 mm. A picture's cell is `c = min(24 / W, 30 / H)` units (02 §2.9).

| Picture width (cells) | Cell on screen | Board kitten head width | Kitten height incl. ears | Physical height |
|---|---|---|---|---|
| 10 | 91 px | 46 px | 69 px | 4.3 mm |
| 14 | 65 px | 33 px | 50 px | 3.1 mm |
| 16–26 | 57–35 px | 32 px (floor) | 49 px | 3.1 mm |
| Basket kittens (lanes) | n/a | 72–88 px | 109–134 px | 6.9–8.4 mm |
| Hero close-ups | n/a | 240–600 px | n/a | 15–38 mm |

**Size rule (locked):** board kitten head width `= clamp(0.5 × cell px, 32, 48)` ref px. Most pictures are 14 cells wide or more, so most levels play at or near the 32 px floor; that floor is what everything below is designed for. A kitten body is 1.15 H long, so at the floor a kitten is at most 1.06 cells long (W = 26) and fits a one-cell channel with a slight squeeze. This is why pictures are capped at **W ≤ 26** and **H ≤ 36**.

At 32 px the face is about 20 px wide, each eye about 7 × 8 px and its main catchlight about 2.5 px. That is enough for a face, but only if every pixel is spent on the right features.

### Twelve techniques, all required

1. **Silhouette first.** Head 1.0 H wide, body only 0.78 H wide, two big rounded-triangle ears (0.34 H tall), a thick stubby tail. At 32 px the outline alone says "kitten". Checked with the silhouette sheet (gallery `G03`): kittens filled solid black at 24, 32 and 48 px must still show two ears, a round head bigger than the body, and a tail.
2. **One accessory silhouette per color.** Each color wears a different head accessory (bow, star clip, leaf sprout, party hat, top hat… see 04 §4.6). It changes the silhouette's top edge, so colors stay distinct at a glance and for color-blind players, even when fur hues are close.
3. **Fur lighter than its own blocks.** A kitten always stands next to blocks of its own color, so fur is a pastel version that is at least 0.17 lighter in luminance than the block color (all ten colors pass with +0.18 to +0.34, 04 §4.1). White muzzle, chest and paws add a second high-contrast patch.
4. **Soft outline.** A 1.6 ref px inverted-hull outline in a deep shade of the kitten's color (never black) separates it from same-colored food. 2.4 px on basket kittens, 3 px in close-ups.
5. **Face drawn by the shader, not textures.** Eyes, catchlights, nose, mouth and blush are signed-distance shapes computed per pixel in head space (04 §4.6). They stay sharp at any size and can change expression instantly. Catchlights are clamped to at least 1.2 px using screen-space derivatives so they never vanish.
6. **Exaggerated motion that scales with size.** Animation amplitudes are multiplied by `amp = lerp(1.6, 1.0, saturate((headPx − 32) / 64))`: the tinier the kitten, the bigger the hop, the squash, the head bob and the butt wiggle. Motion reads at sizes where detail cannot.
7. **Contact shadow under every kitten** on every tier: a soft dark ellipse, 1.1 H × 0.8 H, 35% opacity, shrinking and fading as the kitten jumps.
8. **Rim and wrap light.** A fuzz-rim term on fur (and a backlit key in two worlds) gives every kitten a bright edge against dark crevices and a soft, fluffy look.
9. **Screen-space emotes.** Hearts, "!", sweat drops, "zzz" and tears are drawn at a fixed 28 ref px (40 in close-ups), so they read even when the kitten does not. Capped at 16 on screen to avoid clutter.
10. **Groups read as one shape.** Kittens of one basket tumble out together, run in a loose line, bob in sync and pile up when waiting, so the eye follows a cluster, not specks.
11. **Kittens look at you.** Basket kittens face the camera and follow your finger; a basket kitten slow-blinks at the camera after 6 s without a tap. Faces are seen where they are biggest.
12. **Resolution floors.** Kitten pixels are protected: internal render width never drops below 720 px, dynamic resolution has a floor per tier, and the final pass sharpens when the render scale is below 0.95.

### Where the big "hero" kittens appear

| Place | Head size | What it adds |
|---|---|---|
| Lane baskets (front) | 72–88 px | Peeking, kneading the rim, looking at you, slow blinks. Whiskers and eye lenses on High |
| Slot baskets | 64 px | Waiting faces (hungry, worried), sleeping pile when full |
| Level intro glide | up to 140 px | Two or three kittens sit on the board edge as the camera passes |
| Last-bite push-in | ~90 px | Slow-motion pounce on the final block |
| Win cuddle pile | 240–400 px | Full hero quality: shell fur, whiskers, glossy eye lenses, starry eyes |
| Fail push-in | ~120 px | Droopy ears, one tear bead, tiny mew |
| Feather Wand leap | ~70 px | Huge hunting pupils, sparkle trail |
| Title screen and win postcard | up to 600 px | Showpiece renders |

Kittens shrink from basket scale to board scale during their first hop away from the slot (0.35 s), which reads as running into the distance.

### Proof, not hope

The readability sheet (gallery `G03`, automated in M2): every kitten color at 32 px head size standing on a 5 × 5 field of every block color, 100 combinations, rendered at Low and High. Pass criteria: the outline is present on all four sides, the rendered fur is at least 0.15 lighter in luminance than the blocks around it (the palette guarantees 0.17 before lighting), both eyes and both catchlights are visible as separate dark and light pixels. Failing combinations are listed by name.

---

## 3.2 Lush visuals at a steady 60 fps

A phone GPU has roughly a tenth of the memory bandwidth of a desktop card and heats up within minutes. "Crysis effort" here means spending the budget where the eye is and faking everything else convincingly.

### The strategy

1. **The camera does not move during play, so the room is rendered once.** Everything that is not interactive (walls, window, shelves, props, table) is rendered at level load with the most expensive settings (4096 shadow map, many lights, full depth of field) into a cached backdrop image, plus a separate cached foreground image for the blurred props in the bottom corners. During play only the board, blocks, kittens, baskets and effects are rendered live. When the camera moves a little (push-ins up to 20%), the cached layers are shifted and scaled for parallax; only the intro and win orbit render the room live on High and Medium.
2. **Procedural materials instead of textures.** Pores, swirls, seeds, weave and fur noise are computed in shaders from position. Mobile GPUs have spare arithmetic and scarce bandwidth, so this trades the cheap resource for the expensive one. The only large textures are render targets, the shadow map and the small environment map.
3. **Instancing everything.** Blocks: one draw per food material present (at most 7). Kittens: one skinned instanced draw per mesh level of detail, with bone matrices for up to 256 kittens in a single data texture uploaded once per frame. Particles: one draw per particle type. A busy frame is about 60 draw calls.
4. **Analytic ambient occlusion instead of SSAO.** Blocks know their neighbors, so crevice darkening is computed exactly in the block shader; the board reads a small occupancy texture for contact darkening and for cheap directional shadows on Low. Screen-space AO is rejected: 2–3 ms on a phone for less accuracy.
5. **Event-driven shadows.** The board's shadow map is redrawn when a block changes, not every frame, on Medium. Kittens cast blob shadows there. Only High redraws shadows every frame with kittens in them.
6. **All food is opaque.** Jelly and candy look translucent through shading (wrap light, transmission tint, internal glints, strong Fresnel), not alpha blending, so there is no sorting and no overdraw.
7. **One fullscreen pass at the end.** Bloom runs at half or quarter resolution; tone mapping, color grade (a 32³ lookup table), vignette, grain, dither and sharpening happen in one composite pass. Depth of field only runs live during camera moves.
8. **Three tiers plus dynamic resolution.** Each tier has a feature set and a frame budget (06 §6.9). A controller adjusts render scale every 0.5 s; if the floor is reached and frames still miss, the game drops a tier during a calm moment.
9. **No garbage in the frame loop.** Kitten state lives in typed arrays; no objects are allocated per frame, so the JavaScript garbage collector never stalls a frame.
10. **Shaders compiled during loading.** Every material and tier variant is compiled behind the loading screen, so the first bite never hitches.

### Where the frame goes (Medium tier, the main 60 fps target)

| Work | Budget (ms) |
|---|---|
| Shadow map (amortized, block changes only) | 0.4 |
| Board, blocks, tray, baskets | 3.2 |
| Kittens incl. outlines and accessories | 2.6 |
| Fur shells (close-ups only) | 0.3 |
| Particles, emotes, sunbeams, motes | 1.4 |
| Bloom + composite | 2.4 |
| UI | 0.4 |
| **GPU total** | **10.7 of 16.7** (cap 12.5, 06 §6.9) |
| JavaScript (animation 1.6, presentation 0.8, render submit 2.0, other 0.6) | 5.0 (cap 6.0) |

### What it will not do (candidly)

- No ray tracing, no screen-space reflections, no real refraction: reflections come from a pre-filtered environment map, jelly fakes its see-through look.
- Fur is short shells on close-up kittens only, not strands; board kittens use a fuzz rim.
- The room is a still image during play. Ambient motion (dust, steam, butterflies, twinkles, leaf dapple) is layered on top live, which hides this well.
- Code-made kittens can reach a premium "vinyl toy / plush" look. They will not reach the appeal of a hand-sculpted feature-film character. The asset registry lets a hand-made or licensed kitten model replace the code-made one without code changes if the M2 review asks for it (08 risk R1).

---

## 3.3 The two hard problems that are not in this plan

- **Guaranteed-solvable levels.** The simulation is pure, deterministic and instant (02 §2.3), which is exactly what a solver needs. The visuals only consume the event stream, so the solver can be added without touching rendering. Until it exists, levels use the placeholder lanes (02 §2.11).
- **Synthesized kitten voices.** Every visual moment emits a named presentation event (`kitten.bite`, `basket.land`, `win.lastBite`, …, listed in [07-juice-checklist.md](07-juice-checklist.md)) with the food material and position attached, so the audio and haptics plan can subscribe to the same bus later.
