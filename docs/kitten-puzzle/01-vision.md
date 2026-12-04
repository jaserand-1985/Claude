# 1. Vision summary

**Working title: Mewnchies.** A relaxing color-sort puzzle where baskets of chubby baby kittens tumble out and eat a gorgeous food picture, block by block, in a 3D miniature diorama that looks good enough to show off.

## The pitch

Each level is a pixel-art food picture (a cupcake, a peach, a gingerbread house) built from rounded, glossy, edible blocks standing on a little serving board inside a cozy miniature room. Below it sit five cushions and a few lanes of woven baskets. Every basket holds kittens of one color, and its number says how many kittens are inside. One kitten eats exactly one block.

Tap a basket and it hops onto a free cushion. Its kittens pour out in a fluffy pile, shake themselves off, and scamper to the picture. They can only nibble blocks of their own color that touch the open air at the edge of the picture. Each kitten wiggles its bottom, pounces, takes three tiny bites out of its block, pops it into crumbs, puffs up round and sleepy, and waddles (or rolls) back home to nap. When everyone is back, the basket poofs away and frees the cushion.

If a basket's kittens can't reach any of their color yet, they wait in their basket, peeking hungrily. Fill every cushion with waiting baskets and the tray jams. That is the whole puzzle: choose the order so the right colors get uncovered at the right time. Clear the picture and every kitten in the level does zoomies across the empty board and falls asleep in a cuddle pile.

## What the player sees and feels

- **A tiny world under glass.** A fixed camera looks down at a tabletop diorama at a gentle angle. Tilt-shift blur melts the background, warm sunlight slants through a window, dust motes drift in the beams. Every level opens with a slow camera glide that shows the picture as a delicious sculpture before settling into the play view.
- **Food you want to touch.** Frosting blocks are glossy and piped, sponge is porous and crumbly, jelly is see-through and wobbles, fruit is glazed, sprinkles are real little sprinkles. When a block is bitten you see the bite marks, when it pops its neighbors jiggle.
- **Kittens that stay cute at three millimeters.** Big heads, huge sparkly eyes, a distinct hat or bow per color, bold soft outlines and exaggerated, bouncy motion keep even the smallest kitten readable. The basket kittens are two to three times bigger and look straight at you.
- **No pressure.** No timer, lives, energy, ads or purchases. A gentle fail with one tiny sad mew and an instant retry. A 2x speed button for people who want it.

## Pillars and what they mean on screen

| # | Pillar | On screen it means |
|---|---|---|
| 1 | Unreasonably adorable | Baby-schema kittens everywhere, round shapes only, kittens react to everything (your finger, crumbs, each other), slow blinks at the camera, cuddle piles. |
| 2 | Satisfying to touch | Every tap squashes and bounces, every bite shows a bite mark and pops with crumbs, numbers tick down, rings fill. Each of these has a named event so sound and haptics can attach later. |
| 3 | A showpiece | Real 3D materials, soft shadows, sunbeams, bloom, tilt-shift, cinematic intro and win camera moves, a picture-perfect win postcard. |
| 4 | A fair, thoughtful puzzle | The rules are visible: you can always see which blocks are open, waiting baskets (amber) look different from ones that will finish (green), a long press shows where a color is. |

## Three original name ideas

1. **Mewnchies** (recommended working title). Kittens plus munchies. Says the core action in one word.
2. **Mewsaic.** Mew plus mosaic. Says "pixel picture" and "kittens".
3. **Pawtisserie.** Paws plus pâtisserie. Says "kittens in a pastry shop", fits the bakery world best.

A quick web search found no game with any of these exact names (December 2026). Before publishing on a store, check the Play Store and a trademark search again.

## What this plan covers

This pass covers **the look and graphics of gameplay only**: what appears on screen, how it is built, how fast it must run and how the engineer checks it. Audio, the level solver and difficulty pipeline are deliberately left for a later plan. Where they touch the visuals, this plan defines the hook. See [README](README.md) for scope, assumptions and questions.
