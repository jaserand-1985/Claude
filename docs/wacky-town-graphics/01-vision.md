# 1. Vision

## The look

Fluffington is a toy town sewn from felt, fleece, corduroy, knit and tweed, and the game shows it the way a macro photograph shows a handmade model on a table: a warm key light, deep soft contact shadows, a cool sky fill, a fuzzy bright rim on every edge, a slightly blurred far distance, and colors a touch richer than life. Everything looks touchable. You can see the nap of felt, the ridges of corduroy, the dimple where a seam pulls the stuffing in, the stitches holding it together, and the piping cord running along the edges. Nothing is hard or glossy except buttons, vinyl lamps and the satin river.

The cars are stuffed toys first and cars second: chunky, rounded, with button wheels, piped seams, closed bubble cabins with felt windows, and a felt streamer that flutters behind them at speed. The townsfolk are plush animals with big heads, button eyes and little outfits, who waddle, wave, grumble and dive out of the way. The town is a quilt of districts, each with its own colors and its own landmark you can steer by.

## What the player sees and feels

- **Day, Patchwork Row.** You pull away from the curb in the Puddle Jumper. The yellow ribbon under its antenna pompom streams back and flutters. Awnings with pompom fringes line the street, and the felt walls have piped corners, curtained windows and a few hand-sewn patches. Townsfolk in scarves and beanies wander the pavement. Far down the street the Spool Tower rises out of a soft blue haze.
- **Sunset, the river jump.** Long warm shadows stretch across the tweed road. You hit the striped ramp, the camera drops back, and the car hangs over the satin river with sun glinting off the ripples. You land with a squash, the wheels squish, and a ring of cotton puffs blows out.
- **Night, a Fuzz chase.** Shop windows glow behind curtains. Street lamps throw warm pools on the road. Red and blue siren light sweeps across walls and townsfolk as the cruisers close in. A hard turn leaves dashed stitch marks on the road.
- **A crash.** You clip a lamp post. The game freezes for a heartbeat, the post spins away trailing stuffing, the lamp pops with a spark, and your car's side dents in, then springs back out with a wobble while three felt stars circle its roof. A loose thread dangles from the dent for a few seconds.

## What changes from today

| Area | Today | After this plan |
|---|---|---|
| Car bodies | Rounded fleece shapes that read a little like plastic; flat window patches | Minky fabric with a velvety rim, piped seams on every body edge, appliqué windows with stitched borders and a felt shine, button headlights with thread crosses, decal patches |
| Drivers | None visible | Still none, by the owner's choice: cabins stay closed, with appliqué windows. Each player car carries a felt streamer that shows speed and turns from behind; cars hop to cheer and see dizzy stars after big crashes |
| Car life | Squash, pitch and roll on springs | Plus idle breathing, wobbling antennas and ice-cream scoops, fluttering streamers, a squeezable horn bulb, dents that spring back, exhaust puffs, stitch skid marks |
| Townsfolk | 5 species of simple dolls, rigid, a body roll while walking | 9 species with chibi proportions, button eyes with highlights, muzzles and cheeks, 8 outfit pieces, and a full set of body-part animations (walk, run, wave, grumble, cheer, dive, tumble, dizzy, get up, sit) |
| Critters | None (the pond ducks are declared in code but never built) | Pond ducks, rooftop pigeons that scatter, park butterflies |
| Buildings | Boxes with large quilting and flat window rectangles | Piped corners, inset windows with curtains and sills, window boxes, patches, kick plates, rooftop clutter, chimney smoke, laundry lines, district color schemes |
| Streets | Corduroy roads, plain felt slabs | Tweed felt roads with sewn-on markings and appliqué crosswalks, felt paving tiles, piped curbs, new street furniture |
| Nature | Single pompom balls on sticks | Clustered pompom canopies, knit-wrapped trunks, pinked felt pines, wind sway, trees that shake when hit |
| Landmarks | Town Hall, fountain, ferris wheel, water tower | All upgraded, plus the Spool Tower downtown; every district has one landmark visible over the roofs |
| Light | One hemisphere fill, one sun, sharp short-range shadows, weak occlusion | Baked sky occlusion everywhere, whole-town sun shadows, soft filtered shadows near the car, wrap lighting, height fog with sun glow, drifting cloud shadows |
| Night | Glowing windows, one headlight beam | Light pools under every lamp and headlight, glow halos, baked porch and sign light on walls, sweeping siren light, curtained windows lit in three colors |
| Effects | White spheres of stuffing, small felt chips | Lumpy cotton tufts that float, pinked felt confetti, loose threads, satin splash crowns, yarn boost trails, felt stars |
| Camera | Chase, far and bumper views | Same views with tuned framing, turn lead, landing dip, hit pause and a cinematic title orbit |
| Speed | 1.5 million triangles a frame on High, same town on Low | 900k at most on High, 550k on Medium, 350k on Low, with dynamic resolution and a 60 fps cap |

## Pillars and what they mean on screen

1. **Touchable.** Every surface reads as a specific fabric at arm's length: you could name it. Test: in the 6 m close-up shot, a viewer can tell felt from fleece from knit from tweed.
2. **Soft light, crisp shapes.** Light and shadow are soft; silhouettes, roads and hazards are crisp. Test: shadows have visible penumbras, but road edges, cars and townsfolk stay sharp at 60 m.
3. **Alive.** Nothing is ever completely still: trees sway, townsfolk blink, streamers flutter, smoke curls, clouds drift. Test: in a 10 s shot with the car parked, at least 8 things move.
4. **Readable at full speed.** The look never costs the game. Test: at top speed, a new player can always see the road ahead, oncoming traffic, golden buttons and the Fuzz.

## What "Unreal 5 graphics" means here

We match what the eye notices in a modern console game, using tricks that fit a phone:

| What you notice | How we get it |
|---|---|
| Light that fills every corner softly | Sky occlusion baked into every vertex and ground texel |
| Shadows everywhere, even far away | A whole-town sun shadow map rendered once per time of day |
| Soft, natural shadow edges | Poisson-filtered shadows and wrap lighting |
| Rich, believable materials | The plush shader: 12 procedural fabrics with sheen, fuzz rim, seams, piping and stitch detail |
| Depth and atmosphere | Height fog that glows toward the sun, depth-based blur on High, cloud shadows |
| Glowing lights at night | Light pools, glow halos, bloom on High |
| Lots of detail | Instancing, two detail levels per chunk, and a lighter vertex format |

What we do not get, candidly: true bounced color light, mirror reflections, film-density geometry, and per-pixel lighting from hundreds of lamps. Each is faked where it matters and skipped where it does not.

## Original content rules

- The handmade fabric direction and open-town driving are genres. Nothing is copied from LittleBigPlanet, Midtown Madness or any other game: no characters, no level layouts, no logos, no menus, no names.
- All names are puns on sewing and fabric (Fluffington, Patchwork Row, the Spool Tower, Zipper Motors). Shop names stay in the existing original list in `fabric.js`.
- Townsfolk are generic plush animals with their own design rules (03-art-bible.md, section 3.7). No resemblance to known toy brands or characters.
- Cars have no faces (decision D22).
