# 9. Milestones (visual scope)

Five milestones in the order the brief asks for. Each lists what gets built, the assets that must be real by then, acceptance criteria the engineer can check, how to verify them, and what the owner looks at on the phone. Every milestone ends with a build the owner can install and play.

The game is silent until the audio plan exists, and the level solver comes from the level-pipeline plan. Neither blocks any milestone here: visuals use the placeholder lanes (02 §2.11) and emit every presentation event the audio plan will need (07).

Rough share of the total work: M1 15%, M2 30%, M3 30%, M4 15%, M5 10%.

---

## 9.0 Applies to every milestone

**Definition of done**
1. `npm run check` (type check) and `npm test` pass.
2. The milestone's shots are rendered with `npm run shots`, and every "must" in `shots/report.md` is answered yes. A "no" is fixed, or listed as a known issue that the owner accepts.
3. The registry gate test passes: every asset ID listed for this milestone in [10-asset-schedule.md](10-asset-schedule.md) §10.3 is real, not a placeholder.
4. GitHub Actions builds `Mewnchies.apk` and publishes it on the release page.
5. Nothing outside `kitten-puzzle/` and `.github/workflows/kitten-android.yml` changes. Dead Tide is untouched.
6. The engineer writes a milestone report in plain language: what is new, a direct link to the APK, the key screenshots, measured performance, known issues, and the owner checklist from this file.

**How the owner installs a build** (the same every time)
1. On your phone, open the link in the engineer's milestone report. It goes to the repository's **Releases** page, to the release called **Mewnchies (branch name)**.
2. Tap **Mewnchies.apk** to download it, then open the downloaded file.
3. The first time, Android asks to allow installing apps from your browser. Allow it, then tap **Install**. Later builds install over the old one and keep your progress.
4. Open **Mewnchies** from your home screen.

**How the owner sends feedback.** Take screenshots (power and volume-down together), and paste them with your notes into the chat with the engineer. Short notes are perfect: "kittens' eyes look too far apart", "the purple ones are hard to see on chocolate".

**The debug panel.** Tap the screen with three fingers at once. The top line shows frames per second (60 is the goal). The panel also has level select, "Perf: swarm" and the Gallery.

---

## M1. Graybox loop

**Goal.** The whole loop plays on the owner's phone with simple shapes, the rules are exactly right, and there is early proof that hundreds of kittens can run.

**Scope**
- Project scaffold `kitten-puzzle/` per 06 §6.3: Vite, TypeScript strict, three.js r186, Vitest, Playwright; scripts `dev`, `build`, `check`, `test`, `shots`, `perf`, `assets:validate`. The asset tools' dependencies (06 §6.1) go into `package.json` now, so the asset designer never has to edit it.
- Early in M1, a small pull request "M1a: scaffold and contracts" (skeleton, `src/assets/contracts/` with the types of 05 §5.2, the registry, `assets:validate`, the Android workflow) so the asset designer can start (10 §10.4).
- Simulation per 02 §2.3, including waiting, resuming, jam warning, jam, win, and the rules of the three boosters (their visuals come in M3). Placeholder lanes per 02 §2.11.
- Presentation: scheduler with the five invariants (06 §6.2), kitten assignment, paths, slot states, lanes, backlog boost, fast exit.
- Asset registry with a placeholder for every ID in 05 and the validation contracts. The debug panel lists placeholders.
- Rendering with placeholders: instanced blocks (rounded boxes, flat colors, one directional light and a hemisphere light), platter, tray with cushions and state rings, lanes with baskets and canvas-text numbers, placeholder kittens on the real pipeline (bone texture, instanced skinning, three LOD buckets, the five placeholder clips).
- Framing solver and its tests (06 §6.6).
- Plain versions of the core-loop juice rows J02–J04, J08, J11, J13, J23–J26, J29, J33–J40: correct motion and timing, no particles yet.
- Plain DOM win and fail cards with Retry.
- Debug panel (06 §6.13) without the post-effect toggles; deterministic mode, fast-forward, the shot harness, `?perf=swarm` and `?perf=idle`.
- Test pictures: the cupcake (02 §2.10) plus generated stress pictures `pic.test-16`, `pic.test-24x26` and `pic.test-26x36` (random 7-color blobs). Real pictures 1–10 arrive from the asset designer during M1 and simply load when present.
- Android: `kitten-android.yml` builds `Mewnchies.apk` into the `kitten-latest-<branch>` prerelease, signed with the committed debug keystore (06 §6.12); portrait lock, full screen, screen kept awake; pause when backgrounded.

**Acceptance**
1. Every rule in 02 §2.3 has at least one test. 1,000 random tap sequences replayed twice produce identical event streams.
2. Scheduler invariants 1–5 hold over 200 random tap sequences × 5 pictures.
3. Framing tests pass on all six screen sizes.
4. On the owner's phone, the cupcake can be won and lost by tapping; slot rings show free, green (finishing) and amber (waiting); numbers count down; no kitten ever walks through a block.
5. `?perf=swarm` with 256 placeholder kittens runs on the owner's phone and its numbers are recorded in the report (early warning for R2 and R3; no pass mark yet). In the cloud, presentation plus animation take ≤ 3 ms per frame at 256 kittens, draw calls stay ≤ 40, and the JS heap grows by less than 2 MB over 60 s after warm-up.
6. The app pauses when backgrounded and resumes where it was.

**How to verify.** `npm test`; `npm run shots -- --ids S02,S05`; `npm run perf -- swarm`; the Actions run is green; install the APK.

**Owner review (about 15 minutes)**
- It will look plain, with simple shapes and flat colors. That is expected.
- Play level 1 a few times. Win once, then lose once on purpose by filling all five cushions with baskets that have nothing to eat.
- Look for: does a tap feel instant? Can you tell stuck baskets (amber ring) from ones that will finish (green ring)? Do the numbers count down as blocks vanish? Did any kitten walk through a block?
- Open the debug panel, tap **Perf: swarm**, wait 20 seconds, and screenshot the numbers.
- Send: your phone model (Settings → About phone), that screenshot, and anything that confused you.

---

## M2. Vertical slice

**Goal.** Level 8 "Pancake Stack" in the Bakery world at final visual quality on High and Medium, with the intro, play and win around it. This is the milestone that decides whether the look works.

**Scope**
- Real kittens: mesh with three LODs, rig and all ten accessories (asset batch A1); face shader with all 13 expressions; outlines; fur shading with shells, eye lenses and whiskers on close-ups; always-on layers and springs; motion scaled by size (`amp`); LOD switching with hysteresis.
- Animation system with blending and events, playing the core-loop clips from A1.
- Food: the shading model, block generator with LODs, crevice AO, board AO grid, bites, pop, wobble and per-block variation, with the four materials of levels 1 and 8: `frosting`, `sponge`, `glazed_fruit`, `cream`.
- Bakery world: diorama, light rig, environment lighting, sunbeams, motes, cached backdrop and foreground with parallax, shadows per tier.
- Post: bloom, live depth of field during the intro, Neutral tone mapping, LUT grade, vignette, grain (High), sharpening.
- Cameras `cam.play`, `cam.intro`, `cam.lastBite`, `cam.win`.
- Particle system, sprite atlas, emotes, and every juice row marked M2 in 07.
- Win sequence through the confetti and a first cuddle pile (finished in M3).
- Gallery pages: kitten turntable, animation viewer, expression sheet, readability sheet, material swatches, palette fidelity, effects sandbox, world viewer, post toggles, tier compare. Reachable on the phone from the debug panel.
- Levels 1 and 8 at final quality; High and Medium tiers (Low can still be rough).

**Acceptance**
1. Shots S01–S08 and S10–S14 on High and Medium: every "must" is yes.
2. G01–G05 rendered. G03 passes all 100 kitten-on-block combinations on High and Medium; G05 shows ΔE ≤ 8 for every color.
3. On the owner's phone at Medium, a full play of level 8 keeps the frame interval p90 ≤ 16.9 ms (shown in the debug panel's session stats).
4. Cloud, Medium, `?perf=swarm`: draw calls ≤ 60, triangles ≤ 350k.
5. Registry gate for M2 passes.
6. The owner has answered the cuteness question below. If the answer is "no", R1's fallback is decided before M3 starts.

**How to verify.** `npm run shots -- --tier high,medium --ids S01,S02,S03,S04,S05,S06,S07,S08,S10,S11,S12,S13,S14`; open each gallery sheet; `npm run perf -- swarm --tier medium`; play level 8 on the phone with the debug panel open.

**Owner review (about 30 minutes; the most important review)**
- Play level 1, then level 8 (debug panel → level select).
- Debug panel → **Gallery → Kitten turntable**. Look at every color. Is this cute enough to be the whole brand? Answer yes, almost, or no, and say what feels off (eyes, head shape, ears, body, colors, hats).
- Does the food look tasty? Which block type looks least tasty?
- Watch a big group of kittens eat. Is it fun to watch, or too busy to follow?
- Watch the win. Does it feel like a reward? Too long or too short?
- Screenshot the debug panel during a big swarm.

---

## M3. Content and menus

**Goal.** The full game as a player would meet it: 30 pictures in three worlds, every effect and screen, tutorial and comfort options.

**Scope**
- All 30 pictures (A2) with placeholder lanes; Fruit Picnic and Moonlight Candy Shop worlds with their dioramas, lights, grades, environments and ambient life; all 12 food materials; color-blind block symbols.
- Boosters on screen (02 §2.6, 07 §7.7), jam warning, fail sequence and retry rewind; the full win with zoomies, cuddle pile, win card and gift box.
- Wordless tutorial (02 §2.7) with ghost paw and spotlight.
- Screens: title with the 3D logo, world map, win and fail cards, pause and settings sheet (graphics tier, color-blind mode, reduced motion, bold kitten outlines, battery saver, reset progress with a two-tap confirm), album.
- Progress and settings saves (06 §6.4); cameras `cam.fail`, `cam.booster`, `cam.title`; reduced-motion versions (07 §7.11); every juice row marked M3.

**Acceptance**
1. Shots S01–S16 on High and Medium: S02, S05, S09 and S12 in every world, the rest in any one world; every "must" is yes.
2. All 30 pictures pass validation (02 §2.10). Each level loads, renders, reaches a win through the debug panel's "win now", and the autopilot plays it to an end (win or jam) with no errors.
3. Every 07 row marked M2 or M3 plays from its effects-sandbox button on all three tiers.
4. Settings and progress survive closing and reopening the app.
5. On the owner's phone at the auto-selected tier, levels 20 and 30 keep p90 ≤ 16.9 ms.
6. Registry gate for M3 passes.

**How to verify.** `npm run shots -- --tier high,medium`; `npm test`; autopilot over levels 1–30 (`?autopilot=1&levels=1-30`); sandbox sweep (`gallery.html?page=fx&sweep=1` fires every row on every tier and saves a contact sheet).

**Owner review (about 40 minutes)**
- Reset progress (Settings), then play levels 1–5 without reading anything here first. Did you understand what to do without words?
- Visit each world: debug panel → level select 11 and 21.
- Use each booster once.
- Lose a level on purpose. Does failing feel gentle?
- Turn on color-blind mode, then reduced motion. Still nice?
- Which world is your favorite, and which feels weakest?

---

## M4. Performance and Android packaging

**Goal.** A steady 60 fps on the owner's phone for long sessions, a charming Low tier, and an app that behaves like a real Android app.

**Scope**
- Low tier complete and checked against the charm floor; automatic tier selection (GPU name plus a 2.5 s `perf.swarm` probe); dynamic resolution; CPU relief; the 60 Hz display mode on high-refresh screens; battery saver.
- Measured budgets per tier (06 §6.9) filled in with real numbers; `?perf=win` and `?perf=soak` scenarios.
- WebGL context-loss recovery, shader warm-up, capability fallbacks, cold-start time, memory caps.
- Android: app icon (adaptive icon rendered from the game: a kitten peeking out of a cupcake on a strawberry background), splash (cream background with the logo), app name "Mewnchies", version numbering, immersive full screen, Android back button (closes a sheet, pauses during play, leaves the app from the title), fully offline (every asset bundled, no internet permission). Store signing is prepared but off until the owner wants a store release.

**Acceptance**
1. On the owner's phone at the auto-selected tier: `?perf=swarm` p90 ≤ 16.9 ms with at most 1% of frames over 25 ms; a 20-minute soak ends with p90 ≤ 16.9 ms over its last 5 minutes and at most one tier drop.
2. Forced Low on the owner's phone: S15 rubric all yes, and `?perf=swarm` p90 ≤ 16.9 ms.
3. Cold start to the title within the budget of the tier the phone runs (06 §6.9: 4 s High, 5 s Medium, 7 s Low).
4. "Lose context" in the debug panel recovers within 1 s, and the next frame matches the golden image of S02.
5. Twenty background-and-resume cycles leave the JS heap within 5 MB of where it started.
6. APK size ≤ 30 MB.

**How to verify.** The perf scenarios on the owner's phone (the owner sends debug-panel screenshots); cloud relative numbers; `npm run shots -- --tier low --ids S15`; Android Studio is not needed.

**Owner review (about 30 minutes)**
- Play for 20 minutes straight. Does the phone get hot? Does the game get choppy?
- Settings → Graphics: try High, Medium and Low. Is Low still cute?
- Lock the phone in the middle of a level, then unlock. Does it pick up where you were?
- Look at the app icon and the splash screen.
- Turn on Battery saver. Still smooth enough to enjoy?

---

## M5. Polish

**Goal.** Every small moment finished, every screenshot approved, ready to show anyone.

**Scope**
- Every juice row marked M5 (idle variety, slow blinks, sneezes, sugar noses, burps, crumb glances, album flights); final art tuning from the owner's notes; golden images for every shot on every tier with visual regression checks.
- Store art rendered by the shot harness: six portrait screenshots (1080 × 1920) and a feature graphic (1024 × 500).
- Accessibility pass: text contrast (reference/palette_check.py), touch target sizes, no flashing above 3 Hz.
- Bug bash: autopilot soak over all 30 levels on all three tiers in the cloud.

**Acceptance**
1. Every row of 07 is done (sandbox and rubric).
2. All shots S01–S16 and G01–G05 approved as golden images on all three tiers; reruns differ by ≤ 0.5% of pixels.
3. Cloud soak over 30 levels × 3 tiers with zero errors.
4. The owner signs off.

**How to verify.** `npm run shots -- --tier high,medium,low --golden`; the soak report; the owner's sign-off message.

**Owner review**
- Reset progress and play from the start as a new player would.
- Show it to someone without explaining it. Do they smile?
- Pick your favorite store screenshots.
