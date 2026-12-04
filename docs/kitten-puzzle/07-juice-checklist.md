# 7. Visual juice checklist

Every piece of visual feedback in the game, in one list. Each row names the trigger, what the player sees, the effects and values that build it, how it differs per tier, the presentation event it emits, and the milestone by which it must be at final quality. Effect recipes are in [05-asset-list.md](05-asset-list.md) §5.3, clip motions in [04-art-bible.md](04-art-bible.md) §4.7.

---

## 7.0 Rules for all rows

- **One event per moment.** Every row emits its `PresentEvent` (06 §6.2) exactly once per occurrence with `pos`, and `color`, `material`, `kitten`, `strength` (0…1) where they apply. Effects subscribe to event names; nothing calls an effect directly. Event names are bus names, separate from asset IDs.
- **Hooks for later.** The future audio and haptics plan subscribes to the same names. Adding sound or vibration must not need any change to visual code. That is the whole audio scope of this plan.
- **Time.** Durations are at 1x. Gameplay effects run on presentation time, so 2x speed, the backlog boost and slow motion apply to them. UI springs and the tap ripple run on real time so the interface never feels sluggish.
- **Caps.** Emotes 16 / 10 / 6 on screen (High / Medium / Low), sparkles 64 / 40 / 24, particles and confetti as 04 §4.12. When a pool is full, the oldest ambient effect dies first, then the oldest gameplay effect. Win and fail effects are never dropped.
- **Busy boards stay calm.** When more than 40 kittens are eating, every chance-based extra (hearts, sneezes, burps, waves) is multiplied by `40 / n`.
- **Never hide the rules.** Effects never cover a slot ring or a front basket's number. Emotes that would overlap one are pushed sideways.
- **Safe for eyes.** Nothing flashes faster than 3 Hz, and no effect changes full-screen brightness by more than 20%.
- **Due** is the milestone by which the row must be at final quality ([09-milestones.md](09-milestones.md)). M1 builds plain versions of the core-loop rows (listed in 09 M1) with placeholder art.

---

## 7.1 Tapping and baskets

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J01 | Finger touches the play view | Soft ring at the finger; basket kittens turn to look at the finger while it is down | `fx.tap_ripple` 0.3 s, 0 → 80 ref px, `#FFF6E0` at 40%; look-at target = finger | all | `input.touch` | M2 |
| J02 | Tap a front basket with a free slot | Basket squashes, hops in an arc onto the lowest free cushion, its shadow shrinks at the top of the arc | Squash (1.12, 0.85) 60 ms; arc 0.32 s, peak 0.6 basket heights, 6° forward tilt; shadow 70% at peak | all | `basket.tap`, then `basket.hop` | M2 |
| J03 | Basket lands on a cushion | Landing squash, the cushion dents, dust puff, the slot ring wakes up | Basket 0.88 squash, spring back (stiffness 300, damping 14); cushion dent 0.06 basket heights for 0.2 s; `fx.dust_puff` ×5; ring fades in 0.15 s | puffs 5 / 4 / 3 | `basket.land` | M2 |
| J04 | Lane advances | Queued baskets slide up one by one; the new front basket grows, brightens and its kittens pop up to peek | Slide 0.25 s ease-out-back, 60 ms stagger; scale 0.8 → 1.0; desaturation 25% → 0; `peek` on 2–3 kittens | all | `lane.advance` | M2 |
| J05 | Tap a front basket, no free slot | Basket shakes "no", its kittens flatten their ears, every slot ring flashes amber once | Shake ±0.06 basket widths at 18 Hz for 0.25 s; ears −30° for 0.4 s; rings `#FFB347` 0 → 0.8 → 0 in 0.3 s | all | `basket.denied` | M2 |
| J06 | Tap a queued basket | That basket wobbles; the lane's front basket does a small hop as a hint | Roll ±6° for 0.3 s; front basket hop 0.15 basket heights | all | `basket.nudge` | M2 |
| J07 | Long press 300 ms on any basket (peek) | A ring grows under the finger while pressing; then the board dims, that color's open blocks pulse, buried ones show desaturated with a soft inner shadow | Press ring 0 → 1 over 0.3 s; board dim to 55% in 0.15 s (composite uniform); open blocks emissive 0.6 ↔ 1.0 at 1.5 Hz in the block color lightened 30%; buried: saturation 40%, inner shadow; release restores in 0.15 s | all | `peek.start`, `peek.end` | M3 |
| J08 | A basket's last kitten is home | Basket does a little hop, then poofs into sparkles and two hearts; the cushion springs back | Hop 0.2 basket heights; scale 1.1 → 0 ease-in-back 0.35 s; `fx.sparkle` ×8, `fx.heart` ×2; ring fades 0.2 s | all | `basket.poof` | M2 |
| J09 | Tap while a full basket is still collecting kittens | That basket finishes at once so the slot frees | Remaining kittens switch to `dash`; any still more than 0.2 s away pop into a sparkle and reappear asleep in the basket; poof at 0.2 s | all | `basket.fastExit` | M2 |
| J10 | No tap for 6 s | A front-basket kitten slow-blinks at the camera; sometimes one waves | `slow_blink`; `peek_wave` one time in three | all | `kitten.slowBlink` | M5 |

## 7.2 Kittens on the move

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J11 | Basket lands with kittens to send | Up to 8 kittens tumble out in a heap, land, and shake themselves off | `tumble_out` 0.45 s, 50 ms stagger, 300–540° spin; `land_shake` 0.3 s; `fx.dust_puff` ×2 per kitten (pool-capped) | all | `kitten.tumble`, `kitten.land` | M2 |
| J12 | First hop away from the slot | Kittens shrink from basket size to board size, reading as running into the distance | Scale lerp 0.35 s ease-in-out | all | none | M2 |
| J13 | Kitten runs to its block | Bouncy gallop with stretch and squash, tail up and wagging | `scamper` 6 H/s | all | `kitten.step` (every landing) | M2 |
| J14 | Trip longer than 8 cells | Faster dash, ears flat back, speed lines | `dash` 9 H/s; `fx.speed_lines` ×3 | lines H, M | `kitten.dash` | M2 |
| J15 | Kitten arrives | Skids to a stop with a tiny puff | `stop_skid` 0.2 s; `fx.dust_puff` ×2 at 60% size | all | `kitten.skid` | M2 |
| J16 | Kitten must wait for its block to open | Sits just behind the eaters, kneading, tail swishing, watching the kitten ahead | `queue_wait` | all | none | M2 |
| J17 | Path through a one-cell gap | Body slims 15% and slows 20% | `squeeze` modifier | all | none | M3 |
| J18 | Tap a kitten (boop) | Startled hop with ears straight up, then a heart | `startle` 0.3 s, `fx.heart` | all | `kitten.boop` | M2 |
| J19 | Boop a sleeping kitten | Stretches, yawns, curls up again, one "zzz" | `idle_stretch` 1.2 s → `curl_sleep`; `fx.zzz` | all | `kitten.boopSleepy` | M3 |
| J20 | Fresh crumbs land near idle or queued kittens | They glance at the crumbs and sniff | Look-at target = nearest crumb within 1.5 cells for 0.6 s; head pitch +10° sniff | H, M | none | M5 |
| J21 | Kittens idle in baskets | Each does something every 4–9 s: groom, knead, stretch | `idle_groom`, `idle_knead`, `idle_stretch`, random with no repeats in a row | all (L at 30 Hz) | none | M5 |
| J22 | Always | Breathing, blinks, ear twitches, tail sway, looking at things | Always-on layers, 04 §4.7 | all | none | M2 |

## 7.3 Eating and blocks

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J23 | Kitten reaches its block | Butt wiggle: front down, hips up, three wiggles, hunting eyes | `butt_wiggle` 0.35 s | all | `kitten.wiggle` | M2 |
| J24 | Pounce | Leap onto the block's open side; the block dips under the landing | `pounce` 0.2 s; block wobble impulse at 50% of its material amplitude | all | `kitten.pounce` | M2 |
| J25 | Each of three nibbles | Head bob, cheeks puff; a bite mark appears on the first and second nibble; crumbs and a sugar puff each time; the block shudders | `nibble` 0.45 s; bite spheres r 0.22 cells (04 §4.4); `fx.crumbs.<kind>` 4–8; `fx.sugar_dust`; wobble impulse 30% | crumbs ×1 / ×0.7 / ×0.5 | `kitten.bite` (`strength` 0.33, 0.67, 1.0) | M2 |
| J26 | Third nibble ends | Block swells, then squashes to nothing; a ring spreads; a burst of crumbs; neighbors jiggle away from it; the crevice and board shading around it fade out | Pop 1.12 in 0.05 s → 0 in 0.12 s; `fx.pop_ring`; `fx.crumbs.<kind>` 10–16; neighbors within 1.5 cells wobble; AO fade 0.25 s | all | `block.pop` | M2 |
| J27 | Pop of special materials | Frosting, cream and ice cream leave a splat; jelly flicks glossy drops; chocolate snaps into shards; candy throws glints; sprinkles scatter as real sprinkles | `fx.frosting_splat`, `fx.jelly_drops`, `fx.choco_shards`, `fx.candy_glints`; sprinkle capsules join the crumbs | per 05 | `block.pop` (with `material`) | M3 |
| J28 | Crumb kind per material | Soft crumbs for sponge, frosting, cream, ice cream; crunchy for cookie, pastry, candy, sprinkles; glossy for jelly, glazed fruit, chocolate, leaf | `fx.crumbs.soft` / `.crunchy` / `.glossy` | per 05 | none | M2 |
| J29 | Each pop | The basket's number pops and counts down | Number scale 1.25 → 1.0 spring (stiffness 500, damping 20) | all | `basket.count` | M2 |
| J30 | After the pop | Happy chew with "^ ^" eyes; sometimes a heart | `chew_happy` 0.3 s; `fx.heart` 35% | all | `kitten.chew` | M2 |
| J31 | Dry food (sponge, cookie, pastry, sprinkles), 12% chance | Sneeze: head back, squint, snap forward, little hop back, crumb cloud | `sneeze` 0.6 s; `fx.crumb_puff` | all | `kitten.sneeze` | M5 |
| J32 | After sprinkles, candy or cookie | White sugar dot on the nose for 3 s | Face shader, heads ≥ 40 px only | all | none | M5 |
| J33 | Kitten has eaten | Puffs up round with sleepy eyes; sometimes a tiny burp bubble | `get_round` 0.35 s; `fx.burp_bubble` 20% | bubble H, M | `kitten.full` | M2 (bubble M5) |
| J34 | Walking home | Waddle with a jiggling belly; trips over 4 cells become a tuck-and-roll | `waddle_full`, `roll_ball` 7 H/s | all | `kitten.roll` (when rolling starts) | M2 |
| J35 | Back at the basket | Hops over the rim, curls up asleep, breathes; "zzz" now and then | `climb_in`, `curl_sleep`; `fx.zzz` every 4–7 s; `fx.zzz_bubbles` | bubbles H, M | `kitten.climbIn`, `kitten.sleep` | M2 |

## 7.4 Slots and waiting

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J36 | A basket lands with every kitten's block already decided | Green ring that fills as its blocks pop; the slot already counts as free | `tray.ring` in `#5FB86B`, fill by angle, each step eased over 0.15 s | all | `slot.finishing` | M2 |
| J37 | A finishing basket's last block pops | Paw-check icon pops onto the full green ring; the number hides | Check icon 0.18 s with 1.2× overshoot | all | `slot.done` | M2 |
| J38 | A basket lands that will be left hungry | Amber ring at once; it fills as the reachable blocks pop, then pulses slowly; the kittens hop back in (or never leave) and peek over the rim at the board with hungry eyes | Ring `#FFB347`, then brightness 0.6 ↔ 1.0 at 0.5 Hz; `wait_hungry` | all | `slot.waiting` | M2 |
| J39 | A waiting basket's color opens up | Kittens perk up with "!"; the ring switches to its new verdict (green or amber) with a small pop; they pour out again | `perk_up` 0.35 s; `fx.exclaim`; ring scale 1.15 → 1.0 in 0.2 s; then J11 | all | `slot.resumed` | M2 |
| J40 | Slot becomes free | Cushion springs back, faint paw print fades in | 0.2 s | all | `slot.free` | M2 |

## 7.5 Jam and fail

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J41 | One free slot left and every other slot waiting | Waiting rings pulse faster, waiting kittens look worried with a sweat drop, the free cushion glows white with slow sparkles | Rings 1.2 Hz; `worried`; `fx.sweat` once per basket; cushion emissive 0.4 + `fx.sparkle` every 0.5 s | all | `jam.warning` | M3 |
| J42 | The warning ends without a jam | Rings calm down; kittens' ears pop back up | 0.3 s | all | `jam.clear` | M3 |
| J43 | Jam (after the screen catches up) | Slots pulse amber twice; camera eases toward the tray; ears droop; one kitten gives a tiny sad mew with a single tear; the picture desaturates 30% and cools slightly | `cam.fail` 1.0 s; `sad_droop`; tear bead in the face shader (heads ≥ 80 px, else `fx.tear`); grade blend 0.6 s | all | `fail.start`, `kitten.sadMew` | M3 |
| J44 | Fail card | Soft card slides up with a big Retry and a small Home | Panel entrance (04 §4.11) | all | `ui.cardIn` | M3 |
| J45 | Retry | The picture rewinds: crumbs fly back and blocks re-form, kittens hop home, baskets hop back to their lanes | 0.6 s; crumb particles run their motion backward; blocks 0 → 1.12 → 1.0 | all | `level.retry` | M3 |

## 7.6 Win

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J46 | Last bite of the level | Slow motion, camera pushes in, extra-large pop | Time 0.35x for 0.8 s; `cam.lastBite`; pop crumbs ×1.3, `fx.sparkle` ×12 | all | `win.lastBite` | M2 |
| J47 | Last block gone | A ring of sparkles sweeps out across the board | `fx.clear_wave` 0.6 s | 40 / 30 / 16 | `win.clearWave` | M2 |
| J48 | Then | A sugar-glass ghost of the whole picture fades in and a glint sweeps across it | `fx.ghost_picture`: 0 → 55% in 0.4 s, glint 0.6 s | all | `win.ghost` | M2 |
| J49 | Then | Every ghost block bursts into confetti in its own color, plus two bursts from the bottom corners | `fx.confetti` (3 per ghost block + corner bursts) | 320 / 180 / 90 | `win.confetti` | M2 |
| J50 | Then | Baskets pop back, kittens pour out and do zoomies across the empty board | `zoomies` 2.0 s, tier kitten cap (02 §2.5) | all | `win.zoomies` | M3 |
| J51 | Then | Kittens gather into a cuddle pile; camera orbits in; starry eyes, slow blinks, hearts and little music notes for purring | `pile_join`, `cuddle_idle`, `victory_wave`; `cam.win` 2.4 s; `fx.heart`, `fx.note` | shells, whiskers, lenses H (M close-up only) | `win.pile` | M3 |
| J52 | Win card | Postcard of the picture slides up; a paw stamp thumps onto it; Next gently breathes | Stamp scale 1.6 → 1.0 in 0.12 s with a 2 dp shake and an ink ring (`fx.pop_ring` in `#D9457E`); Next 1.0 ↔ 1.04 at 0.8 Hz | all | `win.card`, `win.stamp` | M3 |
| J53 | A booster was earned | A gift box on the card: the ribbon unties, the lid pops, the booster icon floats up and flies to the booster bar | `fx.gift_open` (J59) | all | `booster.earned` | M3 |

## 7.7 Boosters

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J54 | Extra Cushion | A plump cushion drops in from above at the right end of the tray; the tray re-spaces; it lands with a fwump, dust and sparkles and wears a star badge | `fx.cushion_drop`: cushion from 6 units up, ease-in 0.35 s, landing squash 0.8 and spring; tray re-space 0.3 s (slots shrink up to 8%); `fx.dust_puff` ×5, `fx.sparkle` ×6; badge pops 0.18 s; `cam.booster` | all | `booster.cushion` | M3 |
| J55 | Feather Wand pressed | Hungry baskets in slots glow; after one is picked, all blocks of its color glow and the buried ones shimmer | Basket emissive 0.5 ↔ 1.0 at 1.2 Hz; blocks as J07 peek; buried shimmer = moving highlight band 1 cell/s | all | `booster.featherArm` | M3 |
| J56 | Feather Wand target picked | A feather toy dangles over the block, the kittens' pupils go huge, one kitten leaps over the picture in a high arc with a sparkle trail and eats it | `prop.featherWand` swings on a spring for 0.6 s; `hunting` faces; `hunt_leap` 0.9 s; `fx.feather_trail`; then J25–J26 | trail 12 / 8 / 4 | `booster.featherLeap` | M3 |
| J57 | Yarn Rewind | The screen tints lavender with drifting horizontal streaks while the last tap plays backward fast | `fx.rewind_tint`: composite tint toward `#CDB6F2` at 25% in 0.2 s, 6 streak sprites drifting right to left at 1.5 screen widths/s; events reversed at 3x, at most 1.6 s; tint out 0.2 s | all | `booster.rewind` | M3 |
| J58 | Booster button with none left | The button shakes, the "0" badge blinks once | Shake ±3 dp 0.25 s | all | `booster.denied` | M3 |
| J59 | Gift box opens (J53) | The full gift-box animation | `fx.gift_open` (DOM and SVG on the win card): box `#FF7FA8`, ribbon `#FFE08A`; bow untie 0.3 s, lid up 0.25 s with 6 SVG sparkles, icon rises 0.5 s, flies to its booster button along a curve 0.4 s, button squashes | all | none | M3 |

## 7.8 Level flow and camera

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J60 | Level opens | Slow camera glide shows the picture as a sculpture with creamy background blur; 2–3 kittens sit on the board edge as the camera passes, then scamper back to their baskets; as it arrives a gentle jiggle ripples through the picture from the far row to the near row | `cam.intro` 1.8 s; live depth of field (H, M); ripple 0.02 s per row at 50% wobble amplitude | live DoF H, M | `level.intro` | M2 |
| J61 | Play view settles | HUD and booster bar slide in; lane baskets pop up one by one and their kittens peek | Baskets 0 → 1 with 1.1× overshoot, 60 ms stagger | all | `level.ready` | M2 |
| J62 | Tap during intro or win | Quick ease to the end pose | 0.2 s | all | `level.skip` | M2 |

## 7.9 Interface

| ID | Trigger | What you see | Effects and values | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J63 | Any button down / up | Squash and lip press, spring back with a small overshoot | (1.06, 0.92) in 70 ms, lip 4 → 1 dp; spring stiffness 420, damping 18 | all | `ui.press`, `ui.release` | M3 |
| J64 | Card or sheet opens | Slides up and settles with a tiny squash | Panel entrance (04 §4.11) | all | `ui.cardIn` | M3 |
| J65 | 2x toggled | Button glows lemon when on; its chevrons spin once | Glow `#FFE08A` 0.2 s; rotation 360° in 0.3 s | all | `ui.speed` | M3 |
| J66 | Pause | Game dims to 60% behind the sheet; on resume a 0.3 s fade back | Composite dim | all | `ui.pause`, `ui.resume` | M3 |
| J67 | Tutorial hint | Ghost paw presses where to tap; the rest dims to 60% | `ui.ghostPaw`, pulse ring 1.0 → 1.4 at 0.8 Hz; spotlight radius 1.4 basket widths, soft edge | all | `tutorial.hint` | M3 |
| J68 | Level cleared, back on the map | The node turns into a cookie with the picture, paw prints walk to the next node, which pops open | Node flip 0.3 s; paw prints 0.12 s apart; next node 0 → 1.1 → 1.0 | all | `map.unlock` | M3 |
| J69 | Postcard added | The postcard flies into the album button, which bounces | Curve 0.5 s; button squash | all | `album.add` | M5 |

## 7.10 Ambient life (per world)

| ID | World | What you see | Effects | Tiers | Event | Due |
|---|---|---|---|---|---|---|
| J70 | Bakery | Sunbeams with drifting flour dust, steam curling from the teacup | `world.bakery.beams`, `fx.motes`, `fx.steam` | beams 5 / 4 / 2, motes 300 / 160 / 60 | none | M2 |
| J71 | Picnic | Leaf shadows drift and sway, butterflies flutter, dandelion seeds float, lemonade glints | Gobo (04 §4.3), `fx.butterflies`, `fx.dandelion`, `fx.sparkle` on the pitcher | butterflies 3 / 2 / 1 | none | M3 |
| J72 | Candy shop | Fairy lights twinkle, candy jars glint, sugar motes glow, a shooting star crosses the window every 20–40 s | `live_` bulbs, `fx.jar_twinkles`, `fx.motes`, `fx.shooting_star` | point lights 4 / 2 / 0 | `ambient.shootingStar` | M3 |

---

## 7.11 Reduced motion

The setting keeps all feedback but removes large movement:

- Camera moves become 0.3 s crossfades; the win orbit becomes a static push-in (04 §4.8). No slow-motion push-in on the last bite.
- Pulsing rings change brightness only (no scale change), at half the rate.
- Tumble-outs drop straight down without spinning; zoomies become a short trot into the pile.
- Confetti falls at 60% speed with no spin; the clear wave and glint sweep run at half speed.
- Speed lines, the rewind streaks and the worried shiver are off.
- Kitten idle life, blinks, bites, crumbs and pops stay: they are the game's feedback, and they are small.

## 7.12 Sandbox coverage

The effects sandbox in the gallery (06 §6.13) has one button per row of this list. A row counts as done when its button plays the final effect at a chosen spot on each tier and the matching shot in the rubric (04 §4.13) passes.
