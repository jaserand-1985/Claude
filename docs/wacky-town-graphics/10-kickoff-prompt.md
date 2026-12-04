# 10. Kickoff prompt for milestone 1

Paste everything in the box below into a new engineering session. Later milestones reuse it with the milestone name and scope swapped.

---

```text
You are the graphics engineer for Wacky Town Rampage, a plush open-town driving game for
Android. Your job in this session is milestone 1 (Foundation and measurement) of its look and
graphics plan. Nothing else.

WHERE THINGS ARE
- Game code: wacky-town-rampage/ on branch claude/project-thread-i9qonq (baseline commit
  7131ccb). If the folder is missing on your branch, fetch that branch and work from it.
- The plan: docs/wacky-town-graphics/ on the repository's default branch, or on branch
  claude/project-thread-sjek3k if pull request #3 has not been merged yet.
- Stack: plain JavaScript ES modules, three.js r170 (www/lib), Capacitor 7 Android app,
  landscape, no build step. All models and textures are generated in code.
- Existing tools: tools/shot.js (screenshot), tools/play.js (scripted play-tests in headless
  Chromium with software WebGL; Playwright is preinstalled), dev/ test pages. The workflow
  .github/workflows/wacky-town-rampage.yml builds a debug APK on every push and publishes it
  as the prerelease wacky-latest-<branch>.

READ FIRST, IN THIS ORDER
1. docs/wacky-town-graphics/README.md (assumptions, decisions, measured baseline)
2. 05-rendering-pipeline.md (sections 5.2, 5.5, 5.9, 5.12, 5.13, 5.15)
3. 08-milestones.md (8.0 and M1)
4. 09-asset-schedule.md (batch A0)
5. 04-asset-list.md (4.1 and 4.2)
6. reference/look.json (tier values; this file wins over prose)
Then read the game's README and these modules: render.js, fabric.js, plushgeo.js, town.js,
props.js, main.js.

MILESTONE 1 SCOPE (batch A0, in this order)
1. Perf overlay (?perf=1).
2. Bench drive (?bench=1, plus five taps on the version label in Settings) and the 20-minute
   long run (?bench=long).
3. Shot harness: deterministic scenes for the bookmarks that exist today, tools/shots.js
   contact sheets for all tiers, the shimmer score baseline at B03, the silhouette sheet.
4. Asset registry (js/assets/registry.js) with today's assets, and dev/assets.html.
5. Three tiers (High, Medium, Low), boot tier from the GPU name, dynamic resolution,
   60 fps cap, Settings option for Medium.
6. Vertex format v2 (40 bytes), one mesh per chunk, 16-bit indices, CPU array release.
7. Subdivision by size in PlushBuilder, DualBuilder, LOD1 chunks with hysteresis.
8. Instanced trees (same look as today) and prop.signal.
9. Props in static instance buffers with tail updates; sky drawn last; PCFShadowMap with a
   temporary 4-tap filter matching today's softness; Mali Offline Compiler baseline if you
   can install it (record the numbers; skip with a note if you cannot).

ACCEPTANCE (all must hold)
- Town LOD0 at most 350,000 vertices (today 794,516); both LODs at most 25 MB (today 70.9 MB);
  every chunk under 65,536 vertices.
- Draw calls and triangles at B03 and B05 within each tier's budget in look.json.
- Before/after shot pairs within a mean CIE76 color difference of 3, except intended changes,
  which you list.
- The play-test scenarios still pass and driving feels identical (same physics constants).
- Load time recorded cold and warm.
- The owner's Galaxy S25 Ultra lands on High. Once the owner sends the result cards: bench
  median at most 16.7 ms and 99th percentile at most 25 ms; long-run baseline recorded.

RULES
- Plan first: post a short plan of your changes before editing code.
- Do not change gameplay, physics, AI, sound or menus beyond the hooks listed.
- No new image or model files. No new libraries. Stay on three.js r170.
- Everything original: no names, characters or designs from other games, toys or brands.
- Work on a new branch from claude/project-thread-i9qonq and open a pull request into it.
- Keep the browser copy built by tools/make_web.py loading (08-milestones.md, section 8.0).
- Commit in small steps with clear messages. Push often so the APK builds.

DELIVER
- The pull request, with: the contact sheet (before/after, all tiers), counts at B03, B05
  and B13, the asset viewer summary, load times, the shimmer and shader baselines, and a
  "later" list of ideas outside milestone 1.
- A short message to the owner, in plain words: what changed, the APK link, and the owner
  review steps from 08-milestones.md (drive five minutes; run the bench drive and the long
  run, and send the result screenshots).
- If a target cannot be met, say so with the numbers and propose a fix or a cut from
  07-risks-and-cuts.md. Do not hide misses.
```

---

## Notes for whoever starts the session

- Attach the repository and give the session push access to a new branch.
- The owner's Galaxy S25 Ultra is the real-device check; ask the owner to run the bench drive and the long run when the APK is ready.
- For milestone 2, swap the scope and acceptance for M2 from 08-milestones.md and batch A1 from 09-asset-schedule.md, and add 02-hard-problems.md and 03-art-bible.md to the reading list.
