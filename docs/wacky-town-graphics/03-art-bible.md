# 3. Art bible

Every number here is a starting value to tune in the shot review, and every number is also in `reference/look.json`, which wins if the two disagree. Units are metres, seconds and degrees unless stated. Colors are sRGB hex.

## 3.0 Plush rules (apply to every asset)

1. **No hard edges.** Every box has a corner radius of at least 8 percent of its smallest dimension (never under 0.05 m), and every panel bulges (puff at least 0.02 m on props, 0.12 on cars, 0.15 on buildings).
2. **Seams show how it was made.** Panels meet at a crease 5 to 12 cm wide. Visible seams carry stitches: dashes 1.2 cm long with 0.8 cm gaps, thread 2.5 mm wide, 1.5 cm from the seam line.
3. **Piping marks the important edges.** Building corners and roof edges, car body edges, curbs and the rims of big props get a rolled cord in a trim color (section 3.4).
4. **Fabric by role.** Each kind of surface has one fabric (section 3.3). Nothing is hard or glossy except buttons, vinyl lamps, the satin river and the pond.
5. **Color range.** Darkest allowed is navy felt `#2a2d43`; lightest is cream `#fffaf0`. No pure black or white anywhere. Large areas stay at HSL saturation 0.85 or below; small accents may reach 0.95.
6. **Hand-made imperfection.** Per-instance hue jitter of plus or minus 3 degrees and value of plus or minus 4 percent; puff varies plus or minus 15 percent; buildings rotate up to 1.5 degrees off square; stitch lines wander 3 mm.
7. **Everything touches the ground.** Every object has contact shade: baked occlusion for the town, blob shadows for things that move.
8. **Toy scale.** The reference is a 1.72 m townsperson. Doors are 2.2 m, street lamps 5.8 m (oversized on purpose), cars 2.0 to 2.4 m tall.

## 3.1 Palettes

### Global rules

| Surface | Relative luminance band | Why |
|---|---|---|
| Building walls | 0.25 to 0.85 | Windows and seams must read against them |
| Roofs | 0.04 to 0.45, and darker than the walls below | The roofline reads against the sky |
| Roads | 0.04 to 0.12 | Cars and markings pop against them |
| Sidewalks | 0.50 to 0.75 | Separates walking areas from road at a glance |
| Car bodies | 0.025 to 0.96 | From navy to cream, never pure black or white |
| Townsfolk fur and outfits | Fur and outfit differ by at least 18 in CIE76 color distance | Faces and clothes read as separate shapes |

`reference/check_look.mjs` checks all of these and lists the fur and outfit pairs to avoid.

### Districts

Each district has its own scheme so a player knows where they are from the walls alone. Fabrics are listed in order of how often they are picked.

| District (cell type in `town.js`) | Walls | Roofs and trims | Awnings and accents | Ground | Wall fabrics | Landmark |
|---|---|---|---|---|---|---|
| **Bobbin Heights** (`down`) | `#7fc8f0` `#9ad0ec` `#b39ddb` `#c3aed6` `#84c5be` `#f6e7c8` | trims `#2a2d43` `#fff3dc` `#f2c14e`; flat roofs `#a7a9b8` | `#3d5a80` `#6a4c93` `#2a9d8f` | sidewalk `#d2cbc4` | weave, twill, fleece quilt | Spool Tower (new) |
| **Patchwork Row** (`mid`) | `#e8735a` `#f2c14e` `#ffb38a` `#f4978e` `#ffd6a5` `#f6bd60` `#8fd6b4` `#f7a1c4` | trims `#fff3dc` `#3d5a80` `#fffaf0`; flat roofs `#a7a9b8` | `#e84a5f` `#2a9d8f` `#f2a541` `#43aa8b` `#6a4c93` | sidewalk `#ddd3c6` | felt, knit, cord, felt bricks | Giant Yarn Ball (new) |
| **Cotton Hollow** (`sub`) | `#f6e7c8` `#f7a1c4` `#ffe08a` `#8fd6b4` `#9ad0ec` `#ffd6a5` `#c3aed6` `#84c5be` | roofs `#c0392b` `#3d5a80` `#6a4c93` `#2a9d8f` `#e76f51` `#b5446e`; trims `#fffaf0` `#fff3dc` | doors `#8e44ad` `#2a9d8f` `#c0392b` `#3d5a80` `#6d4c41` | lawns `#7cc46e` `#86c96a` `#6fbf73`; sidewalk `#e3d9c8` | felt, fleece, knit | Water Tower |
| **Button Square** (`plaza`, `hall`) | hall `#f6e7c8`, tower `#e8735a` bricks | `#6a4c93` `#2a9d8f` `#f2c14e` | fountain `#e84a5f` `#8fd6e8` | plaza `#e9b8a0` cobbles | felt | Fluffington Hall, Big Button Fountain |
| **Civic** (`police`, `fire`, `school`) | `#3d5a80`, `#d64545`, `#f2c14e` | trims `#fff3dc` | `#4a7fe0` police lamp | as surroundings | felt | the buildings themselves |
| **Pompom Park** (`park`) | gazebo `#fff3dc` | gazebo roof `#e84a5f` and `#fff3dc` stripes | flowers `#f7a1c4` `#ffd166` `#e84a5f` `#b39ddb` | lawn `#78c46a`; paths `#f0d9a8`; pond `#4fa3d8` | terry | the gazebo and jump hill |
| **Satin Bank** (`river`) | bank bricks `#9aa4c6` | rails `#f2c14e` | | water `#2f7aa6`; promenade `#d9cfc0` | satin, felt | the River Jump |
| **Fluff Fair** (`fair`) | tents `#fff3dc` | tent tops `#e84a5f` `#2a9d8f` `#6a4c93` | `#f2c14e` | burlap `#f4d6a0` | weave, burlap | Ferris wheel |
| **Quilt Hills** (outside the hedge) | | | hedge `#4e9a52` | patches `#e8f4dc` `#f4f0e0` `#a8d5a2` `#c9e4a6` `#f6e7a8` `#f2d68a` `#f4c4c4` | weave patchwork | mountains on the horizon |

Today every building picks from one shared list, so the town looks evenly random. Picking per district is the cheapest identity win in this plan.

The cream wall is `#f6e7c8`, a touch deeper than today's `#fff1d6`, so pale felt windows still read against it (the checker caught `#fff1d6` at luminance 0.89, above the wall band).

### Cars

| Car | Body colors (garage choices) | Piping | Hubcap buttons |
|---|---|---|---|
| Puddle Jumper | `#3fb8af` `#f2c14e` `#e84a5f` `#7fc8f0` `#c3aed6` | navy `#2a2d43` on light bodies (luminance 0.35 and up), cream `#fff3dc` on dark | gold `#f2c14e` |
| Zippity | `#e84a5f` `#3d7fd9` `#2a2d43` `#90be6d` `#ff8a3d` | same rule | gold |
| Sundae Supreme | `#f7a1c4` `#a8e6cf` `#fff3dc` `#7fc8f0` `#ffd166` | same rule | gold |
| Hot Dogger | `#f2a541` `#e84a5f` `#8a5a3c` `#90be6d` `#6a4c93` | same rule | gold |
| Rivals | any player-car color not chosen by the player | same rule | gold |
| Fuzz Cruiser | `#fffaf0` upper, `#2a2d43` lower; star `#f2c14e` | `#3d7fd9` | blue `#3d7fd9` |
| Sedan | `#7fc8f0` `#f7a1c4` `#8fd6b4` `#b39ddb` `#ffb38a` `#f2c14e` `#e8735a` `#9ad0ec` `#fff1d6` `#6fb98f` `#c3aed6` | same rule | grey `#cfd2dc` |
| Taxi | `#ffd23f` with a `#2a2d43` and `#fffaf0` checker band | navy | grey |
| Van | `#f2c14e` `#e84a5f` `#7fc8f0` `#fff3dc` `#90be6d` `#f4978e` | same rule | grey |
| Bus | `#f2a541` `#e84a5f` `#2a9d8f` | cream | grey |
| Mini (new) | `#f7a1c4` `#a8e6cf` `#ffd166` `#c3aed6` `#9ad0ec` | navy | grey |
| Pickup (new) | `#e8735a` `#90be6d` `#3d7fd9` `#f2c14e` | same rule | grey |

Gold buttons mean "racer" at a glance; grey means traffic; blue means the Fuzz.

The navy Zippity is the one body color close to the road (CIE76 difference 14.6): it always gets cream piping and its lights stay bright.

### Townsfolk

| Species | Fur | Fur fabric | Muzzle or face | Extra colors |
|---|---|---|---|---|
| Bear | `#a0704a` | terry | `#e8cfa8` | nose `#3a2a24` |
| Bunny | `#f4efe6` | fleece | `#ffd6e0` | inner ears `#f7a1c4` |
| Cat | `#f2a541` | felt | `#fff1d6` | tail stripes `#d9822b` |
| Frog | `#7cc46e` | felt | belly `#c9e8b0` | mouth `#e84a5f` |
| Pig | `#f7b5c4` | fleece | snout `#f08ca8` | |
| Dog (new) | `#d9a066` | felt | `#fff1d6` | ears `#8a5a3c`; eye patch `#fff1d6` |
| Duck (new) | `#ffd23f` | fleece | bill `#ff8a3d` | feet `#ff8a3d` |
| Sheep (new) | body `#fff3dc` | boucle | face `#4a3f55` | white eye rings `#fffaf0` |
| Mouse (new) | `#b8bccb` | fleece | `#fff1d6` | inner ears and nose `#f7a1c4` |

Eyes: black vinyl `#1c1a24` with a `#fffaf0` highlight. Any species whose face is darker than luminance 0.1 gets a cream felt ring behind each eye (the sheep).

Outfit colors (shirt tint A, accessory tint B): `#e84a5f` `#3d7fd9` `#2a9d8f` `#f2c14e` `#6a4c93` `#ff8a3d` `#90be6d` `#f7a1c4` `#7fc8f0` `#c3aed6` `#fff3dc`. Spawn code skips the pairs that `check_look.mjs` reports as too close to the fur (CIE76 difference under 18):

| Species | Outfit colors to skip |
|---|---|
| Bunny, sheep | `#fff3dc` |
| Cat, duck | `#f2c14e` |
| Frog | `#90be6d` |
| Pig | `#f7a1c4` |
| Mouse | `#c3aed6` |
| Bear, dog | none |

### Light and effect colors

| Use | Color |
|---|---|
| Street lamp pool / glow | `#ffd98a` / `#ffe6a8` |
| Headlight pool and glow | `#fff1d0` |
| Taillight | `#ff4a3a` |
| Window, warm / cool TV | `#ffd98a` / `#9ad0ec` |
| Siren red / blue | `#ff3020` / `#3050ff` |
| Golden button | `#ffd23f` |
| Stuffing / animal dust / smoke and exhaust | `#fffdf6` / `#f4efe6` / `#e8e4dc` |
| Splash | `#8fd0f5` and `#fffaf0` |
| Stars and sparkles | `#ffd23f` |
| Skid stitches | `#2a2d43` at 45 percent opacity |
| Boost yarn trail | `#e84a5f` to `#f2c14e` to `#3fb8af` |

## 3.2 Color pipeline

- Author colors in sRGB hex (as the code does today). `THREE.Color` converts them to linear for lighting.
- With the new byte vertex colors (05, section 5.5), store **sRGB** bytes and convert to linear in the vertex shader. Storing linear values in 8 bits bands the dark navies by up to 4 percent.
- Tone mapping stays Khronos PBR Neutral (D7). `plushGrade()` runs after tone mapping, in display space, on every tier (D6).
- Emissive surfaces (windows at night, lamps, buttons) stay below 4.0 linear so bloom on High catches them and Medium and Low do not clip to flat white.

## 3.3 Fabric library v2

Twelve layers in the fabric texture array (two new). Columns: metres per texture tile, normal strength, roughness, sheen, sheen roughness, fuzz rim (0 to 1), wrap lighting (0 to 0.3), and whether micro detail is used.

| # | Fabric | m/tile | Normal | Rough | Sheen | Sheen rough | Fuzz | Wrap | Used for |
|---|---|---|---|---|---|---|---|---|---|
| 0 | FELT | 1.3 | 0.85 | 0.96 | 0.55 | 0.55 | 0.50 | 0.15 | walls, sidewalks, appliqué, props, townsfolk (cat, frog, dog) |
| 1 | KNIT | 1.1 | 1.10 | 0.92 | 0.45 | 0.45 | 0.35 | 0.20 | trims, roofs, scarves, beanies, tree sweaters, Yarn Ball |
| 2 | CORD | 1.6 | 1.00 | 0.88 | 0.42 | 0.40 | 0.30 | 0.15 | tyres, bumpers, doors, poles, bridge deck, trunks |
| 3 | TERRY | 0.9 | 1.00 | 0.98 | 0.75 | 0.60 | 0.80 | 0.25 | lawns, tree pompoms, bear fur, hedges |
| 4 | WEAVE | 0.55 | 0.80 | 0.88 | 0.35 | 0.50 | 0.20 | 0.10 | shop ground floors, awnings, tents |
| 5 | TWILL | 0.8 | 0.80 | 0.84 | 0.35 | 0.45 | 0.15 | 0.10 | overalls, caps, kick plates, tower walls |
| 6 | FLEECE (minky) | 1.6 | 0.45 | 0.80 | 1.00 | 0.38 | 1.00 | 0.30 | car bodies, shirts, bunny, pig, duck, mouse |
| 7 | BURLAP | 1.2 | 1.20 | 0.97 | 0.20 | 0.70 | 0.25 | 0.10 | fairground, sunhats, sacks |
| 8 | VINYL | 1.0 | 0.00 | 0.22 | 0.00 | 0.50 | 0.00 | 0.00 | buttons, eyes, noses, lamps, sirens, handbags |
| 9 | SATIN | 2.4 | 0.35 | 0.32 | 0.35 | 0.25 | 0.05 | 0.05 | river, pond, pigeon necks, ribbons |
| 10 | TWEED (new) | 1.2 | 0.70 | 0.95 | 0.40 | 0.55 | 0.45 | 0.15 | roads |
| 11 | BOUCLE (new) | 0.7 | 1.40 | 0.97 | 0.60 | 0.60 | 0.90 | 0.30 | sheep, clouds, hedge option, bunny tails |

Changes from today: FLEECE sheen roughness 0.45 to 0.38 for a tighter, brighter velvet rim; KNIT normal 1.25 to 1.1 (it buzzed at distance). TWEED is felt with flecks of `#8a8aa0`, `#c96a4a`, `#3d7fd9` and `#f2c14e` covering 6 percent, smallest fleck 4 cm. BOUCLE is a field of small loops 1.5 to 3 cm across.

Layer resolution: 512 x 512 on High, 256 x 256 on Medium and Low. Generated in the bake worker and cached (05, section 5.6).

## 3.4 Seams, piping, stitches and patches

| Element | Spec |
|---|---|
| Crease | 5 cm wide on props and townsfolk, 8 cm on cars, 12 cm on buildings; darkens to 0.8 at its center; normal bends into the crease |
| Stitches | Dash 1.2 cm, gap 0.8 cm, thread 2.5 mm, 1.5 cm from the seam; thread color = panel color with value raised 35 percent, or the trim color for topstitching |
| Piping (new `SEAM.PIPED`) | A cord band 6 cm wide on buildings and 5 cm on props, drawn in the shader with a round normal profile in the trim color, with a stitch line beside it. On cars it is real geometry: a tube of radius 0.028 m along the beltline, wheel arches and cabin base |
| Trim color | `aFab.w` carries the seam mode in its low 3 bits and a trim palette index (0 to 31) in the high 5; `uTrim[32]` holds the district's trim colors |
| Patches | On 20 percent of buildings, 1 to 3 patches per panel larger than 6 x 4 m: 0.8 to 2.2 m rectangles of another district fabric and color, with a stitched border. Chosen in the shader by hashing the panel |
| Buttons | Vinyl discs with 2 or 4 holes and a thread cross in a contrasting thread (`#e84a5f` on light buttons, `#fff3dc` on dark) |

All of these fade by the 1.5-pixel rule (02, section 2.1).

## 3.5 Light rigs

Three fixed presets (D18). Sun direction is the vector toward the sun (x east, y up, z south), normalized in code.

| | Day ("Saturday morning") | Sunset ("golden hour") | Night ("felt moon") |
|---|---|---|---|
| Sky top / mid / horizon / ground | `#3f8fe0` `#86bdf0` `#f4e6d0` `#b9c9a0` | `#4f6fc0` `#d99aa8` `#ffc68a` `#a08a70` | `#0a1430` `#1c2c5c` `#3a4a7a` `#1a2230` |
| Sun or moon color, intensity | `#fff1dc`, 3.0 | `#ffc27a`, 2.6 | `#a8c0ff`, 0.55 |
| Direction (elevation) | (0.55, 0.62, 0.42), 42 degrees | (0.80, 0.22, -0.35), 14 degrees | (-0.40, 0.75, 0.30), 56 degrees |
| Hemisphere sky / ground, intensity | `#cde4ff` / `#a89a78`, 0.75 | `#f0c8c0` / `#806850`, 0.65 | `#5a70b0` / `#202838`, 0.55 |
| Sky reflection (environment) intensity | 0.90 | 0.70 | 0.35 |
| Fog color, density (exp squared, per m) | `#cfe2ee`, 0.0017 | `#e8c0a8`, 0.0019 | `#22305a`, 0.0021 |
| Fog height falloff (per m) | 0.035 | 0.030 | 0.030 |
| Fog sun glow color, power, strength | `#ffe6c0`, 8, 0.35 | `#ffb070`, 6, 0.55 | `#6a80c0`, 8, 0.20 |
| Exposure | 1.00 | 1.05 | 1.15 |
| Cloud shadow strength | 0.18 | 0.22 | 0 |
| Grade: saturation, contrast | 1.08, 1.05 | 1.12, 1.06 | 1.00, 1.08 |
| Grade: shadow tint, amount | `#3d5a80`, 4 percent | `#5a4a8a`, 6 percent | `#1c2c5c`, 8 percent |
| Grade: highlight tint, amount | `#ffd6a5`, 5 percent | `#ffb38a`, 8 percent | `#ffd98a`, 6 percent |
| Bloom on High: strength, radius, threshold | 0.22, 0.55, 0.95 | 0.30, 0.55, 0.92 | 0.45, 0.60, 0.85 |
| Night factor (windows, lamps) | 0 | 0.35 | 1 |
| Windows lit | none | 30 percent warm | 65 percent warm, 10 percent cool, 25 percent dark |

Hemisphere intensity rises slightly from today (0.70 to 0.75 by day) because baked occlusion now darkens ambient light in corners. Fog moves from linear (140 to 620 m) to exponential squared with a height falloff so tower tops stay clearer than street level.

Sky additions: a felt sun disc with stitched rays (day and sunset), a felt crescent moon at night, today's felt stars, and cotton-ball clouds (section 3.9).

## 3.6 Cars

### Proportions (all player cars)

| Rule | Value |
|---|---|
| Wheel radius | 0.55 (today 0.46); Zippity rear 0.58 |
| Wheelbase as a share of length | 0.62 to 0.66 (short overhangs) |
| Tyre outer face past body side | 0.13 |
| Body bottom height | 0.50 to 0.55 |
| Body corner radius | at least 40 percent of body height |
| Cabin width | 0.86 of body width |
| Cabin corner radius | at least 45 percent of cabin height |
| Overall height | 2.0 to 2.4 (Sundae to the cherry: 7.0) |

### Player cars

No car shows a driver (question 2, D22). Cabins stay closed, as today, with appliqué windows on every side, so windows read as part of the toy rather than as glass to look through.

| Car | Length x width | Wheelbase | Cabin | Streamer | Signature pieces |
|---|---|---|---|---|---|
| Puddle Jumper | 4.2 x 2.1 | 2.70 | Bubble cabin with a quilted soft-top held down by 4 buttons | Ribbon tied under the antenna pompom | Whip antenna with a yellow pompom (wobbles), daisy appliqué on doors, horn bulb |
| Zippity | 4.4 x 2.2 | 2.84 | Low canopy set back, one wraparound window with a piped frame | Twin ribbons from the wing tips | White racing stripes with stitched edges, lightning-bolt appliqué, felt rear wing, horn bulb |
| Sundae Supreme | 5.4 x 2.4 | 3.60 | Closed cab at the front with a big windshield; the side serving window gets a striped felt awning | Pennant on a short pole beside the cone | Knit cone with three terry scoops and a vinyl cherry (scoops jiggle), sprinkle dots, horn bulb |
| Hot Dogger | 4.8 x 2.1 | 3.10 | Small dome cabin at the back of the bun (today's position) | Toothpick flag stuck in the sausage | Fleece sausage, yarn mustard zigzag (puffier), horn bulb |

Streamers do the job drivers' ears would have done: they show speed and turns from behind. Ribbons are 0.6 m long and 0.08 m wide with a pinked tail; pennants and flags are 0.45 m triangles. A streamer's color is whichever of cream `#fffaf0`, gold `#f2c14e` and red `#e84a5f` differs most from the body color, so it never disappears into its own car (`reference/check_look.mjs` checks every body color).

### The Fuzz and traffic

| Car | Length x width | Wheel radius | Cabin | Details |
|---|---|---|---|---|
| Fuzz Cruiser | 4.5 x 2.15 | 0.50 | Closed, felt windows | Siren domes, star door badges, "FUZZ" door patches, blue piping |
| Sedan | 4.4 x 2.1 | 0.46 | Closed | |
| Taxi | 4.4 x 2.1 | 0.46 | Closed | Roof sign "TAXI" from the sign atlas, checker band |
| Van | 4.8 x 2.2 | 0.48 | Closed, tall | Side patch with a shop name from the sign atlas (delivery van) |
| Bus | 8.4 x 2.5 | 0.52 | Window band | Destination sign "LOOP" |
| Mini (new) | 3.2 x 1.8 | 0.42 | Round bubble, one seat | |
| Pickup (new) | 4.9 x 2.2 | 0.52 | Closed cab, open bed | Cargo variants: hay bale, gift boxes, potted pompom tree |

### Materials

| Part | Fabric and color | Seams |
|---|---|---|
| Body | FLEECE, body color | Piping on beltline, wheel arches and cabin base; stitched elsewhere |
| Lower sides and under-tray | FELT `#2a2d43` | stitched |
| Windows | FELT appliqué `#cfe9f5`, two shine stripes in `#fffaf0` (8 and 4 cm, tilted 12 degrees) | stitched border |
| Soft-top roofs (player cars) | Quilted FLEECE in the body color, 4 VINYL tufting buttons in the hubcap color | piped edge |
| Streamers | FELT, color by the streamer rule above, pinked tail | stitched edge |
| Headlights | VINYL button `#fff8dc`, 4 holes, red thread cross, silver felt ring `#cfd2dc` | none |
| Taillights | VINYL `#ff4a3a`, 2 holes | none |
| Bumpers | CORD `#f4efe6` rolls | crease |
| Tyres | CORD `#2f3040`, fine wale (scale 0.35), sidewall stitch ring `#4a4b5c` | crease |
| Hubcaps | VINYL button, color by role (section 3.1) | none |
| Decals | FELT appliqué from the sign atlas: numbers 1 to 9, star, heart, lightning, daisy, paw | stitched border |
| Horn bulb (player cars) | VINYL `#e84a5f` bulb on a FELT `#2a2d43` collar | none |

### Levels of detail and budgets

| Car | LOD0 | LOD1 (beyond) |
|---|---|---|
| Player car (body, cabin, streamer, 4 wheels) | 6,500 vertices (Sundae Supreme 7,100, for the cone) | none, always near |
| Rivals and Fuzz | 6,500 | 1,600 beyond 45 m (no streamer, no piping) |
| Traffic | 2,600 | 900 beyond 40 m |

## 3.7 Townsfolk

### Proportions (bind pose: feet on y = 0, facing +z)

| Part | Shape | Size | Center or pivot |
|---|---|---|---|
| Head | sphere, 6 gores, seam front to back | radius 0.42 (today 0.37) | (0, 1.30, 0); neck pivot (0, 0.98, 0) |
| Body (shirt) | sphere, 6 gores, stretched 1.1 tall | radius 0.40 | (0, 0.62, 0) |
| Belly patch | felt oval on 50 percent of townsfolk | 0.34 x 0.40 | front of body |
| Legs | capsules | radius 0.13, length 0.22 | hip pivots (plus or minus 0.17, 0.32, 0) |
| Feet | spheres stretched 1.45 forward | radius 0.15 | (plus or minus 0.17, 0.11, 0.05) |
| Arms | spheres stretched 2.2 | radius 0.12 | shoulder pivots (plus or minus 0.36, 0.86, 0.02) |
| Paws | spheres | radius 0.11 | arm ends |
| Eyes | vinyl half-spheres | radius 0.085 | (plus or minus 0.15, 1.36, 0.385) |
| Eye highlight | unlit cream dot | radius 0.025 | upper outer quarter of each eye |
| Muzzle | felt oval | 0.32 x 0.22 x 0.08 | (0, 1.21, 0.38) |
| Nose | vinyl | radius 0.055 | (0, 1.26, 0.45) |
| Mouth | embroidered line in the muzzle pattern | 0.12 wide | under the nose |
| Cheeks | pink felt discs `#f7a1c4` | radius 0.07 | (plus or minus 0.27, 1.22, 0.30) |
| Tail | species-specific | | pivot (0, 0.55, -0.38) |

Standing height to the top of the head: 1.72. Head width is 1.1 times body width and 48 percent of height.

### Face

- Eyes are drawn by a new pattern `PAT.EYE` with five modes chosen per instance: 0 open button with highlight, 1 closed (a stitched line), 2 spiral (dizzy), 3 happy arc, 4 cross (grumbling). Blinking is mode 1 for 120 ms every 2.5 to 6 s.
- The highlight ignores lighting so eyes read in shade and at night.
- Heads turn to follow the player car within 15 m, up to 60 degrees, at 4 radians per second.

### Species

| Species | Silhouette hook | Other details | Voice pitch (sound, existing) |
|---|---|---|---|
| Bear | Round ears, radius 0.14, on top at the sides | Dark nose | 1.0 |
| Bunny | Ears 0.62 tall with pink inner felt; one ear flops in half of them | Boucle pompom tail | 1.5 |
| Cat | Pointed cone ears 0.26 tall | Striped tail, 3 whisker stitches per side | 1.3 |
| Frog | Eye bumps on top of the head (radius 0.14) carrying the eyes | Wide stitched smile, pale belly | 0.8 |
| Pig | Snout disc (a button with 2 holes) and small ears tipped forward | Curly tail, 1.5 turns | 1.15 |
| Dog | Long floppy ears hanging to y = 1.0 that swing | Eye patch on one side, wagging tail | 0.95 |
| Duck | Flat bill 0.3 wide and a tuft of 3 felt loops | Webbed feet, flat wing-arms | 1.6 |
| Sheep | Cloud head: 7 boucle bumps around a dark face, small side ears | Dark hooves, cream eye rings | 1.1 |
| Mouse | Giant round ears, radius 0.22, pink inside | Long yarn tail, pink nose | 1.7 |

### Outfits

Each species mesh contains all eight pieces; an 8-bit mask per instance shows the chosen ones (D12). Two tint colors per instance: A for the shirt, B for accessories.

| Bit | Piece | Fabric | Chance | Notes |
|---|---|---|---|---|
| 0 | Overalls: bib, straps, 2 buttons | TWILL, tint B (default denim `#3d7fd9`) | 15 percent | |
| 1 | Scarf with 2 trailing ends | KNIT, tint B | 25 percent | Ends swing |
| 2 | Beanie with pompom | KNIT, tint B | 15 percent | Sits between tall ears |
| 3 | Sunhat | BURLAP `#e8c98a` with a tint-B ribbon | 10 percent | Brim radius 0.5 |
| 4 | Cap | TWILL, tint B | 10 percent | |
| 5 | Backpack | CORD, tint B | 12 percent | |
| 6 | Handbag on the left paw | VINYL, tint B | 8 percent | |
| 7 | Round glasses | VINYL `#2a2d43` | 12 percent | |

At most one hat (bits 2 to 4) and one bag (bits 5 and 6). The shirt is always there: plain 50 percent, stripes 30 percent, dots 20 percent.

### Variation and detail levels

- Per instance: fur hue plus or minus 4 degrees and value plus or minus 5 percent, height scale 0.9 to 1.1, walk speed 1.05 to 1.65 m/s (as today), head tilt plus or minus 6 degrees.
- LOD0 at most 1,400 vertices with every outfit piece; LOD1 at most 350 (body, head, species hook, eyes as pattern) beyond 45 m.
- Drawn within 130 m (High), 110 m (Medium), 90 m (Low).
- No townsperson is shown driving (question 2). If a driver is ever needed, for example in a later garage or podium shot, build it from these species at 0.85 scale, seated: plush, like everyone else.

## 3.8 Critters

| Critter | Look | Where | Count (High / Medium / Low) | Budget |
|---|---|---|---|---|
| Duck | 0.45 long, fleece `#ffd23f`, bill `#ff8a3d` | Pompom Park pond | 6 / 6 / 6 | 220 vertices |
| Pigeon | 0.35 long, felt `#9aa4c6`, satin neck band `#8fd6b4`, feet `#f4978e` | Roof edges in Bobbin Heights and Patchwork Row; Button Square | 40 / 24 / 12 | 160 vertices |
| Butterfly | 0.25 wingspan, two felt wings with dots in `#f7a1c4` `#ffd166` `#9ad0ec` `#c3aed6` | Around park flowers | 12 / 8 / 0 | 16 vertices |

## 3.9 Town

### Buildings

| Element | Rule |
|---|---|
| Wall panels | One quad per 1.5 m, at least 3 x 2 per face; puff 0.15 to 0.30; corner radius 0.35 to 0.60 |
| Corners and roof edges | Piped in the district trim color |
| Kick plate | The bottom 0.55 m of every wall in a tone 25 percent darker, in twill or cord |
| Windows (`PAT.WINDOWS` v2) | Same grid as today (bay, floor height, width and height fractions). Each window is set 0.12 m into the wall by parallax, with an 8 cm frame band in the trim color and a stitched border, a 10 cm rolled sill, and pale felt glass with a shine stripe by day |
| Curtains and blinds | Curtains in 50 percent of windows (two panels, gingham or stripes, tied back), blinds in 15 percent |
| Shop windows | Ground floors keep today's large windows and gain silhouettes of goods on shelves |
| Window boxes | Under 30 percent of upper windows on houses and shops: a 1.2 x 0.3 x 0.3 box with five pompom flowers. LOD0 only |
| Doors | Cord with a stitched border and a button knob; shops get double doors and a felt "OPEN" sign |
| Pitched roofs | Scalloped shingles (`PAT.SHINGLES` v2), cord ridge roll, a round felt vent in each gable |
| Flat roofs | Grey felt `#a7a9b8` with rooftop clutter: AC units and water tanks (existing), antennas with pompoms (existing), chimneys with smoke, skylights, rooftop gardens of 3 to 6 pompom bushes, pigeons, and a billboard with an original ad on 15 percent of towers |
| Laundry lines | Across 8 percent of gaps between Patchwork Row buildings: a yarn line with 4 to 6 felt clothes that sway |
| Awnings | Today's striped awnings with pompom fringes, at 5 x 3 segments per pompom |
| Signs | Today's sign atlas; at night a small gooseneck lamp above each sign adds baked light and a glow |
| Porch lamps | A vinyl lamp beside every house door; baked light and a glow at night |

### Streets

| Element | Rule |
|---|---|
| Road | TWEED `#4b4a57` (decision D16) |
| Lane dashes and edge lines | Felt strips `#fffaf0`, 0.2 wide (dashes 3 m long), with stitched borders |
| Center line | Felt strip `#f2c14e` |
| Crosswalks | Appliqué stripes 0.6 wide with a zigzag stitch |
| Junctions | Tweed with today's big-button manhole covers |
| Sidewalks | FELT in the district sidewalk color with a paving pattern: 1.5 m squares, stitched joints, 1 tile in 12 a shade off |
| Curbs | Piped cream cord along slab edges |
| Bridges | Cord deck `#c98b5e` and felt rails `#f2c14e` (as today) with piping |

### Nature

| Element | Rule |
|---|---|
| Pompom trees (3 variants) | Cord trunk `#8a5a3c`; 30 percent wear a knit sweater band in stripes; canopy of 4 to 7 terry or boucle pompoms of radius 0.9 to 1.8 in greens `#5fb85a` `#6cc25e` `#4ea84a` `#88c057` `#7cc46e`; 25 percent carry felt fruit or blossoms (as today). LOD0 900 vertices, LOD1 180 |
| Pines (2 variants) | 3 to 4 stacked felt cones with pinked (zigzag) bottom edges and a yellow pompom on top. LOD0 700, LOD1 140 |
| Blossom tree (1 variant) | Pink `#f7a1c4` and cream pompoms; Pompom Park and Cotton Hollow |
| Hedges | Today's quilted terry, with pompom flower dots |
| Lawns | Terry; on High, up to 1,500 small yarn tufts near the camera |
| River and pond | Satin with two scrolling ripple layers (3.5 m and 1.3 m tiles, 0.25 and 0.4 m/s), a sharp sun glint, sky reflection by Fresnel, a white felt scallop strip 0.4 wide along the banks, and 14 felt lily pads with pink pompoms on the pond |
| Clouds | 18 cotton-ball clusters (boucle and fleece) 180 to 320 m up, drifting toward +x at 2.5 m/s; cloud shadows move with them |
| Quilt Hills | Today's patchwork hills plus tied buttons at patch corners and felt mountain cards with snowcaps at 900 m |

### Landmarks

Every district has one landmark visible over the roofs within 200 m, and every landmark has a night look.

| Landmark | Recipe | Night |
|---|---|---|
| Fluffington Hall (existing) | Add piping, a cloth flag on the dome | Clock faces lit |
| Big Button Fountain (existing) | Add four satin water arcs with scrolling ripples, droplets and a splash ring (the fountain animation is declared in code but never built) | Light pools in the basin |
| Ferris wheel (existing) | Add vinyl bulbs along the rim | Bulbs chase around the rim |
| Water Tower (existing) | Add stitched "FLUFFINGTON" lettering and a ladder | Lettering lit by a lamp |
| **Spool Tower** (new, Bobbin Heights) | 64 m tall: cord spool ends of radius 14 at base and top, a body of radius 10 wound with knit thread stripes in `#e84a5f`, windows as gaps in the thread, a 14 m vinyl needle antenna with a thread loop | Window gaps glow; a red light on the needle |
| **Giant Yarn Ball** (new, Patchwork Row) | A 9 m knit ball in `#e84a5f` with crossing strands and two knitting needles, on the roof of the YARN BARN shop; turns slowly | Lit by two roof spotlights (light pools) |

### Street props

Today's props stay (lamp, hydrant, mailbox, bin, news box, bench, fence, rail, planter, flower, cone) with upgrades, and seven are added. Recipes are in 04, section 4.6.

## 3.10 Animation list

### Cars

| Animation | Spec | Status |
|---|---|---|
| Suspension squash, pitch, roll | Existing springs | Keep |
| Wheel spin and steer | Existing | Keep |
| Idle breathing | Body scale y plus or minus 1.5 percent at 1.1 Hz below 0.5 m/s | New |
| Wheel squash on landing | Wheel scale y 0.8 for 0.12 s on landings above 6 m/s | New |
| Accessory wobble | Antennas, scoops, wings, streamers: a spring (stiffness 60, damping 6) driven by car acceleration, applied in the vertex shader by a per-vertex weight | New |
| Streamer flutter | Bends back with speed, up to 70 degrees at top speed; a wave runs to the tail at 2 + 0.15 x speed (m/s) Hz with amplitude 0.04 m; when parked it hangs and stirs plus or minus 8 degrees at 0.4 Hz | New |
| Dents | Up to 4 per player, rival and Fuzz car (1 on traffic): depth clamp(impulse x 0.012, 0.04, 0.22) m, radius 0.6 to 1.0; spring back with overshoot to 20 percent outward at 0.25 s, settled by 1.2 s (spring at 14 radians per second, damping ratio 0.35) | New |
| Horn squeeze | Horn bulb scale 0.6 for 0.12 s; body squash 6 percent | New |
| Hop | A 0.25 m bounce of the body mesh (visual only, physics unchanged), squash 10 percent on landing; your car at checkpoints and the finish, a rival when it overtakes you | New |
| Dizzy | Three `fx.star` circle 0.6 m above the roof, one turn per second, for 1.5 s after impacts above 14; the antenna or streamer droops, then springs back | New |
| Boost stretch | Body scale z 1.06 for 0.3 s | New |
| Wheel speed blur | Above 18 radians per second, hubcap holes blend into a radial blur pattern | New |

### Townsfolk clips

| Clip | Spec | Trigger |
|---|---|---|
| Idle | Breathing (torso scale y plus or minus 2 percent at 0.3 Hz), look around (head yaw plus or minus 25 degrees every 3 to 6 s), blink, ear twitch | Standing, waiting |
| Walk | 1.6 steps per second at 1.2 m/s; legs plus or minus 32 degrees; arms plus or minus 22 degrees opposite; body roll plus or minus 7 degrees and bob 0.09 m (as today); head counter-rolls by half; ears lag 0.12 s; tail wags plus or minus 20 degrees | Walking |
| Run | 2.6 steps per second; legs plus or minus 50 degrees; arms up plus or minus 40 degrees; lean forward 12 degrees | Returning after a scare; Fuzz sirens nearby |
| Dive | 0.25 s crouch (squash 15 percent), leap with arms forward 160 degrees and legs back 30 degrees, body pitched to 83 degrees (as today), eyes squeezed; land with squash 0.25 and slide | Car on a collision course (existing) |
| Tumble | Limbs flail plus or minus 70 degrees at 7 Hz while spinning (existing spin) | Bonked (existing) |
| Dizzy | Sitting up dazed, head circles of radius 0.06 at 1.2 Hz, spiral eyes, stars overhead | After a tumble (existing state) |
| Get up | 0.55 s (as today): roll to sitting, push up, head shake plus or minus 20 degrees at 3 Hz, dust off with both paws | After dizzy |
| Cheer | Jump 0.35 m with arms up 150 degrees and happy eyes, twice in 0.8 s | Player collects a golden button within 12 m |
| Wave | Right arm up 140 degrees, waving plus or minus 25 degrees at 2.5 Hz for 1.2 s | Honk within 15 m (60 percent chance) |
| Grumble | Both paws forward 90 degrees shaking plus or minus 12 degrees at 5 Hz, a stomp, cross eyes, 0.9 s | Near miss on the sidewalk (within 2 m above 12 m/s), or bumped by traffic |
| Sit | Legs forward 90 degrees, paws on knees, idle on top | Benches |

### Critters

| Critter | Animations |
|---|---|
| Duck | Paddle a slow ring at 0.4 m/s with a body bob; head dip every 4 to 8 s; scatter with flapping when a car splashes within 10 m |
| Pigeon | Peck (head bob at 2 Hz), hop; take off when a car comes within 10 m (wings at 9 Hz, rising at 45 degrees away at 6 m/s), glide, land back after 10 to 15 s |
| Butterfly | Flutter at 10 Hz on sine paths near flowers; scatter when a car comes within 8 m |

### Town and props

| Animation | Spec |
|---|---|
| Tree sway | Top moves 2 degrees at 0.25 Hz, phase per instance |
| Tree shake when hit | 6 degrees, decaying over 1.2 s, and 4 felt leaves fall |
| Soft walls | Hitting a building pushes the wall in (up to 4 dents in the world at once, radius 1.2 to 2.5 m, depth up to 0.35 m) and it springs back over 1.5 s |
| Ferris wheel | Existing turn |
| Fountain | Ripple scroll on the arcs, droplets |
| Flags, laundry, awning fringes | Vertex wind sway, 0.6 Hz |
| Chimney smoke | One cotton puff every 1.5 s per chimney within 120 m (High and Medium) |
| Clouds | Drift at 2.5 m/s |
| Traffic lights | Existing timing |
| Giant Yarn Ball | Turns once every 40 s |
| Props at rest | Bins and mailboxes wobble 3 degrees when a car passes within 1.5 m |

## 3.11 Camera framing

See `img/framing.svg` for the layout.

| Mode | Distance | Height | Look-at height | Look ahead | Change |
|---|---|---|---|---|---|
| Chase | 9.2, plus 0.045 per m/s (to 45 m/s) | 3.5, plus 0.012 per m/s | 1.5 | 4 | Add turn lead |
| Far | 14.5 | 6.2 | 1.2 | 6 | Add turn lead |
| Bumper | 5.6 | 2.3 | 1.6 | 8 | None |

Field of view: base `clamp(64 - (aspect - 1.6) x 6, 52, 64)` plus up to 9 with speed and 6 with boost (as today).

| Framing rule (chase, going straight) | Value |
|---|---|
| Horizon | 38 to 44 percent down from the top |
| Car height on screen | 17 to 22 percent at rest, 13 to 17 percent at top speed |
| Bottom of the car | 27 to 33 percent up from the bottom edge, clear of the speed readout |
| Car horizontal position | Centered within 3 percent going straight; up to 10 percent off center in hard turns and drifts |
| Turn lead | Camera yaw leads the steering by up to 6 degrees, damped at 4 per second |
| Landing dip | Camera drops 0.25 m on landings above 6 m/s and springs back over 0.3 s |

HUD safe zones (percent of screen, x then y): score panel 0 to 22 by 0 to 16; minimap 79 to 93 by 0 to 32; pause and camera buttons 94 to 100 by 0 to 26; steering pads 0 to 25 by 70 to 100; pedals and honk and drift 80 to 100 by 46 to 96; speed readout 45 to 55 by 88 to 98. The car, golden buttons on the road ahead and the Fuzz alert must never sit under a zone.

Special cameras:

| Camera | Spec |
|---|---|
| Title | A slow orbit (today) becomes four 8 s shots of landmarks with depth blur on High: Spool Tower, Button Square, the River Jump, Fluff Fair |
| Garage | Today's turntable with the off-center view; the car breathes, and shakes itself like a wet dog for 0.4 s when you change its color |
| Race start | Starts low beside the car, swings to the chase position during the 2.5 s countdown |
| Jump | On air time above 0.6 s, distance grows 2 m over 0.4 s, then returns |
| Results | Today's orbit around the car |

## 3.12 Effects style

- Effects are made of the same things as the town: cotton tufts, felt confetti, yarn, thread, buttons and sequins. No realistic smoke, fire or sparks.
- Cotton is floaty: high drag, slow fall, slight sideways sway. Felt pieces flutter and spin. Landings bounce.
- Every effect uses palette colors and is lit by the scene, except sparkles and stars, which glow.
- Counts per effect are in the juice checklist; the total live particles are capped at 600 (High), 400 (Medium), 250 (Low).

## 3.13 Post and grade per tier

| Stage | High | Medium | Low |
|---|---|---|---|
| Antialiasing | MSAA 4x in the composer's HDR target | MSAA 4x on the canvas | MSAA 4x on the canvas |
| Depth tilt-shift blur | Sharp within 8 m of the focus distance (the camera-to-car distance); far blur from focus plus 30 m, full at plus 180 m (4 px at 1080p); near blur closer than 2.5 m | none | none |
| Bloom | Section 3.5 values | none (glow sprites) | none (glow sprites) |
| Tone map and grade | OutputPass, then `plushGrade()` | in the material shader | in the material shader |
| Vignette, grain | 0.28, 0.015 | none | none |

## 3.14 Interface

The felt and stitched interface stays. Display font Luckiest Guy, body font Fredoka, felt swatch backgrounds, dashed stitch borders. This plan only adds juice hooks (score pops, star stitch-ins) listed in 06.

## 3.15 What each tier looks like

| | High | Medium | Low (the charm floor) |
|---|---|---|---|
| Fabric | 512 px layers, detail to 45 m, fuzz shell on the player car | 256 px, detail to 30 m | 256 px, detail to 18 m |
| Shadows | Near map with building stand-ins plus whole-town static map | Near map for moving things and props plus static map | Static map plus blob shadows |
| Light | Baked occlusion, wrap, fuzz rim, cloud shadows, fog | Same | Same without cloud shadows |
| Post | Depth blur, bloom, vignette, grain | none | none |
| Life | 70 townsfolk, 36 traffic, 40 pigeons, 12 butterflies, grass tufts | 50, 28, 24, 8 | 32, 20, 12, 0 |
| Night | Bloom, pools, glows, baked fixture light, siren light, headlight spot | Same without bloom | Same without bloom or spot |

Low must still show: every fabric with seams and fuzz rim, baked occlusion, static shadows, blob shadows, animated townsfolk with faces, car squash and dents, cotton and felt effects, lit windows, light pools and glows, and the grade.

## 3.16 Review rubric and bookmarks

Each shot is scored 1 to 5 on ten items. Milestone 2 passes at an average of 4 with no item under 3 on the slice bookmarks; milestone 5 needs at least 4 on every item.

| # | Item | A 5 looks like |
|---|---|---|
| 1 | Handmade plush up close | You could name every fabric and count stitches |
| 2 | Fabric at distance | No crawling or shimmer in motion |
| 3 | Light quality | Soft occlusion in every corner, soft shadows to the horizon, warm and cool mixing |
| 4 | Car appeal | A toy you want to squeeze, and obviously a car |
| 5 | Townsfolk appeal | Species readable by silhouette; faces cute at 20 m |
| 6 | Town richness | Districts distinct; detail everywhere the eye lands |
| 7 | Night magic | Pools, glows and windows make it cozy and readable |
| 8 | Juice | Every hit, jump and pickup feels soft and satisfying |
| 9 | Clarity | Road, traffic, pickups and Fuzz always readable at speed |
| 10 | Tier consistency | Low is plainly the same game, still charming |

Bookmarks for the shot harness (time of day in brackets):

| ID | Shot |
|---|---|
| B01 | Title orbit over Button Square (day) |
| B02 | Garage turntable, each of the 4 player cars (day) |
| B03 | Chase at rest on a Patchwork Row street (day) |
| B04 | Chase at 30 m/s in a drift (sunset) |
| B05 | Bobbin Heights canyon, looking up the street to the Spool Tower (day) |
| B06 | Cotton Hollow street with houses and trees (day) |
| B07 | Pompom Park pond with ducks (day) |
| B08 | Button Square fountain with a crowd of townsfolk (day) |
| B09 | Townsfolk close-up at 6 m (day) |
| B10 | Townsfolk at 20 m and at 40 m (day) |
| B11 | River Jump, airborne at the top of the arc (sunset) |
| B12 | Bridge crossing (day) |
| B13 | Fuzz chase with sirens (night) |
| B14 | Patchwork Row street with lamps and windows (night) |
| B15 | Fluff Fair with the ferris wheel (night) |
| B16 | Crash frame: dent, stuffing and stars, frozen by the harness (day) |
