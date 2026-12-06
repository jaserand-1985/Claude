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
- **Stunt Park** (the second tab of the course list): five felt roads high over a play mat, raced the
  same way: Loop-de-Loom, Bobbin Twister (a spiral round a giant cotton reel, two loops, a wall ride),
  Thimble Thunder (a ski jump past a giant thimble, a big loop, stepping-stone jumps), Button Bounce
  (camel humps, zigzag hairpins, islands on stacks of giant buttons) and Pincushion Peak (a narrow ridge, a
  corkscrew round a giant pincushion). Cushion rails line every road, but fly over them in the air (off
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
`cd www && python3 -m http.server 8791`. Useful URL options: `?q=low` forces low graphics,
`?play=joyride|race|clock&course=0..2&car=jumper|zippy|sundae|hotdog` jumps straight in.

The public web page is GitHub Pages serving this branch's root (`.nojekyll` there turns off Jekyll), at
https://jaserand-1985.github.io/Claude/wacky-town-rampage/www/ . Its `manifest.webmanifest` lets a phone add it to the
home screen, where it opens full screen in landscape.

For a browser copy to host as a claude.ai Artifact, run `python3 tools/make_web.py OUT_DIR` and publish
`OUT_DIR/index.html` with `style.css` and `js/*.js` beside it. That copy loads three.js from jsDelivr and the
fonts from Google Fonts, since the host only allows those.

The Android app is a Capacitor wrapper around `www/`. Pushing changes under
`wacky-town-rampage/` runs `.github/workflows/wacky-town-rampage.yml`, which builds a debug APK
and attaches it to a pre-release named after the branch.

The Windows version is an Electron wrapper in `desktop/`: `main.js` serves a copy of `www/` from inside the app
on `app://game/` (so the modules load and saves persist) and tells Chromium to use the graphics card even
where it would refuse an old driver. The same pushes run `.github/workflows/wacky-town-rampage-windows.yml`
on a Windows runner, which builds `WackyTownRampage-Setup.exe` (a one-click installer, no admin needed) and
attaches it to the pre-release `wacky-pc-<branch>`. To try it on any desktop: `cd desktop && npm ci && npm start`
(`npm start -- --perf` shows the perf overlay).

## Code map

| File | What it does |
|---|---|
| `js/fabric.js` | procedural fabric textures, sign atlas and the plush shader (seams, stitches, patterns, sheen) |
| `js/plushgeo.js` | puffy rounded boxes, gored spheres, cylinders and roofs with fabric panel coordinates |
| `js/town.js` | Fluffington's layout, merged geometry per chunk, ground height and colliders |
| `js/render.js` | renderer, sky, image lighting, tilt-shift, bloom and grading |
| `js/vehicles.js` | plush car models and the arcade driving physics |
| `js/trackgeo.js`, `js/trackride.js`, `js/stunttracks.js`, `js/stuntpark.js` | the Stunt Park: track pieces and their maths, driving on a track (loops, jumps, rails), the tracks, and the park's road, pillars and toys (`node tools/trackcheck.mjs <track>` checks a track for clashes, loop speeds and jump landings) |
| `js/traffic.js`, `js/peds.js`, `js/props.js` | traffic, plush-animal townsfolk, breakable props and particle effects |
| `js/nav.js`, `js/cops.js`, `js/modes.js` | road routing and AI drivers, the police, race / clock / joyride rules |
| `js/main.js`, `js/ui.js`, `js/input.js`, `js/camera.js`, `js/audio.js`, `js/minimap.js` | game loop, menus and HUD, controls, cameras, synthesised sound, minimap |
| `dev/` | test pages: fabric samples, the bare town, and the icon renderer |
| `tools/` | headless screenshot and play-test scripts, icon and splash generator |
