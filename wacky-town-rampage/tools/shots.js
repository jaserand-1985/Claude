// node tools/shots.js <outdir> [--tiers high,medium,low] [--ids B01,B03] [--w 915] [--h 412] [--dpr 2] [--port 8791]
// Deterministic screenshots of the bookmark scenes (docs: 03-art-bible.md, section 3.16) for before/after checks.
// Math.random is replaced with a seeded generator (reseeded for every shot), the game's own frame loop is held,
// and every frame is stepped here with a fixed time step, so two runs of the same build give the same pictures.
// Writes <outdir>/<tier>/<id>.png and <outdir>/<tier>/counts.json (draw calls, triangles, town vertices).
// Compare two runs with: python3 tools/shotdiff.py <before> <after> <report.html>
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const argv = process.argv.slice(2);
const OUT = argv[0] && !argv[0].startsWith('--') ? argv[0] : '/tmp/shots';
const opt = (k, d) => { const i = argv.indexOf('--' + k); return i >= 0 ? argv[i + 1] : d; };
const TIERS = opt('tiers', 'high,medium,low').split(',');
const W = +opt('w', 915), H = +opt('h', 412), DPR = +opt('dpr', 2), PORT = opt('port', '8791');

// What runs in the page before the game: a seeded Math.random, and a hold on the game loop (the callback
// named "loop"); the loading screen's own animation frames still run.
const INIT = `(() => {
  let s = 1;
  window.__seed = (n) => { s = n >>> 0; };
  Math.random = () => { s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
  window.__seed(20261204);
  const raf = window.requestAnimationFrame.bind(window);
  window.requestAnimationFrame = (cb) => (cb && cb.name === 'loop' ? 0 : raf(cb));
  addEventListener('DOMContentLoaded', () => {
    const st = document.createElement('style');
    st.textContent = '.screen, #hud, #touch, #toast, #perf, #benchTag { display: none !important; }';
    document.head.appendChild(st);
  });
})();`;

// Bookmarks that today's town can show. cam/look: a fixed camera; chase: the player's car parked at x, z,
// heading h with the chase camera behind it.
const BOOKMARKS = {
  B01: { what: 'Title orbit over Button Square', tod: 'day', title: { a: 0.8 } },
  B02: { what: 'Garage turntable, Puddle Jumper', tod: 'day', garage: 'jumper' },
  B02s: { what: 'Garage turntable, Sundae Supreme', tod: 'day', garage: 'sundae' },
  B03: { what: 'Chase at rest on a Patchwork Row street', tod: 'day', chase: { x: -117.5, z: 132, h: 0 } },
  B05: { what: 'Bobbin Heights, looking up the street', tod: 'day', cam: [2.5, 2.6, -128], look: [1, 7, -40] },
  B06: { what: 'Cotton Hollow street with houses and trees', tod: 'day', cam: [-237, 3.2, -186], look: [-239, 3, -120] },
  B07: { what: 'The park from its edge', tod: 'day', cam: [120, 13, -48], look: [118, 0, -120] },
  B08: { what: 'Button Square fountain with townsfolk', tod: 'day', cam: [-6, 7, -6], look: [-30, 1, -30] },
  B09: { what: 'Townsperson close-up at 6 m', tod: 'day', cam: [-6, 7, -6], look: [-30, 1, -30], closeup: 6 },
  B12: { what: 'Bridge crossing from the bank', tod: 'day', cam: [24, 5, 58], look: [0, 2, 92] },
  // cops: [sideways m, ahead m, heading turn] for each police cruiser, placed around the parked player
  B13: { what: 'Fuzz chase with sirens', tod: 'night', chase: { x: -117.5, z: 132, h: 0 }, cops: [[-3.4, 11, Math.PI + 0.12], [2.4, 19, Math.PI - 0.2], [-2.2, 30, Math.PI]] },
  B14: { what: 'Patchwork Row street at night', tod: 'night', chase: { x: -117.5, z: 132, h: 0 } },
  B15: { what: 'Fluff Fair at night', tod: 'night', fair: true },
  AER: { what: 'Whole town from the air (far chunks)', tod: 'day', cam: [40, 170, 420], look: [0, 0, 20] },
  // not in the art bible's list yet: the Stunt Park, which only exists during a stunt race (stunttracks.js).
  // Last, so the bookmarks before them see the same town state as before they were added.
  B17: { what: 'Stunt Park start line, Loop-de-Loom', tod: 'day', stunt: 'loom' },
  B18: { what: 'Stunt Park start line, Bobbin Twister', tod: 'day', stunt: 'bobbin' },
  B19: { what: 'Stunt Park start line, Thimble Thunder', tod: 'day', stunt: 'thimble' },
  B20: { what: 'Stunt Park start line, Button Bounce', tod: 'day', stunt: 'button' },
  B21: { what: 'Stunt Park start line, Pincushion Peak', tod: 'day', stunt: 'pincushion' },
  B22: { what: 'Stunt Park start line, Zipper Zoom', tod: 'day', stunt: 'zipper' },
  B23: { what: 'Stunt Park start line, Needle Slalom', tod: 'day', stunt: 'slalom' },
  B24: { what: 'Stunt Park start line, Rolling Pin Hops', tod: 'day', stunt: 'rolling' },
  B25: { what: 'Stunt Park start line, Yo-Yo Drop', tod: 'day', stunt: 'yoyo' },
  B26: { what: 'Stunt Park start line, Thread Walk', tod: 'day', stunt: 'thread' },
  B27: { what: 'Stunt Park start line, Speed Gate', tod: 'day', stunt: 'gate' },
  B28: { what: 'Stunt Park start line, Double Trouble', tod: 'day', stunt: 'double' },
  B29: { what: 'Stunt Park start line, Crest Control', tod: 'day', stunt: 'crest' },
  B30: { what: 'Stunt Park start line, Twin Gaps', tod: 'day', stunt: 'twin' },
  B31: { what: 'Stunt Park start line, Summit Control', tod: 'day', stunt: 'summit' },
  B32: { what: 'Stunt Park start line, Triple Trouble', tod: 'day', stunt: 'triple' },
  B33: { what: 'Stunt Park start line, Gate Keeper', tod: 'day', stunt: 'gatekeep' },
  B34: { what: 'Stunt Park start line, Summit Drop', tod: 'day', stunt: 'climbdrop' },
  B35: { what: 'Stunt Park start line, Loop Relay', tod: 'day', stunt: 'loopline' },
  B36: { what: 'Stunt Park start line, Grand Finale', tod: 'day', stunt: 'finale' }
};
const IDS = opt('ids', Object.keys(BOOKMARKS).join(',')).split(',');

// Runs in the page: set up one bookmark and step it. Returns what it did.
async function scene(id, B) {
  const g = window.__wtr, G = g.gfx, cam = G.camera;
  window.__seed(1000 + [...id].reduce((a, c) => a * 31 + c.charCodeAt(0), 7));
  g.endMode(); g.clearPreview(); g.fx.clear(); g.props.reset(); g.sprays.length = 0;
  // townsfolk get their walk phase from Math.random when the game boots, after however many random numbers
  // three.js has drawn for object ids by then; give them fixed phases so builds with more objects compare
  g.peds.list.forEach((p, i) => { p.phase = ((i * 0.6180339887) % 1) * 6; });
  if (g.orbit._update) g.orbit.update = g.orbit._update;
  g.orbit.speed = 0;
  if (g.settings.tod !== B.tod) { g.settings.tod = B.tod; g.applyTod(); }
  g.time = 0; g.starT = 0; g.mapT = 0;
  const fixed = (p, l) => {
    g.orbit._update = g.orbit._update || g.orbit.update;
    g.orbit.update = function (dt, fov) { const c = this.cam; c.position.set(p[0], p[1], p[2]); c.lookAt(l[0], l[1], l[2]); c.fov = fov; c.updateProjectionMatrix(); };
  };
  let info = '';
  if (B.chase) {
    g.state = 'menu';
    g.startMode('joyride');
    g.cops.enabled = false;
    const P = g.player;
    P.place(B.chase.x, B.chase.z, B.chase.h);
    g.focus.copy(P.pos);
    g.traffic.reset(B.chase.x, B.chase.z, null); g.peds.reset(B.chase.x, B.chase.z); g.clearNearStart();
    g.chase.reset(P);
    g.sim(1.0, 1 / 30);
    const h = B.chase.h, fx = Math.sin(h), fz = Math.cos(h);
    for (const [side, ahead, turn] of B.cops || []) {
      const car = g.addCar('police', '#ffffff');       // endMode removes it before the next bookmark
      car.place(P.pos.x + fx * ahead + fz * side, P.pos.z + fz * ahead - fx * side, h + turn);
    }
  } else if (B.stunt) {
    // the race's own start: player and rivals on the grid during the countdown, chase camera behind
    const { COURSES } = await import('/js/modes.js');
    g.state = 'menu';
    g.startMode('race', COURSES.find((c) => c.stunt === B.stunt));
    g.sim(1.0, 1 / 30);
  } else if (B.garage) {
    g.settings.car = B.garage;
    g.toGarage();
    g.orbit.speed = 0; g.orbit.a = 0.9;
  } else if (B.title) {
    g.toTitle();
    g.orbit.speed = 0; g.orbit.a = B.title.a;
    g.traffic.reset(-30, -30, null); g.peds.reset(-30, -30);
    g.sim(1.0, 1 / 30);
  } else {
    let p = B.cam, l = B.look;
    if (B.fair) { const f = g.town.landmarks.find((m) => m.name === 'Ferris Wheel'); l = [f.x, 12, f.z]; p = [f.x - 44, 9, f.z - 38]; }
    g.state = 'menu';
    g.focus.set(l[0], 0, l[2]);
    g.traffic.reset(l[0], l[2], null); g.peds.reset(l[0], l[2]);
    fixed(p, l);
    g.sim(1.0, 1 / 30);
    if (B.closeup) {
      // the nearest townsperson to the fountain who is out and about
      let best = null, bd = 1e9;
      for (const q of g.peds.list) { if (q.state === 'off') continue; const d = (q.x - l[0]) ** 2 + (q.z - l[2]) ** 2; if (d < bd) { bd = d; best = q; } }
      if (best) { const a = 0.7; fixed([best.x + Math.sin(a) * B.closeup, best.y + 1.6, best.z + Math.cos(a) * B.closeup], [best.x, best.y + 0.9, best.z]); info = `townsperson ${best.sp} at ${best.x.toFixed(1)},${best.z.toFixed(1)}`; }
    }
  }
  // two fixed steps of rendering (props, animations, shadow follow), then a final frame with the grain fixed
  for (let k = 0; k < 2; k++) g.render(1 / 30, 1000 + k * 33);
  if (G.grade) G.grade.uniforms.time.value = 0;
  const r = G.r, ar = r.info.autoReset;
  r.info.autoReset = false; r.info.reset();       // count every pass of the final frame
  // vertices: what each draw covers (a town chunk's run, an instanced model times its copies); programs: the
  // shader programs the frame uses, and every program compiled so far
  let verts = 0; const mats = new Set();
  const rbd = r.renderBufferDirect;
  r.renderBufferDirect = function (camera, scene, geometry, material, object) {
    const dr = geometry.drawRange, u = object.userData;
    if (dr.count > 0 && dr.start < 1e8) {
      let v = geometry.attributes.position.count;
      if (u && u.lod0) v = dr.start === u.lod0[0] ? u.verts[0] : dr.start === u.shadow[0] && dr.count === u.shadow[1] ? u.verts[2] : u.verts[1];
      if (object.isInstancedMesh) v *= object.count;
      verts += v; mats.add(material);
    }
    return rbd.apply(this, arguments);
  };
  try { g.render(0, 1100); } finally { r.renderBufferDirect = rbd; }
  const progs = new Set();
  for (const m of mats) { const p = r.properties.get(m).currentProgram; if (p) progs.add(p); }
  const calls = r.info.render.calls, tris = r.info.render.triangles;
  r.info.autoReset = ar;
  return { id, info, calls, tris, verts, programs: progs.size, programsAll: r.info.programs.length, dpr: G.dpr || r.getPixelRatio(), quality: G.quality };
}

(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  for (const tier of TIERS) {
    const dir = path.join(OUT, tier);
    fs.mkdirSync(dir, { recursive: true });
    const page = await browser.newPage({ viewport: { width: W, height: H }, deviceScaleFactor: DPR });
    await page.addInitScript(INIT);
    const logs = [];
    page.on('pageerror', (e) => logs.push('pageerror ' + e.message));
    page.on('console', (m) => { if (m.type() === 'error') logs.push('console ' + m.text().slice(0, 300)); });
    const t0 = Date.now();
    await page.goto(`http://localhost:${PORT}/index.html?q=${tier}`);
    await page.waitForFunction(() => window.__ready === true, null, { timeout: 240000 });
    const loadMs = Date.now() - t0;   // to the title, in this headless browser (the first tier loads cold)
    const town = await page.evaluate(() => {
      // Town geometry: LOD0 chunks, LOD1 (far-detail) chunks, the instanced tree and traffic light models,
      // and the countryside. Bytes come from geometry.userData.bytes once the CPU copies are released.
      const T = window.__wtr.town;
      const stat = (geos) => {
        let verts = 0, idx = 0, maxV = 0, bytes = 0;
        for (const geo of geos) {
          const v = geo.attributes.position.count; verts += v; maxV = Math.max(maxV, v);
          idx += geo.index ? geo.index.count : v;
          if (geo.userData.bytes) bytes += geo.userData.bytes;
          else { for (const a of Object.values(geo.attributes)) bytes += a.array.byteLength; if (geo.index) bytes += geo.index.array.byteLength; }
        }
        return { meshes: geos.length, verts, tris: idx / 3, maxChunkVerts: maxV, MB: +(bytes / 1e6).toFixed(2) };
      };
      if (!T.chunks) return { lod0: stat(T.meshes.map((m) => m.geometry)) };
      // chunk meshes hold both levels: count each level's vertices and triangles from the mesh's runs
      const chunks = T.meshes.filter((m) => m.userData.lod0);
      const lvl = (k) => ({ verts: chunks.reduce((a, m) => a + m.userData.verts[k], 0), tris: chunks.reduce((a, m) => a + m.userData.tris[k], 0), maxChunkVerts: Math.max(...chunks.map((m) => m.userData.verts[k])) });
      const all = stat(chunks.map((m) => m.geometry));
      const lod0 = lvl(0), lod1 = lvl(1);
      const pieces = stat(Object.values(T.pieces.models));
      const country = stat(T.meshes.filter((m) => !m.userData.lod0).map((m) => m.geometry));
      const inst = {}; for (const [k, m] of Object.entries(T.pieces.meshes)) inst[k] = m.instanceMatrix.count;
      return { chunks: { meshes: all.meshes, verts: all.verts, maxMeshVerts: all.maxChunkVerts, MB: all.MB }, lod0, lod1, pieces, country, instances: inst, MB: +(all.MB + pieces.MB).toFixed(2) };
    });
    const counts = { tier, loadMs, town, shots: [] };
    for (const id of IDS) {
      const B = BOOKMARKS[id];
      if (!B) { logs.push('unknown bookmark ' + id); continue; }
      const res = await page.evaluate(([fn, id, B]) => (0, eval)(`(${fn})`)(id, B), [scene.toString(), id, B]);
      await page.waitForTimeout(50);
      await page.screenshot({ path: path.join(dir, `${id}.png`) });
      counts.shots.push({ ...res, what: B.what });
      process.stdout.write(`${tier} ${id} ${res.calls ?? ''} calls ${res.tris ?? ''} tris ${res.verts ?? ''} verts ${res.programs ?? ''} programs ${res.info}\n`);
    }
    fs.writeFileSync(path.join(dir, 'counts.json'), JSON.stringify(counts, null, 1));
    console.log(`${tier}: town ${JSON.stringify(town)} in ${((Date.now() - t0) / 1000).toFixed(0)} s${logs.length ? '\n' + logs.join('\n') : ''}`);
    await page.close();
  }
  await browser.close();
})();
