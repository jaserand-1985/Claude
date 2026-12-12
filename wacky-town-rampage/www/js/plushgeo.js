// Geometry for sewn, stuffed shapes. Every shape is made of fabric panels; each panel carries its
// own panel coordinates (metres) so the plush shader can draw seams at its edges, stitching,
// windows and so on. Boxes are rounded and "puffed" like cushions; cylinders and balls have seams
// where their panels meet.
import * as THREE from 'three';
import { FAB, PAT, SEAM } from './fabric.js';

const _c = new THREE.Color();
export function col(hex) { _c.set(hex); return [_c.r, _c.g, _c.b]; }

// A style says which fabric a panel is cut from and what is printed or sewn on it.
//   color: hex or [r,g,b] (linear); fab: FAB.*; pat: PAT.*; pp: 4 pattern params; seam: SEAM.*;
//   scale: fabric scale multiplier (1 = normal); tint: 1 if the instance colour applies
export function style(o = {}) {
  const c = Array.isArray(o.color) ? o.color : col(o.color ?? '#ffffff');
  return {
    c, fab: o.fab ?? FAB.FELT, pat: o.pat ?? PAT.NONE, pp: o.pp ?? [0, 0, 0, 0],
    seam: o.seam ?? SEAM.STITCHED, scale: o.scale ?? 1, tint: o.tint ?? 0, ao: o.ao ?? 1
  };
}
const DEFAULT_STYLE = style();

// Far-detail copies of town chunks (seen beyond 100 to 160 m): rounded edges under FAR.edge metres
// become sharp, rows along flat runs are FAR.seg times further apart (at least FAR.minSeg metres), and
// cylinders and balls get FAR.around times the segments around (at least FAR.minAround).
export const FAR = { edge: 0.3, seg: 3, minSeg: 8, around: 0.6, minAround: 5 };

const FACES = {
  px: { n: [1, 0, 0], u: [0, 0, -1], v: [0, 1, 0] },
  nx: { n: [-1, 0, 0], u: [0, 0, 1], v: [0, 1, 0] },
  pz: { n: [0, 0, 1], u: [1, 0, 0], v: [0, 1, 0] },
  nz: { n: [0, 0, -1], u: [-1, 0, 0], v: [0, 1, 0] },
  py: { n: [0, 1, 0], u: [1, 0, 0], v: [0, 0, -1] },
  ny: { n: [0, -1, 0], u: [1, 0, 0], v: [0, 0, 1] }
};

// Sample positions along one axis of a box face: the rounded edges, then the flat middle every `seg` metres.
// lean (town geometry): edges up to 0.25 m round get one row instead of two, and a thin side (a slab's
// edge) gets one row down its middle instead of two rows a few centimetres apart.
// far (the far-detail copy of a chunk): one row per rounded edge whatever its radius.
function axisSamples(half, r, seg, lean, far) {
  const inner = Math.max(half - r, 0);
  const out = [];
  const edge = r > (far ? 1e9 : lean ? 0.25 : 0.06) ? [0.42, 1] : r > 1e-4 ? [1] : [];
  for (let k = edge.length - 1; k >= 0; k--) out.push(-inner - r * edge[k]);
  if (lean && 2 * inner <= Math.max(r, 0.1)) out.push(0);
  else {
    const n = Math.max(1, Math.ceil((2 * inner) / seg));
    for (let i = 0; i <= n; i++) out.push(-inner + (2 * inner * i) / n);
  }
  for (let k = 0; k < edge.length; k++) out.push(inner + r * edge[k]);
  const res = [];
  for (const v of out) if (!res.length || v - res[res.length - 1] > 1e-4) res.push(v);
  return res;
}

const _m3 = new THREE.Matrix3();
const _v = new THREE.Vector3(), _n = new THREE.Vector3();

// Float to half float, rounded to the nearest (three's DataUtils.toHalfFloat truncates).
const _hf = new Float32Array(1), _hu = new Uint32Array(_hf.buffer);
function toHalf(v) {
  _hf[0] = v;
  const x = _hu[0], s = (x >>> 16) & 0x8000, e = (x >>> 23) & 0xff, m = x & 0x7fffff;
  if (e < 102) return s;                         // rounds to zero
  if (e > 142) return s | 0x7bff;                // past the largest half: clamp
  if (e < 113) { const sh = 126 - e; return s | (((m | 0x800000) + (1 << (sh - 1))) >> sh); } // subnormal
  return s | (((e - 112) << 10) + ((m + 0x1000) >> 13)); // a carry into the exponent rounds up correctly
}
function halves(src) { const out = new Uint16Array(src.length); for (let i = 0; i < src.length; i++) out[i] = toHalf(src[i]); return out; }

export function TRS(x = 0, y = 0, z = 0, ry = 0, rx = 0, rz = 0, s = 1) {
  const m = new THREE.Matrix4();
  m.compose(new THREE.Vector3(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(rx, ry, rz, 'YXZ')), new THREE.Vector3(s, s, s));
  return m;
}

export class PlushBuilder {
  static stats = {};
  constructor() {
    this.pos = []; this.nrm = []; this.col = []; this.st = []; this.pan = []; this.fab = []; this.pat = []; this.tint = [];
    this.idx = [];
    this.groundY = null; // when set, vertices near this height get darker (contact occlusion)
    this.lean = false;   // town geometry: fewer rows where they don't show (see axisSamples)
    this.far = false;    // far-detail copy of a town chunk: coarser still (see FAR below)
  }
  get vcount() { return this.pos.length / 3; }

  _vert(p, n, s, t, pw, ph, S, m, nm) {
    _v.set(p[0], p[1], p[2]); _n.set(n[0], n[1], n[2]);
    if (m) { _v.applyMatrix4(m); _n.applyMatrix3(nm).normalize(); }
    this.pos.push(_v.x, _v.y, _v.z); this.nrm.push(_n.x, _n.y, _n.z);
    let k = S.ao * (this.jk ?? 1);
    if (this.groundY !== null) { const h = _v.y - this.groundY; k *= 0.62 + 0.38 * Math.min(1, Math.max(0, h / 1.4)); }
    this.col.push(S.c[0] * k, S.c[1] * k, S.c[2] * k);
    this.st.push(s, t); this.pan.push(pw, ph);
    this.fab.push(S.fab, S.pat, Math.round(S.scale * 16), S.seam);
    this.pat.push(S.pp[0], S.pp[1], S.pp[2], S.pp[3]);
    this.tint.push(S.tint);
    return this.vcount - 1;
  }

  // Rounded, puffed box centred at the origin of matrix m.
  // o: { w, h, d, r: edge radius, puff, seg: target segment length, style, faces: { px: style|false, ... }, bottom: bool, m }
  box(o) {
    PlushBuilder.stats.box = (PlushBuilder.stats.box || 0) - this.vcount; try { return this._box(o); } finally { PlushBuilder.stats.box += this.vcount; }
  }
  _box(o) {
    const hx = o.w / 2, hy = o.h / 2, hz = o.d / 2;
    const half = [hx, hy, hz];
    let r = Math.min(o.r ?? Math.min(hx, hy, hz) * 0.35, hx * 0.999, hy * 0.999, hz * 0.999);
    const puff = o.puff ?? 0;
    let seg = o.seg ?? 2.5;
    if (this.far) { if (r < FAR.edge) r = 0; seg = Math.max(seg * FAR.seg, FAR.minSeg); }
    // lean ground (no contact darkening to grade): a slab whose puff is too small to see needs no middle rows
    if (this.lean && this.groundY === null && puff <= 0.1) seg = Math.max(seg, 2 * Math.max(hx, hy, hz) + 1);
    const m = o.m || null;
    if (m) _m3.getNormalMatrix(m);
    const nm = m ? _m3.clone() : null;
    const baseStyle = o.style || DEFAULT_STYLE;
    for (const key of ['px', 'nx', 'pz', 'nz', 'py', 'ny']) {
      if (key === 'ny' && !o.bottom) continue;
      const fo = o.faces && key in o.faces ? o.faces[key] : undefined;
      if (fo === false) continue;
      const S = fo || baseStyle;
      const F = FACES[key];
      const ai = F.u.findIndex((x) => x !== 0), bi = F.v.findIndex((x) => x !== 0), ni = F.n.findIndex((x) => x !== 0);
      const hu = half[ai], hv = half[bi], hn = half[ni];
      const as = axisSamples(hu, r, seg, this.lean, this.far), bs = axisSamples(hv, r, seg, this.lean, this.far);
      const start = this.vcount;
      const p = [0, 0, 0], q = [0, 0, 0], nn = [0, 0, 0];
      for (let j = 0; j < bs.length; j++) for (let i = 0; i < as.length; i++) {
        const a = as[i], b = bs[j];
        for (let k = 0; k < 3; k++) p[k] = F.n[k] * hn + F.u[k] * a + F.v[k] * b;
        let len = 0;
        for (let k = 0; k < 3; k++) { const lim = half[k] - r; const c = Math.max(-lim, Math.min(lim, p[k])); nn[k] = p[k] - c; q[k] = c; len += nn[k] * nn[k]; }
        len = Math.sqrt(len) || 1;
        for (let k = 0; k < 3; k++) { nn[k] /= len; q[k] += nn[k] * r; }
        if (r < 1e-4) { for (let k = 0; k < 3; k++) { q[k] = p[k]; nn[k] = F.n[k]; } }
        if (puff) {
          const fa = Math.max(0, 1 - (a / hu) ** 2), fb = Math.max(0, 1 - (b / hv) ** 2);
          const amt = puff * fa * fb;
          const da = (puff * 2 * a) / (hu * hu) * fb, db = (puff * 2 * b) / (hv * hv) * fa;
          for (let k = 0; k < 3; k++) { q[k] += nn[k] * amt; nn[k] = nn[k] + F.u[k] * da + F.v[k] * db; }
          const l2 = Math.hypot(nn[0], nn[1], nn[2]); nn[0] /= l2; nn[1] /= l2; nn[2] /= l2;
        }
        this._vert(q, nn, a + hu, b + hv, 2 * hu, 2 * hv, S, m, nm);
      }
      const W = as.length;
      for (let j = 0; j < bs.length - 1; j++) for (let i = 0; i < W - 1; i++) {
        const v0 = start + j * W + i, v1 = v0 + 1, v2 = v0 + W + 1, v3 = v0 + W;
        this.idx.push(v0, v1, v2, v0, v2, v3);
      }
    }
    return this;
  }

  // Rounded cylinder along local Y. o: { r, h, rr: rim rounding, n: segments around, style, cap: style|false, capBottom, seamAround, m }
  cyl(o) {
    PlushBuilder.stats.cyl = (PlushBuilder.stats.cyl || 0) - this.vcount; try { return this._cyl(o); } finally { PlushBuilder.stats.cyl += this.vcount; }
  }
  _cyl(o) {
    const R = o.r, H = o.h;
    let rr = Math.min(o.rr ?? R * 0.25, R * 0.9, H * 0.49), n = o.n ?? 16, segL = o.seg ?? 1.2;
    if (this.far) { if (rr < FAR.edge) rr = 0; n = Math.max(FAR.minAround, Math.round(n * FAR.around)); segL = Math.max(segL * FAR.seg, FAR.minSeg); }
    const m = o.m || null; if (m) _m3.getNormalMatrix(m); const nm = m ? _m3.clone() : null;
    const S = o.style || DEFAULT_STYLE;
    // side profile: from bottom rim around the rounded edge, up the side, around the top edge
    const prof = [];
    const arcN = rr > 0.08 ? 2 : rr > 1e-4 ? 1 : 0;
    for (let k = 0; k <= arcN; k++) { const th = -Math.PI / 2 + (k / Math.max(arcN, 1)) * (Math.PI / 2); prof.push([R - rr + Math.cos(th) * rr, -H / 2 + rr + Math.sin(th) * rr, Math.cos(th), Math.sin(th)]); }
    const sideN = Math.max(1, Math.ceil((H - 2 * rr) / segL));
    for (let k = 1; k < sideN; k++) prof.push([R, -H / 2 + rr + ((H - 2 * rr) * k) / sideN, 1, 0]);
    for (let k = 0; k <= arcN; k++) { const th = (k / Math.max(arcN, 1)) * (Math.PI / 2); prof.push([R - rr + Math.cos(th) * rr, H / 2 - rr + Math.sin(th) * rr, Math.cos(th), Math.sin(th)]); }
    if (arcN === 0) { prof.length = 0; prof.push([R, -H / 2, 1, 0]); for (let k = 1; k < sideN; k++) prof.push([R, -H / 2 + (H * k) / sideN, 1, 0]); prof.push([R, H / 2, 1, 0]); }
    const tl = [0]; for (let k = 1; k < prof.length; k++) tl.push(tl[k - 1] + Math.hypot(prof[k][0] - prof[k - 1][0], prof[k][1] - prof[k - 1][1]));
    const total = tl[tl.length - 1];
    const circ = 2 * Math.PI * R;
    const start = this.vcount;
    for (let j = 0; j < prof.length; j++) for (let i = 0; i <= n; i++) {
      const a = (i / n) * Math.PI * 2, ca = Math.cos(a), sa = Math.sin(a);
      const pr = prof[j];
      this._vert([pr[0] * sa, pr[1], pr[0] * ca], [pr[2] * sa, pr[3], pr[2] * ca], (i / n) * circ, tl[j], o.seamAround ? circ : 0, total, S, m, nm);
    }
    const W = n + 1;
    for (let j = 0; j < prof.length - 1; j++) for (let i = 0; i < n; i++) {
      const v0 = start + j * W + i, v1 = v0 + 1, v2 = v0 + W + 1, v3 = v0 + W;
      this.idx.push(v0, v1, v2, v0, v2, v3);
    }
    const capR = R - rr;
    const caps = [];
    if (o.cap !== false) caps.push([1, o.cap || S]);
    if (o.capBottom) caps.push([-1, o.capBottom]);
    for (const [sgn, CS] of caps) {
      const c0 = this._vert([0, sgn * H / 2, 0], [0, sgn, 0], capR, capR, 0, 0, CS, m, nm);
      for (let i = 0; i <= n; i++) {
        const a = (i / n) * Math.PI * 2;
        this._vert([capR * Math.sin(a), sgn * H / 2, capR * Math.cos(a)], [0, sgn, 0], capR + capR * Math.sin(a), capR + capR * Math.cos(a), 0, 0, CS, m, nm);
      }
      for (let i = 0; i < n; i++) { if (sgn > 0) this.idx.push(c0, c0 + 1 + i, c0 + 2 + i); else this.idx.push(c0, c0 + 2 + i, c0 + 1 + i); }
    }
    return this;
  }

  // Ball made of `gores` sewn panels (0 = one seamless fuzzy ball). o: { r, sx, sy, sz, w (segments around), h (segments down), gores, style, m, topOnly }
  sphere(o) {
    PlushBuilder.stats.sphere = (PlushBuilder.stats.sphere || 0) - this.vcount; try { return this._sphere(o); } finally { PlushBuilder.stats.sphere += this.vcount; }
  }
  _sphere(o) {
    const R = o.r, sx = o.sx ?? 1, sy = o.sy ?? 1, sz = o.sz ?? 1;
    const gores = o.gores ?? 0;
    let segW = o.w ?? 12, segH = o.h ?? 7;
    if (this.far) { segW = Math.max(FAR.minAround, Math.round(segW * FAR.around)); segH = Math.max(3, Math.round(segH * FAR.around)); }
    const m = o.m || null; if (m) _m3.getNormalMatrix(m); const nm = m ? _m3.clone() : null;
    const S = o.style || DEFAULT_STYLE;
    const panels = Math.max(1, gores);
    const perPanel = Math.max(2, Math.ceil(segW / panels));
    const dLon = (Math.PI * 2) / panels;
    const latMin = o.topOnly ? 0 : -Math.PI / 2;
    for (let g = 0; g < panels; g++) {
      const start = this.vcount;
      for (let j = 0; j <= segH; j++) {
        const lat = latMin + ((Math.PI / 2 - latMin) * j) / segH;
        const cl = Math.cos(lat), sl = Math.sin(lat);
        for (let i = 0; i <= perPanel; i++) {
          const lon = g * dLon + (dLon * i) / perPanel;
          const nx = cl * Math.sin(lon), ny = sl, nz = cl * Math.cos(lon);
          const p = [nx * R * sx, ny * R * sy, nz * R * sz];
          const nrm = [nx / sx, ny / sy, nz / sz]; const l = Math.hypot(nrm[0], nrm[1], nrm[2]);
          // panel coordinates: angular across the gore so its seams line up from pole to pole
          const s = gores ? (lon - g * dLon) * R * sx : lon * R * sx;
          this._vert(p, [nrm[0] / l, nrm[1] / l, nrm[2] / l], s, (lat - latMin) * R * sy, gores ? dLon * R * sx : 0, 0, S, m, nm);
        }
      }
      const W = perPanel + 1;
      for (let j = 0; j < segH; j++) for (let i = 0; i < perPanel; i++) {
        const v0 = start + j * W + i, v1 = v0 + 1, v2 = v0 + W + 1, v3 = v0 + W;
        this.idx.push(v0, v1, v2, v0, v2, v3);
      }
    }
    return this;
  }

  // Flat quad from 4 corners (counter-clockwise seen from the front) with panel coordinates.
  // o: { pts: [[x,y,z] x4], st: [[s,t] x4], panel: [w,h], style, n: normal (optional), m }
  quad(o) {
    const m = o.m || null; if (m) _m3.getNormalMatrix(m); const nm = m ? _m3.clone() : null;
    const S = o.style || DEFAULT_STYLE;
    const p = o.pts;
    let n = o.n;
    if (!n) {
      const ax = p[1][0] - p[0][0], ay = p[1][1] - p[0][1], az = p[1][2] - p[0][2];
      const bx = p[3][0] - p[0][0], by = p[3][1] - p[0][1], bz = p[3][2] - p[0][2];
      n = [ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx]; const l = Math.hypot(n[0], n[1], n[2]) || 1; n = [n[0] / l, n[1] / l, n[2] / l];
    }
    const st = o.st || [[0, 0], [o.panel?.[0] ?? 1, 0], [o.panel?.[0] ?? 1, o.panel?.[1] ?? 1], [0, o.panel?.[1] ?? 1]];
    const pw = o.panel ? o.panel[0] : 0, ph = o.panel ? o.panel[1] : 0;
    const a = this._vert(p[0], n, st[0][0], st[0][1], pw, ph, S, m, nm);
    this._vert(p[1], n, st[1][0], st[1][1], pw, ph, S, m, nm);
    this._vert(p[2], n, st[2][0], st[2][1], pw, ph, S, m, nm);
    this._vert(p[3], n, st[3][0], st[3][1], pw, ph, S, m, nm);
    this.idx.push(a, a + 1, a + 2, a, a + 2, a + 3);
    return this;
  }

  // Ground-level rectangle (y up) subdivided so lighting and fog stay smooth.
  // o: { x0, z0, x1, z1, y, style, st: 'world' | 'local', along: 'x'|'z', seg, panel: bool, m }
  flat(o) {
    const seg = this.far ? 1e4 : o.seg ?? 12;
    const nx = Math.max(1, Math.ceil((o.x1 - o.x0) / seg)), nz = Math.max(1, Math.ceil((o.z1 - o.z0) / seg));
    const S = o.style || DEFAULT_STYLE;
    const W = o.x1 - o.x0, D = o.z1 - o.z0;
    const alongZ = o.along === 'z';
    const flip = o.flipAcross;
    const start = this.vcount;
    const jit = o.jit;     // optional: a brightness factor for each vertex's (x, z), for patchy colour
    for (let j = 0; j <= nz; j++) for (let i = 0; i <= nx; i++) {
      const x = o.x0 + (W * i) / nx, z = o.z0 + (D * j) / nz;
      this.jk = jit ? jit(x, z) : 1;
      let s, t, pw, ph;
      if (o.st === 'world') { s = x; t = -z; pw = 0; ph = 0; }
      else if (alongZ) { s = z - o.z0; t = flip ? (o.x1 - x) : (x - o.x0); pw = D; ph = W; }
      else { s = x - o.x0; t = flip ? (z - o.z0) : (o.z1 - z); pw = W; ph = D; }
      if (o.panel === false) { pw = 0; ph = 0; }
      this._vert([x, o.y ?? 0, z], [0, 1, 0], s, t, pw, ph, S, null, null);
    }
    this.jk = 1;
    const Wn = nx + 1;
    for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) {
      const v0 = start + j * Wn + i, v1 = v0 + 1, v2 = v0 + Wn + 1, v3 = v0 + Wn;
      this.idx.push(v0, v3, v2, v0, v2, v1);
    }
    return this;
  }

  // Gable roof: two puffy slabs meeting at a ridge along local X, plus felt gable ends and a ridge roll.
  // o: { w: length along ridge, d: span, h: rise, t: slab thickness, over: overhang, style, gable: style, ridge: style, m }
  roof(o) {
    const t = o.t ?? 0.45, over = o.over ?? 0.6;
    const half = o.d / 2, ang = Math.atan2(o.h, half);
    const L = Math.hypot(o.h, half) + over;
    const base = o.m || new THREE.Matrix4();
    for (const side of [1, -1]) {
      // slab local: top face up, -Z end at the ridge
      const m = new THREE.Matrix4();
      const rot = new THREE.Matrix4().makeRotationX(ang);
      const yaw = new THREE.Matrix4().makeRotationY(side > 0 ? 0 : Math.PI);
      const tr0 = new THREE.Matrix4().makeTranslation(0, -t / 2, L / 2); // ridge end at the origin
      const tr1 = new THREE.Matrix4().makeTranslation(0, o.h, 0);
      m.multiplyMatrices(base, tr1).multiply(yaw).multiply(rot).multiply(tr0);
      this.box({ w: o.w + over * 2, h: t, d: L, r: t * 0.45, puff: t * 0.35, seg: this.far ? 1e3 : this.lean ? 3 : 2, style: o.style, m });
    }
    const gs = o.gable || o.style;
    for (const sx of [1, -1]) {
      const x = sx * (o.w / 2 - 0.02);
      const pts = sx > 0 ? [[x, 0, half], [x, 0, -half], [x, o.h, 0]] : [[x, 0, -half], [x, 0, half], [x, o.h, 0]];
      if (o.m) { _m3.getNormalMatrix(o.m); }
      const nm = o.m ? _m3.clone() : null;
      const a = this._vert(pts[0], [sx, 0, 0], 0, 0, 0, 0, gs, o.m, nm);
      this._vert(pts[1], [sx, 0, 0], o.d, 0, 0, 0, gs, o.m, nm);
      this._vert(pts[2], [sx, 0, 0], half, o.h, 0, 0, gs, o.m, nm);
      this.idx.push(a, a + 1, a + 2);
    }
    if (o.ridge !== false) {
      const rm = new THREE.Matrix4().multiplyMatrices(base, new THREE.Matrix4().makeTranslation(0, o.h + 0.05, 0)).multiply(new THREE.Matrix4().makeRotationZ(Math.PI / 2));
      // the ridge roll is straight, so lean builds give it no rows along its length
      this.cyl({ r: t * 0.75, h: o.w + over * 2 + 0.1, rr: t * 0.5, n: this.lean ? 8 : 10, seg: this.lean ? 1e3 : undefined, style: o.ridge || o.style, m: rm, capBottom: o.ridge || o.style });
    }
    return this;
  }

  // Append another BufferGeometry (positions/normals/uv) with one style.
  geometry(geo, S, m, stScale = 1) {
    const g = geo.index ? geo.toNonIndexed() : geo;
    const P = g.attributes.position, N = g.attributes.normal, U = g.attributes.uv;
    if (m) _m3.getNormalMatrix(m); const nm = m ? _m3.clone() : null;
    const start = this.vcount;
    for (let i = 0; i < P.count; i++) {
      this._vert([P.getX(i), P.getY(i), P.getZ(i)], [N.getX(i), N.getY(i), N.getZ(i)], U ? U.getX(i) * stScale : 0, U ? U.getY(i) * stScale : 0, 0, 0, S || DEFAULT_STYLE, m, nm);
      this.idx.push(start + i);
    }
    return this;
  }

  // Add another builder's geometry to this one.
  append(b) {
    const base = this.vcount;
    for (const k of ['pos', 'nrm', 'col', 'st', 'pan', 'fab', 'pat', 'tint']) { const a = this[k], src = b[k]; for (let i = 0; i < src.length; i++) a.push(src[i]); }
    for (let i = 0; i < b.idx.length; i++) this.idx.push(b.idx[i] + base);
    return this;
  }

  // Largest half-size of the vertex bounds along any axis (metres).
  halfExtent() {
    const P = this.pos; let e = 0;
    for (let k = 0; k < 3; k++) {
      let lo = Infinity, hi = -Infinity;
      for (let i = k; i < P.length; i += 3) { const v = P[i]; if (v < lo) lo = v; if (v > hi) hi = v; }
      if (hi >= lo) e = Math.max(e, (hi - lo) / 2);
    }
    return e;
  }

  // Vertex colours go to the GPU as 8-bit sRGB (the plush shader decodes them; fabric.js VERT_COLOR).
  _colors() {
    const n = this.vcount, out = new Uint8Array(n * 4), c = this.col;
    for (let i = 0; i < n; i++) {
      for (let k = 0; k < 3; k++) { const v = Math.min(1, Math.max(0, c[i * 3 + k])); out[i * 4 + k] = Math.round(255 * (v <= 0.0031308 ? v * 12.92 : 1.055 * v ** (1 / 2.4) - 0.055)); }
      out[i * 4 + 3] = 255;
    }
    return new THREE.BufferAttribute(out, 4, true);
  }

  build(withTint = false) {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.pos, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(this.nrm, 3));
    g.setAttribute('color', this._colors());
    g.setAttribute('aST', new THREE.Float32BufferAttribute(this.st, 2));
    g.setAttribute('aPanel', new THREE.Float32BufferAttribute(this.pan, 2));
    g.setAttribute('aFab', new THREE.Uint8BufferAttribute(this.fab, 4));
    g.setAttribute('aPat', new THREE.Float32BufferAttribute(this.pat, 4));
    if (withTint) g.setAttribute('aTint', new THREE.Float32BufferAttribute(this.tint, 1));
    const n = this.vcount;
    g.setIndex(n > 65535 ? new THREE.Uint32BufferAttribute(this.idx, 1) : new THREE.Uint16BufferAttribute(this.idx, 1));
    g.computeBoundingSphere(); g.computeBoundingBox();
    return g;
  }

  // Town chunks: 40 bytes a vertex instead of 72. Positions are 16-bit, relative to a centre and scaled by
  // `step` metres per unit (one step for every chunk, centres on the same grid, so neighbouring chunks
  // meet exactly); the mesh carries the centre and scale. Normals 8-bit, colours 8-bit sRGB, panel sizes
  // and pattern numbers half floats; panel coordinates stay full floats (roads use world metres).
  // Returns { geo, center: [x, y, z], scale }.
  buildPacked(step) {
    const n = this.vcount, P = this.pos, scale = step * 32767;
    const lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
    for (let i = 0; i < n; i++) for (let k = 0; k < 3; k++) { const v = P[i * 3 + k]; if (v < lo[k]) lo[k] = v; if (v > hi[k]) hi[k] = v; }
    const center = [0, 1, 2].map((k) => Math.round((lo[k] + hi[k]) / 2 / step) * step);
    const pos = new Int16Array(n * 4), nrm = new Int8Array(n * 4);
    for (let i = 0; i < n; i++) for (let k = 0; k < 3; k++) {
      const q = Math.round((P[i * 3 + k] - center[k]) / step);
      if (q < -32767 || q > 32767) throw new Error('chunk too big for 16-bit positions');
      pos[i * 4 + k] = q;
      nrm[i * 4 + k] = Math.round(Math.max(-1, Math.min(1, this.nrm[i * 3 + k])) * 127);
    }
    const pan = halves(this.pan), pat = halves(this.pat);
    // Windows: the shader fits floor(panel size / bay) windows across and floor(height / floor height) up.
    // Keep the count that full floats give, and keep the half-float ratio clear of a whole number so that
    // no GPU's rounding tips it over (a nudge of one or two half-float steps in the panel size).
    for (let i = 0; i < n; i++) {
      if (this.fab[i * 4 + 1] !== PAT.WINDOWS) continue;
      for (let k = 0; k < 2; k++) {
        const P = this.pan[i * 2 + k], c = this.pat[i * 4 + k];
        if (!(P > 0 && c > 0)) continue;
        const want = Math.floor(Math.fround(Math.fround(P) / Math.fround(c)));
        if (want < 1) continue;
        const ch = THREE.DataUtils.fromHalfFloat(pat[i * 4 + k]);
        let h = pan[i * 2 + k];
        for (let t = 0; t < 8; t++) {
          const r = THREE.DataUtils.fromHalfFloat(h) / ch;
          if (r < want + 2e-4) h++; else if (r > want + 1 - 2e-4) h--; else break;
        }
        pan[i * 2 + k] = h;
      }
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(pos, 4, true));
    g.setAttribute('normal', new THREE.BufferAttribute(nrm, 4, true));
    g.setAttribute('color', this._colors());
    g.setAttribute('aST', new THREE.Float32BufferAttribute(this.st, 2));
    g.setAttribute('aPanel', new THREE.Float16BufferAttribute(pan, 2));
    g.setAttribute('aFab', new THREE.Uint8BufferAttribute(this.fab, 4));
    g.setAttribute('aPat', new THREE.Float16BufferAttribute(pat, 4));
    g.setIndex(n > 65535 ? new THREE.Uint32BufferAttribute(this.idx, 1) : new THREE.Uint16BufferAttribute(this.idx, 1));
    g.computeBoundingSphere(); g.computeBoundingBox();
    return { geo: g, center, scale };
  }
}
