# Wacky Town Rampage: cars, townsfolk and town look and graphics plan

This is a plan only. It contains no code. It is written so that an engineer who has never seen the game can upgrade its look, step by step, and know when each step is done.

**The game:** Wacky Town Rampage, the plush open-town driving game in `wacky-town-rampage/` on branch `claude/project-thread-i9qonq` (baseline commit `7131ccb`). It is plain JavaScript modules with three.js r170 inside a Capacitor Android app, landscape, and every model and texture is generated in code at start-up.

**The goal, in the owner's words:** cars, buildings and people with "more like a stuffed animal look", "kind of like LittleBigPlanet, but with Unreal 5 graphics", in a town you tear around "like the old Microsoft Midtown Madness games". We take the genre and the general handmade-fabric direction only. Every name, character, building and piece of art here is original.

**The target in one line:** a handmade plush toy town, lit and shot like a macro photograph, pushed as far as a phone allows.

## Scope of this pass

In scope: the look of the **cars** (player cars, rivals, the Fuzz, traffic), the **animals** (the townsfolk and new critters), the **town** (buildings, streets, nature, landmarks, street props), and the lighting, effects, camera framing and rendering that make them look that way on Android phones.

Out of scope: game rules, modes, controls, sound and the menu screens. They stay as they are, except where an effect or animation needs a hook (listed in [06-juice-checklist.md](06-juice-checklist.md)).

## Assumptions

1. **The baseline is the code as it stands** at `7131ccb`: modes, physics, AI, UI and sound are kept. Visual systems are upgraded in place, module by module.
2. **Android phones are the target**, in landscape, through Capacitor's system WebView with WebGL2. The owner plays on a Galaxy S25 Ultra, which is the main test phone. The browser copy of the game (`tools/make_web.py`, hosted as a claude.ai Artifact) must keep loading and gets a sensible tier, but it is not tuned for.
3. **The stack stays:** three.js r170 `WebGLRenderer`, plain ES modules, no build step, and procedural art. The only binary assets remain the two fonts.
4. **"Unreal 5 graphics" means the look, not the engine.** Candidly, a phone WebView cannot run real-time global illumination or film-density geometry. We get the look (soft light, deep shadows, rich fabric, atmosphere, depth of field) by baking what does not move, faking what is expensive, and spending real-time effort only near the camera.
5. **One engineer builds it**, milestone by milestone, with an owner review at the end of each milestone (plain-language checklists in [08-milestones.md](08-milestones.md)).
6. **The tone stays kid-friendly slapstick:** townsfolk tumble and see stars, props and cars burst stuffing. Animals never tear and never lose stuffing.
7. **Three fixed times of day stay** (day, sunset, night), picked in Settings, as today.

## Questions for the owner

Each answer can change the plan later at little cost.

### Answered on 4 December 2026

1. **Which phone do you play on?** A Galaxy S25 Ultra. It lands on High, so High is the tier tuned hardest, and it is tuned for the phone as it runs after 15 minutes of play, when it has slowed to about half its starting GPU speed, not for the first few minutes ([05, section 5.2](05-rendering-pipeline.md#the-owners-phone-galaxy-s25-ultra), D23).
2. **Should the cars show drivers?** No. Cabins stay closed with felt appliqué windows, as today. Each player car gets a felt streamer that shows speed and turns from behind, and cars hop to cheer and see dizzy stars after big crashes (D22). If a driver is ever shown, it is a plush animal built with the townsfolk builder.

### Still open

Work continues on the recommended answer without waiting.

3. **Can the roads change from corduroy to dark tweed felt with sewn-on lane markings?** Recommended: yes. Corduroy roads shimmer at a distance and read as a rubber mat. Corduroy stays on tyres, bumpers and the bridge deck.
4. **Are these the right four new townsfolk: dog, duck, sheep and mouse?** They join today's bear, bunny, cat, frog and pig. Swap any for an animal you prefer.
5. **Keep three fixed times of day, or add a slow day-to-night cycle in Joyride?** Recommended: keep the three presets now. A cycle can come after milestone 5, because the baked shadows would need refreshing every couple of minutes.

## Where today's game stands (measured)

Measured on 4 December 2026 with the repository's own play-test tool in headless Chromium (software WebGL). The counts are exact; the run says nothing about speed on a phone, which milestone 1 measures on real devices.

| Measure (High graphics, Joyride start) | Today |
|---|---|
| Town static meshes | 99 |
| Town vertices / triangles | 794,516 / 1,141,831 |
| Bytes per vertex | 72 |
| Town vertex and index memory | 70.9 MB |
| Largest chunk | 32,541 vertices |
| Draw calls per frame, including shadow and post passes | 124 (Low: 105) |
| Triangles per frame, including the shadow pass | 1.54 million (Low: 1.36 million) |
| Shader programs | 23 (Low: 8) |
| Props placed / street lamps / trees | 3,270 / 688 / 522 |
| Car body vertices | 2,400 to 2,980 |
| Townsfolk vertices per species | 814 to 974 |
| Largest vertex consumers | houses 319k (roofs alone 187k), trees 129k, traffic lights 66k, awnings and signs 59k, shops 47k, grass verge 42k, towers 38k |

Two findings drive the plan. First, **the town is heavy for what it shows**: flat walls and roofs are finely subdivided, and repeated things (trees, traffic lights) are copied into every chunk instead of instanced. Low graphics builds exactly the same 794,516 vertices as High. Second, **the look is flat for what it costs**: weak ambient occlusion, sharp but small shadows, no shadows past 75 m, and the same plastic-leaning sheen on everything. The plan buys the second with the savings from the first.

## Files

| File | What it holds |
|---|---|
| [01-vision.md](01-vision.md) | The look target, what changes from today for cars, townsfolk and town, and the pillars |
| [02-hard-problems.md](02-hard-problems.md) | The six hard visual problems and how each is solved, with numbers and proof |
| [03-art-bible.md](03-art-bible.md) | Plush rules, palettes, fabric parameters, light rigs, car and animal proportions, animation lists, camera framing, effects, post, tier looks, review rubric |
| [04-asset-list.md](04-asset-list.md) | Asset registry, contracts, and every asset with ID, description, construction recipe and tier variants |
| [05-rendering-pipeline.md](05-rendering-pipeline.md) | Rendering per tier, budgets, vertex format, baking, shadows, night lights, post, auto tier, measuring tools |
| [06-juice-checklist.md](06-juice-checklist.md) | Every bit of feedback: what you see, timings, sizes, tiers |
| [07-risks-and-cuts.md](07-risks-and-cuts.md) | Risks with mitigations, what to cut first, what never to cut |
| [08-milestones.md](08-milestones.md) | Five milestones with acceptance, verification and owner review |
| [09-asset-schedule.md](09-asset-schedule.md) | Asset batches in build order with effort |
| [10-kickoff-prompt.md](10-kickoff-prompt.md) | A ready-to-paste prompt to start milestone 1 |
| [reference/look.json](reference/look.json) | Every palette, light rig, fabric and tier value in one machine-readable file |
| [reference/check_look.mjs](reference/check_look.mjs) | Checks look.json and lists color pairs to avoid |
| [img/framing.svg](img/framing.svg) | Landscape chase-camera framing with HUD safe zones |

`reference/look.json` is the single source of truth for numbers. Where a document and the JSON disagree, the JSON wins and the document gets fixed.

## Decision log

One choice everywhere. Rejected alternatives get one line each.

| # | Decision | Rejected |
|---|---|---|
| D1 | Stay on three.js r170 `WebGLRenderer` (WebGL2) in Capacitor. | Unreal Engine 5: a full rewrite, a much larger app, and its signature lighting does not run on most Android phones. Unity: a full rewrite. three.js `WebGPURenderer`: the plush shader would need a full rewrite in TSL, and WebGPU in Android WebView depends on the device. Upgrading to r187 now: `PCFSoftShadowMap` was removed in r186 and shader patching changed; revisit after milestone 5. |
| D2 | Bake what does not move: sky occlusion per vertex and per ground texel, computed once in a Web Worker and cached; sun shadows of the whole town from one static depth map per time of day. | Real-time GI or screen-space GI: far over budget. GTAO or SSAO: 2 to 4 ms and noisy at phone resolution. UV lightmaps: procedural geometry has no lightmap UVs. |
| D3 | Real-time shadows only near the camera and only for what moves, plus building stand-ins on High. | One big real-time shadow map for everything: today's approach, sharp but short-range and costly. |
| D4 | Soft shadow filter: rotated Poisson disc PCF inside the plush shader. | PCSS: too many taps. Variance shadow maps: light bleeding through thin felt. |
| D5 | MSAA 4x on every tier. | FXAA: blurs stitches. TAA: ghosting with a fast chase camera, and needs motion vectors. |
| D6 | One color grade function, applied after tone mapping on every tier. | 3D LUT textures: more memory, no gain for this palette. Grading on High only: tiers would look like different games. |
| D7 | Khronos PBR Neutral tone mapping (as today). | AgX: washes out toy colors. ACES: shifts saturated reds and yellows. |
| D8 | Depth-based tilt-shift blur on High only. | Bokeh depth of field: cost. Screen-height tilt-shift (today): blurs near buildings that sit high on screen. |
| D9 | Bloom on High; glow sprites on every tier. | Bloom on Medium: extra full-screen passes on mid-range GPUs. |
| D10 | Fuzz comes from a rim term and wrap lighting on every fabric; a real shell of fuzz only on the player car on High. | Shell fur everywhere: fill-rate cost. Fins: geometry cost and popping. |
| D11 | Townsfolk animate on the GPU by body part, one instanced draw per species. | Skinned meshes: a draw call and skeleton per character. Vertex animation textures: memory and tooling. |
| D12 | Outfits are pieces inside each species mesh, switched per instance by a bit mask. | A mesh per outfit: draw calls multiply. |
| D13 | Everything that repeats is instanced (trees, traffic lights, props, critters); unique buildings stay merged per chunk. | Merging trees into chunks (today): memory. |
| D14 | Two levels of detail per chunk, built in the same pass by one builder feeding two outputs. | Runtime mesh simplification: load time. Building impostors: popping and memory. |
| D15 | Night light from light-pool decals, glow sprites, baked lamp light on walls, and one real spotlight. | Many real lights or clustered shading: too costly in three.js WebGL2. Deferred rendering: memory and MSAA conflict. |
| D16 | Roads in charcoal tweed felt with sewn-on markings (pending question 3). | Corduroy roads: moiré and a rubber-mat read. |
| D17 | Water: animated satin with sun glint and sky reflection. | Planar reflections: doubles the draw calls. |
| D18 | Three fixed times of day (pending question 5). | A continuous cycle: needs shadow re-bakes. |
| D19 | Fabric textures stay procedural, generated in a worker and cached. | Shipping PNG or KTX2 textures: app size, and the procedural pipeline already works. |
| D20 | Particles stay instanced meshes with new shapes. | GPU particles by transform feedback: not exposed by three.js r170. |
| D21 | Frame rate capped at 60 on every phone, with dynamic resolution. | Running at 90 or 120 Hz: double the heat for little gain in a chase-camera game. |
| D22 | Cars have no faces and no visible drivers (the owner's answer to question 2); character comes from shape, accessories, felt streamers and motion. | Eyes on cars: too close to well-known film designs. Visible drivers: the owner sees no need, and they cost about 1,200 vertices and a draw call per car. |
| D23 | Tune High on the owner's Galaxy S25 Ultra at its sustained speed (the last 5 minutes of a 20-minute run), with the pixel ratio cap kept at 2.0. | Tuning on the first minutes: the phone halves its GPU speed after 3 to 4 minutes, so the look would not hold. A higher pixel ratio cap for this phone: more heat, so the slowdown comes sooner. A fourth tier for flagships: one more look to maintain for one phone. |

## Glossary

| Term | Meaning |
|---|---|
| Panel | One piece of fabric in a model: a face of a rounded box, a gore of a sphere, a roof slope. The plush shader draws seams at panel edges. |
| Seam, crease, piping | Seam: where two panels meet. Crease: the dimple a seam pulls into the stuffing. Piping: a rolled cord sewn into a seam, in a trim color. |
| Puff | How far a panel bulges out between its seams. |
| Fuzz rim | A soft bright edge on fabric seen at a glancing angle, the main cue that something is fuzzy. |
| Wrap lighting | Letting light wrap slightly past the shadow line, the way it does on soft fabric. |
| Chunk | A 120 m square of town merged into one mesh. |
| LOD0, LOD1 | Level of detail: full detail near the camera, simplified far away. |
| Bake | Work done once at first launch and cached: sky occlusion, lamp light on walls, fabric textures. |
| Static shadow map | One depth picture of the whole town from the sun, rendered once per time of day. |
| Near shadow map | The real-time shadow map that follows the car. |
| Light pool | A decal that brightens the ground under a light, the way real light would. |
| Glow sprite | A soft additive halo around a light source. |
| Tier | Graphics level: High, Medium or Low. |
| Charm floor | What Low must still show so the game never looks cheap. |
| Shot harness | A dev tool that renders fixed camera bookmarks to images for review. |
| Bench drive | A fixed autopilot drive that measures frame times on a real phone. |
