# 5. Rendering pipeline and budgets

## 5.1 Principles

1. **Bake what does not move.** Sky occlusion, wall light from fixed lamps, the sun's shadow of the town, fabric textures.
2. **Fake what is expensive.** Light pools instead of lights, glow sprites instead of bloom, a fuzz rim instead of fur, a height field instead of ray tracing.
3. **Spend real-time work near the camera.** The near shadow map, micro detail, full animation and LOD0 live within a radius; everything else is cheaper.
4. **Every feature has a tier switch.** Nothing is on everywhere by accident; `reference/look.json` holds every switch.
5. **Measure before and after.** Every change in milestones 1 to 4 lands with perf overlay numbers and a shot sheet.

## 5.2 Tiers, reference phones and budgets

| | High | Medium | Low |
|---|---|---|---|
| Example phones | Galaxy S25 Ultra (Adreno 830; the owner's phone and the main test phone), Galaxy S23 (Adreno 740), Pixel 8 (Mali-G715) | Galaxy A54 (Mali-G68), Pixel 7a (Mali-G710), Pixel 6a | Galaxy A15 (Mali-G57), Galaxy A14 (Mali-G52), Snapdragon 680 phones (Adreno 610) |
| Pixel ratio range (dynamic) | 1.3 to 2.0 | 1.0 to 1.5 | 0.75 to 1.0 |
| Frame target | 60 | 60 | 60, falling back to a steady 30 |
| Canvas antialias flag (fixed at boot) | off (MSAA in the composer target) | on | on |
| Post | depth blur, bloom, grade, vignette, grain | none | none |
| Near shadow map | 2048, 75 m, actors, props, trees, traffic lights, building stand-ins, 12 taps | 1024, 55 m, actors, props, debris, 8 taps | none |
| Static shadow map | 2048 over the whole town, 8 taps beyond the near map | 2048, 4 taps | 2048, 4 taps |
| Fabric layers / micro detail distance | 512 px / 45 m | 256 px / 30 m | 256 px / 18 m |
| LOD0 radius for chunks, props, trees | 160 m | 130 m | 100 m |
| Far plane | 1,100 m | 900 m | 700 m |
| Townsfolk / traffic / pigeons / butterflies | 70 / 36 / 40 / 12 | 50 / 28 / 24 / 8 | 32 / 20 / 12 / 0 |
| Particles / light pools / glows / skid segments | 600 / 160 / 220 / 300 | 400 / 110 / 150 / 160 | 250 / 70 / 90 / 80 |
| Draw calls, all passes | 180 | 120 | 90 |
| Triangles per frame, all passes | 900k | 550k | 350k |
| GPU memory estimate | 350 MB | 220 MB | 160 MB |
| Main-thread time per frame | 5 ms | 5 ms | 6 ms |

Today the game has two tiers. Today's "high" maps to High and today's "low" to Low; Medium is new and is where most phones will land.

### Memory estimate (Medium, 915 x 412 at pixel ratio 1.5)

| Item | MB |
|---|---|
| Town geometry, both LODs, 40-byte vertices, 16-bit indices | 23 |
| Instanced models, actors, effects | 5 |
| Fabric array (12 layers of 256 px with mips) | 4.2 |
| Sign atlas (1024 px with mips) | 5.6 |
| Static shadow depth (2048, 16-bit) | 8 |
| Near shadow map (1024) | 8 |
| Ground occlusion texture (1024, 1 byte) | 1 |
| Canvas with MSAA 4x color and depth | 27 |
| Sky reflection map and small targets | 8 |
| **Total** | **about 90** |

### The owner's phone: Galaxy S25 Ultra

| | Value | What it means for the plan |
|---|---|---|
| Chip and GPU | Snapdragon 8 Elite for Galaxy, Adreno 830; 12 GB of memory | The boot table picks High (Adreno 8xx). Memory never binds: High's estimate is 350 MB |
| Screen | 6.9 inches and 3120 x 1440, but it ships set to 2340 x 1080 (FHD+). The WebView sees 891 x 412 CSS pixels in landscape at a device pixel ratio of 2.625 (3.5 if the owner picks QHD+) | High renders at a pixel ratio of 1.3 to 2.0 and scales up to the screen. At 2.0 that is 1782 x 824, about three quarters of the default resolution in each direction, which the soft fabric look hides well |
| Refresh | Adaptive, up to 120 Hz | The 60 fps cap (D21) and the 60 Hz request (5.12) |
| Speed over time | 3DMark Wild Life Extreme scores about 5,900 to 6,200 on a cool phone. In a 20-minute stress test it throttles after 3 to 4 minutes and settles near 3,000, about 48 percent, the biggest drop among the phones in that test | Judge High after the phone has slowed (D23). Its sustained level is about 84 percent of a cool Galaxy S23 (3,566), the phone High's budgets were drawn for, so the budgets stay and the resolution controller covers the gap |
| Camera hole | A punch-hole at the middle of the left or right edge in landscape | Today's safe-area insets already keep the HUD clear of it |
| Viewport shape | 891 x 412 is 3 percent narrower than the harness's 915 x 412 | The shot harness also renders 1782 x 824 for framing and HUD checks |

Do not raise the pixel ratio cap for this phone: the extra pixels would only bring the slowdown sooner. The values are in `reference/look.json` under `devices`.

## 5.3 What happens each frame

### High

1. Once per time of day: render the static shadow map.
2. Update: simulation (unchanged), culling, instance buffers, uniforms (dents, siren, clouds, time).
3. Near shadow map: 2048 px, a 75 m box centered 30 percent ahead of the car with texel snapping (as today, shifted forward).
4. Main pass into the composer's half-float target with MSAA 4x and a depth texture: opaque chunks, instanced sets, actors and cars, particles; then the sky (moved last, see 5.11); then light pools, blob shadows, glows, trails and speed lines.
5. Depth blur: half-resolution circle-of-confusion from depth, two separable 9-tap passes.
6. Bloom: `UnrealBloomPass` with 3 mip levels (today 5).
7. `OutputPass`: tone mapping and sRGB.
8. Grade pass: depth-blur composite, `plushGrade()`, vignette, grain, flash (today's grade pass, extended).

### Medium

1. Static shadow map once per time of day.
2. Update.
3. Near shadow map: 1024 px, 55 m box, actors, props and debris only.
4. Main pass straight to the canvas (MSAA 4x): opaque, sky last, transparents. Tone mapping and `plushGrade()` happen in each material.

### Low

As Medium without the near shadow map (`renderer.shadowMap.enabled = false`). Moving things get blob shadows.

If High is stepped down at runtime, the context keeps its boot-time antialias flag, so "Medium after a downgrade" runs through the composer with only the output and grade passes until the next app start, when the context is created for Medium.

## 5.4 Plush material v2

One material family, extended from today's `fabric.js`. Everything below is added with `onBeforeCompile` patches, as today.

### Vertex stage

1. Positions arrive as normalized 16-bit values; the mesh's own position and uniform scale decode them (5.5).
2. Vertex color arrives as sRGB bytes; convert to linear.
3. `aBake` gives sky occlusion (r), fixture light (g), wobble or wind weight (b), part ID or flags (a).
4. Actors: rotate the vertex about its part pivot by the clip angles; collapse outfit pieces whose mask bit is off.
5. Cars: apply up to 4 dents (push in along the normal with the spring profile); apply the wobble spring by weight.
6. Town: apply up to 4 world dents (soft walls) and wind sway by weight (trees, flags, laundry).
7. Pass world position, occlusion, fixture light, eye mode and instance data to the fragment stage.

Every deforming variant gets a matching `customDepthMaterial` with the same vertex code, or its shadow would not move with it.

### Fragment stage, in order

1. One fabric texture fetch with the distance and pixel-size fades (02, section 2.1).
2. Pattern by ID (today's switch plus the new patterns in 04, section 4.4). WINDOWS v2 does a one-step parallax offset in panel space.
3. Seams, piping, stitches and patches.
4. Roughness raised by normal variation.
5. three.js physical lighting with sheen, with a one-line patch in `RE_Direct_Physical` for wrap: `dotNL = saturate((dot(N, L) + wrap) / (1.0 + wrap))`.
6. Fuzz rim: `rim = pow(1.0 - saturate(dot(N, V)), 3.0) * fuzz * (0.6 + 0.4 * fiberNoise)`, adding the ambient color mixed 35 percent toward white times `rim * 0.6`, plus sunlight times shadow times `rim * 0.3 * saturate(dot(N, L) + 0.3)`.
7. Shadows: near map with the Poisson filter, static map, combined per tier (5.7); cloud shadow multiplies sunlight.
8. Ambient (hemisphere and sky reflection) times `occlusion ^ 1.2`. Occlusion comes from the ground texture for up-facing fragments below 0.6 m, from the vertex above 1.0 m, blended between. Actors and cars use a per-instance value sampled from the ground texture on the CPU.
9. Night: fixture light (`aBake.g * uNight * #ffd98a * 1.2`), the siren point light, pool light for actors (per instance), emissive windows and lamps.
10. Fog v2 (5.11).
11. Medium and Low: tone mapping, then `plushGrade()`, then sRGB.

### Defines (fixed at boot, so tier changes recompile only at start-up)

| Define | Meaning |
|---|---|
| `PLUSH_TIER` 0, 1, 2 | Low, Medium, High feature switches |
| `PLUSH_ACTOR` | Part animation and outfit masks |
| `PLUSH_CAR` | Dents and wobble |
| `PLUSH_INST` | Instance attributes |
| `PLUSH_GRADE` | Grade inside the material (Medium and Low) |

### Shader cost budget

Dump the final shader sources with `gl.getShaderSource` and run Arm's Mali Offline Compiler for a Mali-G57 and a Mali-G710. Record today's cycles per fragment for the town plush shader in milestone 1. Budgets relative to today: Low at most 1.0 times, Medium at most 1.3 times, High at most 1.8 times; the actor vertex shader at most 2 times today's.

## 5.5 Vertex format v2

| Attribute | Type | Bytes | Notes |
|---|---|---|---|
| `position` | Int16 x 4, normalized | 8 | Chunk-local; decoded by the mesh position (chunk center) and one uniform scale (largest half-extent, about 70 m: 2.1 mm steps). Uniform scale keeps three's normal matrix correct |
| `normal` | Int8 x 4, normalized | 4 | |
| `color` | Uint8 x 4, normalized | 4 | sRGB panel color times contact darkening; alpha free |
| `aST` | Float16 x 2 | 4 | Panel metres; panels stay under 64 m so steps stay under 3 cm |
| `aPanel` | Float16 x 2 | 4 | |
| `aFab` | Uint8 x 4 | 4 | Fabric, pattern, scale x 16, seam mode (low 3 bits) and trim index (high 5 bits) |
| `aPat` | Float16 x 4 | 8 | Pattern parameters |
| `aBake` | Uint8 x 4, normalized | 4 | Occlusion, fixture light, weight, part ID or flags |
| **Total** | | **40** | Today 72 |

Rules: every chunk mesh stays under 65,536 vertices (16-bit indices); ground and solid geometry of a chunk merge into one mesh; after upload and bake, CPU copies of static vertex arrays are released (set the arrays to null in `onUploadCallback`), saving about 20 MB of JavaScript memory. Collision does not use them (it uses the town's own spatial hash).

## 5.6 The bake

Runs in a module Web Worker (`js/bake.worker.js`, new) during loading.

### Inputs (transferred, not copied)

- Footprints with heights: every box in `town.ao` and `town.solid`, plus trees as discs with their canopy top and a 0.6 porosity.
- World positions and normals of every static vertex (from the LOD0 and LOD1 builders).
- Fixed light fixtures: porch lamps, sign lamps, shop window centers, with radius 6 m.
- The fabric generator code and the tier's layer size.

### Steps

1. **Height field:** 1024 x 1024 over the town plus margin (0.73 m per texel), maximum height per texel.
2. **Ground occlusion:** for each texel, 8 directions (rotated per texel) by 6 steps (0.75, 1.5, 3, 6, 12, 24 m): the horizon angle per direction from the height field; visibility is the mean of `1 - sin(horizon)`.
3. **Vertex occlusion:** the same march from each vertex, weighting direction k by `max(0, dot(d_k, n) + n.y)`, so an open wall and open ground both come out at 1; stored as `clamp(V ^ 1.2, 0.35, 1)`.
4. **Fixture light:** for each vertex within 6 m of a fixture, add `(1 - d / 6)^2 * max(0, dot(n, L))`.
5. **Fabric layers:** today's `genLayer` code moves into the worker; 12 layers at the tier's size.
6. **Cloud noise:** a 256 x 256 tileable noise layer for cloud shadows.

### Cache

IndexedDB database `wtr-bake`, key `bake-v{BAKE_VERSION}-seed{seed}-L{layout hash}-fab{size}`. The layout hash covers footprints and vertex counts, so any layout change invalidates it. Stored: ground occlusion (1 MB), per-chunk occlusion and fixture bytes (under 1 MB), fabric layers (3.1 MB at 256 px, 12.6 MB at 512), cloud noise.

### Time budget and fallback

First launch on the Medium reference phone: at most 600 ms for steps 1 to 4 and 6, and at most 400 ms for fabric layers at 256 px (estimates; measured in milestone 2). Warm start: at most 80 ms to read the cache. If the worker fails or runs over 2.5 s, the game uses today's canvas occlusion map for the ground and full visibility for vertices, and logs it.

## 5.7 Shadows

### Static map (all tiers)

- An orthographic camera along the sun direction covering the town's bounds (748 x 748 m, heights to 70 m).
- A 2048 x 2048 16-bit `DepthTexture` (8 MB), rendered with a plain depth material from all merged chunks plus instanced trees and traffic lights. Props are left out because they can be knocked over.
- Rendered at load and whenever the time of day changes. About one million triangles once.
- Sampled in the plush shader through a `sampler2DShadow` (compare mode on the depth texture) with a world-to-light matrix uniform; normal offset 0.25 m against acne. If a device lacks filtered compare, fall back to a manual compare.

### Near map (High and Medium)

- three's directional light shadow, as today, with the shadow type switched from `PCFSoftShadowMap` to `PCFShadowMap` (soft filtering now comes from our own filter; `PCFSoftShadowMap` was removed from three.js in r186, so this also clears the upgrade path).
- Casters by tier (05, section 5.2). Chunk meshes, trees and traffic lights set `castShadow` off on Medium.
- **Building stand-ins on High:** low-poly hulls from `proxy.building` with `castShadow` on, `receiveShadow` off, and a material with `colorWrite` and `depthWrite` off, drawn last. They are invisible in the main pass (they sit just inside the walls, so the depth test rejects them) but three's shadow pass draws them with its own depth material.

### Filter and combination

- Poisson disc of 12 taps (High) or 8 (Medium), radius 2.5 texels, rotated per pixel by interleaved gradient noise. Implemented by replacing the PCF branch of `getShadow` in the plush shader's copy of `shadowmap_pars_fragment`, reusing three's `texture2DCompare`.
- High: near map inside its box (fading over the outer 10 percent), static map outside.
- Medium: `min(near, static)` everywhere (their casters do not overlap).
- Low: static map only.

### Blob shadows (all tiers)

A soft multiply decal under every car, townsperson, critter and flying prop: radius 0.6 times the object's width, opacity 0.45 times `1 - height / 3` above the ground, one instanced draw.

## 5.8 Night lighting

| Element | Spec |
|---|---|
| Light pools | One instanced flat quad mesh with `CustomBlending`, source factor `DstColorFactor`, destination `OneFactor` (result = ground + ground x light), depth test on, depth write off, polygon offset -1. Falloff `(1 - r^2)^2`. Sizes: lamp radius 5.5 at 0.9; headlights an ellipse 3 wide and 9 long starting 1.5 m ahead at 1.0; taillights radius 1.2 red at 0.5; shop windows 4 x 2.5 rectangles at 0.5; sirens radius 8 alternating at 0.7; golden buttons radius 2 gold at 0.6 |
| Pool light on actors | Pools also go into a coarse CPU grid; each townsperson and car samples it per frame and gets a warm light term through its instance data |
| Glows | Camera-facing quads, additive, depth-tested, procedural radial falloff, fading from 150 m: lamp heads 2.2 m, headlights 1.2, taillights 0.8, sirens 1.8 pulsing, window glints on landmarks |
| Fixture light | Baked in `aBake.g` (5.6) |
| Siren light | `uSirenPos` (xyz, radius 14) and `uSirenColor`, intensity `2.0 * (1 - d / 14)^2 * max(0, dot(N, L))`, for the nearest chasing cruiser only; zero otherwise |
| Headlight spot | Today's `SpotLight` (intensity 60, distance 70, angle 0.6, penumbra 0.55) on High and Medium |
| Windows | Per-window hash: 65 percent warm (emission 1.6), 10 percent cool with a 0.3 Hz flicker, 25 percent dark; curtains halve the emission |

## 5.9 Instancing and culling

| Set | Draws | Culling and updates |
|---|---|---|
| Chunks | One mesh per chunk per LOD | three's frustum culling; LOD chosen per chunk by distance with 10 m of hysteresis |
| Trees | 6 models x 2 LODs | Grouped by chunk; per frame, frustum and distance test, then the compacted list is uploaded |
| Traffic lights | 1 model x 2 LODs | As trees; bulb state comes from each node's phase in `aInst` |
| Props | One instanced mesh per type | Standing props within the LOD0 radius are rebuilt into the buffer only when the camera has moved 10 m since the last rebuild; flying props sit at the tail and only that range is uploaded each frame (`addUpdateRange`) |
| Townsfolk | 9 species x 2 LODs | Per frame (as today), plus LOD by distance |
| Critters | 3 | Per frame |
| Traffic | 6 models x 2 LODs | Per frame (as today) |
| Effects, pools, glows, blobs | One each | Per frame, capped |

Today's `frustumCulled = false` on instanced meshes stays, because the CPU culls them.

## 5.10 Post on High

| Pass | Spec | Estimate on the High reference |
|---|---|---|
| Render | Half-float target, MSAA 4x, depth texture | |
| Depth blur | Circle of confusion from linear depth (03, section 3.13); half-resolution downsample with the circle in alpha; two separable 9-tap passes | 1.2 ms |
| Bloom | 3 mips, rig values | 1.0 ms |
| Output | Tone mapping, sRGB | 0.3 ms |
| Grade | Composite blur by circle of confusion, `plushGrade()`, vignette, grain, flash | 0.6 ms |

The garage and title keep stronger blur (today's values), and play keeps the car's depth band sharp.

## 5.11 Atmosphere and sky

- **Fog v2**, one function shared by the plush shader and the sky: `amount = (1 - exp(-(density * dist)^2)) * mix(1, exp(-falloff * max(0, y)), 0.7)`; color is the fog color mixed toward the glow color by `strength * pow(max(dot(viewDir, sunDir), 0), power)`. Values per rig in 03, section 3.5.
- **Sky drawn last:** the sky dome's vertex shader puts it at the far plane and it draws after opaque geometry with depth testing, so covered sky pixels are never shaded (today it draws first).
- **Cloud shadows** (High, Medium): `cloud = smoothstep(0.45, 0.75, noise((xz + sunOffset + wind * t) / 140))` from the cloud noise layer; sunlight times `1 - strength * cloud`.

## 5.12 Auto tier, dynamic resolution and frame cap

### Choosing the tier at boot

From the GPU name (`WEBGL_debug_renderer_info`), with device memory as a tie-break:

| GPU family | Tier |
|---|---|
| Adreno 7xx and 8xx; Immortalis; Mali-G710, G715, G720, G610, G615 with 8 GB or more | High |
| Adreno 640 to 699; Mali-G68, G76, G77, G78; Mali-G710 class under 8 GB | Medium |
| Adreno 5xx and 600 to 630; Mali-G57, G52, G51, G31 | Low |
| Desktop GPUs in the browser copy (names with NVIDIA, AMD, Radeon, Intel Arc or Apple M) | High |
| Apple GPU (Safari on iPhone, iPad and Mac) and Intel integrated graphics | Medium |
| Unknown, masked or other | Medium with 6 GB or more, otherwise Low |

The player can always override in Settings (Auto, High, Medium, Low), as today.

### Dynamic resolution

Exponential average of frame intervals (factor 0.1). Above 17.5 ms for 0.5 s: pixel ratio down 0.1, not below the tier minimum. Below 14.5 ms for 2 s: up 0.1, not above the tier maximum. At most one change every 1.5 s. If the ratio is at its minimum and frames still average over 18.5 ms for 6 s, the tier steps down once per session with today's toast. On Low at its minimum and over 25 ms, the cap drops to 30 fps.

### Frame cap

Frames render only when at least 16.2 ms (or 32.5 ms at the 30 cap) have passed since the last rendered frame, so 90 and 120 Hz phones do not double their heat (D21).

On Android 15 and later, `MainActivity` also asks for 60 Hz on the WebView with `View.setRequestedFrameRate(60)`, so phones with adaptive refresh support can drop the screen to 60 Hz while the game runs. It is a hint the system may ignore; the cap above is the guarantee. The perf overlay shows the interval between animation frames, so the engineer can see whether the S25 Ultra honors it.

## 5.13 Measuring tools

| Tool | What it does |
|---|---|
| Perf overlay `?perf=1` | Frame time average and 95th percentile, fps, draw calls and triangles (with `info.autoReset` off across all passes), current pixel ratio and tier, main-thread time for update and render, live particle and instance counts |
| Bench drive `?bench=1` | The existing autopilot drives a fixed 60 s route (Patchwork Row, Bobbin Heights, Cotton Hollow, the bridge, the park) by day and again by night, then shows and logs JSON: median, 95th and 99th percentile frame time, hitches over 50 ms, average pixel ratio, tier changes. In the APK it is reachable by tapping the version label five times in Settings |
| Long run `?bench=long` | The same route on a loop for 20 minutes, reporting each 5-minute window on its own. Run it unplugged, on a table, at the usual brightness. In the APK it is the second button on the bench card |
| Shot harness `?shot=B03&tier=medium` | Deterministic scenes (fixed seed, fixed time, seeded random) for each bookmark in 03, section 3.16; `tools/shots.js` (new, built on `tools/play.js`) renders all bookmarks for all tiers at 1830 x 824, plus 1782 x 824 (the S25 Ultra's shape) for framing checks, and writes a contact sheet HTML |
| Shimmer score | In the harness: 30-frame slow dolly at B03, temporal Laplacian energy beyond 40 m (02, section 2.1) |
| Asset viewer `dev/assets.html` | Every registry asset at every LOD on a turntable, vertex counts against budgets |
| Shader cost | Mali Offline Compiler on dumped sources (5.4) |
| Memory | `renderer.info.memory`, plus Chrome remote debugging of the WebView over USB (`chrome://inspect`, enabled in debug builds) for the heap |
| Silhouette sheet | All species as black silhouettes at 26 px tall |

## 5.14 Loading

| Step | Cold, first launch (Medium reference) | Warm |
|---|---|---|
| Fonts and interface | 0.3 s | 0.3 s |
| Worker start, fabric layers | 0.4 s | 0.05 s |
| Town layout and build, both LODs | 1.2 s | 1.2 s |
| Bake | 0.6 s | 0.08 s |
| Upload, release CPU arrays | 0.3 s | 0.3 s |
| Static shadow map | 0.1 s | 0.1 s |
| Actors, props, traffic | 0.3 s | 0.3 s |
| Shader warm-up (`compileAsync` plus one hidden draw per variant) | 1.0 s | 1.0 s |
| **To the title screen** | **at most 6 s** | **at most 4.5 s** |

The loading messages keep today's style ("Threading needles...") and add "Fluffing the shadows..." for the bake.

## 5.15 Shader programs

At most 30 compiled at load, all warmed up before the title: plush for chunks, instanced, actors and cars, plus a depth variant of each deforming one (8); sky (1); pools, glows, blobs, trails (4); High post (about 8); spares. No material may change its defines after loading, because a recompile mid-drive is a visible hitch.

## 5.16 Keeping the upgrade path open

- All shader patches stay in `fabric.js` and a new `plushchunks.js`, so a later move to three.js's WebGPU renderer and TSL is one contained project.
- Using `PCFShadowMap` with our own filter removes the dependency on the removed `PCFSoftShadowMap`.
- After milestone 5, evaluate three.js r187 or later and WebGPU in Android WebView on the reference phones as a separate spike.
