# 4. Asset list and registry

Every asset is built in code from `PlushBuilder` calls and the plush shader, as today. There are still no image or model files. This file names every asset, says how to build it, and sets its budget at each level of detail (LOD) and tier.

## 4.1 The registry

### Rules

1. Every asset has an ID (`car.jumper`, `ped.bunny`, `nat.tree.pom.a`) and exactly one entry in `js/assets/registry.js` (new).
2. An entry says what kind of asset it is, how to build each LOD, how it is drawn (merged into chunks, or instanced), its vertex budget per LOD, whether it casts shadows into which map, and its shadow stand-in if it has one.
3. Builders are pure: the same ID, seed and options always produce the same geometry. Randomness comes only from the seeded `RNG` passed in.
4. The asset viewer (`dev/assets.html`, new) builds every asset at every LOD, shows it on a turntable under all three light rigs, and prints its vertex count against its budget in green or red. Milestone acceptance requires all green.
5. Nothing outside the registry calls `PlushBuilder` for a reusable asset. Town layout code places assets; it does not build them inline.

### Entry shape

| Field | Meaning |
|---|---|
| `id` | Dotted ID, as in the tables below |
| `kind` | `merged` (built into town chunks), `instanced` (one model, many copies), `actor` (cars, townsfolk, critters) or `fx` |
| `lods` | A list of `{ maxDist, build(b, rng, opts) }`, nearest first |
| `budget` | Maximum vertices per LOD |
| `shadow` | `static` (whole-town map), `near` (near map), `both`, `blob` or `none` |
| `proxy` | Optional `build(b)` for a low-poly shadow stand-in (High near map) |
| `parts` | For actors: the part table (section 4.2) |
| `tiers` | Optional per-tier overrides (counts, draw distances, features) |

### New builder features

| Feature | What it does |
|---|---|
| `b.tube({ path, r, n, style })` | A tube along a polyline, for piping, yarn, thread, laundry lines and antennas |
| `b.part(id)` | Tags every vertex emitted after it with a body part (for actors) |
| `b.weight(w)` | Sets the wobble or wind weight (0 to 1) for following vertices, stored in `aBake.b` |
| `b.detail`, `{ small: true }` | When `detail` is below 1, subdivisions scale down and calls marked small are skipped |
| `DualBuilder` | Forwards each call to an LOD0 and an LOD1 builder at once, so both levels come from one layout pass and the RNG is consumed once |
| Subdivision by size | `seg` becomes metres per quad with a minimum count, so a 20 m wall and a 1 m sign get sensible grids |

## 4.2 Contracts

### Town chunks (`merged`)

Vertex layout v2 (05, section 5.5). One mesh per 120 m chunk per LOD, under 65,536 vertices, 16-bit indices. Material: the plush material with `PLUSH_TIER` defined.

### Instanced models

Same vertex layout as chunks, plus per-instance attributes:

| Attribute | Type | Use |
|---|---|---|
| `instanceMatrix` | 16 floats | Placement (as today) |
| `instanceColor` | 3 floats | Tint (as today) |
| `aInst` | 4 floats | x: phase, y: shake or wind amount, z: state, w: free (per model meaning below) |

### Actors: part animation

Each vertex of a townsperson or critter carries a part ID in `aBake.a` (0 to 15). Each species has a pivot table of 16 entries (`uPivots[16]`, part origin in model space). The vertex shader rotates each vertex about its part's pivot by angles computed from the instance's clip and time.

| Part ID | Townsfolk | Pigeon and duck |
|---|---|---|
| 0 | Body | Body |
| 1 | Head (and everything on it) | Head |
| 2, 3 | Left arm, right arm | Left wing, right wing |
| 4, 5 | Left leg, right leg | Left foot, right foot |
| 6, 7 | Left ear, right ear | |
| 8 | Tail | Tail |
| 9 | Eyes (pattern modes) | Eyes |
| 10 | Scarf ends | |
| 11 to 15 | Outfit pieces that move with the body (overalls, hats follow the head, bags follow the arm) | |

Per-instance actor attributes:

| Attribute | Type | Use |
|---|---|---|
| `aAnim` | 4 floats | clip ID, clip time, walk phase, speed |
| `aLook` | 2 floats | head yaw and pitch offsets (looking at the car) |
| `aLook2` | 2 floats | outfit mask (8 bits as a float), eye mode |
| `instanceColor` and `aTintB` | 3 + 3 floats | shirt tint A and accessory tint B |

Outfit pieces whose bit is off collapse to a point at their pivot in the vertex shader, so they draw nothing.

### Cars

| Rule | Value |
|---|---|
| Draws | Body (instanced, one instance for the player as today) and wheels (one instanced mesh of 4); no driver |
| Dents | Player, rivals and Fuzz: `uDents[4]` (vec4 position and radius, vec4 depth and age); traffic: one dent in `aInst` |
| Wobble | Per-vertex weight in `aBake.b`; per-car spring offset uniform (2 floats); streamer vertices are flagged in `aBake.a` and also bend back and flutter with a speed uniform (03, section 3.10) |
| Lights | Headlight and taillight positions exported by the builder so pools and glows attach to them |

### Shadows

- `static`: drawn once into the whole-town static map. All merged chunks, instanced trees and traffic lights.
- `near`: drawn every frame into the near map. Actors, props and flying debris (Medium and High), plus `proxy` stand-ins and trees on High.
- `blob`: a soft decal under the object. All actors and flying props on Low; cars and townsfolk on every tier.
- Props are never in the static map, because they can be knocked over.

## 4.3 Asset tables

Status: **keep** (as today), **upgrade** (change in place), **new**. Budgets are vertices, LOD0 / LOD1.

### Cars

| ID | Description | Recipe | Budget | Status |
|---|---|---|---|---|
| `car.jumper` | Puddle Jumper: bubble car with a quilted soft-top | Body box 2.1 x 0.85 x 4.2 (r 0.38, puff 0.16, FLEECE, tint); today's cabin raised with the body, CARWIN v2 on every side, quilted top with 4 tufting buttons, piped window frames; antenna tube with pompom (weight 1) and a `car.streamer` ribbon; piping tubes on beltline and arches; daisy decals; horn bulb; lights and bumpers (today's helper, buttons upgraded) | 4,800 + wheels | upgrade |
| `car.zippy` | Zippity: low roadster with stripes | Body box 2.2 x 0.66 x 4.4 with STRIPES top; low canopy set back (today's cabin) with one wraparound CARWIN v2 window and a piped frame; felt wing on two struts (weight 0.6) with a ribbon at each tip; lightning decals | 4,800 + wheels | upgrade |
| `car.sundae` | Sundae Supreme: ice-cream truck | Lower box; today's closed cab with a big CARWIN v2 windshield; dotted box body; side serving window with a striped felt awning (weight 0.3); cone, 3 terry scoops and cherry (weights 0.3, 0.6, 0.9, 1.0); pennant on a short pole beside the cone | 5,600 + wheels | upgrade |
| `car.hotdog` | Hot Dogger: bun and sausage | Today's bun halves and sausage; today's small cabin at the rear, rounded into a dome with CARWIN v2 windows; mustard as a puffy yarn tube zigzag; toothpick flag in the sausage | 4,600 + wheels | upgrade |
| `car.fuzz` | Fuzz Cruiser | Today's police model; FUZZ door decals; blue piping; CARWIN v2 windows | 2,800 / 1,200 | upgrade |
| `car.sedan` | Traffic sedan | Today's model with piping and CARWIN v2 windows | 2,600 / 900 | upgrade |
| `car.taxi` | Taxi | Sedan with checker band (pattern) and atlas roof sign | 2,600 / 900 | upgrade |
| `car.van` | Delivery van | Today's van with a shop-name side patch from the atlas | 2,600 / 900 | upgrade |
| `car.bus` | Town bus | Today's bus with destination sign | 2,600 / 900 | upgrade |
| `car.mini` | Bubble mini, one seat | Body box 1.8 x 0.7 x 3.2 (r 0.34); dome cabin sphere (sy 0.8) with window appliqué all round | 2,000 / 700 | new |
| `car.pickup` | Pickup with cargo | Cab box + bed walls (4 thin boxes); cargo variant: hay bale (burlap box), 3 gift boxes (felt with ribbon tubes), or potted pompom tree | 2,600 / 900 | new |
| `car.wheel.player` | Wheel, radius 0.55 | Cord tyre (cyl, n 16, rr 0.16) + sidewall stitch ring + gold button hubcap with 4 holes, thread cross | 300 | upgrade |
| `car.wheel.traffic` | Wheel, radius 0.46 | Same with grey button, n 12 | 220 | upgrade |
| `car.hornbulb` | Squeeze horn | Vinyl sphere (sy 1.2) on a felt collar cyl | 120 | new |
| `car.streamer` | Felt streamer | Ribbon: strip 0.6 x 0.08 in 8 segments with a pinked tail, weight rising from 0 at the knot to 1 at the tail, streamer flag set; pennant or flag: a 0.45 m triangle in 6 segments on a cord pole | 80 | new |

### Drivers

None (question 2, D22). If a driver is ever needed, build it from the `ped.*` species at 0.85 scale, seated and without legs, at about 1,100 vertices.

### Townsfolk

| ID | Recipe (on top of the shared body: head, body, arms, legs, feet, eyes, muzzle, cheeks) | Budget | Status |
|---|---|---|---|
| `ped.bear` | Two round ears (spheres r 0.14, sz 0.55) | 1,400 / 350 | upgrade |
| `ped.bunny` | Two ears (spheres r 0.095, sy 3.2) with pink inner pieces; boucle tail | 1,400 / 350 | upgrade |
| `ped.cat` | Cone ears; striped tail sphere (sy 3.2) as today; whiskers in the face pattern | 1,400 / 350 | upgrade |
| `ped.frog` | Eye bumps (spheres r 0.14) carrying the eyes; wide mouth in the face pattern | 1,400 / 350 | upgrade |
| `ped.pig` | Snout button (cyl with BUTTON pattern) as today; forward-tipped cone ears; curly tail tube | 1,400 / 350 | upgrade |
| `ped.dog` | Long ear capsules hanging from the head sides (part 6, 7; weight 1); eye patch (felt disc); wagging tail | 1,400 / 350 | new |
| `ped.duck` | Flat bill (box 0.3 x 0.06 x 0.16, r 0.03) in orange felt; tuft of 3 small tubes; flat wing arms; webbed feet (flattened spheres) | 1,400 / 350 | new |
| `ped.sheep` | Dark felt face sphere (sz 0.6) inside 7 boucle head bumps; small side ears; cream eye rings; dark hooves | 1,400 / 350 | new |
| `ped.mouse` | Ears as flattened spheres r 0.22 with pink inner; long thin tail tube (weight 1) | 1,400 / 350 | new |
| `ped.outfit.*` | 8 pieces per species, built into the species mesh (section 3.7) | inside the 1,400 | new |

### Critters

| ID | Recipe | Budget | Status |
|---|---|---|---|
| `critter.duck` | Body sphere (sz 1.4) + head sphere + bill box + tail point; parts body, head, wings | 220 | new |
| `critter.pigeon` | Body sphere (sz 1.5) + head sphere + satin neck ring + two flat wing boxes (parts 2, 3) + feet | 160 | new |
| `critter.butterfly` | Two quads per side with the DOTS pattern; wings are parts 2 and 3 | 16 | new |

### Buildings and building details

| ID | Recipe | Budget | Status |
|---|---|---|---|
| `bld.house` | Today's `buildHousePlot` with subdivision by size, PIPED corners, kick plate, WINDOWS v2, porch lamp, 30 percent window boxes; chimney with smoke emitter | 1,600 / 400 per house | upgrade |
| `bld.shop` | Today's `buildShop` with the same upgrades, double doors and OPEN sign, sign lamp | 2,200 / 500 | upgrade |
| `bld.tower` | Today's `buildTower` with the same upgrades, rooftop clutter, billboard on 15 percent | 2,600 / 600 | upgrade |
| `bld.civic.police`, `.fire`, `.school` | Today's `buildCivic` with upgrades | 3,000 / 700 | upgrade |
| `det.windowbox` | Box 1.2 x 0.3 x 0.3 (cord) + 5 pompoms (terry, flower colors), small | 90 / 0 | new |
| `det.chimney` | Today's brick chimney, plus a smoke emitter point | 40 / 24 | keep |
| `det.ac`, `det.tank`, `det.antenna` | Today's rooftop pieces | as today | keep |
| `det.skylight` | Felt square with window appliqué, small | 24 / 0 | new |
| `det.garden` | 3 to 6 terry pompom bushes, small | 150 / 0 | new |
| `det.billboard` | Two box legs and a board with an atlas ad face | 120 / 40 | new |
| `det.laundry` | Yarn tube line + 4 to 6 felt clothes (quads with weight 1) | 80 / 0 | new |
| `det.awning` | Today's striped awning and pompom fringe at lower segments | 350 / 60 | upgrade |
| `det.sign` | Today's atlas sign box | 60 / 24 | keep |
| `det.porchlamp`, `det.signlamp` | Vinyl lamp on a cord arm; registers a baked fixture light and a glow | 60 / 0 | new |
| `proxy.building` | Rounded box hull per wall box, prism per pitched roof, slab per awning, for the High near map | 24 to 60 per building | new |

### Streets and ground

| ID | Recipe | Status |
|---|---|---|
| `gnd.road` | `flat` strips in TWEED with ROAD v2 markings (felt strips, stitched borders) | upgrade |
| `gnd.junction` | Tweed square; manhole buttons as today | upgrade |
| `gnd.crosswalk` | Appliqué stripes in the ROAD v2 pattern with zigzag stitch | upgrade |
| `gnd.walk` | Slab box per block in district sidewalk felt with PAVERS pattern and PIPED edge | upgrade |
| `gnd.lawn`, `gnd.park` | Terry slabs as today; flower dots in park lawns | keep |
| `gnd.plaza` | Cobble felt as today | keep |
| `gnd.river` | SATIN with WATER v2; felt scallop foam strip along both banks | upgrade |
| `gnd.pond` | SATIN with WATER v2; 14 `nat.lilypad` | upgrade |
| `gnd.bridge` | Today's bridge with piping on the rails | upgrade |
| `gnd.ramp` | Today's striped ramps | keep |
| `gnd.verge` | Outskirts grass as flat panels (no puff) | upgrade |
| `gnd.hedge` | Today's quilted hedges with flower dots | upgrade |
| `gnd.country` | Today's patchwork hills plus tied buttons at patch corners | upgrade |

### Nature

| ID | Recipe | Budget | Status |
|---|---|---|---|
| `nat.tree.pom.a`, `.b`, `.c` | Cord trunk (cyl n 8) with optional knit sweater band; 4, 5 or 7 terry pompoms clustered; optional felt fruit (instance flag) | 900 / 180 | new (replaces merged trees) |
| `nat.tree.pine.a`, `.b` | Trunk + 3 or 4 felt cones with pinked bottom rims (zigzag vertex offset) + yellow pompom | 700 / 140 | new |
| `nat.tree.blossom` | As pom.b with pink and cream pompoms | 900 / 180 | new |
| `nat.tuft` | 3 crossed yarn quads (High only) | 24 | new |
| `nat.lilypad` | Felt disc with a notch and a pink pompom | 60 | new |
| `nat.cloud.a`, `.b`, `.c` | 5 to 7 boucle spheres, flattened bottoms | 400 | new |
| `nat.mountain` | Large felt quads in a ring at 900 m with snowcap pattern | 200 total | new |

Trees are placed by today's layout code, which now records positions instead of building geometry.

### Landmarks

| ID | Recipe | Budget | Status |
|---|---|---|---|
| `lm.hall` | Today's hall and clock tower, with piping and a cloth flag (quad strip, weight 1) | 6,000 / 1,500 | upgrade |
| `lm.fountain` | Today's fountain plus 4 satin arc tubes, a ripple ring and a droplet emitter | 3,000 / 800 | upgrade |
| `lm.ferris` | Today's wheel and gondolas plus 48 vinyl bulbs (emissive at night, chase pattern) | 7,000 / 2,000 | upgrade |
| `lm.watertower` | Today's tower plus lettering (atlas) and a ladder | 2,500 / 700 | upgrade |
| `lm.spool` | Spool Tower: two cord discs (r 14, h 3), knit body (r 10, h 58) with thread-stripe pattern and window gaps, vinyl needle (cone + cyl, 14 m) with a thread loop tube | 5,000 / 1,200 | new |
| `lm.yarnball` | Giant Yarn Ball: knit sphere r 4.5 with 10 crossing strand tubes and two needles; rotates | 2,500 / 600 | new |

### Street props

| ID | Upgrade or recipe | Budget | Status |
|---|---|---|---|
| `prop.lamp` | Pleated fabric shade (cyl with STRIPES as pleats) and a pompom finial; registers a pool and glow | 300 | upgrade |
| `prop.hydrant` | Button caps on the side outlets | 220 | upgrade |
| `prop.mailbox` | A felt letter sticking out of the slot | 180 | upgrade |
| `prop.bin` | Lid wobble weight | 200 | upgrade |
| `prop.news` | Newspapers visible through the window pattern | 140 | upgrade |
| `prop.bench` | Piping on slats | 260 | upgrade |
| `prop.fence`, `prop.rail` | As today | 120 | keep |
| `prop.planter`, `prop.flower` | As today | 180 | keep |
| `prop.cone` | As today | 90 | keep |
| `prop.signal` | Traffic light as an instanced static model: pole, yellow felt box with the SIGNAL pattern drawing all 12 bulbs on its faces (bulbs no longer geometry) | 700 | new (replaces merged lights) |
| `prop.busstop` | Felt shelter: back panel with an atlas poster, roof slab, bench | 400 | new |
| `prop.streetsign` | Cord pole and two felt blades with stitched original street names (atlas) | 120 | new |
| `prop.meter` | Parking meter with a button head | 80 | new |
| `prop.barrel` | Striped felt barrel like the cone | 140 | new |
| `prop.balloons` | Cart with 8 felt balloons on yarn strings; when hit, balloons float up and away | 500 | new |
| `prop.cart` | Ice-cream cart with a striped umbrella | 450 | new |
| `prop.picnic` | Picnic table with gingham top (park) | 220 | new |

Placement: bus stops every second block on Patchwork Row and Bobbin Heights, street signs at every junction corner (one per corner pair), meters along shop frontages, barrels around the River Jump, balloon carts and ice-cream carts on Button Square and in the park, picnic tables in the park.

### Effects

| ID | Recipe | Cap (High / Medium / Low) | Status |
|---|---|---|---|
| `fx.stuffing` | Lumpy cotton tuft: 3 fused fleece spheres with fiber noise | 320 / 220 / 140 | upgrade |
| `fx.dust` | Pale cotton puff for townsfolk impacts (not stuffing) | shares stuffing pool | new |
| `fx.confetti` | Felt pieces: circle, star, pinked square | 220 / 160 / 100 | upgrade (today's chips) |
| `fx.star` | Rounded 5-point felt star, glowing | 80 / 60 / 40 | upgrade |
| `fx.thread` | Verlet line of 6 segments, drawn as a thin tube | 6 / 4 / 0 | new |
| `fx.splash` | Satin crown (ring of 10 petals that rises and collapses) + droplets | 4 crowns | new |
| `fx.smoke`, `fx.exhaust` | Grey cotton puffs | shares stuffing pool | upgrade |
| `fx.skid` | Dashed stitch decal segments 0.25 wide | 300 / 160 / 80 | new |
| `fx.speedline` | Yarn streak quads near the camera | 14 / 8 / 0 | new |
| `fx.trail` | Yarn ribbon, 40 segments, from each taillight | 2 / 2 / 1 | new |
| `fx.ring` | Expanding gold thread torus (pickups) | 4 | new |
| `fx.pool` | Light-pool decal quad | 160 / 110 / 70 | new |
| `fx.glow` | Glow sprite quad | 220 / 150 / 90 | new |
| `fx.blob` | Blob shadow decal | 140 / 110 / 80 | new |
| `fx.note` | Felt music note (honk) | 6 | new |
| `fx.leaf` | Felt leaf (tree shake) | 24 | new |

### Light, sky and materials

| ID | Contents | Status |
|---|---|---|
| `light.day`, `light.sunset`, `light.night` | The rigs in 03, section 3.5 | upgrade |
| `sky.dome` | Today's sky shader plus the shared fog function | upgrade |
| `sky.sun`, `sky.moon` | Felt disc with stitched rays; felt crescent | new |
| `sky.stars` | Today's felt stars | keep |
| `mat.plush` | Plush material v2 (05, section 5.4) | upgrade |
| `tex.fabric` | 12-layer fabric array | upgrade |
| `tex.atlas` | Sign atlas plus new cells: car decals, street names, billboard ads, OPEN, FUZZ, TAXI, LOOP, FLUFFINGTON | upgrade |

## 4.4 Patterns and seams (shader)

| ID | Pattern | Status |
|---|---|---|
| 0 to 18 | NONE, WINDOWS, STRIPES, QUILT, BRICKS, SHINGLES, DOTS, CARWIN, ROAD, COBBLE, SIGN, CHECKER, CLOCK, PATCHWORK, WATER, SIGNAL, LAMP, BUTTON, SIREN | keep the IDs |
| 1 | WINDOWS v2: inset parallax, frame band, sill, curtains, blinds, night modes | upgrade |
| 3 | QUILT: pillows 1.2 m (today 2.2) with tack buttons at crossings | upgrade |
| 5 | SHINGLES v2: scalloped edges | upgrade |
| 7 | CARWIN v2: appliqué window, shine stripes, piped frame | upgrade |
| 8 | ROAD v2: felt markings with stitched borders, zigzag crosswalks | upgrade |
| 14 | WATER v2: two ripple layers and sun glint | upgrade |
| 15 | SIGNAL v2: all bulbs drawn on box faces | upgrade |
| 17 | BUTTON v2: speed blur mode | upgrade |
| 19 | EYE: 5 modes (03, section 3.7) | new |
| 20 | PAVERS: 1.5 m felt tiles | new |
| 21 | FACE: mouth, whiskers, freckles on the muzzle panel | new |
| 22 | DECAL: atlas cell with stitched border (cars, vans, buses) | new |
| SEAM 4 | PIPED: cord band in the trim color | new |

## 4.5 Construction recipes for the hero assets

### Puddle Jumper (`car.jumper`)

1. Body: `box` 2.1 wide, 0.85 tall, 4.2 long, corner radius 0.38, puff 0.16, centered at y 0.95, FLEECE tinted, seams STITCHED.
2. Under-tray: `box` 1.9 x 0.12 x 3.8 in navy felt at y 0.55.
3. Cabin: `box` 1.84 x 0.86 x 2.3 at y 1.79, z -0.25 (today's cabin, raised with the taller body), corner radius 0.39, puff 0.08, FLEECE tinted, CARWIN v2 on the sides, front and back.
4. Soft-top: the cabin's top face in quilted FLEECE (`PAT.QUILT`, 2 x 2 cells) with 4 VINYL tufting buttons of radius 0.05 at the inner cell corners, in the hubcap color.
5. Window frames: `tube` radius 0.025 around each window, cream, as piping.
6. Piping: `tube` radius 0.028 along the beltline at y 1.36 and around each wheel arch (semicircle of radius 0.66), navy or cream by the body rule.
7. Lights and bumpers: today's helper with buttons upgraded (4 holes, thread cross) and radius 0.26.
8. Antenna: `tube` radius 0.035 from the rear corner of the roof at (-0.6, 2.2, -1.1), 1.1 m up, with `weight` rising from 0 to 1; yellow terry pompom radius 0.22 at the tip with weight 1.
9. Decals: two daisy DECAL patches on the doors.
10. Horn bulb on the right front fender, beside the cabin.
11. Wheels: `car.wheel.player` at x plus or minus 1.0, z plus or minus 1.35, axle height 0.55.
12. Streamer: a `car.streamer` ribbon tied 0.15 m below the pompom, colored by the streamer rule (03, section 3.6).

Budget check: body about 3,000, cabin and soft-top 700, piping 500, extras (lights, bumpers, antenna, horn, decals, streamer) 600, total 4,800 before wheels.

### Bunny townsperson (`ped.bunny`)

1. `part(0)`: body sphere r 0.40, sy 1.1, 6 gores at y 0.62, shirt (FLEECE, tint A, pattern per instance), belly patch.
2. `part(4)`, `part(5)`: leg capsules and feet.
3. `part(2)`, `part(3)`: arms and paws, pivots at the shoulders.
4. `part(1)`: head sphere r 0.42, 6 gores, FLEECE `#f4efe6`, seam STITCHED; muzzle oval with FACE pattern; vinyl nose; cheeks.
5. `part(9)`: eyes with EYE pattern.
6. `part(6)`, `part(7)`: ears (spheres r 0.095, sy 3.2, sz 0.6) with pink inner pieces, pivots at the ear roots; `weight` 0.4 at the root to 1 at the tip.
7. `part(8)`: boucle tail.
8. Outfit pieces on parts 11 to 15 with their mask bits.
9. LOD1: body, head, ears, eyes as pattern only, no outfits; 350 vertices.

### House (`bld.house`)

1. Walls: `box` sized by layout (8.5 to 11 by 7.5 to 9.5, 1 or 2 floors of 3 m), corner radius 0.35, puff 0.2, 1.5 m subdivision, WINDOWS v2, seam PIPED with the district trim.
2. Kick plate: the WINDOWS v2 pattern draws the bottom band; no extra geometry.
3. Roof: `roof` with SHINGLES v2, cord ridge roll at 8 sides, gable vent disc.
4. Door, knob (as today), porch lamp (`det.porchlamp`).
5. Chimney (60 percent) with smoke emitter; window boxes on 30 percent of upper windows (small).
6. Yard: today's fence, mailbox and trees (trees become instances).
7. Proxy: one rounded box hull plus a roof prism.

### Pompom tree (`nat.tree.pom.b`)

1. Trunk: `cyl` r 0.38, h 3.6, n 8, CORD `#8a5a3c`, seam CREASE, `weight` 0 at the base to 0.3 at the top.
2. Sweater band (instance flag): `cyl` r 0.42, h 0.8 at mid-trunk, KNIT with STRIPES, two colors from the district palette.
3. Canopy: 5 terry spheres of radius 1.0 to 1.8 clustered within 1.6 m of the crown center, w 9, h 6, `weight` 1.
4. LOD1: one lumpy sphere (w 7, h 5) and the trunk.
5. Shadow: static (whole-town map) on all tiers, near map on High.

### Spool Tower (`lm.spool`)

1. Base disc: `cyl` r 14, h 3, rr 0.8, n 32, CORD `#c98b5e`, piped rim.
2. Body: `cyl` r 10, h 58, n 28, KNIT with a thread-stripe pattern (STRIPES at 0.35 m, `#e84a5f` on `#d6333f`), window gaps as WINDOWS v2 on a thin band every 3.4 m.
3. Top disc as the base.
4. Needle: `cyl` r 0.6 tapering to a cone, 14 m, VINYL `#cfd2dc`; eye slot as a dark pattern; thread loop `tube` r 0.25 in `#e84a5f` through the eye and down the side (weight 0.5).
5. Night: window gaps glow warm; red glow sprite on the needle tip.
6. Proxy: one cylinder hull.

## 4.6 Prop upgrades in brief

- Every breakable prop registers its smash effect (06, section 6.3) and, if it is a light, its pool and glow, which disappear when it is launched.
- Props keep today's collision radii and masses, so the driving feel does not change.
- Standing props live in per-chunk static instance buffers; when launched, a prop moves to the dynamic buffer and back when it is reset (05, section 5.9).
