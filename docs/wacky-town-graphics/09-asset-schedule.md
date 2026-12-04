# 9. Asset schedule

Assets are built in six batches, in this order. Effort is in work days for one engineer and adds up to the milestone estimates in 08 (M4 is tuning and fixing, with no new assets).

## 9.1 Batches

### A0: tools and technical assets (M1, 8 days)

| Order | Item | Days | Depends on |
|---|---|---|---|
| 1 | Perf overlay | 0.5 | |
| 2 | Bench drive and its hidden Settings entry | 1.0 | 1 |
| 3 | Shot harness: deterministic scenes, bookmarks, contact sheet, shimmer score, silhouette sheet | 1.5 | |
| 4 | Asset registry with today's assets, asset viewer | 1.0 | |
| 5 | Three tiers, boot tier table, dynamic resolution, frame cap | 1.0 | 1 |
| 6 | Vertex format v2, chunk merge, 16-bit indices, CPU array release | 1.0 | 4 |
| 7 | Subdivision by size, `DualBuilder`, LOD1 chunks | 1.0 | 6 |
| 8 | Instanced trees (today's look) and `prop.signal` | 0.5 | 4 |
| 9 | Props in static buffers with tail updates; sky drawn last; `PCFShadowMap` with a matching filter; shader cost baseline | 0.5 | |

### A1: the vertical slice (M2, 15 days)

| Order | Item | Days | Depends on |
|---|---|---|---|
| 1 | `mat.plush` v2 core: fuzz rim, wrap, roughness from variation, fades; `tex.fabric` with TWEED and BOUCLE in the worker | 1.5 | A0 |
| 2 | Patterns: WINDOWS v2, ROAD v2, PAVERS, EYE, FACE, DECAL; seam PIPED and trim palette; patches | 2.0 | 1 |
| 3 | Bake worker and cache; static shadow map; near map casters; Poisson filter; fog v2; cloud shadows; one grade on every tier | 3.0 | 1 |
| 4 | Patchwork Row: district palette, `bld.shop`, `bld.tower`, `bld.house` upgrades, `det.windowbox`, `det.awning`, `det.laundry`, `det.sign`, `det.signlamp`, rooftop clutter, `lm.yarnball`, `prop.busstop`, `prop.streetsign`, `prop.meter` | 2.5 | 2, 3 |
| 5 | `nat.tree.pom.a`, `.b`, `.c` with sway and shake | 0.5 | 1 |
| 6 | `car.jumper` v2, `car.wheel.player`, `car.hornbulb`, `driver.bunny`, dents, wobble | 2.0 | 1, 8 |
| 7 | Part animation system; `ped.bunny`, `ped.bear`, `ped.cat` v2 with outfits and LOD1; head tracking | 2.5 | 1 |
| 8 | Night: `fx.pool`, `fx.glow`, fixture light, siren light, window modes | 0.5 | 3 |
| 9 | Effects: `fx.stuffing`, `fx.dust`, `fx.confetti`, `fx.skid`, `fx.exhaust`, landing ring, hit pause, wall dents, `fx.blob` | 0.5 | 6, 7 |

Item 7 comes before item 6 in practice, because drivers reuse the townsfolk rig.

### A2: cars (M3, 5 days)

| Order | Item | Days |
|---|---|---|
| 1 | `car.zippy` with `driver.cat` (goggles, trailing scarf) | 1.0 |
| 2 | `car.sundae` with `driver.bear` (paper hat), jiggling scoops | 1.0 |
| 3 | `car.hotdog` with `driver.dog` | 0.75 |
| 4 | `car.fuzz` with FUZZ decals and silhouettes | 0.5 |
| 5 | `car.sedan`, `car.taxi`, `car.van`, `car.bus` upgrades with LOD1 | 0.75 |
| 6 | `car.mini`, `car.pickup` with cargo variants | 0.75 |
| 7 | Rival drivers (random species) and number decals | 0.25 |

### A3: townsfolk and critters (M3, 4 days)

| Order | Item | Days |
|---|---|---|
| 1 | `ped.frog`, `ped.pig` upgrades | 0.75 |
| 2 | `ped.dog`, `ped.duck`, `ped.sheep`, `ped.mouse` | 2.0 |
| 3 | All outfit pieces fitted to every species | 0.25 |
| 4 | Drivers for every species | 0.25 |
| 5 | `critter.duck`, `critter.pigeon`, `critter.butterfly` with their behaviors | 0.75 |

### A4: the rest of the town (M3, 9 days)

| Order | Item | Days |
|---|---|---|
| 1 | Bobbin Heights palette and towers, billboards, `lm.spool` | 1.5 |
| 2 | Cotton Hollow houses, porch lamps, yards | 1.0 |
| 3 | Button Square: `lm.hall` flag and piping, `lm.fountain` water | 1.0 |
| 4 | Civic buildings | 0.5 |
| 5 | Pompom Park: pines, blossom trees, `gnd.pond` with lily pads, `prop.picnic`, `prop.balloons`, `prop.cart` | 1.0 |
| 6 | Satin Bank: `gnd.river` v2 with foam, bridges with piping, `prop.barrel` at the jump | 0.75 |
| 7 | Fluff Fair: `lm.ferris` bulbs and night chase | 0.5 |
| 8 | Quilt Hills, `nat.cloud`, `nat.mountain`, `sky.sun`, `sky.moon` | 0.75 |
| 9 | Prop upgrades: lamp, hydrant, mailbox, bin, news box, bench | 1.0 |
| 10 | Sunset rig, title shots, garage presentation, race start camera, checkpoint gates and banners | 1.0 |

A2, A3 and A4 together are the 18 days of M3.

### A5: polish (M5, 8 days)

| Order | Item | Days |
|---|---|---|
| 1 | Remaining juice rows: prop specials, honk notes, pickup ring, countdown numbers, checkpoint confetti, busted banner, loose threads, boost trails, speed streaks, splash crowns, falling leaves | 4.0 |
| 2 | Camera polish | 1.5 |
| 3 | Reduced motion setting | 0.5 |
| 4 | Final grade per time of day | 1.0 |
| 5 | Effects page coverage and showcase screenshots | 1.0 |

## 9.2 Done means

An asset is done when all of these are true:

1. It is built only through its registry entry.
2. Every LOD is within its vertex budget (asset viewer shows green).
3. It looks right on the turntable under day, sunset and night.
4. Its shadows are correct for its shadow setting, including deforming parts.
5. It has its night look if it has one (lamps, windows, glows, pools).
6. It appears in at least one shot-harness bookmark.
7. Its juice rows are wired to the event bus.
8. It follows the plush rules and the original content rules.

## 9.3 Totals

| Milestone | Days |
|---|---|
| M1 | 8 |
| M2 | 15 |
| M3 | 18 |
| M4 | 7 |
| M5 | 8 |
| **Total** | **56** |
