# 4. Art bible

Everything that decides how the game looks, with values the engineer can type in. How each asset is built is in [05-asset-list.md](05-asset-list.md); how it is rendered is in [06-rendering-tech.md](06-rendering-tech.md).

**Conventions.** Hex colors are sRGB; convert to linear before lighting. Sizes on screen are ref px (1080-px-wide screen). Kitten sizes are in `H` (head width). World directions: the board lies on the XZ plane, +Y up, the camera sits at +Z looking toward −Z and down. **Azimuth** of a light is measured on the table: 0° = coming from the camera side (bottom of screen), 90° = from the right, 180° = from behind the board (top of screen), 270° = from the left. **Elevation** is the angle above the table.

---

## 4.0 The look in one paragraph

A handmade miniature photographed with a macro lens on a sunny day: soft, warm, slightly pastel, with deep but gentle shadows, glossy highlights that bloom a little, and a background that melts into creamy blur. Food looks edible and a bit idealized, like a pastry-shop window. Kittens look like premium vinyl toys with a plush finish: perfectly round, soft-lit, bright-eyed. Nothing is sharp-cornered, nothing is grimy, nothing is pure black or pure white.

### Cuteness rules (apply to every asset)

1. Round everything. Minimum bevel on any kitten-scale form is 0.03 H; food blocks have visible rounded bevels; UI corners are generous.
2. Baby proportions: big head, low big eyes, tiny nose and mouth, short limbs.
3. Squash and stretch on everything that moves: kittens, baskets, cushions, blocks, UI buttons.
4. Kittens react: to taps, to crumbs, to each other, to your finger. An idle kitten is never fully still (breathing, blinks, ear twitches).
5. No pure black (darkest color is cocoa `#2A1D26`), no pure white except catchlights and sparkles.
6. Failure is sad-cute, never scary: droopy ears, one tear, no red warning colors (warnings are amber).

---

## 4.1 Gameplay palette (`palette.gameplay`, v1)

Ten flavor colors. A picture uses at most seven. Fur is the kitten coat; outline is the kitten and basket outline; the symbol is embossed on blocks in color-blind mode and printed on basket tags always.

| ID | Block | Fur | Outline | Accessory (silhouette) | Symbol | Coat pattern (hero size only) |
|---|---|---|---|---|---|---|
| `cherry` | `#E23D4E` | `#F7959C` | `#8E1F35` | Cherry clip (two balls, upper left) | Two dots | White front socks |
| `strawberry` | `#FF9CC4` | `#FFD0E2` | `#B03A6E` | Big bow (wide, upper right) | Heart | White muzzle and chest |
| `apricot` | `#F48A2E` | `#FFC085` | `#A24E16` | Tiny straw sun hat (flat disc) | Triangle | Ginger tabby stripes `#F2A35E` |
| `lemon` | `#FFCF3A` | `#FFF0A8` | `#A87A12` | Star clip (point, upper right) | Star | White chest bib |
| `matcha` | `#7CCB62` | `#C6EAAE` | `#356B2B` | Leaf sprout (leaf on a stem) | Leaf | Pale green muzzle `#E6F6DA` |
| `blueberry` | `#62AAF7` | `#B5D9FC` | `#2D63B5` | Knit beanie with pom-pom (round bump) | Circle | Points: ears, tail tip, paws `#8FB8EB` |
| `grape` | `#8D62D4` | `#CDB6F2` | `#4F3290` | Striped party hat (cone) | Diamond | White tail tip |
| `chocolate` | `#77492F` | `#B98D73` | `#4E2D1C` | Puffy chef hat (cloud) | Square | Chocolate tabby stripes `#9A6A4E` |
| `vanilla` | `#F4E2BC` | `#FFFAF2` | `#A88A5E` | Flower behind the right ear (side) | Flower | Caramel points `#E8C79A` |
| `cocoa` | `#48323F` | `#8E7A8E` | `#2A1D26` | Tiny top hat (flat top) | Crescent | Tuxedo: white chest, muzzle, paws |

**Checked with** `reference/palette_check.py` (CIEDE2000 distances, Machado 2009 color-blindness simulation at full severity):

| Check | Result | Requirement |
|---|---|---|
| Closest block pair, normal vision | 17.5 (lemon / vanilla) | ≥ 15 |
| Closest fur pair, normal vision | 14.0 (lemon / matcha) | ≥ 12 |
| Fur lighter than its block (luminance Y) | +0.18 (cocoa) to +0.34 (grape) | ≥ +0.17 |
| Closest pair, protanopia | 8.1 (lemon / matcha) | ≥ 7, symbol needed |
| Closest pair, deuteranopia | 7.2 (apricot / matcha) | ≥ 7, symbol needed |
| Closest pair, tritanopia | 9.5 (lemon / vanilla) | ≥ 7, symbol needed |

Color-blind support therefore never relies on hue alone: accessory silhouettes (always on), basket tag symbols (always on), block symbols (color-blind mode). Pictures avoid long borders between lemon/matcha, apricot/matcha and lemon/vanilla.

**Per-block variation** (seeded by cell): value ±3%, hue ±1.5°, saturation ±3%, footprint ±2%, height ±3%, dome rotation ±4°, pattern offset random. Kitten fur value ±3% per kitten.

### Shared character colors

| Use | Hex |
|---|---|
| Eye iris (all kittens) | `#2B1F2E`, lower glow `#6B4B7A` |
| Catchlights, sparkles | `#FFFFFF` (only place pure white is allowed) |
| Nose | `#FF8FA3` |
| Mouth line | `#7A4A55`; open mouth `#B23A5A`, tongue `#FF8FA3` |
| Blush | `#FF9EBB` at 55% |
| Inner ear (backlit glow) | `#FFB3C7` |
| Paw beans | `#FF9EB5` |
| White fur patches | `#FFF8F2` |
| Tear bead | `#BDE6FF` with white highlight |
| Warning amber (rings, pulses) | `#FFB347` |
| Full / done green | `#5FB86B` |

### UI palette

| Role | Face | Lip / edge | Label |
|---|---|---|---|
| Panel | `#FFF6EC` | border `#F1DCCF` | text `#5A3A45` (9.2:1), muted `#866670` (4.7:1) |
| Primary button (strawberry) | `#FF7FA8` | `#D9457E` | icons and large labels only: `#5A3A45` (4.2:1) or white icon on the lip (4.1:1) |
| Secondary button (mint) | `#7FD8BE` | `#4FB79A` | `#5A3A45` (5.9:1) |
| Tertiary button (lavender) | `#CDB6F2` | `#8D62D4` | `#5A3A45` |
| Badge (lemon) | `#FFE08A` | `#E8B84A` | `#5A3A45` (7.7:1) |
| Dark pill | `#5A3A45` | n/a | `#FFFFFF` (9.9:1) |
| Shadow | `rgba(90,58,69,0.18)` | | |

### World palettes

| World | Table | Board | Walls / sky | Accents |
|---|---|---|---|---|
| Bakery Windowsill | marble `#F6F0EA`, veins `#CEC3D8` | maple `#E9C99B`, grain `#CFA56F` | cream `#FFF1E2`, window frame `#FFF8EE`, curtains `#FFE9EF` | mint mixer `#A6E3CF`, glass tint `#EAF6FF`, cushion gingham `#FFC9D6` / `#FFFFFF`, wicker `#D9A86C` / `#9C7041` |
| Fruit Picnic | gingham `#F48B8B` / `#FFF8F0` over grass `#9BD27A` / `#6DB35A` | straw `#EBCB8B` | sky `#BDE3FF`, hills `#A9D8A0`, trunk `#8D6A55` | hamper `#CF9B5E`, lemonade `#FFF3A6`, clover `#FFFFFF` / `#FFD1E0` |
| Moonlight Candy Shop | glass over wood `#5A3A45` | enamel `#FFE3EE`, gold rim `#E8C170` | plum `#3A2A4A`, stripes `#44325A`, night `#2B3A6E` → `#6A5A9E`, moon `#FFF6D8` | brass `#D9A860`, fairy bulbs `#FFD36B` `#FF9CC4` `#B5D9FC` `#C6EAAE` |

---

## 4.2 Color pipeline

- Linear lighting in a half-float target (High, Medium) or directly to an sRGB 8-bit target (Low).
- **Tone mapping: Khronos PBR Neutral** (three.js `NeutralToneMapping` math, applied in our composite pass). It keeps colors faithful below 0.76 and only rolls off highlights, which keeps the pixel-art palette true. Rejected: ACES (shifts candy pinks toward salmon and yellows toward orange), AgX (desaturates highlights, food looks dull).
- **Irradiance normalization.** In every world, an unshadowed upward-facing surface receives key + sky ≈ 1.0 (±0.1). A block's top face then displays within ΔE 8 of its palette color after grading (automated check `G05`). Side faces are darker by design.
- **Shadow strength 0.72–0.8**: shadows remove only that fraction of the key; the rest stays, so shadows are soft and colored, never black.
- **Exposure** 1.0 unless a world says otherwise. Highlights above 1.0 come from specular, emissive and sparkles and are what bloom picks up.

---

## 4.3 Lighting rigs per world

All intensities are dimensionless multipliers in the shared lighting model (06 §6.7). Kitten-only lights are applied only in the kitten shader (light linking).

### Bakery Windowsill (`world.bakery.light`)

| Light | Direction | Color | Intensity | Notes |
|---|---|---|---|---|
| Key (sun) | az 225°, el 50° (window at upper left, behind the board) | `#FFE0B5` (~4300 K) | 1.0 | Shadows fall toward the camera and right; strength 0.75; softness 0.12 cells |
| Sky ambient (hemisphere top) | +Y | `#DCEBFF` | 0.30 | |
| Ground bounce (hemisphere bottom) | −Y | `#F3D3B4` | 0.18 | |
| Rim | az 150°, el 25° | `#FFF3DC` | kittens 0.6, blocks 0.15 | |
| Kitten face fill | from camera, +20° up, 15° left | `#FFF4EA` | 0.45 | Kittens only |
| IBL (specular) | procedural kitchen: bright window panel left (emissive 3.0, `#FFF3E0`), cream walls `#FFF1E2`, white ceiling, wood floor `#D9B48A` | | 0.8 | Diffuse ambient comes from the hemisphere, not the IBL |
| Sunbeams | along the key direction through the window | `#FFE7C4` | additive 0.12 | 5 shafts (High), width 1.5–3 cells |
| Dust motes | inside the beams | `#FFF3DD` | 4x brighter inside a beam | 300 (High) / 160 / 60 |

### Fruit Picnic (`world.picnic.light`)

| Light | Direction | Color | Intensity | Notes |
|---|---|---|---|---|
| Key (sun) | az 30°, el 66° | `#FFF6E5` (~5200 K) | 1.0 | Leaf gobo: 2-octave soft noise, scale 5 cells, contrast 0.38 (mean 0.82), drift 0.05 cells/s, sway ±0.1 cells at 0.3 Hz; shadow strength 0.72 |
| Sky ambient | +Y | `#CDEBFF` | 0.30 | |
| Ground bounce | −Y | `#CFE8B0` | 0.22 | grass green bounce |
| Rim | az 200°, el 30° | `#FFFBEA` | kittens 0.55, blocks 0.12 | |
| Kitten face fill | camera +20° up | `#FFFFFF` | 0.30 | key already lights faces |
| IBL | sky gradient `#7FC4FF` → `#E8F6FF`, sun disc, dark green canopy blobs `#3F7A3A` overhead | | 1.0 | |
| Ambient FX | | | | 3 butterflies, 40 dandelion seeds, glints on the pitcher |

### Moonlight Candy Shop (`world.candyshop.light`)

| Light | Direction | Color | Intensity | Notes |
|---|---|---|---|---|
| Key (pendant lamp spot) | 40 units above the board, 3 units toward the camera; cone 55°, penumbra 0.6 | `#FFCF94` (~3000 K) | 0.85 at board center | Pool of light; board corners at ~70%; shadow strength 0.8 |
| Sky ambient | +Y | `#3B3A70` | 0.15 | |
| Ground bounce | −Y | `#5A3A55` | 0.10 | |
| Moon rim | az 160°, el 20° | `#A8BDFF` | kittens 1.0, blocks 0.45 | cool edges on warm-lit candy |
| Kitten face fill | camera +20° up | `#FFE6CC` | 0.40 | |
| Fairy lights | 12 bulbs on a string behind the board | palette bulbs, emissive 3–6 | point lights: 4 (High), 2 (Medium), 0 (Low); range 12 cells, intensity 0.6 | twinkle: each bulb ±25% at 0.2–0.6 Hz |
| IBL | dark shop `#2A2038`, warm lamp highlight above (emissive 6.0), cool window panel behind (emissive 1.5, `#9FB8FF`) | | 0.9 | |
| Ambient FX | | | | 20 jar twinkles, 100 glowing sugar motes, a shooting star in the window every 20–40 s |

---

## 4.4 Food materials

One shading model (`FoodMaterial`, 06 §6.7) with these parameters. Every block also gets the per-block variation of §4.1 and crevice AO (06 §6.8). **Geometry** columns define the block mesh for that material: footprint is always 0.92 × 0.92 cells (0.08 crevice between blocks), heights are in cells.

| Material | Height | Bevel | Top shape | Roughness | F0 | Clearcoat (amt / rough) | Sheen | Wrap | Transmission (amt, tint) | Detail pattern | Bite interior | Wobble (ω rad/s, decay, amp cells) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `frosting` | 0.55 | 0.16 | dome +0.08 with piped spiral | 0.38 | 0.035 | 0 | 0.20 | 0.35 | 0.08, base ×1.2 | spiral normal ridges (3 turns, strength 0.35); albedo noise 3% at 0.15 cells | same as base, +8% value | 22, 7, 0.04 |
| `sponge` | 0.60 | 0.07 | flat, crust edge −15% value | 0.85 | 0.02 | 0 | 0.35 | 0.25 | 0 | Worley pores: scale 0.06 cells, pores −25% value, normal depth 0.6 | `#FFF0C8` crumb | 26, 9, 0.025 |
| `jelly` | 0.62 | 0.20 | dome +0.04 | 0.08 | 0.04 | 1.0 / 0.03 | 0 | 0.6 | 0.6, base saturated ×1.3 | 2–3 internal glints with parallax (depth 0.2 cells), Fresnel rim ×1.6 | base, +15% value, glossy | 18, 5, 0.08 |
| `glazed_fruit` | 0.56 | 0.18 | dome +0.05 | 0.20 | 0.03 | 0.8 / 0.05 | 0 | 0.3 | 0.2, base | `detail`: `seeds` (yellow dimples, 7 per block), `fibers` (streak noise), `shine` (extra highlight), `none` | lighter flesh, base ×1.25 | 24, 8, 0.03 |
| `sprinkles` | 0.55 | 0.16 | frosting dome | as frosting | | | | | | frosting + 6–10 sprinkle capsules on top (L 0.14, r 0.025 cells) in pink `#FF9CC4`, mint `#C6EAAE`, lemon `#FFE08A`, sky `#B5D9FC`, lavender `#CDB6F2`, white `#FFF8F2` | as frosting | 22, 7, 0.04 |
| `chocolate` | 0.50 | 0.09 | flat with a molded square inset (0.7 cells, depth 0.03) | 0.28 | 0.04 | 0.3 / 0.15 | 0 | 0.15 | 0 | faint tempered streaks (anisotropic noise, 4%) | `#5E3A26` darker | 34, 14, 0.012 |
| `cookie` | 0.45 | 0.10 | flat, slight domed center +0.02 | 0.90 | 0.02 | 0 | 0.15 | 0.2 | 0 | baked cracks (ridged noise) + dark specks; `chips` detail adds 3 chocolate bumps; edges toasted −12% | `#F3D9A8` | 34, 14, 0.012 |
| `candy` | 0.55 | 0.18 | dome +0.04 | 0.05 | 0.045 | 1.0 / 0.02 | 0 | 0.5 | 0.75, base | `swirl` detail: white spiral stripes inside (3D procedural), Fresnel ×1.8, emissive 0.15 (candy shop only) | base glassy | 30, 12, 0.015 |
| `cream` | 0.58 | 0.22 | piped dome +0.12 (swirl peak) | 0.60 | 0.02 | 0 | 0.50 | 0.5 | 0.15, base | soft swirl ridges (strength 0.25) | base | 20, 6, 0.05 |
| `pastry` | 0.52 | 0.12 | flat, puffed center +0.03 | 0.70 | 0.025 | 0.3 / 0.25 (patchy egg wash) | 0.10 | 0.25 | 0 | flaky layers on the sides (striation noise), golden-brown top gradient −10% at edges | `#FBE3B0` | 28, 10, 0.02 |
| `leaf` | 0.48 | 0.12 | slight ridge | 0.45 | 0.03 | 0.2 / 0.2 | 0 | 0.3 | 0.3, `#B8F09A` | midrib and veins (normal, strength 0.4) | base ×1.2 | 26, 9, 0.025 |
| `ice_cream` | 0.58 | 0.20 | scoop dome +0.10 with soft ridges | 0.50 | 0.02 | 0 | 0.30 | 0.45 | 0.10, base | ice crystal sparkle (tiny glints, 12 per block), wet band at the bottom (roughness 0.2) | base, smoother | 20, 6, 0.045 |

**Detail fade.** Every procedural detail fades out when its pattern frequency exceeds 0.5 cycles per pixel (`fwidth`), so small blocks never sparkle or crawl.

**Color-blind symbol** (color-blind mode): embossed on the top face, 45% of the cell, value ×0.62, with a 1-px highlight edge on the upper left. Shown only when the cell is ≥ 32 ref px.

**Bite marks.** Up to two bite spheres per block (radius 0.22 cells, centered on the face the kitten eats from, the second offset 0.18 cells sideways). Vertices inside are pushed onto the sphere; those fragments use the bite-interior color with a 15% darker rim.

**Pop.** Scale to 1.12 in 0.05 s (ease-out), then to 0 in 0.12 s (ease-in-back) with 0.9/1.1 squash. Neighbors within 1.5 cells get a wobble impulse scaled by `1 − d / 1.5`, pushed away from the popped block.

---

## 4.5 Non-food materials

| ID | Use | Recipe |
|---|---|---|
| `mat.wood.maple` | Bakery board, shelves | Albedo `#E9C99B`, grain: stretched noise along X (freq 0.6/unit along, 9/unit across), grain lines `#CFA56F` at 30%, roughness 0.6, clearcoat 0.15 |
| `mat.marble` | Bakery counter | `#F6F0EA` with veins from warped ridged noise (`#CEC3D8`, 25%), roughness 0.25, F0 0.04, clearcoat 0.4 |
| `mat.gingham` | Picnic blanket, bakery cushions | Two-color checks (picnic 0.9 units, cushions 0.18 units), overlapping stripes darken to 70%, weave micro-normal 0.15, roughness 0.85, sheen 0.4 |
| `mat.straw` | Picnic placemat, sun hat | Basket-weave pattern 0.12 units, `#EBCB8B` / gaps `#B98A4E`, roughness 0.8 |
| `mat.wicker` | Baskets | Over-under weave: 14 strands around × 6 up per basket, strand `#D9A86C`, gaps `#9C7041`, AO in gaps 40%, roughness 0.7 |
| `mat.enamel` | Candy shop tray | `#FFE3EE`, roughness 0.15, clearcoat 0.6, gold rim `#E8C170` metal F0 0.9 roughness 0.3 |
| `mat.glass` | Jars, pitcher, counter | Opaque-shaded glass: tint `#EAF6FF`, Fresnel reflection of IBL ×1.2, roughness 0.03; contents drawn as separate inner meshes; only in the cached backdrop except the candy-shop counter |
| `mat.cushion` | Slot cushions | Pillow shape, world fabric (gingham / straw coaster / glass dish with pastel cushion), sheen 0.5, roughness 0.8 |
| `mat.grass` | Picnic ground | Two greens noise-mixed, tiny clover and daisy decals; cached backdrop only |

---

## 4.6 Kittens

### Proportions (bind pose, `H` = 1.0 = head width; kitten faces +Z, paws on y = 0)

| Part | Shape | Size | Center | Notes |
|---|---|---|---|---|
| Head | ellipsoid, front slightly flattened | 1.00 w × 0.86 h × 0.90 d | (0, 0.82, 0.18) | Smooth-union into body, blend 0.08 |
| Cheek fluff | 3 small spheres per side | r 0.07 | (±0.47, 0.70, 0.22) | Blend 0.05; silhouette tufts |
| Ears | rounded triangular cones | base 0.36, height 0.34, tip radius 0.06 | base at (±0.30, 1.18, 0.12) | Tilted out 14°, forward 8°; inner ear 60% of the front face |
| Muzzle | ellipsoid bump | 0.42 × 0.22 × 0.10 | (0, 0.68, 0.60) | White patch |
| Body | egg / bean | 0.78 w × 0.62 h × 0.95 long | (0, 0.38, −0.06) | Chest patch white for most coats |
| Front legs | capsules | r 0.11, length 0.18 | (±0.20, 0.13, 0.22) | |
| Back legs | capsule + thigh sphere | r 0.12, thigh r 0.16 | (±0.22, 0.13, −0.30) | |
| Paws | flattened spheres | r 0.13, height 0.09 | leg bottoms, y 0.06 | Pink beans underneath (4 toes + pad) |
| Tail | 3 tapered segments + end ball | length 0.60, r 0.09 → 0.07, ball r 0.10 | root (0, 0.42, −0.48), rising 45° | Stubby, curled tip |

Overall: height 1.25 H without ears, about 1.52 H with ears, 1.15 H nose to tail base. The head is 64% of the height.

### Face (drawn in the fragment shader, head-local face space)

Face space: origin between the eyes at eye height, units of H, +x to the kitten's left, +y up. All shapes are anti-aliased signed-distance shapes.

| Feature | Spec |
|---|---|
| Eyes | Centers (±0.24, 0); ellipse rx 0.105, ry 0.125; fill iris `#2B1F2E`; lower 30% blends to `#6B4B7A` at 45% |
| Catchlight 1 | Circle r = 0.36 ry at (−0.32 rx, +0.38 ry) in eye space, white, HDR 1.4 |
| Catchlight 2 | Circle r = 0.16 ry at (+0.34 rx, −0.36 ry), white, HDR 1.0 |
| Catchlight floor | Never smaller than 1.2 px (computed from `fwidth`) |
| Upper lid line (hero ≥ 80 px head) | 0.012 H cocoa arc over the top of each eye + 2 tiny lashes at the outer corner |
| Nose | Rounded inverted triangle 0.07 × 0.05 at (0, −0.13), `#FF8FA3`, tiny highlight |
| Mouth (ω) | Two arcs r 0.035, stroke 0.012 (min 1 px), centers (±0.035, −0.18), `#7A4A55` |
| Open mouth | Rounded triangle 0.06 × 0.05 below the nose, `#B23A5A`, lower half tongue `#FF8FA3` |
| Blush | Ellipses 0.09 × 0.05 at (±0.33, −0.12), `#FF9EBB` × 55%, soft edge 0.02 |
| Tear bead (hero) | Drop 0.04 at the lower outer eye corner, slides 0.08 down over 0.6 s |
| Sugar nose | White dot 0.03 on the nose for 3 s after eating `sprinkles`, `candy` or `cookie` |

**Expressions** (per-kitten parameters `eyeOpen`, `eyeShape`, `pupil`, `look`, `mouth`, `blush`, `tear`):

| Expression | Eyes | Mouth | Extras | Used in |
|---|---|---|---|---|
| `neutral` | round, open 1.0 | ω | blush 0.6 | default |
| `blink` | lids close in 0.06 s, open in 0.06 s | | | every 2.5–5 s |
| `happy` | upward arcs "^ ^" (stroke 0.03) | ω | blush 1.0 | chewing, cuddles |
| `sleepy` | top lids at 50% | ω | | full, waddling |
| `asleep` | closed downward curves | ω small | breathing | curled up |
| `hungry` | 115% size, extra catchlight sparkle | small open | | waiting in basket |
| `hunting` | eyes 120%, iris fills, catchlights shrink 30% | closed | ears forward | butt wiggle, Feather Wand |
| `surprised` | round 110%, look up | small open | | startle, boop |
| `worried` | eyes shimmer (catchlights wobble 0.02 at 9 Hz), inner corners raised | wavy line | sweat drop emote | jam warning |
| `sad` | droop (outer corners lowered 20%), open 0.8 | small frown | tear bead (hero) | fail |
| `mew` | as sad | open wide 0.25 s | | the single fail mew |
| `starry` | catchlight 1 becomes a 4-point star | open happy | blush 1.0 | win, cuddle pile |
| `sneeze` | squint (open 0.2) then closed | open on the sneeze | | sneeze |

### Accessories (one per color, rigid on the head bone)

| Color | Accessory | Construction (H units) | Mount (head-local) |
|---|---|---|---|
| cherry | Cherry clip | Two spheres r 0.07 `#E23D4E` with highlight, curved stems r 0.012 `#5FA84E`, a small leaf | Base of left ear (−0.32, 1.12, 0.16), tilted 20° out |
| strawberry | Bow | Two flattened lobes 0.16 × 0.12 × 0.05 + knot r 0.05, `#FF6FA5` with white polka dots | (0.18, 1.24, 0.10), tilted 15° |
| apricot | Sun hat | Brim disc r 0.22 × 0.03 (straw), crown dome r 0.13 h 0.10, ribbon band `#F48A2E` | Between the ears (0, 1.27, 0.05), tilted 10° back-left |
| lemon | Star clip | Rounded 5-point star r 0.13 / 0.065, 0.04 thick, `#FFCF3A`, white glint | (0.22, 1.30, 0.12) |
| matcha | Leaf sprout | Stem r 0.014, length 0.16, one leaf 0.09 × 0.05 `#7CCB62` with vein, tiny second leaf | Top (0, 1.24, 0.05), spring-driven wobble |
| blueberry | Pom beanie | Knit shell over the top 35% of the head, 0.04 thick, `#62AAF7` rib-knit shader, ears poke through, pom-pom r 0.09 `#FFF8F2` | Pom at (0, 1.34, 0.0) |
| grape | Party hat | Cone r 0.11 h 0.28 `#8D62D4` with white diagonal stripes, pom r 0.04 `#FFCF3A` | (−0.08, 1.28, 0.08), tilted 12° left |
| chocolate | Chef hat | Band r 0.16 h 0.07 + puffy top of 3 merged spheres r 0.12, `#FFF8F2` | (0.06, 1.28, 0.02), tilted 8° |
| vanilla | Flower | 5 petals 0.07 × 0.035 `#FFF6E0`, center r 0.03 `#FFCF3A` | Behind the right ear (0.30, 1.10, 0.04) |
| cocoa | Top hat | Cylinder r 0.11 h 0.16 `#2A1D26`, brim r 0.17 × 0.02, band `#E23D4E` | (0.10, 1.30, 0.06), tilted 10° right |

### Fur shading

| Parameter | Board kittens | Hero kittens |
|---|---|---|
| Diffuse wrap | 0.5 | 0.5 |
| Fuzz rim (power, strength) | 2.5, 0.45 | 2.5, 0.35 (shells add their own) |
| Fur noise | 3D value noise, 14 cycles per H, ±4% value, faded by `fwidth` | same + clump noise 5 per H, ±6% |
| Roughness / F0 / sheen | 0.85 / 0.02 / 0.25 | same |
| Inner ear transmission | 0.6 when backlit, `#FFB3C7` | same |
| Outline | 1.6 ref px (2.4 in baskets) | 3.0 ref px |
| Shell fur | none | 10 shells (High), 6 (Medium, close-ups only); length 0.035 H (head, body), 0.05 H (cheeks, chest, tail), 0.015 H (face, paws); 220 strands per H; root −25% value, tips +10% |
| Whiskers | none | 3 per side, 0.42 H long, curving up 10°, width max(0.008 H, 1 px), white 75% |
| Eye lenses | none | Glossy dome per eye (spherical cap r 0.14, h 0.035), F0 0.04, roughness 0.02 |

### Per-kitten variation (seeded by level, basket and kitten index)

Size ±5%, head size ±4%, ear angle ±6°, ear size ±6%, tail length ±10%, tail curl ±15°, eye spacing ±3%, eye size ±4%, fur value ±3%, 25% chance of white socks if the coat has none, idle phase offsets, blink timing, look-at reaction delay 0–0.15 s.

### Levels of detail

| LOD | Used when | Triangles (body) | Accessory | Features |
|---|---|---|---|---|
| LOD0 hero | head ≥ 70 px | ≤ 6,500 | ≤ 600 | full face, lid lines, whiskers, eye lenses, shells (tier permitting), coat patterns |
| LOD1 board | head 30–70 px | ≤ 1,000 | ≤ 120 | full face, outline, fuzz rim, coat patterns faded |
| LOD2 crowd | head < 30 px or Low tier crowds over 96 | ≤ 400 | ≤ 60 | face (eyes + nose + blush only), outline |

---

## 4.7 Animation list

Kittens use a 14-bone rig (05 `kitten.rig.v1`): `root, body, chest, head, earL, earR, tail1, tail2, tail3, legFL, legFR, legBL, legBR, belly`. Clips are code (procedural curves), sampled every frame and blended over 0.12 s unless stated. Angles: pitch = nose down positive, yaw = nose left positive. All amplitudes are multiplied by the size factor `amp` from 03 §3.1. Times at 1x.

### Clips

| Clip | Dur. (s) | Loop | Motion (key values) | Events |
|---|---|---|---|---|
| `idle_sit` | 2.4 | yes | Sitting (body pitch −15°, back legs folded); breathing via layer; tail wrapped forward 40° | |
| `idle_knead` | 0.8 | yes | Front legs alternate pitch +20°/−5°, eyes `happy`, body sway roll ±4° | |
| `idle_groom` | 1.5 | no | Front paw to mouth (legFL pitch −90°), 3 head nods 10°, paw sweeps over the ear | |
| `idle_stretch` | 1.2 | no | Front paws forward, rear up (body pitch +20°), mouth open wide, eyes closed, tail straight up | |
| `slow_blink` | 1.2 | layer | Lids close 0.4 s, hold 0.3 s, open 0.5 s, head tilt 6° toward camera | |
| `peek` | 2.4 | yes | Rise 0.5 H in 0.25 s, front paws on rim (pitch −70°), look left/right ±25°, sink 0.3 s | |
| `peek_wave` | 0.8 | no | From peek: one paw up, roll ±25° at 3 Hz, `happy` | |
| `tumble_out` | 0.45 | no | Ballistic arc: up 4 H/s, out 2–3 H/s, spin 300–540° about a random horizontal axis, limbs spread | `kitten.land` at end |
| `land_shake` | 0.30 | no | Head roll ±25° at 12 Hz decaying, ears flap via springs | `fx.dust_puff` at 0 |
| `scamper` | 0.30 | yes | Gallop at 6 H/s (stride 1.8 H): bounce 0.18 H, stretch sy 1.15 at push-off (t 0.1), squash 0.85 at landing (t 0.28), body pitch ±8°, head counter-pitch ∓5°, ears back 15°, tail up 50° wagging ±12° at 2× rate, front/back legs ±35°/±30° half a cycle apart | `kitten.step` at 0.28 |
| `dash` | 0.26 | yes | `scamper` at 9 H/s, stride 2.3 H, ears flat back 30° | speed lines |
| `squeeze` | mod | | While in a one-cell channel: body sx 0.85, speed ×0.8 | |
| `stop_skid` | 0.20 | no | Lean back 10°, front paws planted, small slide 0.15 H | `fx.dust_puff` small |
| `queue_wait` | 2.0 | yes | Sitting, tail swish ±20°, head on the eater ahead, kneading | |
| `butt_wiggle` | 0.35 | no | Body pitch +12° (front down), hips up 0.06 H, hip yaw ±12° at 8.5 Hz (3 wiggles), tail tip twitch, ears forward 10°, `hunting` eyes | |
| `pounce` | 0.20 | no | Leap 0.5 H forward, 0.25 H up; stretch 1.25 at 0.08 s; front paws forward 60°; ears back 20°; landing squash 0.82 | `kitten.pounce` at 0, `kitten.land` at 0.2 |
| `nibble` | 0.45 | no | Three bites: head pitch +18° in 0.05 s, back in 0.10 s; mouth open 0.6 → 0; cheeks puff +8% each | `kitten.bite` at 0.05, 0.20, 0.35; `block.pop` at 0.45 |
| `chew_happy` | 0.30 | no | `happy` eyes, head roll ±8°, cheek puff decays | 35% chance `fx.heart` |
| `sneeze` | 0.60 | no | 12% chance after `sponge`, `cookie`, `pastry`, `sprinkles`: head back 15° and squint (0.3 s), snap forward, hop back 0.15 H, ears flap | `kitten.sneeze`, `fx.crumb_puff` |
| `get_round` | 0.35 | no | Belly scale 1.0 → 1.35 (ease-out-back), body sy 1.05 → 0.95, `sleepy` eyes | 20% chance tiny bubble |
| `waddle_full` | 0.50 | yes | 2.2 H/s, roll ±10°, bob 0.03 H, belly jiggle via spring | |
| `roll_ball` | n/a | yes | Curled pose, rotates at speed / 0.5 H rad/s, 7 H/s, small bounces | |
| `climb_in` | 0.30 | no | Hop arc 0.6 H over the rim into the basket | `kitten.climbIn` |
| `curl_sleep` | 3.0 | yes | Curled donut, belly breathing ±4%, `asleep` | `fx.zzz` every 4–7 s |
| `wait_hungry` | 2.0 | yes | Peek pose, head toward the board, ears perked, `hungry` eyes; small tummy shake every 3–5 s | |
| `perk_up` | 0.35 | no | Ear spring impulse up, hop 0.2 H | `fx.exclaim` |
| `startle` | 0.30 | no | Hop 0.35 H, ears straight up, `surprised` | then `fx.heart` |
| `worried` | 1.0 | yes | Ears flattened 30° back-out, shiver 0.01 H at 14 Hz, `worried` eyes | `fx.sweat` once |
| `sad_droop` | 1.0 | no | Ears droop 50°, head pitch +15°, `sad` eyes; one chosen kitten switches to `mew` at 0.4 s | `kitten.sadMew` once per fail |
| `zoomies` | n/a | yes | `dash` at 2.5× scamper speed, roll into turns 20°, random hops 0.4 H every 0.6–1.2 s, occasional spin | |
| `celebrate_hop` | 0.40 | no | Jump 0.5 H, front paws up (pitch −80°), stretch 1.2 | |
| `pile_join` | 0.60 | no | Hop onto a pile slot, land squash, nuzzle | |
| `cuddle_idle` | 3.0 | yes | Breathing, slow blinks every 2–4 s, nuzzle yaw ±15° toward a neighbor, purr shiver 0.005 H at 25 Hz | `fx.heart` occasionally |
| `victory_wave` | 0.80 | no | Sit up, one paw waves (roll ±25° at 3 Hz), `starry` | |
| `hunt_leap` | 0.90 | no | Short wiggle 0.2 s, high arc (peak 2.5 H plus distance) over the picture, stretch 1.3, paws forward | `fx.feather_trail` |

### Always-on layers

| Layer | Spec |
|---|---|
| Breathe | Belly scale ±2.5% at 0.35 Hz (±4% asleep), per-kitten phase |
| Blink | Every 2.5–5 s random, 0.12 s; 10% double blinks |
| Ear twitch | One ear flicks 20° for 0.15 s every 2–6 s |
| Tail sway | Idle yaw ±10° at 0.4 Hz, per-kitten phase |
| Look-at | Head yaw/pitch toward a target with a critically damped spring (ω 10 rad/s), limits yaw ±60°, pitch ±30°; targets: camera (in baskets), finger (while touching), block (on board), neighbor (in piles) |
| Squash from motion | sy = 1 + clamp(vy × 0.06, −0.2, 0.25) with volume preservation sx = sz = 1/√sy |
| Lean | Pitch and roll into acceleration, up to 10° |
| Springs | Ears: stiffness 180, damping 10. Tail chain: 120 / 90 / 60, damping 8. Belly (when full): 140, damping 9. Matcha leaf sprout: 150, damping 6 |

---

## 4.8 Camera framing

| Preset | Pitch | Vertical FOV | Yaw | Framing | Motion |
|---|---|---|---|---|---|
| `cam.play` | 56° down | 26° | 0° | Framing solver (06 §6.6): the max board area 24 × 30 units plus a 1.2-unit margin fills 93% of the screen width inside the picture zone; vertical lens shift centers the board in its zone | Fixed during play, per world |
| `cam.intro` | 28° → 56° | 34° → 26° | −35° → 0° | Starts at 0.6× play distance aimed at the picture center | 1.8 s Catmull-Rom glide, ease-in-out; depth of field focused on the picture; skippable |
| `cam.lastBite` | 56° | 26° | 0° | Dolly 18% toward the last block | 0.6 s in, hold during slow motion, 0.8 s out |
| `cam.win` | 56° → 42° | 26° → 30° | 0° → −20° | 0.55× distance, aimed at the cuddle pile | 2.4 s orbit |
| `cam.fail` | 56° → 50° | 26° | 0° | 0.7× distance, aimed at the tray center | 1.0 s |
| `cam.booster` | 56° | 26° | 0° | Dolly 8% toward the effect | 0.4 s in and out |
| `cam.title` | 35° | 32° | −25° | Hero cake and kittens | Slow 0.5°/s drift |

Requirements: the far edge of the max board area is at least 88% as wide on screen as the near edge (keystone); no camera shake ever; reduced motion replaces every move except the win orbit with a 0.3 s crossfade, and the win orbit with a static push-in.

---

## 4.9 Effects style

- **Shapes:** round, puffy, soft-edged. Sparkles are 4-point stars; hearts are plump; puffs are clusters of circles.
- **Colors:** effects take the food's color (crumbs, splats, confetti) or the warm-white sparkle color `#FFF6E0`. Additive only for sparkles, glints and beams; everything else alpha-blended or opaque.
- **Motion:** pop in with 1.2× overshoot in 0.12–0.18 s, drift, fade the last 25% of life with a scale-down. No effect lives longer than 4 s except ambient ones.
- **Crumbs** are real 3D bits (rounded cubes and chips, 0.05–0.12 cells), food-colored with ±8% value and 20% lighter "sugar" crumbs; they bounce once and rest for 1.5–3 s, then shrink away.
- **Emotes** are flat screen-space icons with a 2 px darker outline, 28 ref px (40 in close-ups), rising 0.4 cells over 0.8 s.
- Full list with timings and IDs: [07-juice-checklist.md](07-juice-checklist.md).

---

## 4.10 Post-processing per world (`world.<id>.grade`)

| Parameter | Bakery | Picnic | Candy shop |
|---|---|---|---|
| Exposure | 1.00 | 1.05 | 0.95 |
| Bloom threshold / knee / strength | 1.1 / 0.5 / 0.32 | 1.2 / 0.5 / 0.25 | 0.9 / 0.6 / 0.55 |
| Bloom mip weights (5 levels) | 0.6, 0.8, 1.0, 0.7, 0.4 | same | 0.5, 0.8, 1.0, 0.9, 0.6 |
| Depth of field: max background / foreground blur | 9 / 7 px | 8 / 6 px | 11 / 8 px |
| White balance temp / tint | +0.06 / +0.01 | +0.02 / 0 | −0.02 / +0.02 |
| Contrast / saturation | 0.96 / 0.94 | 1.00 / 1.00 | 1.04 / 1.05 |
| Shadow tint (color, amount) | `#6E5A8A`, 0.07 | `#4D7A88`, 0.06 | `#3A2F5C`, 0.12 |
| Highlight tint (color, amount) | `#FFF1DC`, 0.05 | `#FFF8E0`, 0.04 | `#FFE3C0`, 0.08 |
| Pastel lift (color, amount) | `#F4E8F0`, 0.04 | `#EEF6F0`, 0.03 | `#3E3050`, 0.02 |
| Vignette intensity / radius / softness / color | 0.20 / 0.90 / 0.60 / `#4A2E3A` | 0.16 / 0.92 / 0.60 / `#2E4A3A` | 0.30 / 0.85 / 0.55 / `#1E1630` |
| Grain | 0.012 | 0.010 | 0.015 |

**Grade function** (bakes into a 32³ lookup table at level load; input is display-linear RGB after tone mapping):

```
wb   = vec3(1 + 0.5*temp, 1 - 0.5*tint, 1 - 0.5*temp)
c2   = c * wb;  c2 *= luma(c) / max(luma(c2), 1e-5)          // white balance, luminance kept
p    = pow(c2, 1/2.2)                                         // perceptual
p    = (p - 0.5) * contrast + 0.5
l    = dot(p, vec3(0.2126, 0.7152, 0.0722))
p    = mix(vec3(l), p, saturation)
p   += shadowAmt * (1-l)*(1-l) * (srgbPerceptual(shadowTint) - l)
p   += highlightAmt * l*l * (srgbPerceptual(highlightTint) - l)
p   += liftAmt * (1-l) * (srgbPerceptual(liftColor) - p)
out  = pow(clamp(p, 0, 1), 2.2)
```

Composite-only terms: vignette `k = intensity * smoothstep(radius - softness, radius, d)` with `d = length((uv - 0.5) * 2) / sqrt(2)`, `c = mix(c, c * linear(vignetteColor) * 4, k)`; grain is luminance noise of the given amplitude, halved in highlights, new every frame; dither ±0.5/255 before 8-bit output.

---

## 4.11 UI look

Soft, squishy, candy-like. Wordless wherever possible.

| Element | Spec |
|---|---|
| Panels | `#FFF6EC`, 2 dp border `#F1DCCF`, radius 28 dp, shadow 0 6 dp 16 dp `rgba(90,58,69,0.18)` |
| Buttons | Face color + 4 dp bottom lip in the lip color; top gloss: white ellipse over the top 45%, 35% → 0% opacity; pill radius = height / 2 |
| Round buttons | HUD 44 dp, boosters 56 dp, Retry 88 dp, Next 88 dp |
| Press | Pointer down: scale (1.06, 0.92) in 70 ms, lip 4 → 1 dp. Release: spring back (stiffness 420, damping 18, about 6% overshoot) |
| Panel entrance | Slide up 40 dp + fade, spring (stiffness 300, damping 24), 4% squash on arrival |
| Type | Fredoka SemiBold (OFL) for numbers and titles, Nunito ExtraBold (OFL) for rare small labels. Level pill 20 dp, booster badge 13 dp |
| Basket numbers (3D sprites) | Fredoka SemiBold, white `#FFFFFF`, 6 ref px outline in the color's outline hex, drop shadow 0 3 px `rgba(90,58,69,0.25)`; height 72 ref px on lane-front baskets, 56 in slots |
| Icons | 24 dp grid, 2.5 dp round-capped strokes, cocoa on light faces, white on lips; paw motifs (retry arrow ends in a paw, home is a cat-eared house, settings is a cupcake with a gear-shaped liner, color-blind is an eye with three dots, reduced motion is a snail, graphics is a sparkle) |
| Ghost paw (tutorial) | White paw with pink beans, 120 ref px, 50% opacity, pulse ring 1.0 → 1.4 at 0.8 Hz |

**Key screens.**
- *Title:* `cam.title` over a hero layer cake with kittens climbing it; logo "Mewnchies" as 3D puffy letters (Fredoka Bold outlines, extruded 0.35, bevel 0.08) in strawberry frosting with a white drizzle and one kitten peeking over the "M"; a pulsing paw button.
- *World map:* vertical scroll of round cookie level nodes along a dotted paw-print trail; each node shows the picture as rounded pixel art (2D, from the picture data); world headers are rendered postcards of each diorama with kittens (rendered once, cached).
- *Win card:* postcard thumbnail of the picture (rendered from the ghost), paw stamp, Next; booster gift box when earned.
- *Fail card:* sleepy kitten icon, big Retry, small Home.
- *Pause and settings sheet:* graphics (Auto / High / Medium / Low), color-blind mode, reduced motion, bold kitten outlines, battery saver (30 fps), plus the audio and haptics toggles that the audio plan will fill in.
- *Album:* grid of cleared-picture postcards.

---

## 4.12 What each tier looks like

The lowest tier must still be charming. These are never cut on any tier (the **charm floor**): kitten faces and catchlights, kitten outlines, accessories, contact shadows, crevice AO, warm key + rim light, bite marks, pop-and-jiggle, crumbs, hearts, the color grade, the win shimmer and confetti, the cached high-quality backdrop.

| Feature | High (Showpiece) | Medium (Balanced) | Low (Cozy) |
|---|---|---|---|
| Shadows | 2048 map, blocks + kittens every frame | 1024 map, blocks only, redrawn on block changes; kittens blob shadows | No map: blocks cast offset occupancy shadows on the board; blob shadows |
| Food detail | All patterns, sprinkle geometry, clearcoat lobe | All patterns; sprinkles as painted dashes | Albedo patterns only (no detail normals), single specular lobe |
| Kittens | LOD0 in baskets with eye lenses, whiskers, 10 fur shells | LOD1 in baskets; shells (6), whiskers, lenses only in close-ups | LOD1 / LOD2, no shells, no whiskers |
| Max kittens | 256 | 192 | 128 (more stay in baskets) |
| Particles / confetti | 4096 / 320 | 2048 / 180 | 1024 / 90 |
| Sunbeams / motes | 5 / 300 | 4 / 160 | 2 / 60 |
| Candy-shop point lights | 4 | 2 | 0 (emissive bulbs only) |
| Bloom | 5 levels from half res | 4 levels from quarter res | 3 levels from quarter res |
| Live depth of field (camera moves) | Depth-based, half res | Depth-based, quarter res | None (pre-blurred cached layers) |
| Anti-aliasing | MSAA 4x | MSAA 4x | MSAA 2x |
| Grain | yes | no | no |

---

## 4.13 Screenshot review rubric

The engineer renders these with the shot harness (06 §6.13) and answers every "must" with yes or no, attaching the image. A "no" is a task.

| Shot | Moment | Must show |
|---|---|---|
| S01 | Intro glide, midway | Picture reads as a sculpture: bevels, domes, crevices visible; background melts into blur; warm light from the correct side |
| S02 | Play view, level start | Picture reads as clean pixel art; palette fidelity ΔE ≤ 8; all zones clear of overlap; basket numbers legible; front baskets clearly brighter than queued ones |
| S03 | Basket mid-hop | Squash/stretch visible; shadow under the basket |
| S04 | Tumble-out pile | 6+ kittens airborne or landing in a heap; faces visible on at least half |
| S05 | Swarm eating, 30+ kittens | Every kitten shows two ears and two eyes; outlines separate kittens from same-color blocks; crumbs and at least one bite mark visible; no kitten intersects a block |
| S06 | Debug close-up of a nibble | Bite mark with interior color; cheek puff; crumbs bounce |
| S07 | A waiting basket | Amber ring; hungry faces looking at the board |
| S08 | Jam warning | Pulsing amber rings; worried faces with a sweat drop; free cushion glowing |
| S09 | Fail moment | Droopy ears; one tear; gentle desaturation; Retry card readable |
| S10 | Last bite, slow motion | Push-in framing; big pop with sparkles |
| S11 | Ghost shimmer | Sugar-glass picture with a diagonal glint |
| S12 | Zoomies + confetti | Confetti in picture colors, lit and two-sided |
| S13 | Cuddle pile close-up | Shell fur (High), whiskers, eye lenses with reflections, starry eyes, blush |
| S14 | Lane basket close-up | Kittens peeking with paws on the rim, looking at the camera |
| S15 | S05 on Low tier | Still charming: faces, outlines, warm light, crumbs, bloom-lite |
| S16 | S02 in color-blind mode | Symbols on blocks and basket tags readable |
| G01 | Kitten turntable sheet | All 10 colors × front, 3/4, side, back at hero size |
| G02 | Expression sheet | All 13 expressions at 48 px and 240 px |
| G03 | Readability sheet | 10 × 10 kitten-on-block grid at 32 px heads, Low and High, with pass/fail marks |
| G04 | Material swatches | All 12 food materials on a block and a sphere under each world's light |
| G05 | Palette fidelity strip | Rendered top face vs palette swatch with ΔE per color |
