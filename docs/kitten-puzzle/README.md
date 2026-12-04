# Mewnchies: gameplay look and graphics plan

The plan for an original mobile puzzle game in which baskets of baby kittens eat a pixel-art food picture in a 3D miniature diorama. This pass covers **how gameplay looks on screen and how the graphics are built**. It is written for three readers: the owner (who plays on an Android phone), the engineer (Claude Opus 5.5, working alone from these files), and the asset designer (Claude in later sessions).

**Owner: what to do next**
1. Skim the questions below. Answering is optional; the plan runs on the defaults.
2. Merge the pull request that adds these files, so the engineer can find them.
3. Open [11-kickoff-prompt.md](11-kickoff-prompt.md) and follow its two steps to start milestone 1. You will get a build to install on your phone at the end of every milestone.

---

## Scope of this pass

Following the owner's instruction ("game play look and graphics only"):

- **In:** vision and names, everything the player sees during play, the rules exactly as far as the screen depends on them, the art bible, the asset list with construction recipes, the rendering pipeline with quality tiers and budgets, the juice checklist, risks and cuts, milestones scoped to visual work, the asset schedule, and the kickoff prompt.
- **Out, for a later pass:** the audio bible and sound list, the haptics plan, and the level pipeline (generator, solver, difficulty scoring).
- **Hooks already in place for them:** every visual moment emits a named event that sound and haptics can subscribe to (07); the simulation is pure, deterministic and instant, which is what a solver needs (02 §2.3); levels use a placeholder basket generator until the pipeline exists (02 §2.11). None of the milestones is blocked by the missing parts.

## Assumptions

1. The owner's phone model is unknown. The plan assumes a mid-range Android phone from 2022 or later, similar to whatever runs Dead Tide smoothly today (Dead Tide already uses WebGL2 with HDR and 4× MSAA in this repository). The Medium tier is the main target, and the game picks its tier automatically.
2. Builds reach the owner the same way Dead Tide's do: an APK on the repository's Releases page, built by GitHub Actions on every push.
3. Every asset is made in code or data. No generated images or recordings; the only third-party files are two open-license fonts.
4. Portrait, one-handed, fully offline, no accounts, no ads, no purchases, no timers or lives (from the brief).
5. The game lives in a new `kitten-puzzle/` folder beside Dead Tide. Dead Tide's files and workflow stay untouched.
6. The interface is wordless (icons, numbers and a ghost paw), so there is nothing to translate.
7. The working title is **Mewnchies** until the owner picks otherwise.

## Questions for the owner

The plan proceeds on the default for each. Each answer's effect on the plan is noted.

| # | Question | Default if no answer | What an answer changes |
|---|---|---|---|
| 1 | Which phone do you play on? (Settings → About phone → Model.) | A mid-range phone that runs Dead Tide smoothly | Which tier is tuned first, the budgets (06 §6.9) and the automatic tier table |
| 2 | Is **Mewnchies** a good name? The alternatives are Mewsaic and Pawtisserie (01). | Mewnchies | The logo, app name and APK name (cheap to change until M3) |
| 3 | Each kitten color wears its own little hat, bow or clip, which keeps colors readable at tiny sizes and for color-blind players. Do you like that, or would you rather have plain kittens with colored collars? | Accessories | The silhouette technique (03 §3.1); without accessories, pictures must be smaller so kittens can be bigger |
| 4 | If the code-made kittens are not cute enough at the M2 review, would you consider paying an artist for a hand-made kitten model? | No spending; keep improving the code-made kitten | Risk R1's fallback (08) |
| 5 | Should the audio plan and the level pipeline (with the solver) be written next? | Yes, as the next pass, while M1 is being built | If the level pipeline lands before M1 ends, the solver joins M1 |

## Files

| File | What it holds |
|---|---|
| [01-vision.md](01-vision.md) | One-page vision, pillars on screen, three name ideas |
| [02-gameplay-on-screen.md](02-gameplay-on-screen.md) | Screen layout, controls, the locked rules spec, slot states, win and fail, boosters, wordless tutorial, three worlds, the first 30 levels, picture and lane formats |
| [03-hard-problems.md](03-hard-problems.md) | How kittens stay adorable at 3 mm tall, and how the visuals hold 60 fps |
| [04-art-bible.md](04-art-bible.md) | Palettes, color pipeline, lights per world, food materials, kitten design, animation list, cameras, effects style, post-processing, UI look, tiers, screenshot rubric |
| [05-asset-list.md](05-asset-list.md) | Asset registry and contracts, every asset with its ID, recipe and tier variants, kitten construction recipe, prop toolkit |
| [06-rendering-tech.md](06-rendering-tech.md) | Stack, architecture, folder layout, data formats, frame loop, framing, shading, render pipeline per tier, budgets, platform, how the engineer checks its work |
| [07-juice-checklist.md](07-juice-checklist.md) | Every visual feedback effect with timings, tiers and event names |
| [08-risks-and-cuts.md](08-risks-and-cuts.md) | Visual risks, mitigations, the ordered cut list, what is never cut |
| [09-milestones.md](09-milestones.md) | M1–M5 with scope, acceptance, verification and the owner's review |
| [10-asset-schedule.md](10-asset-schedule.md) | Asset batches A0–A5 mapped to the milestones, and the running order for the owner |
| [11-kickoff-prompt.md](11-kickoff-prompt.md) | The prompt to paste into Claude Opus 5.5 to start M1 |
| [reference/](reference/) | `palette.json` and `palette_check.py`, the color and contrast check behind 04 §4.1 |
| [img/screen-layout.svg](img/screen-layout.svg) | Screen layout diagram |

**Reading order.** Owner: this file, 01, 02 §2.1 and §2.4–2.5, the owner reviews in 09, 10 §10.4, 11. Engineer: this file, 02, 06, 05, 04, 07, 03, 09, 08. Asset designer: this file, 04, 05, 10, 03.

## Decision log

One choice everywhere. The rejected alternatives, one line each:

| Decision | Chosen | Rejected |
|---|---|---|
| Rendering | three.js r186 on WebGL2 (06 §6.1) | WebGPU: not yet on every Android GPU (Samsung Xclipse still pending); Babylon.js: heavier with less low-level control; game engines: poor fit for an engineer working purely in code |
| Shaders | Own GLSL ES 3.00 shaders with tier `#define`s | Patching built-in materials: brittle across releases; TSL node materials: WebGPU-oriented and young |
| Post-processing | Own small chain with cached room layers | EffectComposer and pmndrs postprocessing: generic, heavier depth of field, hard to fit the cached layers |
| Kitten animation | Procedural rig → bone texture → instanced skinning | Vertex animation textures: no blending or look-at; one SkinnedMesh per kitten: one draw call each |
| Kitten model | Built in code from signed-distance shapes (05 §5.4), swappable by contract | Hand-made or licensed model now: costs money, not needed unless the M2 review says so |
| Kitten faces | Drawn per pixel in the shader | Face textures: blur at small sizes and cannot change expression instantly |
| Fur | Fuzz rim everywhere, short shells on close-ups only | Strand fur: far too expensive on a phone |
| Tone mapping | Khronos PBR Neutral | ACES: shifts candy pinks and yellows; AgX: dulls highlights |
| Ambient occlusion | Analytic, from block neighbors | Screen-space AO: 2–3 ms on a phone for less accuracy |
| Translucent food | Opaque with faked translucency | Alpha blending: sorting and overdraw |
| Room | Rendered once per world into cached layers | Live room every frame: spends the budget where the eye isn't |
| Particles | Computed on the GPU from spawn data | CPU particles: CPU time and garbage collection |
| Interface | DOM and CSS; baskets, numbers and tray in 3D | WebGL-drawn UI: more work, worse text |
| Android shell | Capacitor 7.6.x, same toolchain as Dead Tide | Capacitor 9: needs Node 24 and a newer Android Studio, no benefit yet |
| Asset tools | Node and TypeScript; the kitten generator also runs in the gallery | Blender scripts: heavier, slower to iterate, cannot run in the gallery |
| Builds for the owner | APK on the Releases page from M1 on | A web link for mobile Chrome: needs repository settings changes, and the APK arrives just as early |
| APK signing | A committed throwaway debug key, so updates install in place | A new key per build: every update would need an uninstall and lose progress |
| Kitten size | Head width `clamp(0.5 × cell, 32, 48)` ref px, pictures W ≤ 26, H ≤ 36 | Bigger pictures: kittens become unreadable specks |
| One kitten per block | Basket number = kitten count = blocks it eats | Kittens eating several blocks each: the number would stop matching what you see |
| Camera | Fixed per world during play; scripted moves for intro, last bite, win and fail; never shakes | Free or shaking camera: breaks the cached room, readability and comfort |
| Levels before the pipeline exists | Placeholder basket generator (02 §2.11) | Waiting for the solver: would block the visuals for no reason |

## Glossary

| Term | Meaning |
|---|---|
| ref px | Pixels on a 1080-pixel-wide portrait screen; scales with the real screen width |
| H | A kitten's head width, the unit for all kitten proportions |
| B | A basket's rim diameter, the unit for baskets, cushions and the tray |
| Cell, `c` | One picture block's square on the board, `c = min(24 / W, 30 / H)` world units for a W × H picture |
| Slot, cushion | One of the holding places on the tray between the picture and the lanes |
| Waiting | A basket in a slot whose kittens are hungry but cannot reach any block of their color |
| Jam | Every slot full of waiting baskets: the level is lost |
| Tier | Quality level: High (Showpiece), Medium (Balanced), Low (Cozy) |
| Charm floor | Features kept on every tier (04 §4.12) |
| Hero kitten | A kitten seen big: in baskets, push-ins, win and fail moments |
| LOD | Level of detail: simpler meshes for smaller kittens |
| `amp` | The factor that exaggerates motion for tiny kittens (03 §3.1) |
| SimEvent, PresentEvent | What the rules decided, and what the screen shows happening (06 §6.2) |
| Registry, contract, placeholder | How every asset is looked up by ID, the format it must meet, and the stand-in used until the real one exists (05 §5.1) |
| Cached layers | The room rendered once into images, drawn behind and in front of the live play area |
| Tilt-shift | Depth-of-field blur that makes the scene look like a tiny model |
| LUT | A lookup table that applies the color grade in one step |
| p90 | The value 90% of frames are faster than; the main smoothness measure |
