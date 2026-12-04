// Small shared helpers: math, seeded random numbers, saved settings and a spatial hash.

export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const lerp = (a, b, t) => a + (b - a) * t;
export const smoothstep = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
export const damp = (a, b, lambda, dt) => lerp(a, b, 1 - Math.exp(-lambda * dt));
export const TAU = Math.PI * 2;
export function wrapAngle(a) { a = (a + Math.PI) % TAU; if (a < 0) a += TAU; return a - Math.PI; }
export const sign = (v) => (v < 0 ? -1 : 1);

export function mulberry32(seed) {
  let s = seed >>> 0;
  return function () {
    s = (s + 0x6d2b79f5) >>> 0;
    let t = s;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export class RNG {
  constructor(seed = 1) { this.f = mulberry32(seed); }
  next() { return this.f(); }
  range(a, b) { return a + (b - a) * this.f(); }
  int(a, b) { return Math.floor(a + (b - a + 1) * this.f()); }
  pick(arr) { return arr[Math.floor(this.f() * arr.length)]; }
  chance(p) { return this.f() < p; }
  sign() { return this.f() < 0.5 ? -1 : 1; }
}

// Hash of two integers to [0,1), stable across runs.
export function hash2(x, y) {
  let h = (Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263)) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

export const store = {
  get(k, d) { try { const v = localStorage.getItem('wtr.' + k); return v == null ? d : JSON.parse(v); } catch (e) { return d; } },
  set(k, v) { try { localStorage.setItem('wtr.' + k, JSON.stringify(v)); } catch (e) { /* private mode */ } }
};

// Uniform-grid spatial hash over the ground plane (x, z). Items are any objects; each query
// de-duplicates with a stamp so an item spanning several cells is returned once.
export class SpatialHash {
  constructor(cell = 16) { this.cell = cell; this.map = new Map(); this.stamp = 1; }
  _key(ix, iz) { return ((ix + 2048) << 12) | (iz + 2048); }
  insert(item, minX, minZ, maxX, maxZ) {
    const c = this.cell;
    const x0 = Math.floor(minX / c), x1 = Math.floor(maxX / c), z0 = Math.floor(minZ / c), z1 = Math.floor(maxZ / c);
    for (let ix = x0; ix <= x1; ix++) for (let iz = z0; iz <= z1; iz++) {
      const k = this._key(ix, iz); let b = this.map.get(k);
      if (!b) { b = []; this.map.set(k, b); }
      b.push(item);
    }
  }
  query(minX, minZ, maxX, maxZ, out = []) {
    const c = this.cell, st = ++this.stamp;
    const x0 = Math.floor(minX / c), x1 = Math.floor(maxX / c), z0 = Math.floor(minZ / c), z1 = Math.floor(maxZ / c);
    for (let ix = x0; ix <= x1; ix++) for (let iz = z0; iz <= z1; iz++) {
      const b = this.map.get(this._key(ix, iz)); if (!b) continue;
      for (let i = 0; i < b.length; i++) { const it = b[i]; if (it._qs !== st) { it._qs = st; out.push(it); } }
    }
    return out;
  }
  clear() { this.map.clear(); }
}

// A loose grid for moving things (cars, people). Rebuilt every frame: cheap for a few hundred items.
export class DynamicGrid {
  constructor(cell = 12) { this.cell = cell; this.map = new Map(); this.stamp = 1; }
  clear() { this.map.clear(); }
  add(item, x, z) {
    const k = ((Math.floor(x / this.cell) + 2048) << 12) | (Math.floor(z / this.cell) + 2048);
    let b = this.map.get(k); if (!b) { b = []; this.map.set(k, b); } b.push(item);
  }
  query(x, z, r, out = []) {
    const c = this.cell, st = ++this.stamp;
    const x0 = Math.floor((x - r) / c), x1 = Math.floor((x + r) / c), z0 = Math.floor((z - r) / c), z1 = Math.floor((z + r) / c);
    for (let ix = x0; ix <= x1; ix++) for (let iz = z0; iz <= z1; iz++) {
      const b = this.map.get(((ix + 2048) << 12) | (iz + 2048)); if (!b) continue;
      for (const it of b) if (it._dq !== st) { it._dq = st; out.push(it); }
    }
    return out;
  }
}

export const $ = (id) => document.getElementById(id);

export function fmtTime(t) {
  if (!isFinite(t)) return '--:--';
  const m = Math.floor(t / 60), s = t - m * 60;
  return m + ':' + (s < 10 ? '0' : '') + s.toFixed(1);
}
