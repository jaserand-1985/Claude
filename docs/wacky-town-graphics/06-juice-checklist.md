# 6. Visual juice checklist

Juice is the feedback that makes every action feel soft, bouncy and satisfying. Every row is an item to build and tick off. Status: **keep** (exists today), **tune**, **new**. Tier: H, M, L, or "all".

## 6.0 Rules for all rows

1. **Soft, not violent.** Things squash, bounce, puff and wobble. Nothing shatters, burns or bleeds. Townsfolk never tear and never lose stuffing: they puff dust and see stars.
2. **Fast in, slow out.** Impacts land within 1 frame; recoveries ease out over 0.3 to 1.5 s.
3. **One event, one bus.** Every effect is triggered from one event bus (`fx.emit(name, data)`), fed by today's `events` arrays on cars, traffic and townsfolk. Effects never call game logic.
4. **Budgets are hard caps.** When a cap is reached, the oldest instance is recycled, never the newest.
5. **Reduced motion** (new setting) turns off camera shake, hit pause, field-of-view kicks and speed lines, and halves particle counts. Everything else stays.
6. **Distance matters.** Effects more than 80 m away spawn at half count; more than 140 m away, not at all (sounds follow today's distance rules).

## 6.1 Driving

| Event | What you see | Numbers | Tier | Status |
|---|---|---|---|---|
| Parked | Car breathes; the streamer hangs and stirs | Body scale y plus or minus 1.5 percent at 1.1 Hz; streamer sways plus or minus 8 degrees at 0.4 Hz | all | new |
| Throttle from rest | Rear squats, exhaust puffs | Existing pitch spring; 3 puffs per second while throttle over 0.5 and speed under 12 m/s, size 0.2 to 0.35, life 0.7 s, `#e8e4dc` | all (L: 1.5 per s) | tune, new |
| Cornering | Body rolls; antenna, streamer and scoops swing out | Existing roll; accessories lag on the wobble spring (03, section 3.10) | all | keep, new |
| Drift | Cotton tyre smoke and dashed stitch skid marks | Smoke as today; skid segments 0.25 wide, stitch dash pattern, `#2a2d43` at 45 percent, fading over 12 s | all, caps by tier | keep, new |
| High speed | Yarn speed streaks at the screen edges; field of view widens | 6 to 14 streaks above 28 m/s, 2 to 4 m long, opacity 0.25; FOV as today (+9) | H, M | new, keep |
| Boost | Rainbow yarn trails from both taillights; body stretches | 40-segment ribbons lasting 0.6 s; body scale z 1.06 for 0.3 s; FOV +6 (existing) | all (L: one trail) | new |
| Honk | Horn bulb squeezes, car squashes, felt music notes pop out; nearby townsfolk react | Bulb scale 0.6 for 0.12 s; body squash 6 percent; 2 or 3 notes rising 1 m over 0.8 s; wave (60 percent) within 15 m, grumble if you are on the sidewalk | all | new |
| Streamers | Each player car's streamer bends back and flutters with speed | Up to 70 degrees back at top speed; a wave runs to the tail at 2 + 0.15 x speed (m/s) Hz, amplitude 0.04 m | all | new |
| Take-off from a ramp | Wheels droop, camera hangs back | Wheels drop 0.12 m; camera distance +2 m over 0.4 s | all | new |
| Landing | Body squash (existing), wheels squish, cotton dust ring, camera dips | Wheel scale y 0.8 for 0.12 s; 10 puffs in a ring (today 6); camera dips 0.25 m, back in 0.3 s | all | tune, new |
| Big air in Joyride | Short slow motion at the top of the arc with an "AIR!" pop | Air time 1.2 s or more: time scale 0.6 for 0.25 s at the apex; never in races | all | new (cuttable) |
| Splash into the river | Satin splash crown, droplets, "Splash!" | Crown of 10 petals rising 1.5 m and collapsing over 0.6 s; existing droplets and banner | all | tune |
| Driving through the pond | Small splashes from each wheel | 2 droplet puffs per wheel per 0.1 s above 4 m/s | all | tune |
| Respawn after a dunk | Car pops in with a squash and a stuffing puff | Scale from 0.6 to 1.08 to 1 over 0.35 s; existing puff | all | tune |

## 6.2 Collisions and damage

| Event | What you see | Numbers | Tier | Status |
|---|---|---|---|---|
| Any player impact | Hit pause, camera shake (existing) | Simulation freezes 50 ms for impacts over 14, 30 ms for 8 to 14; at most once every 0.4 s; rendering continues | all | new, keep |
| Car body dent | The body pushes in at the hit, overshoots outward, springs back | Depth `clamp(impulse x 0.012, 0.04, 0.22)` m, radius 0.6 to 1.0; overshoot 20 percent outward at 0.25 s; settled by 1.2 s | all | new |
| Big hit | Stuffing tufts burst from the seam nearest the dent | `clamp(impulse / 2, 2, 10)` tufts (existing count), new lumpy shapes, floaty fall | all | tune |
| Very big hit | A loose thread dangles from the dent | Impulse over 18: a 0.5 m, 6-segment thread swinging for 6 s | H, M | new |
| Car against car | Both bodies squash and dent; felt stars burst | Existing squash; 4 to 6 stars over impulse 10 | all | tune, new |
| Car against a building | The wall pushes in and springs back | World dent radius 1.2 to 2.5 m, depth up to 0.35 m, back over 1.5 s; at most 4 at once | all | new |
| Car after a big crash | Three felt stars circle the roof; the antenna or streamer droops, then springs back | 1.5 s after impacts over 14; `fx.star` orbit 0.6 m above the roof, one turn per second | all | new |
| Traffic knocked loose | Spins (existing), dazed stars (existing), steam puffs | 3 grey puffs from the hood | all | keep, new |

## 6.3 Props

| Prop | When hit | Numbers | Tier | Status |
|---|---|---|---|---|
| All props | Launch and tumble (existing), stuffing (existing), felt confetti in the prop's color | Existing counts; confetti replaces chips | all | tune |
| Street lamp | Bulb pops: a bright flash and 6 sparkles; its light pool and glow go out | Flash 0.1 s; pool removed | all | new |
| Hydrant | Satin water ribbon and droplets for 5 s (existing spray, new look) | Ribbon 2.5 m tall, wobbling | all | tune |
| Mailbox | Felt envelopes flutter out | 6 envelopes, gliding and spinning, life 2.5 s | all | new |
| Bin | Felt litter tumbles out | 5 pieces (paper ball, apple core, banana peel) | all | new |
| News box | Newspapers flap out and glide | 4 sheets | all | new |
| Planter, flower | Pompom flowers scatter and bounce | 5 pompoms | all | new |
| Fence, rail | Pickets spin away | Existing | all | keep |
| Cone, barrel | Bounce with a squash | Squash 0.7 on each bounce | all | new |
| Balloon cart | Balloons float up and away, swaying | 8 balloons rising 3 m/s, gone after 8 s | all | new |
| Trees (not breakable) | Shake, felt leaves fall | 6 degrees decaying over 1.2 s; 4 leaves | all | new |
| Props at rest | Wobble when a car passes close | 3 degrees within 1.5 m | H, M | new |

## 6.4 Townsfolk and critters

| Event | What you see | Numbers | Tier | Status |
|---|---|---|---|---|
| Car approaching | Heads turn to follow it | Within 15 m, up to 60 degrees | all | new |
| Car on a collision course | Dive (existing), now with a crouch first and squeezed eyes | 0.25 s crouch | all | tune |
| Bumped | Tumble (existing) with flailing limbs, dust puffs (not stuffing), 4 felt stars | 3 dust puffs `#f4efe6` | all | tune |
| Dizzy | Sitting dazed, spiral eyes, stars orbiting (existing stars) | Head circles at 1.2 Hz | all | tune |
| Getting up | Push up, shake head, dust off | 0.55 s (existing timing) | all | tune |
| Honk nearby | Wave | 60 percent chance within 15 m | all | new |
| Near miss on the sidewalk | Grumble with cross eyes | Within 2 m above 12 m/s | all | new |
| Golden button collected nearby | Cheer and jump | Within 12 m | all | new |
| Fuzz sirens close | Townsfolk cover their ears or run | Within 20 m | all | new |
| Pigeons | Scatter into the air and return | Within 10 m; back after 10 to 15 s | all (L: 12 birds) | new |
| Ducks | Scatter with flapping when splashed | Within 10 m of a splash | all | new |
| Butterflies | Scatter | Within 8 m | H, M | new |

## 6.5 Golden buttons, races and the Fuzz

| Event | What you see | Numbers | Tier | Status |
|---|---|---|---|---|
| Golden button waiting | Spins, bobs, glints, glows; light pool at night | 90 degrees per second; bob 0.15 m at 0.8 Hz; glint sweep every 2 s | all | tune |
| Golden button collected | Pop, 12 gold felt stars, gold thread ring, rising score number | Scale 1 to 1.4 to 0 over 0.18 s; ring 0 to 3 m over 0.3 s; number rises 1.2 m and fades over 0.6 s | all | new |
| Combo up | HUD multiplier bounces | Scale 1.25 back to 1 over 0.25 s | all | new |
| Race countdown | Felt numbers 3, 2, 1 drop onto the road ahead and squash | One per second, squash 0.6 on landing | all | new |
| Checkpoint gate | Felt banner arch with pompom pillars; wobbles and fires confetti when passed; your car hops | 40 confetti; arch spring 0.6 s; hop 0.25 m | all | new |
| Finish | Bigger burst, pillars jiggle, banner flaps; your car hops | 120 confetti; hop 0.25 m | all | new |
| Rival overtakes you | The rival hops and squeezes its horn bulb | Hop 0.25 m; bulb squeeze 0.12 s | all | new |
| Fuzz chase starts | "Uh oh, the Fuzz!" (existing), siren light sweeps the street | Siren pools and the shader siren light at 3 Hz | all | keep, new |
| Fuzz stars in the HUD | Each star stitches in with a needle | 0.4 s per star | all | new |
| Busted | Cruisers squash-bounce; "BUSTED!" felt banner stitches in from the top | Banner 0.6 s | all | new |
| Got away | "Got away!" ribbon and confetti | 60 confetti | all | new |

## 6.6 Town life

| Item | What you see | Numbers | Tier | Status |
|---|---|---|---|---|
| Trees | Sway | 2 degrees at 0.25 Hz | all | new |
| Flags, laundry, awning fringes | Sway in the wind | 0.6 Hz | all | new |
| Chimneys | Cotton smoke puffs rising | One per 1.5 s per chimney within 120 m | H, M | new |
| Fountain | Water arcs, droplets, ripple ring | 4 arcs | all | new |
| Ferris wheel | Turns (existing); bulbs chase at night | | all | keep, new |
| Giant Yarn Ball | Turns | Once every 40 s | all | new |
| Clouds | Drift, with shadows | 2.5 m/s | all (L: no shadows) | new |
| River and pond | Ripples, sun glints, lily pads bob | | all | new |
| Shop signs at night | One letter flickers on 5 percent of signs | | all | new |
| Traffic lights | Existing timing | | all | keep |

## 6.7 Camera

| Item | Numbers | Tier | Status |
|---|---|---|---|
| Turn lead | Up to 6 degrees ahead of the steering | all | new |
| Drift swing | Existing blend toward velocity | all | keep |
| Speed pull-back and FOV | Existing | all | keep |
| Shake | Existing, with reduced motion respected | all | tune |
| Landing dip | 0.25 m, back in 0.3 s | all | new |
| Checkpoint whoosh | FOV +4 pulse for 0.2 s | all | new |
| Race start swing | Low beside the car to chase position during the countdown | all | new |
| Title shots | Four 8 s landmark shots with depth blur | all (blur H only) | new |

## 6.8 Coverage

The shot harness gets an effects page (`?shot=fx`) that triggers every row above on a loop in a quiet street, so each one can be reviewed, timed and counted without playing. Milestone 5 requires every row ticked on it.
