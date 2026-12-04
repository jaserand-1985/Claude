# 8. Milestones

Five milestones, each ending in a pull request, a downloadable APK and an owner review. Estimates are work days for one engineer.

## 8.0 Applies to every milestone

**Where the work happens.** The game lives in `wacky-town-rampage/` on branch `claude/project-thread-i9qonq`. Each milestone works on its own branch from there and opens a pull request into it. The existing workflow builds a debug APK on every push and publishes it as the prerelease `wacky-latest-<branch>`, which is how the owner installs each milestone.

**Every milestone pull request includes:**

1. A shot sheet: all existing bookmarks at all three tiers, before and after, as a contact sheet page (from `tools/shots.js`), attached to the pull request.
2. Counts at bookmarks B03, B05 and B13 for each tier: draw calls, triangles, vertices, programs.
3. The asset viewer summary: every registry asset's vertex count against its budget.
4. Bench drive results from at least one real phone (see below).
5. The play-test scenarios in `tools/play.js` still pass, and gameplay is unchanged: same speeds, handling, collisions and mode rules.
6. A "later" list for good ideas that are out of the milestone's scope.

**Real phones.** The engineer works in a cloud container without phones. Headless Chromium gives exact counts and images but not speed. Speed is measured by the bench drive inside the APK on real phones: the owner's Galaxy S25 Ultra at every milestone (tap the version label in Settings five times, then send a screenshot of the result card), plus any reference phones available. The S25 Ultra lands on High and slows to about half its starting GPU speed after 3 to 4 minutes, so High is judged on the last 5 minutes of the 20-minute long run (D23), never on a cool phone. At each review the owner also plays a minute on Medium, which is what most phones will show. If the owner wants wider coverage, a device farm (for example Firebase Test Lab) can run the bench on the three reference phones; that needs the owner's account and is optional.

**The browser copy.** `tools/make_web.py` builds the copy of the game that is hosted as a claude.ai Artifact. It must keep loading after every milestone: new modules ship beside `js/*.js`, the bake falls back to today's occlusion if a worker cannot start (05, section 5.6), and the bake cache is skipped if IndexedDB is unavailable.

**Never:** new image or model files (fonts excepted), changes to gameplay feel, or content that resembles an existing game, toy or brand.

---

## M1. Foundation and measurement (8 days)

The town should look the same and run much lighter, and every later step gets measured.

### Scope

- Perf overlay, bench drive and 20-minute long run (with the hidden Settings entry), shot harness with deterministic scenes and contact sheets, shimmer score baseline, silhouette sheet.
- Asset registry with today's assets moved into it, and the asset viewer.
- Three tiers, boot-time tier choice by GPU, dynamic resolution, 60 fps cap.
- Vertex format v2, chunk merge, 16-bit indices, CPU array release.
- Geometry diet: subdivision by size in `PlushBuilder`, `DualBuilder` and LOD1 chunks.
- Instanced trees and traffic lights; props in static buffers with tail updates.
- Sky drawn last; shadow type switched to `PCFShadowMap` with a temporary 4-tap filter that matches today's softness.
- Shader cost baseline with the Mali Offline Compiler.

### Acceptance

| Check | Target |
|---|---|
| Town LOD0 vertices | 350,000 or fewer (today 794,516) |
| Town geometry memory, both LODs | 25 MB or less (today 70.9 MB) |
| Largest chunk | under 65,536 vertices |
| Draw calls and triangles at B03 and B05 | within each tier's budget (05, section 5.2) |
| Look unchanged | Every before/after bookmark pair within a mean color difference of 3 (CIE76), except listed intended changes |
| Owner's S25 Ultra, bench drive | Lands on High; median frame at most 16.7 ms; 99th percentile at most 25 ms |
| Owner's S25 Ultra, long run | Recorded for each 5-minute window: median and 99th percentile frame time, average pixel ratio, tier changes. This is today's look, the baseline M4 is judged against |
| Load time | Recorded for cold and warm start |

### Verification

Automated: `tools/shots.js` before/after with the color-difference report; asset viewer; play-tests. On the phone: bench drive on the owner's phone.

### Owner review

1. Install the M1 APK.
2. Drive for five minutes in Joyride. Does it feel smoother than before? Did anything vanish or look broken?
3. In Settings, tap the version label five times to run the bench drive, and send a screenshot of the result card.
4. Once, do the same and pick the long run: leave the phone unplugged on a table for 20 minutes, then send its result card.

---

## M2. Vertical slice (15 days)

One district, one hero car and three townsfolk at final quality, by day and by night. This is where the look is proven or changed.

### Scope

- Plush material v2: fuzz rim, wrap lighting, piping, patches, WINDOWS v2, ROAD v2 with TWEED, PAVERS, all fades, roughness from normal variation.
- The bake (worker, cache, fallback), static shadow map, near map casters per tier, Poisson filter, fog v2, cloud shadows, one grade on every tier.
- Patchwork Row complete: district palette, building upgrades, window boxes, awnings, laundry lines, rooftop clutter, Giant Yarn Ball, new street props on its streets.
- Instanced pompom trees v2 with sway and shake.
- Puddle Jumper v2 with its closed bubble cabin and quilted soft-top: piping, appliqué windows, buttons, antenna and streamer, horn bulb, dents, wheel squash, idle breathing.
- Bunny, bear and cat v2: proportions, faces with EYE modes, outfits, LOD1, part animation with idle, walk, run, dive, tumble, dizzy, get up, wave, grumble and cheer; heads that follow the car.
- Blob shadows; night light pools, glows, fixture light, siren light, window modes.
- Effects: stuffing tufts, confetti, dust, skid stitches, exhaust, landing ring, hit pause, car and wall dents.
- Day and night rigs final for the slice.

### Acceptance

| Check | Target |
|---|---|
| Rubric on B03, B04, B08, B09, B10, B14, B16 | Average 4 or more, no item under 3, at High and Medium |
| Shimmer score at B03 | 50 percent of the M1 baseline or less |
| Silhouette sheet | The owner names bunny, bear and cat from silhouettes |
| Budgets | Within tier budgets at the slice bookmarks; bench on the owner's phone as in M1 |
| Bake time | Logged on the owner's phone; at most 600 ms, or the fallback works |
| Asset viewer | Green for every slice asset |

### Verification

Shot sheet with rubric scores filled in by the engineer, then by the owner; shimmer report; bench; asset viewer; the effects page for the slice's juice rows.

### Owner review

1. Look at the side-by-side sheet (old and new) and play the APK in Patchwork Row by day and by night.
2. Answer: "Does it look like a toy town you would want to squeeze?" and "Is anything ugly, creepy or hard to see?"
3. Pick one of two options for each: eye style (plain button with highlight, or button with a white felt ring) and road color (charcoal tweed or warm grey tweed).
4. Run the bench drive and send the result.

---

## M3. Content (18 days)

Everything else, to the standard the slice set.

### Scope

- All districts: Bobbin Heights (with the Spool Tower), Cotton Hollow, Button Square, the civic buildings, Pompom Park, Satin Bank, Fluff Fair, Quilt Hills.
- Landmark upgrades: hall, fountain water, ferris wheel bulbs, water tower lettering.
- All cars: Zippity, Sundae Supreme and Hot Dogger with their closed cabins and streamers; rival colorways and numbers; car hops and dizzy stars; the Fuzz Cruiser; sedan, taxi, van, bus, mini and pickup with LOD1.
- All nine species with outfits and LOD1; ducks, pigeons and butterflies.
- All prop upgrades and the seven new props.
- Nature: pines, blossom trees, hedges, water v2 with lily pads and foam, clouds, mountains.
- Sunset rig; title shots; garage presentation; race start camera; checkpoint gates and banners.

### Acceptance

| Check | Target |
|---|---|
| Asset viewer | Every asset green |
| Rubric on B01 to B16 | Average 4 or more, no item under 3, at High and Medium; Low average 3.5 or more |
| Silhouette sheet | The owner names all nine species |
| Budgets | Within tier budgets at B05, B13 and B15 |

### Verification

Full shot sheet at all tiers; asset viewer; bench on the owner's phone.

### Owner review

1. Take the tour: drive through each district by day, sunset and night.
2. Open the garage and look at every car; open the asset viewer page and look at every townsperson.
3. Name anything that looks wrong, plain or too much.

---

## M4. Performance and Android (7 days)

Make it hold up on real phones for a long session.

### Scope

- Tune on the owner's phone and any reference phones; fix device-specific bugs.
- Check the boot tier table against real results.
- Long runs (20 minutes) on the owner's S25 Ultra at High and on any other phones; memory checks; load time.
- On Android 15 and later, ask for 60 Hz on the WebView (05, section 5.12).
- A Low charm-floor review; apply the cut list if any tier misses its target.

### Acceptance

| Check | Target |
|---|---|
| High and Medium bench | Median at most 16.7 ms; 99th percentile at most 25 ms |
| Low bench | Median at most 16.7 ms, or a steady 30 fps cap with 99th percentile at most 40 ms |
| 20-minute long run | Median of the last 5 minutes at most 1.1 times the first 5 minutes |
| Owner's S25 Ultra, last 5 minutes of the long run at High | Median at most 16.7 ms, 99th percentile at most 25 ms, average pixel ratio 1.5 or more, no tier step-down |
| Loading on the Medium reference or owner's phone | Cold at most 6 s, warm at most 4.5 s to the title |
| Stability | No crash or reload in 30 minutes on the Low setting |

### Verification

Bench JSON from every phone tried, thermal logs, load timings, crash log check through remote debugging.

### Owner review

1. Play for 20 minutes. Did the phone get hot or slow down?
2. Is the loading time fine?
3. Switch Settings to Low. Is it still charming?

---

## M5. Polish (8 days)

### Scope

- Every row of the juice checklist, with the effects page as the checklist.
- Camera polish: turn lead, landing dip, checkpoint whoosh, race start, title shots.
- The reduced motion setting.
- Final grade per time of day.
- Eight showcase screenshots from the shot harness at High.

### Acceptance

| Check | Target |
|---|---|
| Rubric | 4 or more on every item at every bookmark, High and Medium; Low 3.5 or more on every item |
| Juice | Every row ticked on the effects page |
| Reduced motion | Every listed effect off when enabled |
| Budgets | Bench still within targets |

### Owner review

1. Play every mode once.
2. Turn on reduced motion and check it feels calmer.
3. Choose the eight showcase screenshots you like.
