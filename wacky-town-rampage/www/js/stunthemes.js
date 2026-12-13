// The look of a themed stunt park: its ground, its hills (or mesas, or snowy peaks), the props scattered round the
// road, and the tunnels through mountains and buildings. Where things go is decided in stuntplace.js; this draws it.
import * as THREE from 'three';
import { style, TRS } from './plushgeo.js';
import { FAB, PAT, SEAM } from './fabric.js';
import { DS } from './trackgeo.js';
import { TUNNEL_OUT, TUNNEL_FOOT } from './stuntplace.js';

// a plush material: fabric, pattern, the pattern's numbers, and how big the weave is
const M = (color, fab = FAB.FELT, pat = PAT.NONE, pp = [0, 0, 0, 0], scale = 1) => style({ color, fab, pat, pp, seam: SEAM.NONE, scale });

// the stadium dressing (see ARENA in stuntplace.js): the same in every theme
const ARENA_LOOK = {
  seat: M('#2f6fd1', FAB.VINYL, PAT.STRIPES, [1.4, 1, 1, 1]), roof: M('#f4f6fa', FAB.VINYL), metal: M('#b4bcc8', FAB.VINYL),
  lamp: M('#fff3c4', FAB.VINYL), glass: M('#7fc8f0', FAB.VINYL, PAT.WINDOWS, [3, 3, 0.45, 0.5])
};

// what each theme is made of: the mat, the hills, the rock of its mountains and tunnels, its buildings and props
export const THEME_LOOK = {
  town: {
    ground: M('#a6dc8c', FAB.FELT, PAT.NONE, [0, 0, 0, 0], 3), hill: 'dome', hillSt: M('#7cc16a', FAB.KNIT, PAT.NONE, [0, 0, 0, 0], 3),
    rock: M('#c9b89a', FAB.FELT, PAT.BRICKS, [2.2, 1.1, 0.4, 0]), building: M('#f2e2c4', FAB.FELT, PAT.WINDOWS, [2.6, 2.6, 0.45, 0.5]),
    body: M('#f7e7c1', FAB.FELT, PAT.WINDOWS, [2.4, 2.6, 0.45, 0.5]), roof: M('#c95b4a', FAB.FELT, PAT.SHINGLES, [0.8, 0.8, 0.4, 0]),
    leaf: M('#4caf50', FAB.KNIT), trunk: M('#8d6e63', FAB.FELT), metal: M('#cfd2dc', FAB.VINYL), accent: M('#ffd166', FAB.VINYL),
    sky: { clouds: 1 }
  },
  forest: {
    ground: M('#4e8c3a', FAB.KNIT, PAT.NONE, [0, 0, 0, 0], 3), hill: 'dome', hillSt: M('#2f6b34', FAB.KNIT, PAT.NONE, [0, 0, 0, 0], 3),
    rock: M('#6d7a5a', FAB.FELT, PAT.BRICKS, [2.6, 1.3, 0.4, 0]), building: M('#8e9396', FAB.FELT, PAT.BRICKS, [2.6, 1.3, 0.4, 0]),
    body: M('#8a5a3c', FAB.FELT, PAT.STRIPES, [0.9, 0.55, 0.36, 0.2]), roof: M('#3e3a46', FAB.FELT, PAT.SHINGLES, [0.8, 0.8, 0.4, 0]),
    leaf: M('#24582c', FAB.KNIT), trunk: M('#5b3b24', FAB.FELT), metal: M('#cfd2dc', FAB.VINYL), accent: M('#e84a5f', FAB.VINYL),
    sky: { top: '#4f94c9', mid: '#a9d6e6', hor: '#e9f6dc', fog: '#d6eed2', clouds: 1 }
  },
  desert: {
    ground: M('#e9c46a', FAB.BURLAP, PAT.NONE, [0, 0, 0, 0], 2.5), hill: 'dome', hillSt: M('#f4d58d', FAB.BURLAP, PAT.NONE, [0, 0, 0, 0], 2.5),
    rock: M('#c8763c', FAB.FELT, PAT.BRICKS, [3.0, 1.5, 0.3, 0]), building: M('#e4b07a', FAB.BURLAP, PAT.WINDOWS, [2.8, 3.0, 0.4, 0.4]),
    body: M('#e0a86a', FAB.BURLAP, PAT.WINDOWS, [2.8, 3.0, 0.4, 0.4]), roof: M('#b5653a', FAB.FELT, PAT.SHINGLES, [0.8, 0.8, 0.4, 0]),
    leaf: M('#5fa35a', FAB.VINYL), trunk: M('#b98b5a', FAB.FELT), metal: M('#cfd2dc', FAB.VINYL), accent: M('#2a9d8f', FAB.VINYL),
    sky: { top: '#3f86d0', mid: '#94c9ec', hor: '#f8dca2', fog: '#f1d9a8', clouds: 1 }
  },
  city: {
    ground: M('#4a4f5c', FAB.TWILL, PAT.COBBLE, [0, 0, 0, 0], 3), hill: 'dome', hillSt: M('#7b8190', FAB.FELT, PAT.NONE, [0, 0, 0, 0], 3),
    rock: M('#8a8f9c', FAB.FELT, PAT.BRICKS, [3.4, 1.7, 0.4, 0]), building: M('#9fb3c8', FAB.VINYL, PAT.WINDOWS, [2.2, 2.4, 0.5, 0.55]),
    body: M('#cfd8e3', FAB.VINYL, PAT.WINDOWS, [2.2, 2.4, 0.5, 0.55]), roof: M('#33384a', FAB.TWILL),
    leaf: M('#5fa35a', FAB.KNIT), trunk: M('#5b5f6b', FAB.VINYL), metal: M('#b4bcc8', FAB.VINYL), accent: M('#ffe066', FAB.VINYL),
    sky: { top: '#2f3b5c', mid: '#6b7b98', hor: '#b7c0d0', fog: '#a2adbf', clouds: 0.6 }
  },
  space: {
    ground: M('#4a4f86', FAB.VINYL, PAT.DOTS, [9, 0.35, 0, 0], 2), hill: 'dome', hillSt: M('#8e92bd', FAB.FELT, PAT.NONE, [0, 0, 0, 0], 2),
    rock: M('#6c6f85', FAB.FELT, PAT.BRICKS, [3.0, 1.5, 0.4, 0]), building: M('#8fa6c8', FAB.VINYL, PAT.WINDOWS, [2.0, 2.2, 0.5, 0.5]),
    body: M('#c7d3e6', FAB.VINYL, PAT.WINDOWS, [2.0, 2.2, 0.5, 0.5]), roof: M('#6c6f85', FAB.VINYL),
    leaf: M('#9d4edd', FAB.SATIN), trunk: M('#6c6f85', FAB.VINYL), metal: M('#dfe6f0', FAB.VINYL), accent: M('#7fffd4', FAB.VINYL),
    sky: { top: '#3150b0', mid: '#5a6fd0', hor: '#b49ae8', ground: '#2a2f62', fog: '#8a86d6', night: 0.85 }
  },
  snow: {
    ground: M('#f5fbff', FAB.WEAVE, PAT.QUILT, [14, 0, 0, 0], 4), hill: 'peak', hillSt: M('#ffffff', FAB.WEAVE, PAT.NONE, [0, 0, 0, 0], 4),
    rock: M('#eef6fb', FAB.WEAVE, PAT.NONE, [0, 0, 0, 0], 4), building: M('#bfe3f5', FAB.VINYL, PAT.WINDOWS, [2.4, 2.6, 0.45, 0.5]),
    body: M('#e7f3fb', FAB.WEAVE, PAT.WINDOWS, [2.4, 2.6, 0.45, 0.5]), roof: M('#2b6cb0', FAB.FELT, PAT.SHINGLES, [0.8, 0.8, 0.4, 0]),
    leaf: M('#2e7d5b', FAB.KNIT), trunk: M('#7b5233', FAB.FELT), metal: M('#dfe6f0', FAB.VINYL), accent: M('#e84a5f', FAB.VINYL),
    sky: { top: '#7db2e4', mid: '#c2e0f6', hor: '#f3f9ff', fog: '#e4f1fb', clouds: 1 }
  },
  beach: {
    ground: M('#f1dca7', FAB.BURLAP, PAT.NONE, [0, 0, 0, 0], 2.5), hill: 'dome', hillSt: M('#f4e1b0', FAB.BURLAP, PAT.NONE, [0, 0, 0, 0], 2.5),
    rock: M('#c9a27a', FAB.FELT, PAT.BRICKS, [3.2, 1.6, 0.35, 0]), building: M('#fdf6ec', FAB.FELT, PAT.WINDOWS, [2.6, 2.8, 0.42, 0.45]),
    body: M('#fdf6ec', FAB.FELT, PAT.WINDOWS, [2.6, 2.8, 0.42, 0.45]), roof: M('#e8772e', FAB.FELT, PAT.SHINGLES, [0.8, 0.8, 0.4, 0]),
    leaf: M('#3c9d5a', FAB.KNIT), trunk: M('#8d6e63', FAB.FELT), metal: M('#ffffff', FAB.VINYL), accent: M('#ff8a3d', FAB.VINYL),
    sky: { top: '#2a8ee0', mid: '#7ccfff', hor: '#fff1d0', fog: '#dcf2ff', clouds: 1 }
  },
  stadium: {
    ground: M('#2f8f3f', FAB.KNIT, PAT.STRIPES, [6, 0.36, 0.7, 0.3], 2), hill: 'dome', hillSt: M('#3f9f4f', FAB.KNIT, PAT.NONE, [0, 0, 0, 0], 2),
    rock: M('#8d98a6', FAB.FELT, PAT.BRICKS, [3.0, 1.5, 0.4, 0]), building: M('#9aa5b3', FAB.FELT, PAT.STRIPES, [1.1, 0.3, 0.35, 0.5]),
    body: M('#eef1f5', FAB.FELT, PAT.STRIPES, [1.1, 0.25, 0.4, 0.6]), roof: M('#5c6675', FAB.VINYL),
    leaf: M('#2f8f3f', FAB.KNIT), trunk: M('#6c7480', FAB.VINYL), metal: M('#b4bcc8', FAB.VINYL), accent: M('#ffd166', FAB.VINYL),
    sky: { clouds: 1 }
  },
  canyon: {
    ground: M('#d9895a', FAB.BURLAP, PAT.NONE, [0, 0, 0, 0], 2.5), hill: 'mesa', hillSt: M('#c8703c', FAB.BURLAP, PAT.STRIPES, [2.4, 0.6, 0.35, 0.2]),
    rock: M('#b5653a', FAB.FELT, PAT.STRIPES, [2.4, 0.62, 0.35, 0.2]), building: M('#e0a86a', FAB.BURLAP, PAT.WINDOWS, [2.8, 3.0, 0.4, 0.4]),
    body: M('#e0a86a', FAB.BURLAP, PAT.WINDOWS, [2.8, 3.0, 0.4, 0.4]), roof: M('#b5653a', FAB.FELT, PAT.SHINGLES, [0.8, 0.8, 0.4, 0]),
    leaf: M('#5fa35a', FAB.VINYL), trunk: M('#b98b5a', FAB.FELT), metal: M('#cfd2dc', FAB.VINYL), accent: M('#e84a5f', FAB.VINYL),
    sky: { top: '#3c7fd6', mid: '#f0a06c', hor: '#ffd8a6', fog: '#f0c49c', clouds: 1 }
  }
};

// the sky and haze a theme gives a park by day, or null where the day's own sky stays
export function skyOf(theme) { return (THEME_LOOK[theme] && THEME_LOOK[theme].sky) || null; }

const ROUND = 14; // sides on a round prop

// distances along a cross-section from its first point, in metres: the across coordinate of a texture
function arcs(pts) {
  const out = [0];
  for (let q = 1; q < pts.length; q++) {
    const a = pts[q - 1][0], c = pts[q][0];
    out.push(out[q - 1] + Math.hypot(c[0] - a[0], c[1] - a[1], c[2] - a[2]));
  }
  return out;
}

// two triangles for the quad v0 v1 v2 v3 (in order round it), wound to face the way the quad's normals point: the
// outside of a rock faces out, and a lining faces in, whichever way its profile runs
function quad(b, v0, v1, v2, v3) {
  const P = b.pos, N = b.nrm;
  const ax = P[v1 * 3] - P[v0 * 3], ay = P[v1 * 3 + 1] - P[v0 * 3 + 1], az = P[v1 * 3 + 2] - P[v0 * 3 + 2];
  const bx = P[v2 * 3] - P[v0 * 3], by = P[v2 * 3 + 1] - P[v0 * 3 + 1], bz = P[v2 * 3 + 2] - P[v0 * 3 + 2];
  const cx = ay * bz - az * by, cy = az * bx - ax * bz, cz = ax * by - ay * bx;
  const nx = N[v0 * 3] + N[v1 * 3] + N[v2 * 3] + N[v3 * 3];
  const ny = N[v0 * 3 + 1] + N[v1 * 3 + 1] + N[v2 * 3 + 1] + N[v3 * 3 + 1];
  const nz = N[v0 * 3 + 2] + N[v1 * 3 + 2] + N[v2 * 3 + 2] + N[v3 * 3 + 2];
  if (cx * nx + cy * ny + cz * nz >= 0) b.idx.push(v0, v1, v2, v0, v2, v3);
  else b.idx.push(v0, v2, v1, v0, v3, v2);
}

// a tube-like surface along samples i0..i1, every `stride` metres. prof(k) gives the cross-section as points
// [position, normal], in order round it.
function strip(b, tr, i0, i1, S, prof, stride = 3) {
  const ks = [];
  for (let k = i0; k <= i1; k += stride) ks.push(k);
  if (ks[ks.length - 1] !== i1) ks.push(i1);
  const start = b.vcount;
  let cnt = 0;
  for (const k of ks) {
    const pts = prof(k), L = arcs(pts);
    cnt = pts.length;
    pts.forEach(([p, nn], q) => b._vert(p, nn, k * DS, L[q], 1, 1, S, null, null));
  }
  for (let r = 0; r < ks.length - 1; r++) for (let q = 0; q < cnt - 1; q++) {
    const v0 = start + r * cnt + q;
    quad(b, v0, v0 + 1, v0 + cnt + 1, v0 + cnt);
  }
}

// a tunnel through a mountain (rock) or a building (flat roof): the outside of the rock, from the mat over the road,
// and a lining inside, so a car sees the road under an arch. Each mouth is closed by a ring of rock.
export function drawTunnel(b, tr, t, look) {
  const flat = t.kind === 'building';
  const S = flat ? look.building : look.rock;
  const Wo = TUNNEL_OUT;                 // half-width of the roof
  const Ho = flat ? 24 : 20;             // height of the roof above the road
  const Wb = flat ? Wo : TUNNEL_FOOT;    // half-width where the outside meets the mat
  const V0 = flat ? Ho : 0.35 * Ho;      // where a rock arch springs from
  const at = (k, u, v) => [0, 1, 2].map((c) => tr.P[k * 3 + c] + tr.B[k * 3 + c] * u + tr.N[k * 3 + c] * v);
  const mat = (k, u) => [tr.P[k * 3] + tr.B[k * 3] * u, 0, tr.P[k * 3 + 2] + tr.B[k * 3 + 2] * u];
  const dir = (k, u, v) => {
    const x = tr.B[k * 3] * u + tr.N[k * 3] * v, y = tr.B[k * 3 + 1] * u + tr.N[k * 3 + 1] * v;
    const z = tr.B[k * 3 + 2] * u + tr.N[k * 3 + 2] * v, l = Math.hypot(x, y, z) || 1;
    return [x / l, y / l, z / l];
  };
  // the outside, from the left foot over the roof to the right foot: eleven points, as the lining has
  const outside = (k) => {
    const pts = [[mat(k, -Wb), dir(k, -1, flat ? 0 : 0.5)]];
    for (let q = 0; q <= 8; q++) {
      const s = q / 8;
      if (flat) {
        const u = -Wo + 2 * Wo * s, v = Ho - 0.14 * Ho * (1 - Math.sin(Math.PI * s));
        pts.push([at(k, u, v), dir(k, u / Wo, (v - Ho / 2) / Ho)]);
      } else {
        const a = Math.PI - s * Math.PI;
        pts.push([at(k, Wo * Math.cos(a), V0 + (Ho - V0) * Math.sin(a)), dir(k, Math.cos(a), Math.sin(a))]);
      }
    }
    pts.push([mat(k, Wb), dir(k, 1, flat ? 0 : 0.5)]);
    return pts;
  };
  // the lining: walls and an arch a little above the car, facing in
  const Wi = 13, Hi = 9;
  const lining = (k) => {
    const pts = [[at(k, -Wi, -0.6), dir(k, 1, 0)]];
    for (let q = 0; q <= 8; q++) {
      const a = Math.PI - (q / 8) * Math.PI;
      pts.push([at(k, Wi * Math.cos(a), Hi * Math.sin(a) + 0.6), dir(k, -Math.cos(a), -Math.sin(a))]);
    }
    pts.push([at(k, Wi, -0.6), dir(k, -1, 0)]);
    return pts;
  };
  // the ring of rock at a mouth, from the outside to the lining, facing away from the tunnel: sign -1 at the start
  // of the tunnel, +1 at its end
  const portal = (k, sign) => {
    const po = outside(k), pl = lining(k), n = po.length;
    const nrm = [sign * tr.T[k * 3], sign * tr.T[k * 3 + 1], sign * tr.T[k * 3 + 2]];
    const start = b.vcount;
    for (const pts of [po, pl]) {
      const L = arcs(pts);
      pts.forEach(([p], q) => b._vert(p, nrm, k * DS, L[q], 1, 1, S, null, null));
    }
    for (let q = 0; q < n - 1; q++) quad(b, start + q, start + q + 1, start + n + q + 1, start + n + q);
  };
  strip(b, tr, t.i0, t.i1, S, outside);
  strip(b, tr, t.i0, t.i1, S, lining);
  portal(t.i0, -1);
  portal(t.i1, 1);
}

// a quilted-style hill (a dome of sphere), a peak (a cone), or a mesa (a flat-topped drum), at a hill's place
export function drawHill(b, h, look) {
  if (look.hill === 'peak') {
    const H = h.r * h.sy * 1.1;
    b.geometry(new THREE.ConeGeometry(h.r, H, 20, 1), look.hillSt, TRS(h.x, H / 2, h.z), 1);
  } else if (look.hill === 'mesa') {
    const H = h.r * h.sy * 1.2, R = h.r * 0.75;
    b.cyl({ r: R, h: H, rr: 8, n: 28, style: look.hillSt, capBottom: look.hillSt, m: TRS(h.x, H / 2, h.z) });
  } else {
    b.sphere({ r: h.r, sy: h.sy, w: 18, h: 6, topOnly: true, style: look.hillSt, m: TRS(h.x, h.cy, h.z) });
  }
}

// one prop of a theme, at (x, z), standing on the mat. s scales it; ry turns it.
export function drawProp(b, p, look) {
  const { kind, x, z, s, ry } = p;
  const cone = (r, h, seg, st, yy, dy = 0) => b.geometry(new THREE.ConeGeometry(r, h, seg, 1), st, TRS(x, yy + h / 2 + dy, z, ry), 1);
  const cyl = (r, h, st, yy = 0, rr = Math.min(0.5, r * 0.4)) => b.cyl({ r, h, rr, n: 10, style: st, capBottom: st, m: TRS(x, yy + h / 2, z, ry) });
  const sph = (r, st, yy, sy = 1) => b.sphere({ r, sy, w: 10, h: 6, style: st, m: TRS(x, yy, z, ry) });
  const box = (w, h, d, st, yy = 0) => b.box({ w, h, d, r: 0.5, puff: 0, seg: 2, style: st, m: TRS(x, yy + h / 2, z, ry) });
  const L = look;
  switch (kind) {
    case 'house': box(9 * s, 6.5 * s, 8 * s, L.body); cone(7.2 * s, 4.5 * s, 4, L.roof, 6.5 * s); break;
    case 'church': box(7 * s, 6 * s, 7 * s, L.body); cyl(2 * s, 14 * s, L.body, 0, 0.5); cone(2.8 * s, 6 * s, ROUND, L.roof, 14 * s); break;
    case 'tree': cyl(0.9 * s, 4.5 * s, L.trunk); sph(4.2 * s, L.leaf, 6.8 * s); break;
    case 'pine': cyl(0.7 * s, 3 * s, L.trunk); cone(4.4 * s, 6 * s, 9, L.leaf, 2.5 * s); cone(3.4 * s, 5 * s, 9, L.leaf, 6 * s); cone(2.2 * s, 4 * s, 9, L.leaf, 9.2 * s); break;
    case 'mushroom': cyl(0.5 * s, 2.2 * s, L.body); sph(2.4 * s, L.accent, 2.2 * s, 0.5); break;
    case 'stump': cyl(2.2 * s, 1.6 * s, L.trunk); break;
    case 'rock': case 'boulder': sph(3.6 * s, L.rock, 0, 0.6); break;
    case 'cactus': cyl(1.1 * s, 7 * s, L.leaf); cyl(0.8 * s, 3 * s, L.leaf, 3 * s); cyl(0.8 * s, 2.5 * s, L.leaf, 4.5 * s); break;
    case 'dune': b.sphere({ r: 12 * s, sy: 0.18, w: 14, h: 5, topOnly: true, style: L.ground, m: TRS(x, 0, z) }); break;
    case 'tower': box(6 * s, 22 * s, 6 * s, L.building); cyl(0.25 * s, 6 * s, L.metal, 22 * s); break;
    case 'block': box(9 * s, 12 * s, 9 * s, L.building); break;
    case 'lamp': cyl(0.25 * s, 8 * s, L.metal); sph(1.2 * s, L.accent, 8.2 * s); break;
    case 'planet': sph(10 * s, L.leaf, 14 * s); b.geometry(new THREE.TorusGeometry(15 * s, 1.1 * s, 8, 36), L.accent, TRS(x, 14 * s, z, ry, 1.1), 1); break;
    case 'asteroid': sph(3 * s, L.rock, 3 * s, 0.8); break;
    case 'star': sph(0.9 * s, L.accent, 1.0 * s); break;
    case 'snowpine': cyl(0.7 * s, 3 * s, L.trunk); cone(4.4 * s, 6 * s, 9, L.metal, 2.5 * s); cone(3.2 * s, 5 * s, 9, L.metal, 6 * s); break;
    case 'snowman': sph(2.6 * s, L.metal, 2.6 * s); sph(1.9 * s, L.metal, 6.2 * s); sph(1.3 * s, L.metal, 8.6 * s); cone(0.4 * s, 1.6 * s, 6, L.accent, 8.6 * s); break;
    case 'iceberg': sph(6 * s, L.metal, 0, 0.6); break;
    case 'palm': cyl(0.6 * s, 12 * s, L.trunk); for (let q = 0; q < 5; q++) { const a = (q / 5) * Math.PI * 2 + ry; b.sphere({ r: 4 * s, sy: 0.22, w: 8, h: 4, style: L.leaf, m: TRS(x + Math.cos(a) * 3.2 * s, 12.6 * s, z + Math.sin(a) * 3.2 * s, a) }); } break;
    case 'umbrella': cyl(0.25 * s, 6 * s, L.metal); cone(3.4 * s, 2.2 * s, 8, L.accent, 5.8 * s); break;
    case 'ball': sph(2.5 * s, L.accent, 2.5 * s); break;
    case 'stand': box(16 * s, 6 * s, 6 * s, L.body); break;
    case 'floodlight': cyl(0.5 * s, 42 * s, ARENA_LOOK.metal); box(12 * s, 5 * s, 2 * s, ARENA_LOOK.lamp, 41 * s); break;
    case 'flag': cyl(0.2 * s, 12 * s, L.metal); box(4 * s, 2.4 * s, 0.2 * s, L.accent, 8.6 * s); break;
    case 'grandstand': {
      // a stepped stand whose blue and white seats rise away from the road, with a roof along the back
      const W = 70 * s, D = 8 * s;
      for (let t = 0; t < 4; t++) {
        const h = (6 + 5 * t) * s, lz = (1.5 - t) * D;   // t = 0 is nearest the road, and lowest
        b.box({ w: W, h, d: D, r: 0.4, puff: 0, seg: 2, style: ARENA_LOOK.seat, m: TRS(x + lz * Math.sin(ry), h / 2, z + lz * Math.cos(ry), ry) });
      }
      const top = (6 + 5 * 3) * s, lzr = -2.5 * D;
      b.box({ w: W + 2 * s, h: 1.2 * s, d: 3 * s, r: 0.3, puff: 0, seg: 2, style: ARENA_LOOK.roof, m: TRS(x + lzr * Math.sin(ry), top + 0.6 * s, z + lzr * Math.cos(ry), ry) });
      break;
    }
    case 'glass': { // a glass tower in the background, with an aerial on its roof
      const h = 84 * s;
      box(14 * s, h, 14 * s, ARENA_LOOK.glass);
      cyl(0.3 * s, 12 * s, ARENA_LOOK.metal, h);
      break;
    }
    case 'mesa': cyl(24 * s, 30 * s, L.rock, 0, 4); break;
    case 'spire': cone(4 * s, 16 * s, 8, L.rock, 0); break;
    default: sph(2 * s, L.rock, 0);
  }
}

// the ground of a themed park: the whole mat in the theme's stuff, out to the far edge of the fog
export function drawGround(b, look, x0, z0, x1, z1) {
  b.flat({ x0, z0, x1, z1, y: 0, seg: 100, st: 'world', style: look.ground, jit: patchTint });
}
// soft lighter and darker patches over the mat (big ones a few hundred metres across, and a little grain), the same everywhere
function hash2(i, j) { const s = Math.sin(i * 127.1 + j * 311.7) * 43758.5453; return s - Math.floor(s); }
function vnoise(x, y) {
  const i = Math.floor(x), j = Math.floor(y), fx = x - i, fy = y - j;
  const u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
  const a = hash2(i, j), b = hash2(i + 1, j), c = hash2(i, j + 1), d = hash2(i + 1, j + 1);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
function patchTint(x, z) { return 0.86 + 0.26 * vnoise(x * 0.0045, z * 0.0045) + 0.06 * vnoise(x * 0.04 + 17.1, z * 0.04 - 9.3); }
