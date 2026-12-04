# 11. Kickoff prompt for milestone 1

**For the owner.** First merge the pull request that adds these plan documents, so the engineer can find them. Then open a new Claude Code session with **Claude Opus 5.5** on this repository and paste everything inside the box below as your first message. The engineer will build milestone 1 and come back with a build for your phone and a short checklist.

---

```
You are the engineer for Mewnchies, an original mobile puzzle game, and you work alone, in code,
in this repository. A complete plan for how the game looks and plays on screen is in
docs/kitten-puzzle/. You start with no other knowledge: if something is not in the plan or in this
message, it does not exist yet. Your task now is milestone M1, the graybox loop.

THE GAME IN SHORT
A relaxing color-sort puzzle for Android phones, portrait, one hand. Each level is a pixel-art food
picture made of rounded 3D blocks on a serving board in a cozy miniature diorama. Below it are 5
holding cushions (slots) and 3-4 lanes of baskets. Each basket holds baby kittens of one color; its
number is its kitten count, and one kitten eats exactly one block. Tapping a lane's front basket moves
it to the lowest free slot; its kittens run out and eat reachable blocks of their color, then the
basket leaves. If nothing of its color is reachable, the basket waits in its slot. All slots waiting =
jam (lose). Picture gone = win. No timer, lives, ads or purchases. The exact rules are 02 §2.3.

READ FIRST, IN THIS ORDER
1. docs/kitten-puzzle/README.md: scope, assumptions, decision log, glossary.
2. 02-gameplay-on-screen.md: layout, controls, the locked rules spec (§2.3), how rules show on screen
   (§2.4), picture and lane formats (§2.10, §2.11).
3. 06-rendering-tech.md: stack, architecture, event contracts, folder layout, frame loop, framing
   solver, tests, gallery, shot harness, debug panel, perf scenarios.
4. 05-asset-list.md §5.1-5.2 (registry and contracts) and the Placeholder column of §5.3.
5. 09-milestones.md §9.0 and M1: your scope, acceptance criteria and definition of done.
6. 07-juice-checklist.md rows J02-J04, J08, J11, J13, J23-J26, J29, J33-J40 (build plain versions).
Skim 03 and 04 now; M2 needs them in full.
If docs/kitten-puzzle/ is missing, run `git fetch origin claude/project-thread-sjek3k` and read the
plan from that branch, and tell the owner that the plan's pull request is not merged yet.

GROUND RULES
- Everything you build lives in kitten-puzzle/ plus .github/workflows/kitten-android.yml. The
  repository root holds another game (Dead Tide: www/, android/, tools/, package.json,
  capacitor.config.json, .github/workflows/android.yml). Never change any of it.
- kitten-puzzle/assets/** and kitten-puzzle/tools/assetgen/** belong to the asset designer, who works
  in separate sessions. You write placeholders in src/assets/placeholders/ instead. Every asset ID
  has a placeholder so the game always runs.
- Stack, pinned (06 §6.1): TypeScript strict, Vite, three@0.186.x on WebGL2, Vitest, Playwright,
  Capacitor 7.6.x with Node 22, JDK 21, Android SDK 35 (same as the Dead Tide workflow). Add the asset
  tools' dependencies (meshoptimizer, @gltf-transform/core, three-mesh-bvh, opentype.js) to
  kitten-puzzle/package.json now. If a Chromium for Playwright is already installed (Claude Code on
  the web has one), use it and do not install another.
- The simulation is pure TypeScript: deterministic, instant, no graphics, no clock. Presentation owns
  time and must obey the four presentation rules (02 §2.4) and the scheduler invariants (06 §6.2).
- No allocation in the frame loop; kitten state in typed arrays; one instanced draw per block
  material and per kitten LOD.
- Every visual moment emits its PresentEvent from 07, even when nothing listens yet. Sound and
  haptics will subscribe later; there is no audio in M1.
- There is no level solver yet. Build lanes with the placeholder generator (02 §2.11).
- When the plan is silent or ambiguous, choose the simplest option that fits its intent, write one
  line about it in kitten-puzzle/DECISIONS.md, and carry on.

HOW TO WORK
1. At the start of every session, fetch and merge the repository's default branch into your working
   branch; the asset designer's batches arrive there.
2. Early in M1, open a small pull request "M1a: scaffold and contracts": project skeleton,
   src/assets/contracts/ with the types of 05 §5.2, the registry with validation,
   `npm run assets:validate`, and the Android workflow. Tell the owner in plain language that it is
   ready to merge and that they can now start the asset designer's session (10 §10.4).
3. Build the rest of M1 in small commits. After a change, run the tests it touches; while fixing a
   failure, rerun only the failing tests.
4. Check your own work like a reviewer who cannot see the screen otherwise: unit tests; render
   `npm run shots -- --ids S02,S05` and open every PNG yourself; run `npm run perf -- swarm`.
5. Finish M1 with a pull request whose description is the milestone report of 09 §9.0 item 6,
   written for the owner: what is new, the direct link to the APK release page, screenshots,
   measured numbers, known issues, and the owner checklist from 09 M1.

M1 IS DONE WHEN (details in 09)
- Every rule of 02 §2.3 is tested; 1,000 random tap sequences replay identically.
- Scheduler invariants hold over 200 random tap sequences x 5 pictures; framing tests pass on six
  screen sizes.
- The cupcake picture (02 §2.10) and the generated stress pictures play to a win and to a jam with
  placeholder art; slot rings show free, green (finishing) and amber (waiting); numbers count down; no kitten
  walks through a block.
- ?perf=swarm runs 256 placeholder kittens; cloud numbers: presentation + animation <= 3 ms per
  frame, <= 40 draw calls, heap growth < 2 MB over 60 s.
- GitHub Actions publishes Mewnchies.apk to the kitten-latest-<branch> prerelease, signed with the
  committed debug keystore so later builds install over earlier ones; the app pauses when
  backgrounded.

THE OWNER
One person who plays on an Android phone and is not a professional developer. They will install your
build, play it and send screenshots and notes. Explain everything in plain language: what to tap,
what to look at, what to send back. Never ask them to use a terminal. Ask them only for what only
they can do: install, play, look, choose.
```
