# 5. Asset list and registry

Every visual asset, with a stable ID, what it is, the exact recipe to build it in code or data, and its tier variants. Design values (colors, sizes, timings) come from [04-art-bible.md](04-art-bible.md).

Nothing here is a bitmap or a recording. Assets are procedural meshes, shaders, data files and code. The only third-party files are two open-license fonts.

---

## 5.1 The registry

### Rules

1. **Stable IDs** of the form `domain.kind.name[.variant]` (for example `kitten.mesh`, `food.mat.jelly`, `world.bakery.light`). An ID never changes meaning.
2. **Contracts.** Each ID has a contract (§5.2) with a version number. Code declares the contract it expects; a file meeting that contract can replace any other, hand-made or licensed, with no code changes.
3. **Placeholders first.** Every ID has a placeholder built in code by the engineer, so the game always runs. The registry uses the real asset when the manifest lists one with a matching contract and it validates; otherwise the placeholder, and it says so in the debug panel and in the log (`PLACEHOLDER kitten.mesh`).
4. **Ownership.** `kitten-puzzle/assets/**` and `kitten-puzzle/tools/assetgen/**` belong to the asset designer; `kitten-puzzle/src/**` to the engineer. Changing a contract means editing this file and bumping the contract number in the same pull request.
5. **Determinism.** Generators take a seed and produce byte-identical output for the same inputs, so diffs are meaningful.

### Code shape

```ts
// src/assets/registry.ts
export type AssetKind =
  | 'mesh' | 'rig' | 'clip' | 'material' | 'palette' | 'picture' | 'lanes'
  | 'diorama' | 'lightRig' | 'grade' | 'env' | 'fx' | 'spriteAtlas' | 'icon' | 'font' | 'theme';

export interface AssetDecl<T> {
  id: string;                     // 'kitten.mesh'
  kind: AssetKind;
  contract: number;               // contract major version this code expects
  placeholder: () => T;           // always available, built in code
  validate: (a: T) => string[];   // [] means valid; run on load and in tests
}
```

```json
// assets/manifest.json (written by tools/assetgen, hand-edited for data files)
{
  "kitten.mesh":        { "file": "meshes/kitten.glb",         "contract": 1, "version": "a1.2", "sha256": "…" },
  "food.mat.frosting":  { "file": "materials/frosting.json",   "contract": 1, "version": "a1.0", "sha256": "…" }
}
```

Milestone gates include a test that lists which IDs must be real (not placeholders) by then (09-milestones).

---

## 5.2 Contracts

### `kitten.mesh` (contract 1), file `meshes/kitten.glb`

- Three meshes named `LOD0`, `LOD1`, `LOD2`, all skinned to one 14-joint skin whose joint names and order match `kitten.rig`.
- Units: `H` = 1.0 = head width. Kitten faces +Z, +Y up, paws on y = 0, centered between the paws at x = z = 0.
- Attributes: `POSITION`, `NORMAL` (float32×3), `JOINTS_0` (uint8×4), `WEIGHTS_0` (float32×4, sum 1), `_PART` (uint8: 0 fur, 1 white patch candidate, 2 inner ear, 3 nose, 4 paw pad, 5 eye region, 6 cheek), `_FACEUV` (float32×2, face space of 04 §4.6; vertices off the face get (9, 9)), `_AO` (float32, 0 occluded … 1 open), `_FUR` (float32, fur length factor 0…1.5).
- Triangle limits: LOD0 ≤ 6,500, LOD1 ≤ 1,000, LOD2 ≤ 400. No materials or textures inside; shading is ours.
- Validation: joint names/order, attribute presence and ranges, triangle limits, bounding box within (±0.7, 0…1.7, ±0.9).

### `kitten.rig` (contract 1), file `meshes/kitten.rig.json`

```json
{
  "bones": ["root","body","chest","head","earL","earR","tail1","tail2","tail3","legFL","legFR","legBL","legBR","belly"],
  "parents": [-1, 0, 1, 2, 3, 3, 1, 6, 7, 2, 2, 1, 1, 1],
  "bind": [ { "t": [0,0,0], "r": [0,0,0,1] }, "… one per bone, local to parent" ],
  "face": { "origin": [0, 0.78, 0.60], "eyes": [[0.24, 0], [-0.24, 0]], "nose": [0, -0.13], "mouth": [0, -0.18] },
  "mounts": { "cherry": { "t": [-0.32, 1.12, 0.16], "r": [0,0,0.17,0.99] }, "…": "one per accessory, head-local" },
  "springs": { "ear": [180, 10], "tail": [[120, 8], [90, 8], [60, 8]], "belly": [140, 9], "sprout": [150, 6] },
  "whiteMasks": [ { "name": "muzzle", "ellipsoid": { "c": [0, 0.68, 0.60], "r": [0.23, 0.13, 0.12] } }, "…" ]
}
```

`whiteMasks` are ellipsoids in bind-pose space that the kitten shader evaluates per pixel to paint muzzle, chest, socks, bib and tuxedo patches crisply at any size. Each coat in `palette.gameplay` lists which masks it turns on.

### `kitten.clip.<name>` (contract 1), file `assets/clips/<name>.ts`

```ts
export interface PoseBuffer { t: Float32Array; r: Float32Array; s: Float32Array } // 14×3, 14×4, 14×3 (local to bind)
export interface ClipParams { amp: number; speed: number; seed: number; target?: [number, number, number] }
export interface Clip {
  id: string; duration: number; loop: boolean;
  events?: { t: number; name: string }[];           // e.g. { t: 0.05, name: 'kitten.bite' }
  sample(t: number, p: ClipParams, out: PoseBuffer, face: FaceParams): void; // no allocation
}
```

Clips are pure functions of time and parameters (tested for no allocation and for staying inside joint limits).

### `kitten.acc.<color>` (contract 1), file `meshes/kitten-accessories.glb`

Ten meshes named by color, each with `LOD0` ≤ 600, `LOD1` ≤ 120, `LOD2` ≤ 60 triangles, origin at the mount point, attributes `POSITION`, `NORMAL`, `_PART` (0 base color, 1 accent, 2 shine). Rigid on the head bone.

### `food.mat.<material>` (contract 1), file `materials/<material>.json`

```json
{
  "id": "frosting",
  "geometry": { "height": 0.55, "bevel": 0.16, "top": { "type": "dome", "amount": 0.08, "spiral": 3 } },
  "shading":  { "roughness": 0.38, "f0": 0.035, "clearcoat": [0, 0], "sheen": 0.2, "wrap": 0.35,
                "transmission": [0.08, 1.2], "detail": { "type": "spiral", "strength": 0.35, "noise": [0.03, 0.15] } },
  "bite":     { "interior": "base", "valueShift": 0.08 },
  "wobble":   { "omega": 22, "decay": 7, "amp": 0.04 },
  "fx":       { "crumbs": "fx.crumbs.soft", "extra": "fx.frosting_splat" }
}
```

Keys and ranges are validated; unknown keys are errors. The block mesh is generated at runtime from `geometry` (§5.3 `food.mesh.block`).

### `palette.gameplay` (contract 1), file `palette/gameplay.json`

Ten entries `{ id, block, fur, outline, accessory, symbol, coat: { masks: [...], pattern, patternColor } }` exactly as 04 §4.1. Validated by the palette test (ΔE thresholds of 04 §4.1).

### `pic.<id>` and `lanes.<id>` (contract 1)

Formats in 02 §2.10 and §2.11.

### `world.<id>.diorama` (contract 1), file `worlds/<id>/diorama.glb`

- Scene nodes tagged by name prefix: `bg_*` (cached backdrop layer), `fg_*` (cached foreground layer), `live_*` (rendered live: animated props such as the fairy-light bulbs), `anchor_*` (empties: `anchor_board` center of the board area, `anchor_window`, `anchor_lamp`, `anchor_beams`).
- Vertex attributes `POSITION`, `NORMAL`, `COLOR_0` (albedo × baked AO, linear), optional `_ROUGH` (float) and `_EMIT` (float, emissive strength); no textures. Glass and special surfaces use node name suffixes `_glass`, `_emissive`, `_water`.
- World units as in the game (board area 24 × 30 centered at `anchor_board`).

### `world.<id>.light`, `world.<id>.grade`, `world.<id>.env` (contract 1)

JSON with exactly the parameters of 04 §4.3 and §4.10. `env` describes the procedural environment scene: `{ "sky": [top, horizon, bottom], "panels": [ { "dir": [x,y,z], "size": [w,h], "color", "emissive" } ], "blobs": [...] }`.

### `fx.<name>` (contract 1), file `fx/<name>.json`

```json
{ "id": "crumbs.soft", "kind": "mesh-particles", "mesh": "chunk", "count": [4, 8], "life": [1.5, 3.0],
  "speed": [1.2, 2.4], "cone": 55, "gravity": 9.0, "bounce": 0.35, "size": [0.05, 0.12],
  "color": "block", "colorJitter": 0.08, "sugarChance": 0.2, "fadeOut": "shrink" }
```

`kind` is one of `mesh-particles`, `sprites`, `ribbons`, `decal`, `screen` (screen-space effects like the rewind tint).

### `sprite.atlas` (contract 1), file `sprites/shapes.json`

Named frames as signed-distance shape definitions (circles, rounded polygons, Bézier paths) rendered into a 1024² atlas at load (512² on Low). Frames: `heart, star4, star5, circle_soft, ring, drop, zzz, exclaim, question, tear, note, paw, puff, confetti_rect, confetti_circle, confetti_heart, leaf, petal, speed_line, sparkle_cross, check, symbol_*` (10 symbols).

### UI (`ui.icon.<name>`, `ui.font.display`, `ui.font.body`, `ui.theme`)

Icons are SVG files on a 24-unit grid with round caps and joins, `currentColor` fills. Fonts are WOFF2. `ui.theme` is CSS custom properties generated from 04 §4.11.

---

## 5.3 Asset table

**Tier variants** say what changes per tier (H = High, M = Medium, L = Low). "Runtime generator" means code inside the game builds it at load from parameters; everything else is a file in `assets/`.

### Kittens

| ID | Description | Construction recipe | Tier variants | Placeholder |
|---|---|---|---|---|
| `kitten.mesh` | The kitten body, three LODs | **§5.4** (SDF sculpt → surface nets → simplify → bake) | LOD0 baskets and close-ups (H), close-ups only (M); LOD1 board; LOD2 L crowds above 96 and heads < 30 px | Merged primitives: sphere head r 0.5, capsule body, cone ears, 3 cylinder tail segments, 4 sphere paws, each rigidly bound to its bone; `_FACEUV` by planar projection; ~800 tris |
| `kitten.rig` | Skeleton, bind pose, face anchors, mounts, springs, white masks | Written by the generator from the proportions table (04 §4.6) | same | Same JSON with the placeholder's bind pose |
| `kitten.acc.cherry` … `kitten.acc.cocoa` | Ten head accessories | Small SDF or lathe/extrude models per 04 §4.6, meshed at 1/160 H voxels, simplified to 600 / 120 / 60 tris, `_PART` painted by primitive | LOD per kitten LOD; L skips accessory outlines | Colored primitive per color (cone, sphere, box, disc…) so silhouettes still differ |
| `kitten.shell` | Fur shell mesh | File `meshes/kitten-shell.glb` from the kitten generator: an LOD1-density mesh (~2,000 tris) from the same SDF with `_FUR`, skinned like `kitten.mesh`; drawn N times with an instance-to-shell index | H 10 shells, M 6 (close-ups), L none | none (feature off) |
| `kitten.eyeLens` | Glossy dome per eye | Spherical cap r 0.14 H, h 0.035 H, 64 tris, placed at `face.eyes` on the head surface | H baskets + close-ups, M close-ups, L none | none |
| `kitten.whisker` | Whisker ribbons | 6 camera-facing ribbons, 8 segments each, built at runtime from `face` anchors | H baskets + close-ups, M close-ups, L none | none |
| `kitten.clip.*` | The 35 clips and modifiers of 04 §4.7 | TypeScript modules: keyframes with cubic Hermite curves and math (sine bounce, springs, noise) per the clip table; each exports events | same everywhere; L updates idle and sleeping kittens' bones at 30 Hz | Five simple clips: `idle_sit` (breathing), `scamper` (bounce), `nibble` (head bob), `tumble_out` (arc), `curl_sleep` |
| `kitten.face` | Face shader parameters | Code in the kitten shader (06 §6.7) using `kitten.rig.face` | Lid lines only ≥ 80 px head | Two dark dots + one catchlight each |

### Food and board

| ID | Description | Construction recipe | Tier variants | Placeholder |
|---|---|---|---|---|
| `food.mat.frosting` … `food.mat.ice_cream` | 12 food materials | JSON per 04 §4.4 | H full; M sprinkle geometry → painted dashes; L no detail normals, no clearcoat lobe, no internal glints | Rough plastic, roughness 0.5 |
| `food.mesh.block` | Block meshes per material and LOD | **Runtime generator**: rounded box of footprint 0.92, height and bevel from the material; bevel arcs with 4 / 2 / 1 segments, top grid 6×6 / 3×3 / 1×1; top shaped by `dome` (`h · (1 − r²)^1.5`), `spiral` (ridges along an Archimedean spiral of 3 turns), `inset` (chocolate square) or `scoop`. Side faces subdivided 4×3 at LOD0 so bites deform. Bottom face omitted. Attributes `_H01` (0 bottom … 1 top), `_TOP` (top-face weight), `_EDGE` (distance to the bevel edge) | LOD chosen per level from cell size: ≥ 70 px LOD0, 45–70 LOD1, < 45 LOD2; M one step coarser, L two | Rounded box, 1 bevel segment |
| `food.sprinkle` | Sprinkle capsule | Runtime capsule, 24 tris, instanced 6–10 per sprinkles block with seeded positions | H only | none |
| `pic.w1-01` … `pic.w3-30` | The 30 pictures | Hand-authored JSON grids (02 §2.9, §2.10) | same | A 10×10 test pattern with 3 colors |
| `lanes.*` | Basket queues | Placeholder generator 02 §2.11 until the level pipeline | same | Generator |
| `board.platter.<world>` | The serving board under the picture | **Runtime generator** sized to the picture + 1.2-unit margin: bakery rounded slab r 0.6, 0.5 thick, `mat.wood.maple`; picnic straw placemat 0.15 thick with a 0.2 frayed fringe (displaced strips); candy shop enamel tray r 0.8 with a raised gold rim torus 0.12 | same | Flat beige rounded box |
| `board.aoGrid` | Occupancy / contact AO texture | **Runtime**: W+2 × H+2 R8 texture from the grid, blurred 1.5 cells, updated on every pop with a 0.25 s fade; also sampled with a light-direction offset for Low-tier block shadows | same | same |

### Tray, lanes and baskets

| ID | Description | Construction recipe | Tier variants | Placeholder |
|---|---|---|---|---|
| `basket.mesh` | Woven basket with cushion, bow and tag | Lathe profile (bottom r 0.42 B, top r 0.50 B, height 0.42 B, 32 segments) + rim torus r 0.035 B + inner cushion (SDF pillow) + bow (scaled `kitten.acc.strawberry` lobes, recolored per basket) + round tag r 0.16 B with the color symbol embossed; `mat.wicker` | LOD0 3,000 tris (H), LOD1 1,000 (M, L) | Brown cylinder with a colored band |
| `basket.number` | Kitten count label | **Runtime digit atlas**: digits 0–9 rasterized from `ui.font.display` with Canvas 2D at 128 px with the outline baked per color, drawn as camera-facing sprites | Atlas 1024² (H, M), 512² (L) | Canvas text |
| `tray.cushion.<world>` | Slot cushion | SDF pillow (rounded superellipsoid 1.2 B × 0.25 B) in the world fabric; picnic: straw coaster with a leaf; candy shop: glass dish + pastel cushion | same | Flat disc |
| `tray.ring` | Slot state ring | Runtime torus r 0.66 B, tube 0.035 B, emissive in the state color, fill drawn by angle in the shader | same | same |
| `tray.shelf.<world>` | Raised front shelf for the tray | Rounded box 26 × 2.2 × 0.4 units with a scalloped paper edge (bakery), tablecloth runner (picnic), glass shelf with gold trim (candy shop) | same | Plain box |
| `lane.rail.<world>` | Lane backing | Shallow rounded troughs per lane in the world material | same | Plain strips |
| `prop.featherWand` | Feather toy for the Feather Wand booster (07 J56) | Runtime: stick `tube` r 0.03 units × 3 cells in `mat.wood.maple`, string as a catenary `tube` r 0.008, tuft of 3 SDF feathers (`#FF9CC4`, `#FFF6E0`, `#CDB6F2`) and a bead r 0.06; the tuft hangs on a spring (stiffness 60, damping 4) | same | Pink sphere on a line |

### Worlds

Diorama props are rendered only into the cached backdrop and foreground layers, so they may be detailed (budget per world: ≤ 250k triangles, ≤ 40 objects).

| ID | Description | Construction recipe | Tier variants | Placeholder |
|---|---|---|---|---|
| `world.bakery.diorama` | Marble counter, maple board area, cream wall with wainscot, window (frame, sheer curtains, garden bokeh), shelves with 5 sprinkle and candy jars, mint stand mixer, cake stand with 6 macarons, rolling pin, whisk, flour sack, potted basil, cooling rack with cookies; foreground: teacup with saucer (left), sugar bowl (right) | Toolkit §5.5: `roundedBox` (counter, shelves), `lathe` (jars, cups, bowls, cake stand, pot, rolling pin), `sdfMesh` (mixer, flour sack, macarons, cookies, basil leaves), `tube` (whisk wires, cooling rack), `cloth` (curtains: plane with 7 sine folds and hem, sheer `_glass`-like translucency), `scatter` (sprinkles and candies inside jars); AO baked into `COLOR_0` | Cache rendered at full res with 4096 shadows on every tier; L stores it at 0.75 res | Gradient wall + flat counter |
| `world.picnic.diorama` | Gingham blanket with soft folds on grass, straw placemat area, wicker hamper, lemonade pitcher with ice and lemon slices, jam jar with gingham lid, tree trunk, berry bushes, distant hills, sky dome; foreground: big strawberry with leaves (left), clover clump (right) | `cloth` (blanket), instanced grass blades (20k tapered quads, cached only), `lathe` (pitcher, jar), `roundedBox` (ice), `sdfMesh` (hamper body with weave shader, trunk with noise, bushes as blob unions with berry spheres, hills, strawberry) | as above | Green ground + blue sky |
| `world.candyshop.diorama` | Glass counter with an inner shelf of candies, enamel tray area, striped plum wallpaper, dark wood shelves with 8 glowing candy jars, lollipop bouquet, pastel cash register, fairy-light string (12 bulbs), window with moon and stars, 2 paper lanterns, pendant lamp; foreground: jellybean jar (left), swirl lollipop (right) | `lathe` (jars, lanterns, lamp shade), `sdfMesh` (register, gumdrops), `tube` (fairy-light wire as a catenary, lollipop sticks), discs with swirl shader (lollipops), emissive bulbs tagged `live_` so they twinkle | as above; bulbs live on all tiers | Dark wall + emissive dots |
| `world.<id>.light` | Lighting rig | JSON from 04 §4.3 | Point lights 4 / 2 / 0; shadow map 2048 / 1024 / none | Single directional light |
| `world.<id>.grade` | Post settings and LUT source | JSON from 04 §4.10, baked into a 32³ LUT at load | Grain H only | Identity |
| `world.<id>.env` | IBL environment | JSON scene (04 §4.3) rendered at load into a 128² cube map, then pre-filtered (three.js PMREM) | 128² (H, M), 64² (L) | Uniform gray |
| `world.<id>.beams` | Sunbeam cards | Runtime: N long quads aligned to the key direction, soft-edged by a 1D falloff across and a 3D noise scroll (0.03/s), depth-fade 0.5 units against the scene | 5 / 4 / 2 shafts | none |

### Effects

Each effect is a JSON definition (§5.2 `fx`) run by the particle system (06 §6.10). Timings are in [07-juice-checklist.md](07-juice-checklist.md).

| ID | Description | Recipe | Tier variants |
|---|---|---|---|
| `fx.crumbs.soft` / `.crunchy` / `.glossy` | Food bits per bite and pop | Mesh particles: chunk mesh (rounded cube, 20 tris, or flat chip), 4–8 per bite, 10–16 per pop, analytic ballistic flight + one bounce, block color ±8%, 20% sugar-white | Counts ×1 / ×0.7 / ×0.5 |
| `fx.sugar_dust` | Soft puff at a bite | 6 `circle_soft` sprites, 0.6 s, expand 1.0 → 2.2, alpha 0.5 → 0 | 6 / 4 / 3 |
| `fx.frosting_splat` | Splat on pop of frosting/cream/ice cream | 1 decal blob on the board + 3 droplets on neighbors, fade over 4 s | H, M; L droplets only |
| `fx.jelly_drops` | Glossy droplets on jelly pop | 5 sphere particles with clearcoat shading | 5 / 4 / 2 |
| `fx.choco_shards` | Shards on chocolate pop | Flat chips, spin, glossy | 8 / 6 / 4 |
| `fx.candy_glints` | Glints on candy pop | 4 `sparkle_cross` additive, 0.4 s | same |
| `fx.crumb_puff` | Crumb cloud from a sneeze | 8 `puff` sprites tinted with the last food color + 4 tiny chunk particles, 0.5 s | 8 / 6 / 4 |
| `fx.pop_ring` | Expanding ring on every pop | 1 `ring` sprite, 0.25 s, 0 → 1.4 cells, block color lightened 40% | same |
| `fx.sparkle` | Generic twinkle | `star4` additive, scale pulse 0 → 1.2 → 0 in 0.35 s, `#FFF6E0` | caps 64 / 40 / 24 |
| `fx.heart`, `fx.exclaim`, `fx.question`, `fx.sweat`, `fx.zzz`, `fx.tear`, `fx.note` | Emotes | Screen-space sprites, 28 ref px, pop-in 0.18 s with overshoot, rise 0.4 cells over 0.8 s, fade last 0.25 s | Emote cap 16 / 10 / 6 |
| `fx.dust_puff` | Landing puffs | 5 `puff` sprites, warm gray `#E8DCD2` at 60%, 0.4 s | 5 / 4 / 3 |
| `fx.tap_ripple` | Ring at the touch point | `ring` sprite, 0.3 s, 0 → 80 ref px | same |
| `fx.speed_lines` | Dash streaks | 3 `speed_line` sprites trailing a dashing kitten | H, M |
| `fx.confetti` | Win confetti | 3D quads 0.25 × 0.12 cells (rect, circle, heart masks), two-sided, picture palette + `#FFF8F2` + gold `#E8C170` (gold uses F0 0.9), drag fall with flutter: spin 6–14 rad/s about a random axis, sway sin(2.5 t), life 3.5 s; 3 per ghost block plus two bursts from emitters just off-screen at the bottom corners | 320 / 180 / 90 |
| `fx.clear_wave` | Ring of sparkles from the last block | 40 `star4` placed along an expanding ring (0 → 1.5× board size in 0.6 s) | 40 / 30 / 16 |
| `fx.ghost_picture` | Sugar-glass picture at win | All original blocks redrawn with the ghost shader: Fresnel 0.9, base colors at 35%, additive; diagonal glint band 0.15 board-widths wide crossing in 0.6 s; then each block emits 3 confetti | same (confetti per tier) |
| `fx.zzz_bubbles`, `fx.burp_bubble` | Sleep and burp bubbles | `circle_soft` with a highlight, float and pop | H, M |
| `fx.feather_trail` | Sparkle trail behind a hunting leap | Ribbon of `star4` sprites spawned every 30 ms | 12 / 8 / 4 per leap |
| `fx.gift_open`, `fx.cushion_drop`, `fx.rewind_tint` | Booster moments | Recipes in 07 J59, J54 and J57 (`fx.gift_open` is DOM and SVG on the win card; `fx.rewind_tint` is a `screen` effect) | same |
| `fx.motes` | Dust / pollen / sugar motes | GPU point sprites with curl-noise drift, brighter inside beams | 300 / 160 / 60 |
| `fx.butterflies` (picnic), `fx.dandelion` (picnic), `fx.jar_twinkles` (candy shop), `fx.steam` (bakery teacup), `fx.shooting_star` (candy shop window) | Ambient life | Butterflies: 2-quad wings flapping 9 Hz on a Lissajous path; dandelion seeds: sprite + 6-ray tuft; steam: 8 `circle_soft` rising and widening; jar twinkles: 20 `star4` glints blinking on jar glass; shooting star: streak sprite across the window every 20–40 s | Butterflies 3 / 2 / 1 |
| `sprite.atlas` | All sprite shapes | §5.2 | 1024² / 1024² / 512² |

### UI

| ID | Description | Recipe | Tier variants |
|---|---|---|---|
| `ui.font.display` | Fredoka (SIL Open Font License) | WOFF2, weights 500–700, Latin subset; license file alongside | same |
| `ui.font.body` | Nunito (SIL Open Font License) | WOFF2, weight 800, Latin subset; license file alongside | same |
| `ui.theme` | Colors, radii, shadows, motion springs | CSS custom properties from 04 §4.11 | same |
| `ui.icon.pause`, `.play`, `.speed2x`, `.retry`, `.home`, `.settings`, `.album`, `.next`, `.colorblind`, `.motion`, `.graphics`, `.battery`, `.sound`, `.music`, `.haptics`, `.lock`, `.booster.cushion`, `.booster.feather`, `.booster.rewind`, `.gift`, `.check`, `.stamp` | Icons | Hand-written SVG paths on a 24 grid (04 §4.11 motifs) | same |
| `ui.logo` | 3D "Mewnchies" logo | Runtime: Fredoka Bold glyph outlines via opentype.js → shapes → extrude 0.35, bevel 0.08 with 4 segments, `food.mat.frosting` in strawberry + drizzle tube along each glyph's top edge in `#FFF8F2`; placeholder is the word in CSS | Bevel segments 4 / 3 / 2 |
| `ui.ghostPaw` | Tutorial paw | `paw` atlas frame at 120 ref px | same |
| `ui.postcard` | Win postcard frame | Runtime: render target 1080 × 1350 with a scalloped frame; the paw stamp is the separate `ui.icon.stamp` SVG layered on top so it can thump (07 J52) | H, M at 1080; L at 720 |
| `ui.mapNode` | Level node thumbnail | Runtime: picture grid drawn as rounded 2D pixels with Canvas 2D (each cell a rounded square with a top highlight) | same |

---

## 5.4 Kitten construction recipe

Tool: `tools/assetgen/kitten.ts`, run with `npm run assets:kitten`. TypeScript on Node, using only `meshoptimizer` (simplification) and `@gltf-transform/core` (writing GLB). The same module runs in the browser gallery so proportions can be tuned live with sliders.

1. **Signed-distance sculpt.** Build three families of primitives from the proportions table (04 §4.6): *head* (head ellipsoid, cheek fluff spheres, muzzle bump), *ears* (two rounded cones), *body* (bean body, legs, thighs, paws, tail segments as round cones, tail ball). Within a family, combine with polynomial smooth-min (blend radius 0.08 head/body, 0.05 cheeks, 0.03 paws). Ears join the head with blend 0.03 so their edges stay crisp. Head joins body with blend 0.08 at the neck.
2. **Mesh.** Surface nets on a grid with voxel size 1/96 H over the bounding box (about 1.4 × 1.8 × 1.9 H → 134 × 173 × 182 cells), producing ~70k triangles. Normals from the SDF gradient (central differences, step 0.002 H), not from triangles, so shading is perfectly smooth.
3. **Part IDs.** Each vertex takes the part of the primitive with the smallest distance; inner ear = ear vertices whose normal points within 60° of the ear's front axis and lie inside the inner triangle (60% of the ear); paw pads = paw vertices with normal.y < −0.6; eye region = head vertices within 0.16 H of an eye center in face space.
4. **Skin weights.** Every primitive belongs to a bone (head family → `head`, ear → `earL/R`, body → `body`/`chest` by z, legs → leg bones, tail segments → `tail1..3`, belly region → `belly`). Weight for bone b = softmax(−d_b / 0.04) over the four closest bones' primitives, pruned below 0.05 and renormalized. Neck vertices blend `chest` and `head`; ear bases keep 30% `head`.
5. **Face space.** Spherical projection about the head center: `u = atan2(x, z − 0.18) · 0.5`, `v = y − 0.78`; vertices whose normal faces away from +Z by more than 100° get (9, 9).
6. **Baked attributes.** `_AO`: SDF ambient occlusion, 5 steps along the normal at 0.03 H, weights halving per step. `_FUR`: 0.4 on the face center and paws, 1.4 on cheeks, chest and tail, 1.0 elsewhere.
7. **Simplify.** `meshoptimizer.simplifyWithAttributes` to 6,500 / 1,000 / 400 triangles, with normal weight 0.5 and part boundaries locked, then vertex-cache and fetch optimization.
8. **Write.** `meshes/kitten.glb` (three meshes, one skin), `meshes/kitten-shell.glb` and `meshes/kitten.rig.json` (bind pose from the primitive anchors, face anchors, mounts, springs, white masks).
9. **Verify in the gallery.** Turntable at hero size, silhouette sheet at 24/32/48 px, expression sheet, readability sheet. Revise proportions until the sheets pass the rubric (04 §4.13).

Accessories use the same pipeline at voxel 1/160 H (`npm run assets:accessories`).

## 5.5 Prop toolkit (for dioramas, baskets and cushions)

All in `tools/assetgen/lib/`, deterministic, seeded.

| Function | Builds | Parameters |
|---|---|---|
| `sdfMesh(sdf, bounds, voxel, tris)` | Organic shapes | Surface nets + gradient normals + simplify |
| `lathe(profile, segments)` | Jars, cups, bowls, cake stands, baskets, lamp shades | Profile as (radius, height) points with optional per-point bevel |
| `extrudeRounded(shape, depth, bevel, segs)` | Stars, letters, frames, signs | 2D shape from SVG path data |
| `roundedBox(size, radius, segs)` | Counters, shelves, ice cubes, register | |
| `tube(curve, radius(t), sides, segs)` | Whisks, stems, wires, lollipop sticks | Curve as Catmull-Rom points or a catenary |
| `cloth(w, h, folds, hem, seed)` | Curtains, blanket | Displaced grid: sum of folds sin waves + noise, hem roll |
| `scatter(surface, count, mesh, seed)` | Sprinkles in jars, clover, candies, grass | Poisson-disk sampling on a surface or inside a volume |
| `bakeAO(mesh, occluders)` | Vertex AO for all props | 32 hemisphere rays per vertex against a BVH (`three-mesh-bvh` in Node), max distance 1.5 units |
| `writeGlb(nodes)` | Output | `@gltf-transform/core`, quantized positions, `COLOR_0` linear |
