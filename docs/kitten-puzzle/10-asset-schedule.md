# 10. Asset production schedule

The asset designer (Claude in later sessions; the brief names Claude Fable 5.2 for this role) delivers the real assets in six batches, A0–A5. Each batch lands one milestone before the engineer needs it, and the engineer always has a placeholder for every ID (05 §5.1), so the engineer is never blocked.

---

## 10.1 How a batch is delivered

1. The asset designer works on its own branch and touches only `kitten-puzzle/assets/**` and `kitten-puzzle/tools/assetgen/**`. A contract change also edits [05-asset-list.md](05-asset-list.md) and bumps the contract number in the same pull request (05 §5.1 rule 4).
2. Every batch is one pull request containing: the files, their `assets/manifest.json` entries with hashes, the output of `npm run assets:validate`, preview images (turntables, sheets, swatches) in the description, and the list of IDs that are now real.
3. The owner merges it: open the pull request link, tap **Merge pull request**, then **Confirm merge**.
4. The engineer merges the repository's default branch into its working branch at the start of every session (the kickoff prompt says so). From then on the registry uses the real assets.

**Previews without the game.** Until the engineer's gallery exists (M2), the asset designer checks its work with `tools/assetgen/preview.ts`: a small three.js page rendered to PNG by Playwright that draws turntables, silhouette sheets at 24 / 32 / 48 px, and material swatches.

## 10.2 Batches

| Batch | Runs during | Needed by | Contents | Done when |
|---|---|---|---|---|
| **A0 Data foundation** | M1 | M2 start | `palette.gameplay` (from [reference/palette.json](reference/palette.json) plus accessories, symbols and coats of 04 §4.1); pictures `pic.w1-01` … `pic.w1-10`; materials `frosting`, `sponge`, `glazed_fruit`, `cream`; `world.bakery.light`, `.grade`, `.env`; `sprite.atlas` shape list; fonts Fredoka and Nunito (WOFF2 with their OFL license files) | `npm run assets:validate` passes; `python3 docs/kitten-puzzle/reference/palette_check.py` passes; every picture reads in grayscale at 25% size (preview sheet) |
| **A1 Kitten and Bakery** | M1 (after the engineer's scaffold-and-contracts pull request is merged) | M2 start | Kitten generator `tools/assetgen/kitten.ts` (05 §5.4) and its outputs `kitten.mesh`, `kitten.rig`, `kitten.shell` (`meshes/kitten-shell.glb`), `kitten.acc.*` (10); the 23 core clips (list below); prop toolkit `tools/assetgen/lib/*` (05 §5.5); `world.bakery.diorama`; `basket.mesh`; `tray.cushion.bakery`, `tray.shelf.bakery`, `lane.rail.bakery`; the M2 effect definitions (list below) | Turntable, silhouette sheet and expression sheet previews posted; triangle limits met; owner has seen the turntable before M2 begins |
| **A2 Content** | M2 | M3 start | Pictures `pic.w2-11` … `pic.w3-30`; the other 8 materials; Picnic and Candy-shop `diorama`, `light`, `grade`, `env`; their `tray.cushion`, `tray.shelf`, `lane.rail`; the 7 M3 clips; the M3 effect definitions; all `ui.icon.*` SVGs; `ui.theme` | Validation passes; G04 material sheet and world previews posted |
| **A3 Tiers and packaging** | M3 | M4 start | LOD and tier review of every asset (triangle counts, Low-tier material look in G04, diorama object counts ≤ 40, ≤ 250k triangles); scene specs for the app icon and splash (`assets/store/icon.json`, `splash.json`: camera, kittens, pose, background) that the engineer's shot harness renders | A short asset budget report (memory and triangles per asset) in the pull request |
| **A4 Polish** | M4 | M5 start | The 5 M5 clips; `fx.crumb_puff`, `fx.burp_bubble`; tuning passes from the owner's M2–M4 notes (proportions, colors, materials, timings); scene specs for six store screenshots and the feature graphic (`assets/store/*.json`) | Revised sheets posted next to the previous version |
| **A5 Final** | M5 | M5 end | Joint rubric pass with the engineer on every shot and sheet on all tiers; golden-image approval; `assets/CREDITS.md` (fonts and licenses; everything else is original) | Every "must" in the rubric is yes |

### Clips per batch (the 35 clips of 04 §4.7)

- **A1, for M2 (23):** `idle_sit`, `peek`, `tumble_out`, `land_shake`, `scamper`, `dash`, `stop_skid`, `queue_wait`, `butt_wiggle`, `pounce`, `nibble`, `chew_happy`, `get_round`, `waddle_full`, `roll_ball`, `climb_in`, `curl_sleep`, `wait_hungry`, `perk_up`, `startle`, `celebrate_hop`, `pile_join`, `cuddle_idle`.
- **A2, for M3 (7):** `squeeze`, `idle_stretch`, `worried`, `sad_droop`, `zoomies`, `victory_wave`, `hunt_leap`.
- **A4, for M5 (5):** `idle_knead`, `idle_groom`, `slow_blink`, `peek_wave`, `sneeze`.

### Effect definitions per batch (`fx/*.json`, 05 §5.2)

- **A1, for M2:** `fx.tap_ripple`, `fx.dust_puff`, `fx.sparkle`, `fx.heart`, `fx.exclaim`, `fx.zzz`, `fx.zzz_bubbles`, `fx.speed_lines`, `fx.crumbs.soft`, `fx.crumbs.crunchy`, `fx.crumbs.glossy`, `fx.sugar_dust`, `fx.pop_ring`, `fx.clear_wave`, `fx.ghost_picture`, `fx.confetti`, `fx.motes`, `fx.steam`.
- **A2, for M3:** `fx.question`, `fx.sweat`, `fx.tear`, `fx.note`, `fx.frosting_splat`, `fx.jelly_drops`, `fx.choco_shards`, `fx.candy_glints`, `fx.feather_trail`, `fx.cushion_drop`, `fx.rewind_tint`, `fx.gift_open`, `fx.butterflies`, `fx.dandelion`, `fx.jar_twinkles`, `fx.shooting_star`.
- **A4, for M5:** `fx.crumb_puff`, `fx.burp_bubble`.

Assets marked "runtime generator" in 05 (block meshes, platters, the board AO grid, basket numbers, slot rings, sunbeams, eye lenses, whiskers, the logo, postcards, map nodes, the feather-wand prop) are built by the engineer in game code from the parameters in 04 and 05.

## 10.3 Registry gate: IDs that must be real

The engineer's gate test (09 §9.0) checks this table. Each gate needs only batches that were due a milestone earlier.

| Gate | Must be real |
|---|---|
| End of M1 | Nothing (placeholders are fine) |
| End of M2 | Everything in A0 and A1 |
| End of M3 | Everything in A2 |
| End of M4 | Everything in A3; no placeholder anywhere except the A4 IDs |
| End of M5 | Everything; the debug panel's placeholder list is empty |

## 10.4 Running order for the owner

Two sessions can run side by side, but one at a time works too, because every batch only has to land before the next milestone starts.

1. Paste the kickoff prompt ([11-kickoff-prompt.md](11-kickoff-prompt.md)) into a new Claude Opus 5.5 session. It starts M1.
2. Early in M1 the engineer opens a small "scaffold and contracts" pull request and tells you. Merge it.
3. Start an asset session and paste the prompt below with `A0 and A1`. Merge its pull request when it says it is done.
4. When M1 is done, review it (09 M1), then tell the engineer to start M2. Start the next asset session with `A2`.
5. Repeat: each milestone review, then the next milestone, with the next asset batch alongside it.

**Asset session prompt** (replace the batch names):

```
You are the asset designer for Mewnchies, an original kitten color-sort puzzle game in this repository.
Read docs/kitten-puzzle/README.md, then 04-art-bible.md, 05-asset-list.md and 10-asset-schedule.md.
Produce batch A0 and A1 exactly as 10-asset-schedule.md §10.2 describes. Work only in
kitten-puzzle/assets/ and kitten-puzzle/tools/assetgen/. Every asset meets its contract in 05 §5.2
and passes npm run assets:validate. Open one pull request with preview images and the list of IDs
that are now real, and explain to me in plain language what to look at.
```
