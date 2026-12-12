// Where a themed stunt park puts its scenery: its hills, the props scattered round the road, and the tunnels
// through mountains and buildings. Plain arithmetic on the track with no drawing, so the checks can run in node.
import { RNG } from './util.js';
import { F_SURF, F_GAP } from './trackgeo.js';

export const CLEAR = 14;        // scenery keeps this far beyond a road's edge
export const HILL_CY = -2;      // the quilted hills sit this low, so their tops show above the mat
export const TUNNEL_OUT = 26;   // a tunnel's roof reaches this far out from the road's centre
export const TUNNEL_FOOT = 38;  // a rock tunnel's outside reaches this far out, where it meets the mat

// what each theme scatters beside its road: [kind, weight]; how many; how far past the road's clearance they reach
export const THEME_PROPS = {
  town: { list: [['house', 4], ['tree', 4], ['church', 1]], count: 120, band: 170 },
  forest: { list: [['pine', 6], ['mushroom', 2], ['stump', 2], ['rock', 1]], count: 150, band: 170 },
  desert: { list: [['cactus', 5], ['rock', 3], ['dune', 1]], count: 90, band: 170 },
  city: { list: [['tower', 5], ['block', 3], ['lamp', 3]], count: 120, band: 170 },
  space: { list: [['planet', 2], ['asteroid', 4], ['star', 12]], count: 100, band: 170 },
  snow: { list: [['snowpine', 6], ['snowman', 2], ['iceberg', 1]], count: 110, band: 170 },
  beach: { list: [['palm', 5], ['umbrella', 3], ['ball', 2]], count: 100, band: 170 },
  stadium: { list: [['stand', 3], ['floodlight', 3], ['flag', 2]], count: 70, band: 170 },
  canyon: { list: [['mesa', 2], ['spire', 3], ['cactus', 2], ['boulder', 3]], count: 80, band: 170 }
};
// the stadium dressing every themed park has beyond its own scenery: grandstands with blue and white seats, floodlight
// masts, flags and glass towers, a little further out than the theme's props
export const ARENA = { list: [['grandstand', 3], ['floodlight', 4], ['flag', 2], ['glass', 2]], count: 60, band: 110 };
// how far each kind of prop reaches from its middle (the road keeps clear of this plus CLEAR)
export const PROP_FOOT = {
  house: 6, church: 6, tree: 4, pine: 4, mushroom: 2.5, stump: 2.5, rock: 4, cactus: 2.5, dune: 12,
  tower: 6, block: 7, lamp: 1.5, planet: 12, asteroid: 3, star: 1.2, snowpine: 4, snowman: 2.5, iceberg: 6,
  palm: 4, umbrella: 3.5, ball: 3, stand: 9, floodlight: 6, flag: 2.5, mesa: 26, spire: 4, boulder: 4,
  grandstand: 40, glass: 12
};

// the middle of a track: the average of its road, sampled every 8 m as the quilted hills always were
export function trackCentre(tr) {
  let cx = 0, cz = 0, m = 0;
  for (let i = 0; i < tr.n; i += 8) { cx += tr.P[i * 3]; cz += tr.P[i * 3 + 2]; m++; }
  return [cx / m, cz / m];
}

// a per-track seed, so the same track always gets the same scenery
export function seedOf(id) {
  let h = 2166136261;
  for (let k = 0; k < id.length; k++) h = Math.imul(h ^ id.charCodeAt(k), 16777619);
  return (h >>> 0) % 1000003 + 17;
}

// how far out from a hill's middle it reaches at height y, plus a margin m; -1 when y is above it all
export function hillReach(h, y, m) {
  const up = y - h.cy, top = h.r * h.sy;
  if (up > top + m) return -1;
  const q = Math.min(1, Math.max(0, up / top));
  return h.r * Math.sqrt(1 - q * q) + m;
}

// sixteen hills in a ring round the track, 1050 to 1300 m from its middle, as the quilted hills always were.
// A hill that the road or a tunnel's rock runs into is marked clash: it is left out.
export function placeHills(tr, seed, tunnels = []) {
  const [cx, cz] = trackCentre(tr);
  const rng = new RNG(seed);
  const hills = [];
  for (let k = 0; k < 16; k++) {
    const a = (k / 16) * Math.PI * 2 + rng.range(-0.1, 0.1), dist = rng.range(640, 860);
    const r = rng.range(120, 220), sy = rng.range(0.3, 0.7);
    hills.push({ x: cx + Math.cos(a) * dist, z: cz + Math.sin(a) * dist, r, sy, cy: HILL_CY, clash: false });
  }
  // the samples a tunnel's rock stands round, which need more room than the road does
  const inTunnel = new Uint8Array(tr.n);
  for (const t of tunnels) inTunnel.fill(1, t.i0, t.i1 + 1);
  for (const h of hills) {
    for (let i = 0; i < tr.n && !h.clash; i++) {
      const m = inTunnel[i] ? TUNNEL_FOOT + CLEAR : tr.fl[i] & F_SURF ? CLEAR : -1;
      if (m < 0) continue;
      const R = hillReach(h, tr.P[i * 3 + 1], m);
      if (R >= 0 && Math.hypot(tr.P[i * 3] - h.x, tr.P[i * 3 + 2] - h.z) < R) h.clash = true;
    }
  }
  return { cx, cz, hills };
}

// the runs of road a piece's tunnel flag covers: consecutive pieces with the same kind make one tunnel
function flagRuns(tr, def) {
  const runs = [];
  for (let i = 0; i < tr.n;) {
    const kind = def.pieces[tr.piece[i]]?.tunnel;
    if (!kind || !(tr.fl[i] & F_SURF) || (tr.fl[i] & F_GAP)) { i++; continue; }
    let j = i;
    while (j + 1 < tr.n && (tr.fl[j + 1] & F_SURF) && !(tr.fl[j + 1] & F_GAP) && def.pieces[tr.piece[j + 1]]?.tunnel === kind) j++;
    runs.push({ i0: i, i1: j, kind }); i = j + 1;
  }
  return runs;
}

// every tunnel of a track: the runs of its pieces tagged with a tunnel kind, merged where they touch
export function tunnelRuns(tr, def) {
  const out = [];
  for (const r of flagRuns(tr, def)) {
    const last = out[out.length - 1];
    if (last && r.i0 <= last.i1 + 10) last.i1 = Math.max(last.i1, r.i1);
    else out.push({ ...r });
  }
  return out;
}

// the scenery of each kind of prop, scattered beside the road (on either side, out to cfg.band metres past its
// clearance), clear of the road, the tunnels, the hills, the landmarks and each other, and inside the box of mat
// [x0, z0, x1, z1]. Returns [{ kind, x, z, foot, s, ry }].
// the scenery of one kind list (cfg: { list, count, band }): clear of the road, the tunnels, the hills, the landmarks,
// the props in avoid and each other, and inside the box of mat
function scatter(tr, cfg, seed, hills, decor, tunnels, box, avoid = []) {
  const rng = new RNG(seed);
  const road = [], inside = [];
  for (let i = 0; i < tr.n; i += 3) if (tr.fl[i] & F_SURF) road.push(i);
  for (const t of tunnels) for (let i = t.i0; i <= t.i1; i += 3) inside.push(i);
  const live = hills.filter((h) => !h.clash);
  const total = cfg.list.reduce((s, [, w]) => s + w, 0);
  const pick = () => {
    let r = rng.range(0, total);
    for (const [k, w] of cfg.list) { if ((r -= w) < 0) return k; }
    return cfg.list[cfg.list.length - 1][0];
  };
  const props = [];
  for (let tries = 0; props.length < cfg.count && tries < 6000; tries++) {
    const kind = pick(), foot = PROP_FOOT[kind];
    const i = road[Math.floor(rng.next() * road.length)], side = rng.next() < 0.5 ? -1 : 1;
    const out = tr.hw[i] + CLEAR + foot + rng.range(0, kind === 'glass' ? cfg.band * 2 : cfg.band);   // towers stand further back
    const hx = -tr.T[i * 3 + 2], hz = tr.T[i * 3], hl = Math.hypot(hx, hz) || 1;
    const x = tr.P[i * 3] + (side * out * hx) / hl, z = tr.P[i * 3 + 2] + (side * out * hz) / hl;
    if (x < box[0] || x > box[2] || z < box[1] || z > box[3]) continue;
    let ok = true;
    for (const i of road) {
      const reach = foot + tr.hw[i] + CLEAR;
      if ((tr.P[i * 3] - x) ** 2 + (tr.P[i * 3 + 2] - z) ** 2 < reach * reach) { ok = false; break; }
    }
    if (ok) for (const i of inside) {
      const reach = foot + TUNNEL_FOOT + CLEAR;
      if ((tr.P[i * 3] - x) ** 2 + (tr.P[i * 3 + 2] - z) ** 2 < reach * reach) { ok = false; break; }
    }
    if (ok) for (const h of live) if (Math.hypot(h.x - x, h.z - z) < h.r + foot + 4) { ok = false; break; }
    if (ok) for (const [dx, dz, dr] of decor) if (Math.hypot(dx - x, dz - z) < dr + foot + 8) { ok = false; break; }
    if (ok) for (const p of props) if (Math.hypot(p.x - x, p.z - z) < p.foot + foot + 3) { ok = false; break; }
    if (ok) for (const p of avoid) if (Math.hypot(p.x - x, p.z - z) < p.foot + foot + 3) { ok = false; break; }
    if (!ok) continue;
    // a grandstand turns to face the road it stands beside; anything else turns at random
    const s = rng.range(0.85, 1.2), turn = rng.range(0, Math.PI * 2);
    const ry = kind === 'grandstand' ? Math.atan2(-side * hx / hl, -side * hz / hl) : turn;
    props.push({ kind, x, z, foot, s, ry });
  }
  return props;
}
// a themed park's own scenery (see THEME_PROPS)
export function placeProps(tr, theme, seed, hills, decor, tunnels, box) {
  const cfg = THEME_PROPS[theme];
  return cfg ? scatter(tr, cfg, seed, hills, decor, tunnels, box) : [];
}
// the stadium dressing (see ARENA), kept clear of the theme's own props too
export function placeArena(tr, seed, hills, decor, tunnels, box, avoid) {
  return scatter(tr, ARENA, seed, hills, decor, tunnels, box, avoid);
}
