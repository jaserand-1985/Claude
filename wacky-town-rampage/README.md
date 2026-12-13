# Wacky Town Rampage

An open-town driving game set in **Fluffington**, a town where everything is sewn from felt,
knit, corduroy and fleece. Drive plush cars anywhere you like, race rivals through traffic,
smash the street furniture into clouds of stuffing and keep away from the plush cops.

Everything (town, cars, townsfolk, textures, sound and music) is generated in code at start-up;
the only assets are three.js and two open-licence fonts.

## Modes

- **Joyride**: free roam. Smashing things, big air, drifts and bumping traffic score points, with
  a combo multiplier. Find the 20 golden buttons hidden around town. Cause too much chaos and the
  Fuzz come after you: shake them off to score, or get busted and pay a fine.
- **Checkpoint Race**: you against three rivals on three courses. Any route between checkpoints
  is allowed, including the river jump and cutting through the park.
- **Stunt Park** (the second tab of the course list): twenty felt roads high over a play mat, raced the
  same way. The first five are Loop-de-Loom, Bobbin Twister (a spiral round a giant cotton reel, two loops,
  a wall ride), Thimble Thunder (a ski jump past a giant thimble, a big loop, stepping-stone jumps), Button
  Bounce (camel humps, zigzag hairpins, islands on stacks of giant buttons) and Pincushion Peak (a narrow
  ridge, a corkscrew round a giant pincushion). The next five are Zipper Zoom (a zip of little humps that
  lift a fast car off the road, a long sweeper, a loop and a jump), Needle Slalom (four tight banked bends
  between giant sewing needles, a wall ride, a loop and a jump), Rolling Pin Hops (three big humps, a loop
  with a speed pad, and two jumps with an island between), Yo-Yo Drop (a steep plunge past a giant yo-yo, a
  big loop, a banked hairpin and a jump) and Thread Walk (a narrow thread of road, a corkscrew round a giant
  pompom, a loop and two narrow jumps). The last ten are Speed Gate (three gaps that need more speed each time), Double Trouble (a double jump, where a medium speed clears both gaps), Crest Control (two steep climbs over crests, the second taken under control), Twin Gaps (two double jumps back to back, then a loop), Summit Control (a steep climb over a tight crest, then a double jump and a loop), Triple Trouble (three gaps in a row with a narrow speed window), Gate Keeper (three gaps that need 44, 46 and 48 m/s), Summit Drop (a long steep climb over a tight crest, a drop, then a gap), Loop Relay (two loops with a double jump between) and Grand Finale (a crest, a double jump, a controlled crest, a gap and a loop in one run). Each of the fifteen new tracks has its own surroundings (a town, a forest, a desert, a city, space, snow, a beach, a stadium or a canyon, with its own sky by day), and some run through a mountain or a building by a tunnel. Cushion rails line every road, but fly over them in the air (off
  a jump, a crest or a Spring Jump) and you're off the track, and put back at the last checkpoint.
- **Beat the Clock**: the same courses, solo, against a time limit.

## Controls

| | Phone (landscape) | Keyboard | Gamepad |
|---|---|---|---|
| Steer | left / right pads (or tilt the phone, in Settings) | arrows or A / D | left stick |
| Gas / brake + reverse | GAS / BRAKE pedals | up / down or W / S | RT / LT |
| Drift | DRIFT | space | X or RB |
| Honk | HONK | H | Y |
| Camera | CAM | C | |
| Pause | II | Esc or P | Start |

## Running it

Serve `www/` with any static web server and open `index.html`, for example
`cd www && python3 -m http.server 8791`. Useful URL options: `?q=high|medium|low` forces a graphics level,
`?play=joyride|race|clock&course=0..2&car=jumper|zippy|sundae|hotdog` jumps straight in.

Graphics levels and measuring (`js/tiers.js`, `js/perf.js`, `js/bench.js`):

- Auto picks High, Medium or Low from the GPU's name (with the device's memory as a tie-break). If a level can't keep
  up even at its lowest pixel ratio, Auto steps down once and remembers that for the build.
- Frames are drawn at most 60 times a second (90 and 120 Hz screens included), and the pixel ratio moves within the
  level's range to keep frames on time. `?fps=30|0` changes the cap (0 = off); `?dyn=0|1` turns the pixel ratio
  controller off or on. Automated browsers (`tools/play.js`, `tools/shot.js`) get High and no controller unless asked.
- `?perf=1` shows the perf overlay: frame times, draw calls, triangles, pixel ratio, level.
- `?bench=1` runs the bench drive (60 s by day, 60 s by night, on autopilot) and shows a result card;
  `?bench=long` runs 20 minutes in 5-minute windows; `&benchsec=N` shortens each window for tests. In the app,
  tap the version label in Settings five times for the bench card. Results are also logged as `LOG bench {...}`.
- `node tools/shots.js OUT [--tiers high,medium,low] [--ids B03,B08]` takes deterministic screenshots of the
  bookmark scenes (seeded randomness, fixed time steps) with draw call and triangle counts, and
  `python3 tools/shotdiff.py BEFORE AFTER report.html` reports the color difference of each pair (mean CIE76;
  the bar for "looks the same" is 3).
- APKs built from `claude/wacky-graphics*` branches install beside the main game as "Wacky Test".

How the town stays light (`js/plushchunks.js`, `js/cull.js`):

- Each 120 m chunk is sewn twice, full detail and a far-detail copy without small things, into one mesh.
  Chunks within the level's LOD0 radius (160, 130 or 100 m) or near the shadow box draw full detail; the
  rest draw the copy. The shadow pass always uses the far-detail buildings as casters.
- Trees and traffic lights are instanced near the camera (one model each, copies placed per chunk); the
  far-detail copies carry simple sewn-in versions of them.
- Instanced things (trees, traffic lights, props, cars, townsfolk) are drawn only when on screen or inside the
  shadow box, shadow box first, so the shadow pass draws just that first run. `?cull=0` turns this off.
- Chunk vertices take 40 bytes instead of 72 (`PlushBuilder.buildPacked`): 16-bit positions on one 2 mm grid,
  8-bit normals and sRGB colours, half-float panel sizes and pattern numbers, 16-bit indices. Once a chunk is
  on the GPU its JavaScript copy is dropped, so a lost WebGL context reloads the page.
- The sun's shadow is read with four hardware-filtered taps (the plush shader's own filter on three's
  `PCFShadowMap`, about as soft as the 16 and 17 taps before), and the sky draws last, on the far plane.

The public web page is GitHub Pages serving this branch's root (`.nojekyll` there turns off Jekyll), at
https://jaserand-1985.github.io/Claude/wacky-town-rampage/www/ . Its `manifest.webmanifest` lets a phone add it to the
home screen, where it opens full screen in landscape.

For a browser copy to host as a claude.ai Artifact, run `python3 tools/make_web.py OUT_DIR` and publish
`OUT_DIR/index.html` with `style.css` and `js/*.js` beside it. That copy loads three.js from jsDelivr and the
fonts from Google Fonts, since the host only allows those.

The Android app is a Capacitor wrapper around `www/`. Pushing changes under
`wacky-town-rampage/` runs `.github/workflows/wacky-town-rampage.yml`, which builds a debug APK
and attaches it to a pre-release named after the branch. The build reads Maven Central through Google's
public mirror of it (`tools/central-mirror.gradle`), since Maven Central turns busy shared build machines
away with "429 Too Many Requests".

The Windows version is an Electron wrapper in `desktop/`: `main.js` serves a copy of `www/` from inside the app
on `app://game/` (so the modules load and saves persist) and tells Chromium to use the graphics card even
where it would refuse an old driver. The same pushes run `.github/workflows/wacky-town-rampage-windows.yml`
on a Windows runner, which builds `WackyTownRampage-Setup.exe` (a one-click installer, no admin needed) and
attaches it to the pre-release `wacky-pc-<branch>`. To try it on any desktop: `cd desktop && npm ci && npm start`
(`npm start -- --perf` shows the perf overlay).

Those per-branch builds are test builds (Settings shows "Test build abc1234"). A numbered release comes from
`.github/workflows/wacky-town-rampage-release.yml`. To make one, put the new number at the end of the first
line of `RELEASE.md` (the rest of the file is what's new) and push; or run the workflow from the Actions tab
with the number; or make a release on the Releases page with a new tag named `wacky-v1.2`. It builds the APK
and the installer from the same commit through the two workflows above, stamps the number into the game
(Settings shows "Version 1.2"), the APK's version name and the installer's version, and publishes both files
as the release "Wacky Town Rampage 1.2", marked as the repo's latest. So these links always fetch the newest
one: `https://github.com/jaserand-1985/Claude/releases/latest/download/WackyTownRampage.apk` and
`.../releases/latest/download/WackyTownRampage-Setup.exe`. A number that's out already is never made twice.

Every APK is signed with `android/app/wacky-debug.keystore` (a debug key with the standard debug passwords,
so not a secret), so a new APK installs over the old app and keeps its saves. An installed Windows release
keeps itself up to date (`desktop/main.js`, with electron-updater): it reads `latest.yml` from the repo's
latest release when it starts and every 4 hours, downloads a newer installer in the background, shows a note
in the game, and installs it when the game is closed. An Android release can't install itself, so it asks the
GitHub API for the latest release when it starts (`www/js/appupdate.js`) and, if it's newer, shows a note on the
title screen with a Download button that opens the APK in the phone's browser. Test builds don't check, or
they'd go back to an older release.

## Code map

| File | What it does |
|---|---|
| `js/fabric.js` | procedural fabric textures, sign atlas and the plush shader (seams, stitches, patterns, sheen) |
| `js/plushgeo.js` | puffy rounded boxes, gored spheres, cylinders and roofs with fabric panel coordinates |
| `js/town.js` | Fluffington's layout, merged geometry per chunk, ground height and colliders |
| `js/plushchunks.js`, `js/cull.js` | far-detail chunk copies, instanced trees and traffic lights, drawing only what is on screen or casting shadows |
| `js/render.js` | renderer, sky, image lighting, tilt-shift, bloom and grading |
| `js/tiers.js`, `js/perf.js`, `js/bench.js` | graphics levels and Auto's pick, frame cap, resolution controller, perf overlay, bench drive |
| `js/vehicles.js` | plush car models and the arcade driving physics |
| `js/trackgeo.js`, `js/trackride.js`, `js/stunttracks.js`, `js/stuntpark.js` | the Stunt Park: track pieces and their maths, driving on a track (loops, jumps, rails), the tracks, and the park's road, pillars and toys (`node tools/trackcheck.mjs <track>` checks a track for clashes, loop speeds and jump landings) |
| `js/stuntplace.js`, `js/stunthemes.js` | where a themed park's hills, props and tunnels go (plain arithmetic, so the checks run in node), and how each theme looks: its ground, hills, buildings, props, tunnels and sky |
| `js/traffic.js`, `js/peds.js`, `js/props.js` | traffic, plush-animal townsfolk, breakable props and particle effects |
| `js/nav.js`, `js/cops.js`, `js/modes.js` | road routing and AI drivers, the police, race / clock / joyride rules |
| `js/registry.js` | every reusable asset with its levels of detail, vertex budget and shadow (see `dev/assets.html`) |
| `js/main.js`, `js/ui.js`, `js/input.js`, `js/camera.js`, `js/audio.js`, `js/minimap.js` | game loop, menus and HUD, controls, cameras, synthesised sound, minimap |
| `dev/` | test pages: fabric samples, the bare town, the icon renderer, and the asset viewer (`assets.html`: every registry asset on a turntable, vertex counts against budgets) |
| `tools/` | headless screenshot and play-test scripts, icon and splash generator, the APK build's Maven Central mirror |
