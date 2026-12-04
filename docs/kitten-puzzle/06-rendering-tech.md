# 6. Rendering and technical spec

Architecture, folder layout, data formats, the render pipeline per tier, budgets, and the tools the engineer uses to check its own work. Scope: everything needed to put the game on screen. The level solver and audio are out of scope (their hooks are §6.2 and [07-juice-checklist.md](07-juice-checklist.md)).

---

## 6.1 Stack (pinned)

| Piece | Choice | Why | Rejected (one line each) |
|---|---|---|---|
| Language / build | TypeScript (strict) + Vite, multi-page (`index.html`, `gallery.html`) | Fast reloads, simple static output that works offline | Plain JS: no types to catch contract mistakes |
| 3D | three.js **r186** (`three@0.186.x`, exact version pinned in `package-lock.json`), `WebGLRenderer` on **WebGL2** | Mature, and already used by Dead Tide in this repository's Android app (r170, HDR targets with MSAA) | WebGPU: shipped on Android Chrome only for ARM/Qualcomm GPUs on Android 12+, Samsung Xclipse still "TBD", WebView status unclear; Babylon.js: heavier, less low-level control; game engines: not code-only friendly |
| Shaders | `ShaderMaterial` / `RawShaderMaterial`, GLSL ES 3.00, our own chunk includes, `#define` variants per tier | Full control of instancing, skinning from textures, per-tier variants | `onBeforeCompile` patching of built-in materials: brittle across three releases; TSL node materials: WebGPU-oriented and younger |
| Post-processing | Our own small chain (§6.9) | Exact control of formats, render scale, MSAA and cached layers on mobile | three's `EffectComposer` and pmndrs `postprocessing`: generic passes, heavier depth of field, harder to fit to the cached-layer design |
| Kitten animation | CPU procedural rig → bone data texture → instanced GPU skinning | Procedural clips, look-at, springs and squash for 256 kittens in one draw per LOD | Vertex animation textures (Dead Tide's approach): no blending, no look-at, large memory; one `SkinnedMesh` per kitten: one draw call each |
| Particles | GPU-analytic: spawn parameters in instance attributes, motion computed in the vertex shader | Zero per-frame CPU cost per particle | CPU-simulated particles: CPU time and garbage |
| UI | DOM + CSS for HUD and menus; baskets, numbers and tray are 3D | Crisp text and icons at any density, cheap springs | WebGL-drawn UI: more work, worse text |
| Android | Capacitor **7.6.x**, Node 22, JDK 21, Android SDK 35, exactly as Dead Tide's working CI | Known-good build in this repository | Capacitor 9 (needs Node 24 and Android Studio 2026.1.4); upgrade later only if a Play Store release needs a newer target SDK |
| Tests | Vitest (logic), Playwright with the pre-installed Chromium (screenshots, relative perf) | Runs in the cloud with no setup | |
| Asset tools | Node + TypeScript, `meshoptimizer`, `@gltf-transform/core`, `three-mesh-bvh`, `opentype.js` | Same language as the game; the kitten generator also runs live in the gallery | Blender via Python (`bpy`): powerful but heavy, slower iteration, cannot run in the gallery |

---

## 6.2 Architecture

```
 input ─▶ Sim (pure TS, instant) ──SimEvent[]──▶ Presentation (scheduler, kitten AI, sequences)
                                                     │  PresentEvent bus ──▶ FX  (and later audio, haptics)
                                                     ▼
                                     Anim (clips, layers, springs) ──▶ bone texture
                                                     ▼
                         Render (board, blocks, kittens, fx, world, post)  ◀── Assets registry
                                                     ▼
                                          DOM UI (HUD, cards, menus)
```

- **Sim** knows nothing about time or graphics. `tap(lane)` returns the events of that tap or `null` if not allowed. It is deterministic and snapshot-able (for Rewind and tests).
- **Presentation** owns time. It queues SimEvents, assigns bites to kittens, enforces the two pounce conditions of 02 §2.4, runs sequences (intro, win, fail, tutorial, boosters) and emits `PresentEvent`s.
- **Anim** turns kitten states into bone matrices. **Render** draws. **UI** is DOM.
- Visual randomness (kitten variation, particles) uses seeded PRNGs (`mulberry32`) keyed by `(level, basket, kitten)` or `(event seq, emitter)`, so deterministic runs reproduce frames exactly.

### Event contracts

```ts
// src/sim/events.ts
export type ColorId = 'cherry'|'strawberry'|'apricot'|'lemon'|'matcha'|'blueberry'|'grape'|'chocolate'|'vanilla'|'cocoa';
export type SimEvent =
  | { type: 'levelStart'; picture: string; slots: number }
  | { type: 'basketPlaced'; basket: number; lane: number; slot: number; color: ColorId; count: number }
  | { type: 'laneAdvanced'; lane: number }
  | { type: 'bite'; seq: number; basket: number; slot: number; cell: number; color: ColorId; exposedBy: number | 'booster' | null }
  | { type: 'basketFull'; basket: number; slot: number }
  | { type: 'basketWaiting'; basket: number; slot: number }
  | { type: 'basketResumed'; basket: number; slot: number }
  | { type: 'jamWarning' }
  | { type: 'jam' }
  | { type: 'win' }
  | { type: 'slotAdded'; slot: number }                 // Extra Cushion
  | { type: 'rewound'; restoredTap: number };           // Yarn Rewind

// src/present/bus.ts
export interface PresentEvent {
  name: string;                 // 'kitten.bite', 'block.pop', 'basket.land', … (07-juice-checklist)
  pos: [number, number, number];
  color?: ColorId; material?: string; strength?: number; kitten?: number;
}
```

### Scheduler invariants (unit-tested over 200 random tap sequences × 5 pictures)

1. Every `bite` is popped exactly once, by a kitten of its basket.
2. No pounce on bite `k` before `exposedBy(k)` has popped.
3. No kitten path crosses a cell whose block has not popped yet.
4. Slot visuals match sim slot states within one frame of the event.
5. Win and fail sequences start only when the queue is empty and all kittens are home.

---

## 6.3 Folder layout

```
kitten-puzzle/
  package.json  tsconfig.json  vite.config.ts  capacitor.config.json  index.html  gallery.html
  src/
    main.ts                      boot: registry → renderer warm-up → title
    sim/                         grid.ts reach.ts settle.ts boosters.ts events.ts placeholderLanes.ts
    present/                     scheduler.ts kittenAI.ts paths.ts blocksAnim.ts slots.ts lanes.ts bus.ts
      sequences/                 intro.ts win.ts fail.ts tutorial.ts boosters.ts
    anim/                        rig.ts pose.ts mixer.ts layers.ts springs.ts boneTexture.ts
    render/
      core/                      renderer.ts targets.ts tiers.ts dynres.ts frameLoop.ts warmup.ts
      board/                     blocks.ts blockMesh.ts platter.ts aoGrid.ts
      kittens/                   crowd.ts lod.ts outline.ts shells.ts accessories.ts lenses.ts whiskers.ts
      fx/                        particles.ts emotes.ts confetti.ts ghost.ts beams.ts motes.ts
      world/                     diorama.ts lighting.ts env.ts caches.ts
      camera/                    framing.ts presets.ts moves.ts
      post/                      bloom.ts dof.ts composite.ts lut.ts
      shaders/                   common.glsl lighting.glsl food.glsl kitten.glsl face.glsl fur.glsl particles.glsl post/*.glsl
    ui/                          hud.ts cards.ts sheets.ts map.ts album.ts theme.css icons/
    assets/                      registry.ts contracts/ placeholders/ loaders.ts
    debug/                       panel.ts overlays.ts perf.ts autopilot.ts
    platform/                    lifecycle.ts save.ts display.ts
  assets/                        (asset designer) manifest.json meshes/ materials/ palette/ pictures/ lanes/
                                 worlds/<id>/ fx/ sprites/ clips/ ui/ fonts/
  tools/
    assetgen/                    (asset designer) kitten.ts accessories.ts props/ lib/
    shots/                       shots.ts rubric-template.md
    perf/                        perf.ts
  tests/                         sim/ present/ render-logic/ assets/
  android/                       Capacitor project
.github/workflows/kitten-android.yml   (repository root)
```

The app is self-contained in `kitten-puzzle/` with its own `package.json` and Android project, so the Dead Tide game and its workflow are untouched.

---

## 6.4 Data formats

| Data | Format | Defined in |
|---|---|---|
| Pictures | JSON rows + legend | 02 §2.10 |
| Lanes | JSON | 02 §2.11 |
| Palette, materials, lights, grades, environments, effects, sprites | JSON | 05 §5.2 |
| Kitten, accessories, dioramas | GLB with custom attributes | 05 §5.2 |
| Clips | TypeScript modules | 05 §5.2 |
| Settings save | `localStorage` key `kp.settings.v1`: `{ tier: 'auto'|'high'|'medium'|'low', autoTier, colorBlind, reducedMotion, boldOutlines, batterySaver, speed2x }` | here |
| Progress save | `localStorage` key `kp.progress.v1`: `{ cleared: string[], boosters: { cushion, feather, rewind }, firstClears, tutorialSeen: string[], album: string[] }`, written after every level end | here |

---

## 6.5 Frame loop

```
frame(now):
  dtReal = clamp(now − last, 0, 50 ms)
  dt     = dtReal × speed(1|2) × backlogBoost(1…1.5) × slowMo(0.35…1)
  input  → sim.tap → SimEvents → presentation.enqueue
  presentation.update(dt)     scheduler, kitten AI and paths, block states, sequences, PresentEvents → fx spawns
  anim.update(dt)             clips + layers + springs → bone texture rows
  render.frame()              shadows? → main → bloom → (dof) → composite
  dynres.sample(dtReal, cpuWorkMs)
```

- **Deterministic mode** (`?det=1&seed=N`): `dt` is exactly 1/60 per frame regardless of real time, all PRNGs seeded. Used by screenshots and tests.
- **Fast-forward** (`?t=SECONDS`): runs presentation and animation for that long without rendering, then renders. Makes screenshots quick even in software rendering.
- **High-refresh screens.** The Android app requests a 60 Hz display mode natively (`platform/display.ts` calls a few lines in `MainActivity` that set `preferredDisplayModeId` to the 60 Hz mode). In the browser: at 120 Hz render every second frame; at 90 Hz render every frame if work time p90 < 9 ms, else every second frame.
- **Battery saver**: 30 fps cap (every second 60 Hz frame) and tier capped at Medium.

---

## 6.6 Framing solver (`render/camera/framing.ts`)

Inputs: canvas size in px, safe-area insets, zone fractions (02 §2.1), the world's `cam.play` pitch (56°) and vertical FOV (26°), the max board area (24 × 30 units + 1.2 margin), lane count, slot count.

1. Compute zone rectangles in px from the usable height. On aspect ratios shorter than 19.5:9, shrink the lanes zone first (show one queued basket instead of two), never the picture zone.
2. Aim the camera at `anchor_board`. Binary-search the camera distance so the projected max board area is 93% of the screen width; if its projected height exceeds the picture zone, fit the height instead.
3. Apply a vertical lens shift (`camera.setViewOffset`) so the board's projected center sits at the picture zone's center. A lens shift keeps the perspective of a camera aimed at the board, so the keystone stays ≥ 0.88.
4. Unproject the tray zone's center line onto the tray shelf plane (y = 0.4) to place slots: spacing = zone width / S, cushion diameter `1.2 B = min(spacing × 0.86, 2.6 units)`.
5. Unproject each lane column onto the lane plane (y = 0.2): front basket at the zone's top 30%, queued baskets below at scales 0.8 and 0.66, desaturated 25% / 45% and darkened 10% / 20%.
6. Measure px per world unit at the board center; derive the board kitten head size `clamp(0.5 × cellPx, 32, 48)` ref px (floor 36 on Low) and the basket kitten head `0.38 B`.

Recomputed on resize, orientation change and safe-area change. Unit tests run the solver for 1080×2160, 1080×2340, 1080×2400, 1440×3200, 720×1600 and 1080×2520, and assert: board inside the picture zone, no zone overlap, keystone ≥ 0.88, every front basket's tap target ≥ 72 dp wide, kitten head ≥ 32 ref px.

---

## 6.7 Shading model

One lighting library (`shaders/lighting.glsl`) shared by all scene shaders. Units are the dimensionless multipliers of 04 §4.3.

```glsl
uniform vec3  uKeyDir, uKeyColor;  uniform float uKeyI, uShadowStrength;
uniform vec3  uSky, uGround;                         // already × intensity
uniform vec3  uRimDir, uRimColor;  uniform float uRimI;
uniform vec3  uFaceDir, uFaceColor; uniform float uFaceI;  // kittens only (light linking)
uniform samplerCube uEnv;          uniform float uEnvI;    // PMREM-filtered
uniform sampler2D uGobo;           uniform vec4  uGoboXform; // picnic dapple; 1×1 white elsewhere

vec3  hemi(vec3 n)                 { return mix(uGround, uSky, 0.5 + 0.5 * n.y); }
float wrapLit(float ndl, float w)  { return clamp((ndl + w) / (1.0 + w), 0.0, 1.0); }
float keyVis(vec3 wp)              { return mix(1.0, shadowPCF(wp), uShadowStrength) * gobo(wp); }
// Specular: GGX distribution, Smith-GGX correlated visibility, Schlick Fresnel. Environment: textureLod(uEnv, R, roughness × maxMip).
```

**Food** (`food.glsl`, one compiled variant per material with `#define MAT_<NAME>` and tier defines):

```
albedo   = instanceColor × detailAlbedo × creviceAO
diffuse  = albedo × (uKeyColor·uKeyI·wrapLit(N·L, wrap)·keyVis + hemi(N)) × (1 − clearcoat·Fcc)
spec     = uKeyColor·uKeyI·GGX(N,V,L,rough,F0)·keyVis + env(R,rough)·uEnvI·F(F0,N·V)·specOcclusion
coat     = clearcoat · (uKeyColor·uKeyI·GGX(N,V,L,ccRough,0.04)·keyVis + env(R,ccRough)·uEnvI·F(0.04,N·V))
sheen    = sheen · (1 − N·V)^4 · (0.5 + 0.5·N·L) · uKeyColor·uKeyI
transmit = transmission · tint · albedo · uKeyColor·uKeyI · pow(saturate(dot(V, −L)), 4) · (1 − _H01·0.4)
rim      = rimAmt · uRimColor · uRimI · pow(1 − N·V, 3) · saturate(dot(N, uRimDir) + 0.3)
color    = diffuse + spec + coat + sheen + transmit + rim + emissive
```

**Kittens** (`kitten.glsl` + `face.glsl` + `fur.glsl`):

```
fur      = coatColor(bindPos, part, whiteMasks, pattern) × (1 ± furNoise) × _AO
diffuse  = fur × (uKeyColor·uKeyI·wrapLit(N·L, 0.5)·shadowOrBlob + uFaceColor·uFaceI·wrapLit(N·Lf, 0.5) + hemi(N) + boardAO)
fuzz     = mix(fur, vec3(1), 0.6) × (0.35·uKeyColor·uKeyI + uRimColor·uRimI) × pow(1 − N·V, 2.5) × fuzzAmt
ears     = earPink × uKeyColor·uKeyI × pow(saturate(dot(V, −L)), 3) × 0.6        (part == inner ear)
eyes     = face(faceUV, expression) — GGX roughness 0.06 + env reflection inside the eye region
color    = mix(diffuse + fuzz + ears, faceColor, faceMask) + eyeSpec
```

Kittens on the board sample `board.aoGrid` at their feet so they darken next to tall blocks. All shaders end with either linear HDR output (High, Medium) or Neutral tone mapping + sRGB output (Low, §6.9).

---

## 6.8 Board and blocks

- **Instancing.** One `InstancedMesh` per material present in the level (≤ 7), all using the level's block LOD (05 `food.mesh.block`). Instance attributes (6 × vec4): `cell.xy, height, seed` · `color.rgb, neighborBits` · `popT, popScale, biteCount, flags` · `biteA (center.xyz, r)` · `biteB` · `wobble (t0, amp, dir.xz)`. Eaten blocks keep their slot with scale 0 (no buffer churn; ≤ 936 instances).
- **Crevice AO** in the fragment shader from the 8 neighbor bits: each present side neighbor darkens fragments within 0.12 cells of that side by up to 55% (less toward the top, `× (1 − 0.6·_H01)`); diagonal neighbors darken corners by up to 30%. When a neighbor pops, its bit fades out over 0.25 s (a per-instance fade value).
- **Board contact AO and fake shadows.** `board.aoGrid` (R8, W+2 × H+2, bilinear, blurred 1.5 cells) darkens the platter around blocks by up to 40%. On Low, a second lookup offset by the key direction × 0.6 cells gives directional block shadows on the platter.
- **Shadow map.** Directional (spot in the candy shop), frustum fitted once per level to the board, tray and lanes. Instanced shadow casters use custom depth materials that apply the same wobble, bite and pop deformation. Medium redraws only when a block changes; High every frame with kittens and baskets.
- **Bites and wobble** are vertex-shader deformations driven by the instance attributes (04 §4.4 values).
- **Color-blind symbols**: sampled from the sprite atlas onto the top face (`_TOP` weight), embossed via a derivative-based normal tweak.

---

## 6.9 Render pipeline per tier

### Pass list

| # | Pass | High | Medium | Low |
|---|---|---|---|---|
| 1 | Shadow map | 2048², every frame (blocks, kittens, baskets) | 1024², only after block changes (blocks only) | none |
| 2 | Main scene → MSAA target | RGBA16F, 4× MSAA | RGBA16F, 4× MSAA | sRGB RGBA8, 2× MSAA, tone map + grade in shaders |
|   | 2a backdrop quad (cached) · 2b opaque: platter, blocks, tray, baskets, kittens, accessories, eye lenses, sprinkles, crumbs, confetti · 2c outlines · 2d fur shells (alpha-to-coverage) · 2e additive/alpha: beams, motes, sprites, emotes, ghost · 2f foreground quad (cached) | all | no shells except close-ups | no shells, no lenses |
| 3 | Resolve MSAA | color + depth | color (+ depth during camera moves) | color |
| 4 | Bloom | prefilter at ½ res, 5 down / 5 up | prefilter at ¼ res, 4 / 4 | ¼ res, 3 / 3, threshold on display values > 0.85 |
| 5 | Live depth of field (only during camera moves) | CoC from depth vs the tilted focus plane, ½ res, 16-tap golden-angle disk, near/far | ¼ res | none |
| 6 | Composite to canvas | DoF mix + bloom + exposure + Neutral tone map + 32³ LUT + vignette + grain + dither + sharpen when scale < 0.95 | same, no grain | bloom add + LUT + vignette + dither |

**Tilted focus plane.** The plane passes through the board surface and the tray shelf. `CoC = clamp(|signedDistance(worldPos, plane)| × k, 0, maxBlur)` with `maxBlur` from 04 §4.10, so the play area stays sharp while the room behind and the props in front melt away.

### Resolution

| | High | Medium | Low |
|---|---|---|---|
| Internal width cap | 1200 px | 900 px | 720 px |
| Dynamic scale range (of the cap) | 0.80 – 1.00 | 0.80 – 1.00 | fixed 1.0 |
| Absolute floor | 720 px wide | 720 px | 720 px |
| Canvas backing store | device px (composite upsamples + sharpens) | device px | internal px (browser upscales) |
| Board kitten head floor | 32 ref px | 32 ref px | 36 ref px |

Render targets are allocated once at the cap; dynamic resolution changes only the viewport and the UV scale (no reallocation hitches).

### Dynamic resolution and automatic tier (`render/core/dynres.ts`, `tiers.ts`)

```
every 0.5 s over the last window:
  gpuBound = p90(frame interval) > 17.2 ms && p90(cpu work) < 10 ms
  if gpuBound:                       scale = max(min, scale − 0.05)
  elif p90(frame interval) < 14.5 ms for 3 windows:  scale = min(1, scale + 0.05)
  if scale == min && p90 > 18 ms for 5 s:  drop one tier at the next calm moment (no camera move, no sequence);
                                           immediately if p90 > 25 ms
  if p90(cpu work) > 10 ms for 3 s:  CPU relief — idle kittens' bones at 30 Hz, kitten cap −25%, particle caps −30%
```

**First launch:** read the GPU name (`gl.getParameter(gl.RENDERER)`, or `WEBGL_debug_renderer_info` if exposed) for a first guess (Adreno 730+, Adreno 8xx, Mali-G71x/G72x, Immortalis, Xclipse 9xx → High; Adreno 64x–72x, Mali-G68/G7x/G61x, Xclipse 5xx → Medium; everything else → Low), then run the `perf.swarm` scene for 2.5 s behind the title screen at that tier and step down until p90 ≤ 15 ms. Saved in `kp.settings.v1.autoTier`; re-checked once if the saved tier later forces a drop. The player can override in settings.

### Performance budgets (on the tier's reference GPU class, 60 fps)

| Budget | High | Medium | Low |
|---|---|---|---|
| Reference GPU class | Adreno 740 / Immortalis-G715 / Mali-G715 | Adreno 710 / Mali-G68 MP5 / Mali-G615 MC2 / Xclipse 530 | Mali-G57 MC2 / Adreno 610–619 |
| GPU frame | ≤ 12.5 ms | ≤ 12.5 ms | ≤ 13.5 ms |
| — shadows | 1.2 | 0.4 (amortized) | 0 |
| — opaque play layer (board, blocks, tray, baskets) | 3.5 | 3.2 | 4.0 |
| — kittens incl. outlines, accessories | 2.8 | 2.6 | 3.0 |
| — fur shells, lenses, whiskers | 1.2 | 0.3 (close-ups only) | 0 |
| — particles, emotes, beams, motes | 1.4 | 1.4 | 1.5 |
| — post (bloom, composite, live DoF) | 2.2 | 2.4 | 1.6 |
| — UI | 0.2 | 0.4 | 0.6 |
| JavaScript per frame | ≤ 6 ms | ≤ 6 ms | ≤ 7 ms |
| Draw calls | ≤ 80 | ≤ 60 | ≤ 45 |
| Triangles drawn | ≤ 600k | ≤ 350k | ≤ 160k |
| Max kittens / particles | 256 / 4096 | 192 / 2048 | 128 / 1024 |
| GPU memory (targets + textures + buffers) | ≤ 220 MB | ≤ 150 MB | ≤ 70 MB |
| JS heap | ≤ 150 MB | ≤ 150 MB | ≤ 120 MB |
| Cold start to title | ≤ 4 s | ≤ 5 s | ≤ 7 s |

The budgets are starting points. The real gate is the owner's phone holding 60 fps in the auto-selected tier (09 milestones); the cloud can only measure relative numbers (draw calls, triangles, CPU time) because it renders in software.

---

## 6.10 Kitten crowd and particles

**Kitten state** lives in structure-of-arrays typed arrays sized to the tier's max: position, velocity, heading, scale, LOD, bone row, state, clip A/B ids, times and blend weight, expression parameters, color index, seed, spring states. No per-kitten objects in the frame loop.

**Bone texture.** `RGBA32F`, 42 × maxKittens texels (14 bones × a 3×4 matrix = 3 texels per bone, one row per kitten). Each frame only the rows of animated kittens are uploaded with `texSubImage2D` (≈ 170 KB at 256 kittens).

**Draws.** One instanced draw per LOD bucket (LOD0, LOD1, LOD2), each with per-instance `boneRow, colorIndex, expression (2 × vec4), flags`. Outline: the same buckets drawn again with front-face culling, extruded in clip space by `outlinePx × 2 / viewportPx × w`. Accessories: one instanced draw per accessory type present (≤ 7) reading the head bone. Shells: `instanceCount = heroKittens × shells`, shell index = `gl_InstanceID % shells`. Lenses and whiskers: instanced from the head bone and face anchors.

**LOD selection** per kitten per frame from its projected head size (04 §4.6 thresholds) with 10% hysteresis.

**Update rates.** All active kittens at 60 Hz; on Low (or under CPU relief) sleeping, idle and basket-hidden kittens at 30 Hz on alternating frames.

**Paths.** Margin-ring cells (02 §2.3) are drawn as the platter's 1.2-unit rim whatever the cell size; kittens there follow the rim's center line. A BFS over the visual walkable grid (≤ 28 × 38 cells including the margin) runs whenever a block pops; each kitten gets a path when it is assigned a bite or sent home, smoothed with Catmull-Rom; local separation from neighbors within 0.8 body lengths using a spatial hash.

**Particles.** One instanced draw per particle kind with a ring buffer of instances. Spawning writes only the new range (`addUpdateRange`). The vertex shader computes position from `(now − spawnTime)`: ballistic flight with drag, one precomputed bounce, rest, then shrink. Dead particles collapse to zero size. Emotes are screen-space sprites sized in pixels.

---

## 6.11 Cached backdrop and foreground layers

1. On entering a world (and on resize), render `bg_*` nodes with "beauty" settings into an HDR texture at the internal cap (Low: 0.75 of it): 4096 shadow map (2048 on Low), all world point lights, environment lighting, then apply depth of field once using the tilted focus plane. Render `fg_*` nodes into a premultiplied-alpha texture the same way.
2. Every frame: draw the backdrop as a full-screen quad first (depth test and write off), then the live play layer, then the foreground quad.
3. Camera moves: for dolly or push-in factor `f` toward screen point `p`, scale the backdrop by `1 + (f − 1) × 0.35` and the foreground by `1 + (f − 1) × 1.6` about `p` (parallax). On High and Medium, the intro glide and win orbit render `bg_*` live instead (with live depth of field); Low always uses the transformed cache.
4. `live_*` nodes (twinkling bulbs) render every frame over the backdrop.

The backdrop is shared across all levels of a world in a session (the play camera is fixed per world).

---

## 6.12 Platform

- **Pause when backgrounded.** `visibilitychange` (web) and Capacitor `App` `pause`/`resume` stop the frame loop and the presentation clock; nothing renders in the background.
- **WebGL context loss.** Handle `webglcontextlost` (prevent default) and `webglcontextrestored`: rebuild targets, re-upload meshes from CPU copies kept by the registry, re-bake caches and LUTs, recompile shaders. A sleeping-kitten overlay covers the ~0.5 s rebuild.
- **Shader warm-up.** During loading, compile every material × tier variant in use with `renderer.compileAsync` (uses `KHR_parallel_shader_compile` when available). No first-use hitches.
- **Capability fallbacks.** If `EXT_color_buffer_half_float`/`EXT_color_buffer_float` is missing or a half-float MSAA target fails to allocate, that device uses the Low pipeline for passes 2–6 whatever its tier.
- **Precision.** `highp` in all vertex shaders and in fragment shaders that use world positions or the bone texture.
- **Saves.** Settings in `localStorage` (persists inside the Capacitor WebView).
- **Android build.** `.github/workflows/kitten-android.yml` (paths `kitten-puzzle/**`): `npm ci`, `npm run build`, `npx cap sync android`, `./gradlew assembleDebug`, publish `Mewnchies.apk` to a prerelease tagged `kitten-latest-<branch>`, mirroring Dead Tide's workflow. The APK is signed with a committed throwaway debug keystore (`kitten-puzzle/android/app/debug.keystore`, the standard public `android` passwords, the same practice as the React Native app template), so each new build installs over the last one and keeps saves; that key is never used for a store release. App id `com.kittenpuzzle.game`, name "Mewnchies", portrait lock, full screen, screen kept awake while playing.

---

## 6.13 How the engineer checks its own work

### Unit tests (Vitest)

| Area | Tests |
|---|---|
| Sim | Reachability, settle order, tie-breaks, waiting/resume, jam and win detection, boosters, determinism (same taps → identical events) |
| Presentation | Scheduler invariants 1–5 (§6.2) over 200 random tap sequences × 5 pictures; backlog speed-up; slot fast-forward |
| Render logic | Framing solver on 6 screen sizes (§6.6); LOD selection with hysteresis; tier configs within budgets (estimated draws and triangles); LUT generation (identity grade → identity LUT within 1/255) |
| Assets | Every manifest entry validates against its contract; picture validation (02 §2.10); palette thresholds (04 §4.1, port of `reference/palette_check.py`); clips allocate nothing and stay within joint limits |

### Gallery (`gallery.html`)

| Page | Shows | Used for |
|---|---|---|
| Kitten turntable | Any color × LOD × tier, rotating; live proportion sliders (runs the generator in the browser) | `G01` |
| Animation viewer | Any clip, scrub bar, speed, loop, bone overlay, event markers, size factor `amp` slider | Clip review |
| Expression sheet | All expressions at 48 px and 240 px | `G02` |
| Readability sheet | 10 × 10 kitten-on-block grid at 32 px heads with automatic pass/fail | `G03` |
| Material swatches | Each food material on a block and a sphere under each world's light | `G04` |
| Palette fidelity | Rendered top faces vs palette hex with ΔE | `G05` |
| Effects sandbox | Buttons to fire every `fx.*` and every PresentEvent at a chosen spot | Juice review |
| World viewer | Each diorama with every camera preset; cached vs live layers toggle | Lighting review |
| Post toggles | Each post effect on/off, split-screen before/after | Tuning |
| Tier compare | Same frame at High / Medium / Low side by side | `S15` |
| UI kit | Every button, card, icon and their press animations | UI review |

Every gallery page accepts `?det=1&seed=N` for repeatable screenshots.

### Screenshot harness (`npm run shots`)

Playwright with the pre-installed Chromium, emulating a Pixel 7 (1080 × 2400 output). `npm run shots -- --tier high,low --ids S01,S05` loads `index.html?shot=S05&tier=high&det=1&seed=1`, fast-forwards to the scripted moment, captures a PNG to `shots/<tier>/<id>.png`, and writes `shots/report.md` with the rubric of 04 §4.13 for each image. The engineer then opens each PNG, answers every "must" yes or no in the report, and turns each "no" into a task. Running the same shot twice must give an identical image (determinism check). Once a shot is approved, it becomes a golden image; later runs report a pixel-difference percentage so unintended visual changes are caught.

### Debug panel (three-finger tap, or `?debug=1`)

FPS (average, p90, 1% low), session stats (the same numbers over the whole level), frame-time graph, CPU work time, render scale, tier switch (live), draw calls, triangles, kitten count by LOD, particle count, GPU name, placeholder asset list, level select and skip, time scale (0.1x–4x), pause and single-step, freeze camera, toggles for every post effect and feature, reachability overlay, sim state overlay (slots, hunger, `exposedBy` arrows), camera presets, spawn-N-kittens stress test, win now, fail now, autopilot on/off, lose WebGL context (recovery test), a Gallery button that opens `gallery.html` inside the app.

### Perf scenarios

`?perf=swarm` (level 30's picture, a synthetic tray of seven 12-kitten baskets eating at once plus wandering kittens up to the tier's kitten cap, continuous effects), `?perf=win` (win sequence with max confetti), `?perf=idle`, `?perf=soak&minutes=20` (autopilot plays levels in a loop). Each prints average / p50 / p90 / p99 frame time, CPU work, draws, triangles, kitten and particle counts and JS heap to the debug overlay (so the owner can screenshot it) and to the console (so Playwright can collect relative numbers in the cloud).
