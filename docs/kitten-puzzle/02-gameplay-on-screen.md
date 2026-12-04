# 2. Gameplay on screen

How the game looks and behaves moment to moment, with the exact rules the visuals depend on. Art values (colors, lights, materials) live in [04-art-bible.md](04-art-bible.md); the render architecture lives in [06-rendering-tech.md](06-rendering-tech.md).

**Conventions used in every doc.** Screen sizes are given as **px at a 1080-px-wide portrait screen** ("ref px") and scale linearly with the real screen width. `H` is a kitten's head width, the unit all kitten proportions use. Times are at 1x speed. World units: the board area that holds the picture is at most **24 × 30 units**; one picture cell is `c` units wide (section 9).

---

## 2.1 Screen layout (portrait, one thumb)

![Screen layout](img/screen-layout.svg)

Zones are fractions of the usable screen height (after the status bar and gesture-bar insets). They are fixed for 20:9 and 19.5:9 screens; the framing solver (06 §6.6) squeezes the lanes zone first on shorter screens.

| Zone | Height band | Contents | Notes |
|---|---|---|---|
| HUD | 0.00 – 0.07 | Level pill (left), 2x toggle and pause (right) | DOM overlay, 44 dp round buttons |
| Picture | 0.07 – 0.53 | Serving board with the picture, kittens eating | Board fills 93% of screen width |
| Tray | 0.53 – 0.62 | 5 slot cushions in a row (4–7 supported) | 3D, on a raised shelf in front of the board |
| Lanes | 0.62 – 0.91 | 3 or 4 lanes; front basket + 2 queued baskets visible | 3D; front basket is the tap target |
| Booster bar | 0.91 – 1.00 | 3 round booster buttons with count badges | DOM overlay, 56 dp buttons |

- **18:9 screens** (e.g. 1080 × 2160): lanes show the front basket + 1 queued basket; all other zones keep their size.
- **21:9 screens**: the extra height goes to the picture zone (taller pictures get bigger).
- Everything the thumb taps (front baskets, boosters, 2x) sits in the bottom 47% of the screen, except pause.
- Lanes: 3 lanes when the picture is ≤ 12 cells wide, else 4. A lane column is the full lane-zone height wide-open tap target (min 72 dp wide).

## 2.2 Controls

| Input | Where | Result | Visual feedback (details in [07-juice-checklist.md](07-juice-checklist.md)) |
|---|---|---|---|
| Tap | Front basket of a lane | Basket moves to the lowest free slot | Squash, hop arc to the slot, landing puff |
| Tap | Front basket, no free slot | Nothing | Basket shakes, kittens' ears flatten, all slots flash amber once |
| Tap | A queued (non-front) basket | Nothing | That basket wobbles, the lane's front basket bounces as a hint |
| Long press (300 ms) | Any basket (lane or slot) | **Peek**: shows where that color is | Board dims to 55%; that color's open blocks pulse with a glow, buried ones show desaturated with a soft inner shadow; release restores in 0.15 s |
| Tap | A kitten (board or basket) | **Boop**, no gameplay effect | Kitten startles, then a heart; sleeping kittens stretch and resettle |
| Tap | 2x button | Toggles presentation speed 1x / 2x | Button glows lemon when on; persists per save |
| Tap | Booster button | Starts that booster (section 2.6) | Button squash; booster-specific effect |
| Tap | Anywhere during intro or win | Skips the cinematic | Quick 0.2 s ease to the end pose |

Touch radius for kittens is 24 dp around the kitten. Baskets win over kittens when both are hit.

## 2.3 Rules spec (locked for the visuals)

The simulation is pure TypeScript with no graphics, deterministic and instant. The full solver and difficulty pipeline are planned separately; these rules are what the screen must show.

**Grid.** `W × H` cells, `x` 0…W−1 left to right, `y` 0…H−1 from the far edge (top of screen) to the near edge (next to the tray). A cell is empty or holds one block of one color.

**Walkable cells.** Every empty grid cell, plus a one-cell **margin ring** around the grid (x = −1 or W, or y = −1 or H). The margin is the board's border where kittens walk.

**Outside region `O`.** The walkable cells 4-connected to the margin ring. Holes inside the picture that are sealed off are not in `O` until something opens them.

**Reachable block.** A block with at least one 4-neighbor in `O`.

**Walk distance.** `d(cell)` for cells in `O` is the 4-connected BFS distance from the **entry row** (the margin cells at y = H, the side facing the tray). A reachable block's **bite distance** is `1 + min d(n)` over its 4-neighbors `n` in `O`.

**Baskets and slots.** A basket has a color and a hunger `h` (its kitten count, shown as its number). The tray has `S` slots (default 5) numbered 0…S−1 left to right. Slot `i` maps to grid column `sx(i) = (i + 0.5) / S × W − 0.5`.

**Tap.** Allowed only if a slot is free. The front basket of the tapped lane moves to the **lowest-numbered free slot**, then **Settle** runs.

**Settle.** Repeat rounds until a round makes no bite. In each round, visit slots 0…S−1 in order. For each slot holding a hungry basket of color `k`:
1. Let `R` be the reachable blocks of color `k`. If `R` is empty, skip this slot.
2. Pick the block in `R` with the smallest bite distance; break ties by smallest `|x − sx(i)|`, then largest `y` (nearer the tray), then smallest `x`.
3. Remove it. Emit a `bite` event with a running sequence number `seq`. `h −= 1`.
4. Recompute `O`, reachability and distances. Every block that became reachable because of this bite records `exposedBy = seq`. Blocks reachable at level start have no `exposedBy`.
5. If `h == 0`, the basket is full: emit `basketFull`, and the slot is free from now on.

After Settle, a hungry basket with nothing reachable is **waiting**.

**Win.** The grid has no blocks after Settle.
**Lose (jam).** After Settle: no slot is free, every slot holds a waiting basket, and blocks remain.

Because every basket's hunger equals exactly the blocks of its color across the level, a jam is the only way to get stuck. Losing is always a consequence of tap order, never chance or timing: the outcome depends only on the sequence of lanes tapped.

## 2.4 From rules to screen

The simulation finishes a tap instantly; the screen then plays the resulting events over a few seconds. The presentation layer follows four rules:

1. **Kittens never bite through anything.** A kitten pounces on bite `k` only after (a) the block named in `exposedBy(k)` has visibly popped, and (b) a path of visibly empty cells leads from the kitten to an open side of its block. Until then it waits behind the eaters, kneading impatiently.
2. **One kitten, one bite.** A basket with number 12 holds 12 kittens; each bite event is assigned to the next kitten still in that basket, in `seq` order.
3. **Slots tell the truth immediately.** After Settle, every occupied slot has a verdict, and its ring shows it the moment the basket lands: **green** means every kitten in the basket already has a block, so the slot counts as free for the next tap; **amber** means the basket will be left waiting. The ring's fill shows progress as the bites pop on screen. If a tap sends a new basket to a slot whose green basket is still collecting kittens, the old basket fast-forwards its exit (0.2 s) to make room.
4. **The screen catches up.** If more than 3 s of animation is queued, the presentation speeds up to 1.5x until less than 1.5 s remains (on top of the 2x toggle). Win and fail sequences start only after everything queued has played.

### Slot states

| State | Simulation | Cushion ring | Basket | Kittens |
|---|---|---|---|---|
| Free | No basket | Faint paw print, ring off | none | none |
| Finishing | Basket full (all its bites assigned); the slot counts as free | Green `#5FB86B`, fills as its blocks pop; a paw-check icon pops in when the last one pops | Number ticks down on each pop and hides at 0 | Out eating, then returning to curl up inside |
| Waiting | Still hungry, nothing of its color reachable | Amber `#FFB347`, fills as its current bites pop, then pulses slowly (0.5 Hz) | Number shows the remaining hunger | Eat what they can reach, then peek over the rim at the board with hungry faces |

When a waiting basket's color opens up (`basketResumed`), its kittens perk up with "!", the ring switches to its new verdict with a small pop, and they pour out again.

**Jam warning.** When the simulation sees exactly one free slot (empty or green) and every other slot waiting: waiting rings pulse at 1.2 Hz, waiting kittens get worried faces and a sweat drop, the free cushion glows white with slow sparkles.

### Timeline of one tap (1x)

| t (s) | What happens |
|---|---|
| 0.00 | Basket squashes (60 ms), lifts off |
| 0.06–0.38 | Hop arc to the slot (peak 0.6 basket heights), lands with a squash and dust puff |
| 0.38 | Lane advances: queued baskets slide up with a 60 ms stagger, new front basket grows from 0.8 to 1.0 scale and its kittens pop up to peek |
| 0.50 | Up to 8 kittens tumble out in a pile (50 ms stagger), land, shake off (0.3 s) |
| 0.85+ | Kittens scamper to their blocks at 6 H/s (9 H/s "dash" with speed lines for trips over 8 cells), shrinking from basket scale to board scale during the first hop |
| arrival | Butt wiggle 0.35 s → pounce 0.2 s → three nibbles 0.45 s (bite marks appear) → block pops → happy chew 0.3 s |
| after | Kitten puffs up round (0.35 s), waddles back; trips longer than 4 cells turn into a tuck-and-roll at 7 H/s; climbs in, curls up asleep |
| all back | Basket hops and poofs into sparkles and hearts (0.35 s); slot is free |

A basket of 12 typically resolves in 2.5–4 s at 1x. Kittens after the first 8 leave the basket one by one as their bites become ready (within 1.0 s of being able to pounce), so the board never floods.

**Waiting and resuming.** If a basket's kittens can't reach anything, they hop back in (or never leave), the ring turns amber. When a later bite opens blocks of their color, the simulation emits `basketResumed`; the kittens perk up with a "!" and pour out again.

## 2.5 Win and fail on screen

**Win (about 6 s, skippable after 1.5 s).**
1. Last bite: time slows to 0.35x for 0.8 s, camera pushes 18% toward the last kitten, extra-large pop.
2. A sparkle ring sweeps out from the last block (0.6 s). A sugar-glass ghost of the whole picture fades in (0 to 55% over 0.4 s), a diagonal glint sweeps across it (0.6 s), then every ghost block bursts into confetti in its own color.
3. Every basket of the level pops back onto the tray and lanes in a puff of sparkles, and the kittens pour onto the empty board and do zoomies (2.0 s). Up to the tier's kitten cap take part (256 / 192 / 128, every color represented); any others cheer from their baskets.
4. They gather into a cuddle pile in the board's center. Camera orbits 20° and pushes in to frame the pile with hero-quality kittens. Hearts and slow blinks.
5. The win card slides up: the picture's postcard thumbnail, a paw stamp, Next. No scores.

**Fail (about 3 s).** When the screen has caught up with a jam: slots pulse amber twice; camera eases 30% toward the tray; every waiting kitten's ears droop and one kitten gives a tiny open-mouthed sad mew with a single tear bead; the image desaturates 30% and cools slightly. A soft card slides up with one big Retry button (circular arrow with a paw) and a small Home button. No "fail" text. Retry rewinds the picture: crumbs fly back and blocks re-form in 0.6 s.

## 2.6 Boosters (earned through play)

One booster is earned per 3 levels cleared for the first time, rotating Cushion → Feather → Rewind; at most 3 of each are held. Earning shows a gift box on the win card (ribbon unties, lid pops, icon floats up).

| Booster | Rule | On screen |
|---|---|---|
| **Extra Cushion** | `S += 1` for this attempt; once per attempt | A plump cushion drops from above into a new slot at the right end of the tray; the tray re-spaces in 0.3 s (slots shrink 8% if needed); lands with a fwump, dust puff and sparkles; wears a small star badge |
| **Feather Wand** | Pick a hungry basket in a slot, then any block of its color, even a buried one. That block is eaten as a normal bite by that basket (its `exposedBy` is the booster), then Settle runs | Waiting baskets glow; after picking one, its color's blocks glow and buried ones shimmer. A feather toy dangles over the chosen block; the kittens' pupils go huge; one kitten leaps over the picture in a high arc with a sparkle trail and eats it |
| **Yarn Rewind** | Undo the last tap: restore the simulation state from before it | Soft lavender tint with drifting horizontal streaks; the last tap's events play backward at 3x (blocks re-form from crumbs, kittens run backward into the basket, the basket hops back into its lane), capped at 1.6 s |

## 2.7 Wordless tutorial

No text anywhere. A **ghost paw** (white paw with pink beans, 120 ref px, 50% opacity, soft pulse ring) shows what to do, and a spotlight dims the rest of the screen to 60%.

| Level | Teaches | How |
|---|---|---|
| 1 Cupcake | Tap a basket | Spotlight on lane 1's front basket; ghost paw taps it every 1.2 s until you do. Afterwards the paw reappears on the next useful basket only if you wait 3 s |
| 2 Glazed Donut | Buried blocks and waiting | Paw suggests the dough basket first. Its kittens run out, sniff at the glaze, show a "?", trot back and wait (amber ring). Paw moves to the glaze basket; once the glaze is gone the waiting kittens perk up with "!" and eat |
| 3 Macaron | Jams | When the tray reaches one free slot with the rest waiting, the jam warning plays and the ghost paw hovers over the basket that unblocks it |
| 4 Layer Cake | Peek | Ghost paw does a press-and-hold with a growing ring on a basket; the peek view shows |
| 5 Croissant | 2x speed | The 2x button glows twice |
| First booster earned | Using it | Gift box, then the ghost paw points at the booster button |

## 2.8 The three worlds

Full lighting and dressing values are in [04-art-bible.md §4.3](04-art-bible.md#43-lighting-rigs-per-world).

| World | Mood | Board | Light | Signature effects |
|---|---|---|---|---|
| **Bakery Windowsill** (levels 1–10) | Sunny morning in a pastel bakery | Pale maple pastry board on white marble | Warm sun through a window on the left-back, sheer curtains | Sunbeams with flour dust, steam from a teacup |
| **Fruit Picnic** (11–20) | Bright noon under a tree | Woven straw placemat on a gingham blanket over grass | High sun with moving leaf-dapple shadows | Butterflies, drifting dandelion seeds, sparkling lemonade |
| **Moonlight Candy Shop** (21–30) | Cozy night in a sweet shop | Pastel enamel candy tray with a gold rim on a glass counter | Warm pendant lamp pool, cool moonlight rim from the window | Glowing candy jars, fairy lights, twinkles, a shooting star |

## 2.9 The first 30 levels

Pictures are hand-authored pixel grids (asset IDs `pic.w1-01` …). **Slots** and **feel** are provisional until the level pipeline exists; the picture, size and colors are the art spec. Cell size `c = min(24 / W, 30 / H)` units. Kitten head size on the board follows 03 §3.1.

| # | Picture | Size W×H | Colors (color: material) | Slots | Feel |
|---|---|---|---|---|---|
| 1 | Strawberry Cupcake | 10×10 | strawberry: frosting, cherry: glazed fruit, chocolate: sponge | 5 | Tutorial |
| 2 | Glazed Donut (with hole) | 10×10 | strawberry: sprinkles, apricot: pastry, vanilla: cream | 5 | Tutorial |
| 3 | Macaron | 12×10 | grape: cookie, vanilla: cream, cocoa: chocolate | 5 | Tutorial |
| 4 | Layer Cake Slice | 12×12 | strawberry: frosting, vanilla: cream, chocolate: sponge, cherry: glazed fruit | 5 | Easy |
| 5 | Croissant | 14×10 | apricot: pastry, chocolate: pastry, lemon: glazed fruit, cocoa: chocolate | 5 | Easy |
| 6 | Cinnamon Roll | 14×14 | apricot: pastry, chocolate: sponge, vanilla: frosting, cocoa: chocolate | 5 | Easy |
| 7 | Cherry Pie Slice | 14×14 | apricot: pastry, cherry: jelly, vanilla: cream, chocolate: cookie, cocoa: chocolate | 5 | Medium |
| 8 | Pancake Stack (vertical slice) | 16×16 | apricot: sponge, chocolate: glazed fruit (syrup), lemon: cream (butter), blueberry: glazed fruit, vanilla: cream | 5 | Medium |
| 9 | Blueberry Muffin | 16×16 | apricot: sponge, blueberry: glazed fruit, lemon: cookie, vanilla: cookie, cocoa: chocolate | 5 | Tricky |
| 10 | Birthday Cake | 18×18 | strawberry: frosting, vanilla: cream, chocolate: sponge, cherry: glazed fruit, blueberry: candy, lemon: candy | 6 | Hard |
| 11 | Watermelon Slice | 14×12 | cherry: glazed fruit, matcha: glazed fruit, vanilla: sponge, cocoa: candy | 5 | Easy |
| 12 | Pineapple | 12×18 | lemon: glazed fruit, apricot: cookie, matcha: leaf, chocolate: cookie | 5 | Medium |
| 13 | Banana Bunch | 16×14 | lemon: glazed fruit, matcha: leaf, chocolate: cookie, vanilla: cream | 5 | Medium |
| 14 | Peach | 14×14 | apricot: glazed fruit, strawberry: glazed fruit, matcha: leaf, chocolate: cookie, lemon: glazed fruit | 5 | Medium |
| 15 | Grapes | 14×18 | grape: glazed fruit, blueberry: glazed fruit, matcha: leaf, chocolate: cookie, vanilla: candy | 5 | Tricky |
| 16 | Lemonade Glass | 16×18 | lemon: jelly, vanilla: candy, matcha: leaf, strawberry: candy, blueberry: candy | 5 | Tricky |
| 17 | Fruit Tart | 18×18 | apricot: pastry, vanilla: cream, strawberry: glazed fruit, blueberry: glazed fruit, matcha: glazed fruit, grape: glazed fruit | 5 | Hard |
| 18 | Big Strawberry | 16×16 | cherry: glazed fruit, strawberry: glazed fruit, lemon: candy, matcha: leaf, cocoa: chocolate | 5 | Medium |
| 19 | Fruit Sandwich | 18×16 | vanilla: sponge, apricot: pastry, strawberry: cream, cherry: glazed fruit, matcha: glazed fruit, cocoa: chocolate | 5 | Hard |
| 20 | Picnic Fruit Basket | 22×22 | apricot: cookie, cherry: glazed fruit, lemon: glazed fruit, grape: glazed fruit, matcha: leaf, cocoa: chocolate | 6 | Hard |
| 21 | Swirl Lollipop | 16×16 | strawberry: candy, vanilla: candy, chocolate: cookie, grape: candy | 5 | Medium |
| 22 | Gummy Bear | 14×18 | cherry: jelly, strawberry: jelly, vanilla: candy, cocoa: chocolate | 5 | Medium |
| 23 | Ice Cream Cone | 16×22 | strawberry: ice cream, matcha: ice cream, apricot: cookie, chocolate: cookie, cherry: glazed fruit | 5 | Tricky |
| 24 | Candy Jar | 18×22 | vanilla: candy, blueberry: candy, cherry: candy, lemon: candy, matcha: candy, grape: candy | 5 | Hard |
| 25 | Hot Cocoa | 18×18 | chocolate: chocolate, vanilla: cream, strawberry: cream, blueberry: candy, cocoa: chocolate | 5 | Tricky |
| 26 | Chocolate Bar with a Bite | 20×14 | chocolate: chocolate, cocoa: chocolate, apricot: glazed fruit (caramel), vanilla: cream, lemon: candy | 5 | Tricky |
| 27 | Cotton Candy | 18×22 | strawberry: cream, blueberry: cream, vanilla: cream, grape: cream, chocolate: cookie | 5 | Hard |
| 28 | Jelly Mould | 20×20 | cherry: jelly, apricot: jelly, lemon: jelly, matcha: jelly, blueberry: jelly, vanilla: candy | 6 | Hard |
| 29 | Banana Split | 22×24 | lemon: glazed fruit, strawberry: ice cream, chocolate: ice cream, vanilla: cream, cherry: glazed fruit, blueberry: candy, cocoa: chocolate | 6 | Expert |
| 30 | Gingerbread Candy House | 24×26 | chocolate: cookie, vanilla: frosting, cherry: candy, matcha: candy, lemon: candy, strawberry: candy, cocoa: chocolate | 6 | Expert |

Limits that keep kittens readable (03 §3.1): **W ≤ 26, H ≤ 36, at most 7 colors per picture**, one material per color per picture.

**Picture art rules** (for the asset designer): the subject must read in grayscale at 25% size; outer outline in cocoa where it helps the silhouette; no lone single cells except deliberate details (seeds, sprinkles, candle flames); avoid long borders between the color-blind-confusable pairs lemon/matcha, apricot/matcha and lemon/vanilla (04 §4.1); shading comes from lighting and materials, not from extra colors.

## 2.10 Picture data format

One JSON file per picture in `kitten-puzzle/assets/pictures/<id>.json`. Row 0 is the far edge (top of the screen). `.` is an empty cell.

```json
{
  "id": "w1-01",
  "name": "Strawberry Cupcake",
  "world": "bakery",
  "size": [10, 10],
  "legend": {
    "c": { "color": "cherry",     "material": "glazed_fruit", "detail": "shine" },
    "s": { "color": "strawberry", "material": "frosting" },
    "w": { "color": "chocolate",  "material": "sponge" }
  },
  "rows": [
    ".....c....",
    "....cc....",
    "..ssccss..",
    ".ssssssss.",
    "ssssssssss",
    ".ssssssss.",
    ".wwwwwwww.",
    ".wwwwwwww.",
    "..wwwwww..",
    "..wwwwww.."
  ]
}
```

Validation (unit test): every row has length W, every non-`.` char is in the legend, colors exist in `palette.gameplay`, materials exist in the material registry, at most 7 colors, W ≤ 26, H ≤ 36. Optional per-legend `detail` values: `shine`, `seeds`, `chips`, `swirl`, `fibers`, `none` (04 §4.4).

## 2.11 Placeholder baskets until the level pipeline exists

The real basket queues will come from the level pipeline plan (with a solver that proves every level winnable). Until then, M1–M3 build lanes with this deterministic placeholder so the visuals can be developed. **It does not guarantee a solvable or well-paced level.**

1. For each color with `n` blocks: `k = ceil(n / 10)` baskets, sizes as equal as possible (each 1…12).
2. Give each color a depth: the mean, over its blocks, of the number of block layers between the block and the margin (BFS over all cells, counting blocks crossed). Sort baskets by color depth ascending, then size descending.
3. Deal baskets round-robin into the lanes (3 lanes if W ≤ 12, else 4).

Lane data format, used by both the placeholder and the future pipeline:

```json
{ "picture": "w1-01", "slots": 5, "lanes": [ [ { "color": "strawberry", "count": 10 }, { "color": "cherry", "count": 5 } ], [ ... ] ] }
```
