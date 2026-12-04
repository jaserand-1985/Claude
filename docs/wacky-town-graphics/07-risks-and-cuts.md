# 7. Risks, mitigations and what to cut first

## 7.1 Risks

Likelihood and impact: H high, M medium, L low.

| # | Risk | Likelihood | Impact | Mitigation | Early warning |
|---|---|---|---|---|---|
| R1 | Mid-range phones cannot hold 60 fps even after the geometry diet | M | H | Dynamic resolution, the cut list below, the 30 fps fallback on Low; measure on real phones from milestone 1, not at the end | Bench median over 16.7 ms on the Medium reference after milestone 1 |
| R2 | Phones heat up and slow down. The owner's Galaxy S25 Ultra drops to about half its starting GPU speed after 3 to 4 minutes of heavy load | H | H | 60 fps cap on 90 and 120 Hz screens; the 20-minute long run from milestone 1, with High judged on its last 5 minutes (D23); the resolution controller absorbs slow-downs | Frame time or pixel ratio drifting over the long run |
| R3 | Hitches when a shader compiles mid-drive | M | M | Fixed defines per tier; warm up every variant during loading; at most 30 programs | Hitches over 50 ms in the bench log at first sight of something |
| R4 | The bake is too slow on budget phones | M | M | Worker, so loading stays responsive; cached after the first launch; fallback to today's occlusion map after 2.5 s | Bake time logged per device |
| R5 | The app runs out of memory on 4 GB phones | M | H | Budgets per tier; 16-bit indices; release CPU vertex arrays; Low uses LOD1 sooner | WebView crash or reload on the Low reference |
| R6 | Fabric detail reads as noise on small screens | M | M | Pixel-size fades, distance fades, shimmer score; owner review on the owner's own phone at milestone 2 | Shimmer score above 50 percent of today's |
| R7 | Tiers look like different games | M | M | One grade, static shadows and baked occlusion on every tier; rubric item 10 | Side-by-side tier sheet at each milestone |
| R8 | Townsfolk look creepy instead of cute | L | H | Big heads, button eyes with highlights, rounded shapes, the cuteness rules; owner review of the slice at milestone 2 with two face options | Owner reaction to B09 |
| R9 | Scope creep | H | M | Milestone gates; the cut list; new ideas go to a "later" list in the pull request, not into the current milestone | Milestone running more than 30 percent over its estimate |
| R10 | Precision artefacts from the lighter vertex format | L | M | Panels under 64 m; uniform-scale position decode; a dedicated bookmark at the town edge | Stitch or marking jitter at B12 |
| R11 | GPU driver bugs on some Mali or Adreno phones (large uniform arrays, branching) | M | M | Test on three GPU families; small uniform arrays; no loops with variable bounds in the plush shader | Rendering errors on one reference phone only |
| R12 | Something accidentally resembles a famous game or toy | L | H | The original content rules (01); no faces on cars; original names; owner review | Anyone says "that looks like..." |
| R13 | Players who prefer today's corduroy roads | L | L | Question 3 to the owner; the old road pattern stays selectable in code until milestone 3 | Owner answer |
| R14 | Debugging is hard inside the Android WebView | M | M | Chrome remote debugging over USB in debug builds; the perf overlay and bench drive work in the APK | Bugs that only show on the phone |
| R15 | The owner's flagship hides problems that most phones have | M | M | The S25 Ultra checks High; Medium and Low are held to their draw-call and triangle budgets in the harness, and at each review the owner also plays a minute on Medium | A Medium phone (device farm or anyone's) over budget |

## 7.2 What to cut first

If a tier cannot hold its frame target, or the schedule slips, cut in this order. Each cut lists what it saves.

| Order | Cut | Saves | Tiers affected |
|---|---|---|---|
| 1 | Grass tufts | Up to 36k vertices and their fill | High |
| 2 | Fuzz shell on the player car | One extra car draw with alpha to coverage | High |
| 3 | Speed streaks | Transparent fill near the camera | High, Medium |
| 4 | Chimney smoke and laundry lines | Particles and wind vertices | High, Medium |
| 5 | Butterflies, then pigeons (ducks stay) | Actor draws and CPU | all |
| 6 | Cloud shadows | One texture fetch per pixel | High, Medium |
| 7 | Depth blur | About 1.2 ms | High |
| 8 | Bloom (glow sprites remain) | About 1.0 ms | High |
| 9 | Building stand-ins in the near map (fall back to the Medium approach) | Shadow-pass triangles | High |
| 10 | Window parallax (flat windows remain) | About 10 instructions per wall pixel | all |
| 11 | Townsfolk count, 70 to 50 to 40 | Vertex and CPU time | by tier |
| 12 | Loose threads | CPU verlet and tube updates | High, Medium |
| 13 | Big-air slow motion in Joyride | A feel risk, not a cost | all |

## 7.3 Never cut (the charm floor)

These stay on every tier, whatever happens:

- The plush material with seams, stitches, piping and fuzz rim.
- Baked sky occlusion and the static sun shadows.
- Blob shadows under everything that moves.
- Townsfolk with faces and body-part animation.
- Car squash, dents and streamers on player cars.
- Cotton and felt effects for every impact.
- Lit windows, light pools and glow sprites at night.
- The one grade on every tier.
