// The stunt park: a quilted play mat far out past the countryside, with a track of padded felt road on
// giant cotton-reel pillars, candy-striped cushion rails, speed pads, and giant sewing-box toys lying about.
// One park (one track) is built at a time; it stays built between races on the same track.
import * as THREE from 'three';
import { PlushBuilder, style, TRS, col } from './plushgeo.js';
import { FAB, PAT, SEAM } from './fabric.js';
import { buildTrack, DS, F_SURF, F_RAIL, F_LOOP, F_PAD, F_GAP } from './trackgeo.js';
import { STUNT_TRACKS, PARK } from './stunttracks.js';
import { RNG } from './util.js';
import { THEME_LOOK, drawTunnel, drawHill, drawProp, drawGround } from './stunthemes.js';
import { placeHills, placeProps, placeArena, tunnelRuns, seedOf } from './stuntplace.js';

const CH = 48;        // metres of road per mesh chunk (so the camera can skip the ones it can't see)
const TH = 1.1;       // thickness of the road slab
const SH = 0.75;      // the shoulder each side of the road, where the rails sit
const PALETTES = {
  loom: { side: '#3d7fd9', rail: '#e84a5f', rail2: '#fff6e0', pipe: '#f2c14e', thread: ['#e84a5f', '#2a9d8f', '#f2c14e', '#7fc8f0', '#c3aed6'] },
  bobbin: { side: '#8a63d2', rail: '#2a9d8f', rail2: '#fff6e0', pipe: '#f7a1c4', thread: ['#f7a1c4', '#8a63d2', '#90be6d', '#f2c14e', '#7fc8f0'] },
  thimble: { side: '#e8772e', rail: '#3d7fd9', rail2: '#fff6e0', pipe: '#90be6d', thread: ['#3d7fd9', '#e8772e', '#f2c14e', '#e84a5f', '#90be6d'] },
  button: { side: '#2a9d8f', rail: '#f2a541', rail2: '#fff6e0', pipe: '#e84a5f', thread: ['#f2a541', '#2a9d8f', '#e84a5f', '#8a63d2', '#7fc8f0'] },
  pincushion: { side: '#d6343f', rail: '#2a9d8f', rail2: '#fff6e0', pipe: '#f2c14e', thread: ['#d6343f', '#f2c14e', '#2a9d8f', '#7fc8f0', '#c3aed6'] },
  zipper: { side: '#f2c14e', rail: '#2a2d43', rail2: '#fff6e0', pipe: '#e84a5f', thread: ['#2a2d43', '#f2c14e', '#e84a5f', '#7fc8f0', '#90be6d'] },
  slalom: { side: '#c3aed6', rail: '#e84a5f', rail2: '#fff6e0', pipe: '#2a9d8f', thread: ['#e84a5f', '#c3aed6', '#7fc8f0', '#f2c14e', '#2a9d8f'] },
  rolling: { side: '#90be6d', rail: '#f7a1c4', rail2: '#fff6e0', pipe: '#8a63d2', thread: ['#90be6d', '#f7a1c4', '#f2c14e', '#3d7fd9', '#ff8a3d'] },
  yoyo: { side: '#ff8a3d', rail: '#2a9d8f', rail2: '#fff6e0', pipe: '#f2c14e', thread: ['#ff8a3d', '#2a9d8f', '#e84a5f', '#7fc8f0', '#c3aed6'] },
  thread: { side: '#7fc8f0', rail: '#f2c14e', rail2: '#2a2d43', pipe: '#f7a1c4', thread: ['#f2c14e', '#7fc8f0', '#e84a5f', '#90be6d', '#8a63d2'] },
  gate: { side: '#9be7a6', rail: '#1d3b2f', rail2: '#fff6e0', pipe: '#e84a5f', thread: ['#1d3b2f', '#9be7a6', '#f2c14e', '#e84a5f', '#7fc8f0'] },
  double: { side: '#ffb4a2', rail: '#5c2a4a', rail2: '#fff6e0', pipe: '#2a9d8f', thread: ['#5c2a4a', '#ffb4a2', '#f2c14e', '#7fc8f0', '#90be6d'] },
  crest: { side: '#a5d8ff', rail: '#274c77', rail2: '#fff6e0', pipe: '#f2c14e', thread: ['#274c77', '#a5d8ff', '#e84a5f', '#f7a1c4', '#2a9d8f'] },
  twin: { side: '#ffd6a5', rail: '#6d2e46', rail2: '#fff6e0', pipe: '#3d7fd9', thread: ['#6d2e46', '#ffd6a5', '#3d7fd9', '#90be6d', '#c3aed6'] },
  summit: { side: '#cdb4db', rail: '#2b2d42', rail2: '#fff6e0', pipe: '#f2a541', thread: ['#2b2d42', '#cdb4db', '#f2a541', '#e84a5f', '#7fc8f0'] },
  triple: { side: '#ffadad', rail: '#3d2c8d', rail2: '#fff6e0', pipe: '#f2c14e', thread: ['#3d2c8d', '#ffadad', '#f2c14e', '#7fc8f0', '#90be6d'] },
  gatekeep: { side: '#bde0fe', rail: '#0b3954', rail2: '#fff6e0', pipe: '#e84a5f', thread: ['#0b3954', '#bde0fe', '#e84a5f', '#f2c14e', '#2a9d8f'] },
  climbdrop: { side: '#ffd166', rail: '#06d6a0', rail2: '#fff6e0', pipe: '#8a63d2', thread: ['#06d6a0', '#ffd166', '#8a63d2', '#e84a5f', '#7fc8f0'] },
  loopline: { side: '#caffbf', rail: '#9d4edd', rail2: '#fff6e0', pipe: '#f2a541', thread: ['#9d4edd', '#caffbf', '#f2a541', '#3d7fd9', '#e84a5f'] },
  finale: { side: '#fdffb6', rail: '#e63946', rail2: '#2b2d42', pipe: '#3d7fd9', thread: ['#e63946', '#fdffb6', '#3d7fd9', '#2a9d8f', '#f2c14e'] }
};

let cur = null;
// the park for stunt track `id`, built if it isn't already: { id, track, group, map }
export function stuntPark(scene, mats, id, grav) {
  if (cur && cur.id === id) { cur.group.visible = true; return cur; }
  dropPark(scene);
  const def = STUNT_TRACKS[id];
  const track = buildTrack(def, grav);
  const group = new THREE.Group();
  const pal = PALETTES[id] || PALETTES.loom;
  buildRoad(group, track, mats.plain, pal, new Set(def.pieces.flatMap((p, i) => (p.deco === 'buttons' ? [i] : []))));
  const decor = buildDecor(group, track, def, mats.plain, pal);
  // a themed park has its own ground, hills, props and tunnels; the other parks keep the quilted mat and its toys
  let info = null;
  if (def.theme && THEME_LOOK[def.theme]) info = buildThemeGround(group, track, def, id, mats.plain, decor);
  else buildGround(group, track, mats.plain, decor);
  scene.add(group);
  cur = { id, track, group, map: drawMap(track), chunks: group.children.filter((m) => m.userData.chunk), info };
  return cur;
}
// Pieces of road wholly past `far` aren't drawn. On Low, `far` is the end of the fog: a long track seen end to
// end would otherwise draw every piece in view, more than Low can afford (past the fog they'd only show as
// fog-coloured outlines against the sky, which the other levels keep).
export function cullPark(cam, far) {
  if (!cur) return;
  for (const m of cur.chunks) { const s = m.geometry.boundingSphere; m.visible = cam.position.distanceTo(s.center) - s.radius < far; }
}
export function hidePark() { if (cur) cur.group.visible = false; }
export function dropPark(scene) {
  if (!cur) return;
  scene.remove(cur.group);
  cur.group.traverse((o) => { if (o.geometry) o.geometry.dispose(); });
  cur = null;
}

// ---------------------------------------------------------------- the road
// noPillars: pieces held up by something else (their landmark)
function buildRoad(group, tr, mat, pal, noPillars) {
  const road = style({ color: '#5e5b66', fab: FAB.CORD, pat: PAT.ROAD, pp: [0, 0, 1, 0], seam: SEAM.NONE, scale: 1.4 });
  const side = style({ color: pal.side, fab: FAB.FELT, seam: SEAM.STITCHED });
  const shoulder = style({ color: '#fff3dc', fab: FAB.FELT, seam: SEAM.STITCHED });
  const under = style({ color: '#fff3dc', fab: FAB.FLEECE, pat: PAT.QUILT, pp: [2.2, 0, 0, 0], seam: SEAM.STITCHED });
  const rail = style({ color: pal.rail, fab: FAB.FLEECE, pat: PAT.STRIPES, pp: [1.4, ...col(pal.rail2)], seam: SEAM.STITCHED });
  const pipe = style({ color: pal.pipe, fab: FAB.KNIT, seam: SEAM.NONE });
  const pad = style({ color: '#ffd23f', fab: FAB.VINYL, seam: SEAM.NONE });
  const P = tr.P, T = tr.T, N = tr.N, B = tr.B, n = tr.n;
  const at = (i, d, h) => [P[i * 3] + B[i * 3] * d + N[i * 3] * h, P[i * 3 + 1] + B[i * 3 + 1] * d + N[i * 3 + 1] * h, P[i * 3 + 2] + B[i * 3 + 2] * d + N[i * 3 + 2] * h];
  const nb = (i, b, nn) => [B[i * 3] * b + N[i * 3] * nn, B[i * 3 + 1] * b + N[i * 3 + 1] * nn, B[i * 3 + 2] * b + N[i * 3 + 2] * nn];
  const chev = chevronGeo();
  const rng = new RNG(7);
  for (let c0 = 0; c0 < n - 1; c0 += CH) {
    const c1 = Math.min(n - 1, c0 + CH);
    const b = new PlushBuilder();
    // runs of road (gaps have none), and within them runs with and without rails
    for (let i = c0; i < c1;) {
      if (!(tr.fl[i] & F_SURF)) { i++; continue; }
      let j = i; while (j < c1 && tr.fl[j + 1] & F_SURF) j++;
      if (j === i) { i++; continue; }
      const L = (j - i) * DS;
      // the slab: the road, a cream shoulder each side (where the rails sit), blue sides, a quilted underside
      sweep(b, i, j, road, (k) => { const hw = tr.hw[k]; return [[at(k, hw, 0), nb(k, 0, 1), 0, 2 * hw], [at(k, -hw, 0), nb(k, 0, 1), 2 * hw, 2 * hw]]; }, tr.len, 0, true);
      sweep(b, i, j, shoulder, (k) => { const hw = tr.hw[k]; return [[at(k, hw + SH, 0), nb(k, 0, 1), 0], [at(k, hw, 0), nb(k, 0, 1), SH]]; }, L, SH);
      sweep(b, i, j, shoulder, (k) => { const hw = tr.hw[k]; return [[at(k, -hw, 0), nb(k, 0, 1), 0], [at(k, -hw - SH, 0), nb(k, 0, 1), SH]]; }, L, SH);
      sweep(b, i, j, side, (k) => { const w = tr.hw[k] + SH; return [[at(k, -w, 0), nb(k, -1, 0), TH], [at(k, -w, -TH), nb(k, -1, 0), 0]]; }, L, TH);
      sweep(b, i, j, side, (k) => { const w = tr.hw[k] + SH; return [[at(k, w, -TH), nb(k, 1, 0), 0], [at(k, w, 0), nb(k, 1, 0), TH]]; }, L, TH);
      sweep(b, i, j, under, (k) => { const w = tr.hw[k] + SH; return [[at(k, -w, -TH), nb(k, 0, -1), 0], [at(k, w, -TH), nb(k, 0, -1), 2 * w]]; }, L, 2 * tr.hw[i] + 2 * SH);
      // edges: cushion rails, or a knitted piping along the slab's edge where the road is open
      for (let a = i; a < j;) {
        const railed = !!(tr.fl[a] & F_RAIL);
        let e = a; while (e < j && !!(tr.fl[e + 1] & F_RAIL) === railed) e++;
        if (e > a) for (const sd of [-1, 1]) {
          if (railed) ring(b, a, e, rail, at, nb, tr, sd, 0.4, 0.3, 0.5, 8);
          else ring(b, a, e, pipe, at, nb, tr, sd, SH, 0.18, 0.18, 6);
        }
        a = e === a ? a + 1 : e;
      }
      i = j;
    }
    // speed pads: big yellow chevrons on the road
    for (let i = c0; i < c1; i++) {
      if (!(tr.fl[i] & F_PAD) || (i > 0 && tr.fl[i - 1] & F_PAD)) continue;
      for (const o of [1.5, 5, 8.5]) b.geometry(chev, pad, frameMatrix(tr, i + o, 0, 0.04), 1);
    }
    // cotton-reel pillars under the road (but never down through another stretch of it, as under a spiral)
    for (let i = c0; i < c1; i++) {
      if (i % 34 !== 17 || !(tr.fl[i] & F_SURF) || tr.fl[i] & F_LOOP || N[i * 3 + 1] < 0.85 || noPillars.has(tr.piece[i])) continue;
      const x = P[i * 3], z = P[i * 3 + 2], top = P[i * 3 + 1] - TH * N[i * 3 + 1] - 0.15;
      if (top < 3 || roadBelow(tr, i, x, z, top)) continue;
      reel(b, x, z, top, rng.pick(pal.thread));
    }
    if (!b.vcount) continue;
    const m = new THREE.Mesh(b.build(), mat);
    m.castShadow = true; m.receiveShadow = true; m.userData.chunk = true;
    group.add(m);
  }
  // red chevrons up each jump's kicker, and a big cushion at the very end of the road
  const f = new PlushBuilder();
  const warn = style({ color: '#e84a5f', fab: FAB.VINYL, seam: SEAM.NONE });
  for (let i = 1; i < n; i++) {
    if (!(tr.fl[i] & F_GAP) || tr.fl[i - 1] & F_GAP) continue;
    for (const o of [26, 17, 8]) f.geometry(chev, warn, frameMatrix(tr, i - o, 0, 0.04), 1);
  }
  const hw = tr.hw[n - 1] + SH;
  f.box({ w: 2 * hw, h: 3.2, d: 2.4, r: 1, puff: 0.5, seg: 1.5, style: style({ color: pal.rail, fab: FAB.FLEECE, pat: PAT.STRIPES, pp: [1.4, ...col(pal.rail2)], seam: SEAM.STITCHED }), m: frameMatrix(tr, (n - 2) * DS, 0, 1.6) });
  const m = new THREE.Mesh(f.build(), mat);
  m.castShadow = true; m.receiveShadow = true;
  group.add(m);
}

// a strip along samples i..j: prof(k) gives the cross-section points [pos, normal, t, panel height?] (clockwise
// seen from behind, so faces point out); panel coordinates run along the strip (from 0, or the road's own s) and across
function sweep(b, i, j, S, prof, panelL, panelT, globalS = false) {
  const start = b.vcount; let cnt = 0, rows = 0;
  for (let k = i; k <= j; k++) {
    const pts = prof(k); cnt = pts.length;
    for (const [p, nn, t, ph] of pts) b._vert(p, nn, globalS ? k * DS : (k - i) * DS, t, panelL, ph ?? panelT, S, null, null);
    rows++;
  }
  for (let r = 0; r < rows - 1; r++) for (let q = 0; q < cnt - 1; q++) {
    const v0 = start + r * cnt + q, v1 = v0 + 1, v2 = v0 + cnt + 1, v3 = v0 + cnt;
    b.idx.push(v0, v1, v2, v0, v2, v3);
  }
}
// a padded tube along one edge (sd: -1 right, 1 left), centred `out` past the edge and `up` above the road
function ring(b, i, j, S, at, nb, tr, sd, out, rx, ry, segs) {
  const circ = Math.PI * (rx + ry);
  sweep(b, i, j, S, (k) => {
    const hw = tr.hw[k], pts = [];
    for (let q = 0; q <= segs; q++) {
      const a = (q / segs) * Math.PI * 2 + Math.PI; // the seam underneath
      const sx = -Math.sin(a), cy = Math.cos(a);
      const len = Math.hypot(sx / rx, cy / ry);
      pts.push([at(k, sd * (hw + out) + sx * rx, ry + 0.02 + cy * ry), nb(k, sx / rx / len, cy / ry / len), (q / segs) * circ]);
    }
    return pts;
  }, 0, circ);
}
// placing a model on the road: x across (left), y up, z along
const _mm = new THREE.Matrix4(), _bx = new THREE.Vector3(), _by = new THREE.Vector3(), _bz = new THREE.Vector3();
function frameMatrix(tr, s, d, h) {
  const i = Math.min(tr.n - 1, Math.round(s / DS)), P = tr.P, B = tr.B, N = tr.N, T = tr.T;
  _bx.set(B[i * 3], B[i * 3 + 1], B[i * 3 + 2]); _by.set(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]); _bz.set(T[i * 3], T[i * 3 + 1], T[i * 3 + 2]);
  _mm.makeBasis(_bx, _by, _bz);
  _mm.setPosition(P[i * 3] + _bx.x * d + _by.x * h, P[i * 3 + 1] + _bx.y * d + _by.y * h, P[i * 3 + 2] + _bx.z * d + _by.z * h);
  return _mm.clone();
}
function chevronGeo() {
  const sh = new THREE.Shape();
  sh.moveTo(-4.2, -0.9); sh.lineTo(0, 1.3); sh.lineTo(4.2, -0.9); sh.lineTo(4.2, 0.4); sh.lineTo(0, 2.6); sh.lineTo(-4.2, 0.4); sh.closePath();
  const g = new THREE.ExtrudeGeometry(sh, { depth: 0.06, bevelEnabled: false });
  g.rotateX(Math.PI / 2); g.translate(0, 0.06, 0); // flat on the road, pointing along +z
  return g;
}
// a giant cotton reel holding the road up
function reel(b, x, z, top, thread) {
  const wood = style({ color: '#d9b48f', fab: FAB.FELT, seam: SEAM.STITCHED });
  const yarn = style({ color: thread, fab: FAB.KNIT, seam: SEAM.NONE, scale: 0.6 });
  const H = top;
  b.cyl({ r: 1.15, h: H - 1, rr: 0.1, n: 14, style: yarn, cap: false, m: TRS(x, H / 2, z) });
  b.cyl({ r: 2.0, h: 0.55, rr: 0.18, n: 16, style: wood, capBottom: wood, m: TRS(x, 0.28, z) });
  b.cyl({ r: 2.0, h: 0.55, rr: 0.18, n: 16, style: wood, capBottom: wood, m: TRS(x, H - 0.28, z) });
}

// is there road (other than near sample i) under the point (x, z) and below height `top`?
function roadBelow(tr, i, x, z, top) {
  const P = tr.P;
  for (let j = 0; j < tr.n; j += 2) {
    if (Math.abs(j - i) < 40 || P[j * 3 + 1] > top + 1) continue;
    const r = tr.hw[j] + SH + 3;
    if ((P[j * 3] - x) ** 2 + (P[j * 3 + 2] - z) ** 2 < r * r) return true;
  }
  return false;
}

// ---------------------------------------------------------------- landmarks a piece asks for (deco)
// 'reel': a giant cotton reel in the middle of a spiral; 'thimble': a giant thimble beside a jump; 'pincushion':
// a giant tomato pincushion stuck with pins in the middle of a corkscrew; 'buttons': a stack of giant buttons
// holding up a stretch of road (an island between jumps); 'needle': a giant sewing needle stuck in the felt beside a
// bend; 'yoyo': a giant yo-yo lying beside a drop; 'pompom': a giant knitted pompom in the middle of a corkscrew.
// Returns their footprints [x, z, r] so the toys keep clear.
function buildDecor(group, tr, def, mat, pal) {
  const b = new PlushBuilder(), out = [];
  def.pieces.forEach((p, pi) => {
    if (!p.deco) return;
    let n = 0, cx = 0, cz = 0, top = 0;
    for (let i = 0; i < tr.n; i++) if (tr.piece[i] === pi) { cx += tr.P[i * 3]; cz += tr.P[i * 3 + 2]; top = Math.max(top, tr.P[i * 3 + 1]); n++; }
    if (!n) return;
    cx /= n; cz /= n;
    if (p.deco === 'reel') {
      // in the middle of the spiral, as wide as the road round it allows
      [cx, cz] = spiralCentre(tr, pi, p);
      const H = top + 8;
      let near = 1e9;
      for (let i = 0; i < tr.n; i++) if (!(tr.fl[i] & F_GAP) && tr.P[i * 3 + 1] < H + 6) near = Math.min(near, Math.hypot(tr.P[i * 3] - cx, tr.P[i * 3 + 2] - cz) - tr.hw[i] - SH);
      const R = Math.max(8, (near - 3) / 1.32);
      const wood = style({ color: '#d9b48f', fab: FAB.FELT, seam: SEAM.STITCHED, scale: 3 });
      b.cyl({ r: R, h: H - 6, rr: 0.5, n: 40, style: style({ color: pal.thread[0], fab: FAB.KNIT, seam: SEAM.NONE, scale: 5 }), cap: false, m: TRS(cx, H / 2, cz) });
      for (const y of [1.6, H - 1.6]) b.cyl({ r: R * 1.32, h: 3.2, rr: 1, n: 44, style: wood, capBottom: wood, m: TRS(cx, y, cz) });
      // the end of the thread trailing off round the reel
      b.cyl({ r: R * 0.35, h: 0.8, rr: 0.3, n: 24, style: wood, m: TRS(cx, H + 0.4, cz) });
      out.push([cx, cz, R * 1.32]);
    } else if (p.deco === 'thimble') {
      // beside the gap (to the left, so cars that fall short drop past it) and as tall as the jump
      const i = tr.piece.indexOf(pi) + Math.floor(n / 2), r = 19, h = Math.max(30, top + 2), side = r + 18;
      const x = cx + tr.B[i * 3] * side, z = cz + tr.B[i * 3 + 2] * side;
      b.cyl({ r, h, rr: r * 0.4, n: 40, style: style({ color: '#cfd2dc', fab: FAB.VINYL, pat: PAT.DOTS, pp: [r * 0.1, r * 0.03, 0, 0], seam: SEAM.NONE }), m: TRS(x, h / 2, z) });
      b.cyl({ r: r * 1.04, h: 2.4, rr: 0.8, n: 40, style: style({ color: '#b7bccb', fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(x, 1.2, z) });
      out.push([x, z, r * 1.1]);
    } else if (p.deco === 'pincushion') {
      [cx, cz] = spiralCentre(tr, pi, p);
      out.push(pincushion(b, tr, cx, cz));
    } else if (p.deco === 'buttons') {
      // under the middle of the island, from the floor up to the slab's underside
      const i = tr.piece.indexOf(pi) + Math.floor(n / 2), ix = tr.P[i * 3], iz = tr.P[i * 3 + 2], topY = tr.P[i * 3 + 1] - TH;
      const rng = new RNG(pi * 7 + 3);
      const cols = ['#e84a5f', '#f2c14e', '#2a9d8f', '#7fc8f0', '#c3aed6', '#f7a1c4', '#90be6d', '#ff8a3d'];
      for (let y = 0; y < topY - 0.2;) {
        const h = Math.min(rng.range(1.6, 2.6), topY - y), r = rng.range(5, 6.4), c = rng.pick(cols);
        const face = style({ color: c, fab: FAB.VINYL, pat: PAT.BUTTON, pp: [r * 0.2, r * 0.1, r, 0], seam: SEAM.NONE });
        b.cyl({ r, h, rr: Math.min(0.6, h * 0.3), n: 28, style: style({ color: c, fab: FAB.VINYL, seam: SEAM.NONE }), cap: face, capBottom: face, m: TRS(ix + rng.range(-0.35, 0.35), y + h / 2, iz + rng.range(-0.35, 0.35), rng.range(0, 6.28)) });
        y += h;
      }
      out.push([ix, iz, 7]);
    } else if (p.deco === 'needle') {
      // a giant sewing needle stuck point-down in the felt, on the outside of a bend (where a car sees it coming)
      const i = tr.piece.indexOf(pi) + Math.floor(n / 2), off = -Math.sign(p.ang) * (tr.hw[i] + SH + 10);
      const x = tr.P[i * 3] + tr.B[i * 3] * off, z = tr.P[i * 3 + 2] + tr.B[i * 3 + 2] * off, H = tr.P[i * 3 + 1] + 16;
      const steel = style({ color: '#cfd2dc', fab: FAB.VINYL, seam: SEAM.NONE });
      b.cyl({ r: 1, h: H, rr: 0.3, n: 14, style: steel, cap: false, m: TRS(x, H / 2, z) });
      b.geometry(new THREE.ConeGeometry(1, 3.5, 14, 1), steel, TRS(x, 1.75, z, 0, Math.PI), 1); // the point
      b.geometry(new THREE.TorusGeometry(2.2, 0.4, 8, 20), steel, TRS(x, H - 3, z, 0, Math.PI / 2), 1); // the eye
      out.push([x, z, 3]);
    } else if (p.deco === 'yoyo') {
      // a giant yo-yo lying flat on the felt beside the drop: two discs with the axle between them
      const i = tr.piece.indexOf(pi) + Math.floor(n / 2), R = 9, side = tr.hw[i] + SH + 20;
      const x = tr.P[i * 3] + tr.B[i * 3] * side, z = tr.P[i * 3 + 2] + tr.B[i * 3 + 2] * side;
      const disc = style({ color: '#e84a5f', fab: FAB.VINYL, pat: PAT.DOTS, pp: [R * 0.12, R * 0.03, 0, 0], seam: SEAM.NONE });
      const axle = style({ color: '#cfd2dc', fab: FAB.VINYL, seam: SEAM.NONE });
      b.cyl({ r: R, h: 2.4, rr: 0.8, n: 32, style: disc, m: TRS(x, 1.2, z) });
      b.cyl({ r: 1.8, h: 2.4, rr: 0.4, n: 16, style: axle, m: TRS(x, 3.6, z) });
      b.cyl({ r: R, h: 2.4, rr: 0.8, n: 32, style: disc, m: TRS(x, 6, z) });
      out.push([x, z, R + 2]);
    } else if (p.deco === 'pompom') {
      // a giant knitted pompom sitting in the middle of a corkscrew: as big as the road round it allows
      [cx, cz] = spiralCentre(tr, pi, p);
      const R = fitBall(tr, cx, cz, 1);
      b.sphere({ r: R, w: 40, h: 20, style: style({ color: pal.thread[0], fab: FAB.KNIT, seam: SEAM.NONE, scale: 3 }), m: TRS(cx, R, cz) });
      out.push([cx, cz, R + 4]);
    }
  });
  if (b.vcount) {
    const m = new THREE.Mesh(b.build(), mat);
    m.castShadow = true; m.receiveShadow = true;
    group.add(m);
  }
  return out;
}

// the middle of a spiral (or corkscrew) piece: the centre of its tightest part
function spiralCentre(tr, pi, p) {
  const turn = (i) => { const d = tr.yaw[i + 1] - tr.yaw[i]; return Math.abs(Math.atan2(Math.sin(d), Math.cos(d))) / Math.max(0.2, Math.cos(tr.pitch[i])); };
  let kmax = 0, m = 0, cx = 0, cz = 0;
  for (let i = 0; i < tr.n - 1; i++) if (tr.piece[i] === pi) kmax = Math.max(kmax, turn(i));
  for (let i = 0; i < tr.n - 1; i++) {
    if (tr.piece[i] !== pi || turn(i) < kmax * 0.97) continue;
    const bl = Math.hypot(tr.B[i * 3], tr.B[i * 3 + 2]) || 1, r = Math.sign(p.ang) / (turn(i) * bl);
    cx += tr.P[i * 3] + tr.B[i * 3] * r; cz += tr.P[i * 3 + 2] + tr.B[i * 3 + 2] * r; m++;
  }
  return [cx / m, cz / m];
}

// The biggest ball, squashed to SY on its height, that can sit at (cx, cz) and keep clear of the road (and a car on
// it) at every height. (R is at least 12.)
function fitBall(tr, cx, cz, SY) {
  const n = tr.n, P = tr.P;
  for (let r = 60; r > 12; r--) {
    const cy = r * SY;
    let ok = true;
    for (let i = 0; i < n && ok; i++) {
      if (tr.fl[i] & F_GAP) continue;
      // the widest the ball is between just under the slab and a car's height above the road
      const lo = P[i * 3 + 1] - TH - 0.6 - cy, hi = P[i * 3 + 1] + 3 - cy, k = lo > 0 ? lo : hi < 0 ? hi : 0;
      const w = r * Math.sqrt(Math.max(0, 1 - (k / (r * SY)) ** 2));
      if (w > 0 && Math.hypot(P[i * 3] - cx, P[i * 3 + 2] - cz) - tr.hw[i] - SH - 2.5 < w) ok = false;
    }
    if (ok) return r;
  }
  return 12;
}

// A giant tomato pincushion at (cx, cz): as big as it can be and still keep clear of the road (and a car on it) at
// every height, with a leafy green top and big pins stuck in it (any pin that would reach the road is left out).
function pincushion(b, tr, cx, cz) {
  const SY = 0.78, n = tr.n, P = tr.P;
  const clear = (x, y, z, r) => {
    for (let i = 0; i < n; i += 2) {
      if (tr.fl[i] & F_GAP) continue;
      if (Math.abs(P[i * 3 + 1] - y) < 5 && Math.hypot(P[i * 3] - x, P[i * 3 + 2] - z) < tr.hw[i] + SH + 3 + r) return false;
    }
    return true;
  };
  const R = fitBall(tr, cx, cz, SY);
  const cy = R * SY * 0.97, topY = cy + R * SY;
  b.sphere({ r: R, sy: SY, w: 40, h: 16, gores: 10, style: style({ color: '#d6343f', fab: FAB.SATIN, seam: SEAM.STITCHED, scale: 4 }), m: TRS(cx, cy, cz) });
  // the leafy top and its stalk
  const leaf = style({ color: '#5aa469', fab: FAB.FELT, seam: SEAM.STITCHED, scale: 2 });
  for (let k = 0; k < 6; k++) {
    const a = (k / 6) * Math.PI * 2 + 0.2;
    b.sphere({ r: R * 0.3, sx: 0.32, sy: 0.08, sz: 1, w: 12, h: 6, style: leaf, m: TRS(cx + Math.sin(a) * R * 0.2, topY - R * 0.02, cz + Math.cos(a) * R * 0.2, a, 0.3) });
  }
  b.cyl({ r: R * 0.05, h: R * 0.16, rr: R * 0.02, n: 12, style: leaf, m: TRS(cx, topY + R * 0.06, cz) });
  // pins: steel shafts with bright round heads
  const steel = style({ color: '#cfd2dc', fab: FAB.VINYL, seam: SEAM.NONE });
  const heads = ['#f2c14e', '#7fc8f0', '#fff6e0', '#90be6d', '#c3aed6', '#f7a1c4', '#3d7fd9', '#ff8a3d'];
  const q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0), dir = new THREE.Vector3(), one = new THREE.Vector3(1, 1, 1);
  for (let k = 0; k < 9; k++) {
    const a = k * 0.698 + 0.35, lat = 0.62 + (k % 3) * 0.14, el = 0.95 + (k % 4) * 0.13;
    const bx = cx + Math.cos(lat) * R * Math.cos(a), by = cy + Math.sin(lat) * R * SY, bz = cz + Math.cos(lat) * R * Math.sin(a);
    dir.set(Math.cos(el) * Math.cos(a), Math.sin(el), Math.cos(el) * Math.sin(a));
    const L = R * 0.42, inside = R * 0.15, hr = R * 0.065;
    const hx = bx + dir.x * (L + hr * 0.8), hy = by + dir.y * (L + hr * 0.8), hz = bz + dir.z * (L + hr * 0.8);
    if (!clear(hx, hy, hz, hr) || !clear(bx + dir.x * L * 0.5, by + dir.y * L * 0.5, bz + dir.z * L * 0.5, 1)) continue;
    q.setFromUnitVectors(up, dir);
    const mid = new THREE.Vector3(bx + dir.x * (L - inside) / 2, by + dir.y * (L - inside) / 2, bz + dir.z * (L - inside) / 2);
    b.cyl({ r: 0.25 + R * 0.01, h: L + inside, rr: 0.1, n: 8, style: steel, m: new THREE.Matrix4().compose(mid, q, one) });
    b.sphere({ r: hr, w: 14, h: 9, style: style({ color: heads[k % heads.length], fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(hx, hy, hz) });
  }
  return [cx, cz, R + 4];
}

// ---------------------------------------------------------------- the play mat and its toys
function buildGround(group, tr, mat, decor = []) {
  const b = new PlushBuilder();
  const R = 1500;
  b.flat({ x0: PARK.x - R, z0: PARK.z - R, x1: PARK.x + R, z1: PARK.z + R, y: 0, seg: 100, st: 'world', style: style({ color: '#ffffff', fab: FAB.WEAVE, pat: PAT.PATCHWORK, pp: [34, 0, 0, 0], seam: SEAM.NONE, scale: 4 }) });
  const rng = new RNG(11);
  // where the road runs (to keep the toys out from under it)
  const pts = []; for (let i = 0; i < tr.n; i += 8) pts.push([tr.P[i * 3], tr.P[i * 3 + 2]]);
  const clear = (x, z, r) => pts.every(([px, pz]) => (px - x) ** 2 + (pz - z) ** 2 > (r + 14) ** 2);
  let cx = 0, cz = 0; for (const [x, z] of pts) { cx += x; cz += z; } cx /= pts.length; cz /= pts.length;
  const toys = [];
  for (let k = 0; k < 140 && toys.length < 34; k++) {
    const a = rng.range(0, Math.PI * 2), dist = rng.range(60, 900), x = cx + Math.cos(a) * dist, z = cz + Math.sin(a) * dist;
    const r = rng.range(5, 14);
    if (!clear(x, z, r) || toys.some((t) => (t[0] - x) ** 2 + (t[1] - z) ** 2 < (t[2] + r + 6) ** 2) || decor.some((t) => (t[0] - x) ** 2 + (t[1] - z) ** 2 < (t[2] + r + 10) ** 2)) continue;
    toys.push([x, z, r]);
    const kind = rng.int(0, 4), c = rng.pick(['#e84a5f', '#f2c14e', '#2a9d8f', '#7fc8f0', '#c3aed6', '#f7a1c4', '#90be6d', '#ff8a3d']);
    if (kind === 0) { // a ball of yarn
      b.sphere({ r, w: 14, h: 9, style: style({ color: c, fab: FAB.KNIT, seam: SEAM.NONE, scale: 2.5 }), m: TRS(x, r * 0.85, z, rng.range(0, 6), rng.range(-0.4, 0.4)) });
    } else if (kind === 1) { // a sewing button lying flat
      const face = style({ color: c, fab: FAB.VINYL, pat: PAT.BUTTON, pp: [r * 0.2, r * 0.1, r, 0], seam: SEAM.NONE });
      b.cyl({ r, h: r * 0.22, rr: r * 0.08, n: 24, style: style({ color: c, fab: FAB.VINYL, seam: SEAM.NONE }), cap: face, m: TRS(x, r * 0.11, z) });
    } else if (kind === 2) { // a cotton reel
      const h = r * 1.8;
      b.cyl({ r: r * 0.55, h, rr: 0.2, n: 18, style: style({ color: c, fab: FAB.KNIT, seam: SEAM.NONE, scale: 1.5 }), cap: false, m: TRS(x, h / 2, z) });
      for (const y of [0.4, h - 0.4]) b.cyl({ r: r * 0.85, h: 0.8, rr: 0.3, n: 20, style: style({ color: '#d9b48f', fab: FAB.FELT, seam: SEAM.STITCHED }), capBottom: style({ color: '#d9b48f', fab: FAB.FELT }), m: TRS(x, y, z) });
    } else if (kind === 3) { // a pincushion
      b.sphere({ r, sy: 0.7, w: 16, h: 9, gores: 8, style: style({ color: '#e84a5f', fab: FAB.SATIN, seam: SEAM.STITCHED }), m: TRS(x, r * 0.45, z) });
      for (let q = 0; q < 6; q++) {
        const pa = rng.range(0, Math.PI * 2), pr = rng.range(0, r * 0.6);
        b.sphere({ r: r * 0.09, w: 8, h: 6, style: style({ color: rng.pick(['#f2c14e', '#7fc8f0', '#fff6e0']), fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(x + Math.cos(pa) * pr, r * 1.1 + rng.range(0, r * 0.3), z + Math.sin(pa) * pr) });
      }
    } else { // a thimble
      b.cyl({ r: r * 0.6, h: r * 1.1, rr: r * 0.25, n: 18, style: style({ color: '#cfd2dc', fab: FAB.VINYL, pat: PAT.DOTS, pp: [r * 0.12, r * 0.03, 0, 0], seam: SEAM.NONE }), m: TRS(x, r * 0.55, z) });
    }
  }
  // soft quilted hills round the edge
  for (let k = 0; k < 16; k++) {
    const a = (k / 16) * Math.PI * 2 + rng.range(-0.1, 0.1), dist = rng.range(1050, 1300), r = rng.range(120, 220);
    b.sphere({ r, sy: rng.range(0.2, 0.45), w: 18, h: 6, topOnly: true, style: style({ color: rng.pick(['#ffffff', '#f4f0e0', '#e8f4dc']), fab: FAB.WEAVE, pat: PAT.PATCHWORK, pp: [30, 0, 0, 0], seam: SEAM.NONE, scale: 4 }), m: TRS(cx + Math.cos(a) * dist, -2, cz + Math.sin(a) * dist) });
  }
  const m = new THREE.Mesh(b.build(), mat);
  m.receiveShadow = true; m.castShadow = false;
  group.add(m);
}

// a themed park: its own ground, hills (a hill that a road or a tunnel runs into is left out), tunnels and props,
// in place of the quilted mat and its toys. Returns where everything went, for the checks.
function buildThemeGround(group, tr, def, id, mat, decor) {
  const theme = def.theme, look = THEME_LOOK[theme];
  const R = 1500;
  const b = new PlushBuilder();
  drawGround(b, look, PARK.x - R, PARK.z - R, PARK.x + R, PARK.z + R);
  const seed = seedOf(id);
  const tunnels = tunnelRuns(tr, def);
  const { hills } = placeHills(tr, seed, tunnels);
  for (const h of hills) if (!h.clash) drawHill(b, h, look);
  for (const t of tunnels) drawTunnel(b, tr, t, look);
  const box = [PARK.x - R + 50, PARK.z - R + 50, PARK.x + R - 50, PARK.z + R - 50];
  const props = placeProps(tr, theme, seed + 1, hills, decor, tunnels, box);
  for (const p of props) drawProp(b, p, look);
  const arena = placeArena(tr, seed + 2, hills, decor, tunnels, box, props);
  for (const p of arena) drawProp(b, p, look);
  const m = new THREE.Mesh(b.build(), mat);
  m.receiveShadow = true; m.castShadow = false;
  group.add(m);
  return { theme, hills, tunnels, props, decor };
}

// ---------------------------------------------------------------- the minimap's picture of the track
export function drawMap(tr) {
  const k = 0.55, pad = 60;
  let x0 = Infinity, x1 = -Infinity, z0 = Infinity, z1 = -Infinity;
  for (let i = 0; i < tr.n; i++) { const x = tr.P[i * 3], z = tr.P[i * 3 + 2]; x0 = Math.min(x0, x); x1 = Math.max(x1, x); z0 = Math.min(z0, z); z1 = Math.max(z1, z); }
  const c = document.createElement('canvas');
  c.width = Math.ceil((x1 - x0 + 2 * pad) * k); c.height = Math.ceil((z1 - z0 + 2 * pad) * k);
  const g = c.getContext('2d'), ox = -x0 + pad, oz = -z0 + pad;
  g.fillStyle = '#8cc97a'; g.fillRect(0, 0, c.width, c.height);
  const runs = [];
  for (let i = 0; i < tr.n;) {
    if (!(tr.fl[i] & F_SURF)) { i++; continue; }
    let j = i; while (j < tr.n - 1 && tr.fl[j + 1] & F_SURF) j++;
    runs.push([i, j]); i = j + 1;
  }
  const line = (w, col, dash) => {
    g.strokeStyle = col; g.lineWidth = w; g.lineCap = 'round'; g.lineJoin = 'round'; g.setLineDash(dash || []);
    for (const [i, j] of runs) {
      g.beginPath();
      for (let q = i; q <= j; q += 2) { const x = (tr.P[q * 3] + ox) * k, z = (tr.P[q * 3 + 2] + oz) * k; if (q === i) g.moveTo(x, z); else g.lineTo(x, z); }
      g.stroke();
    }
  };
  line(2 * 7 * k + 3, '#3d7fd9');
  line(2 * 7 * k, '#5b5e70');
  line(1, 'rgba(255,240,200,0.55)', [3, 3]);
  g.setLineDash([]);
  return { canvas: c, ox, oz, k };
}
