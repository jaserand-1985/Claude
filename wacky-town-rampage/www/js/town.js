// Fluffington: the plush town. Lays out a 10x10 grid of blocks with a river, a park, a town square,
// districts (downtown towers, midtown shops, suburban houses), landmarks, ramps and bridges; builds
// the merged plush geometry per chunk; and answers the physics questions (how high is the ground
// here, what is solid, where are the roads).
import * as THREE from 'three';
import { PlushBuilder, style, TRS, col } from './plushgeo.js';
import { Pieces, PieceSet, DualBuilder } from './plushchunks.js';
import { FAB, PAT, SEAM, SHOP_NAMES } from './fabric.js';
import { RNG, SpatialHash, clamp, hash2 } from './util.js';

export const N = 10, P = 60, ROAD = 12, HR = 6, WALK = 4, CURB = 0.25;
export const LX = (i) => (i - N / 2) * P;
export const HALF = (N / 2) * P;          // 300: outer road centre lines
export const EDGE = HALF + 44;            // hedge boundary
export const RIVER_ROW = 6, BRIDGES = [2, 5, 8];
export const WATER_Y = -1.5;
const RIVER_Z0 = LX(RIVER_ROW) + HR + WALK, RIVER_Z1 = LX(RIVER_ROW + 1) - HR - WALK; // 70 .. 110
const CHUNK = 120;

const WALLS = ['#e8735a', '#f2c14e', '#7fc8f0', '#b39ddb', '#8fd6b4', '#ffb38a', '#e84a5f', '#fff1d6', '#6fb98f', '#f7a1c4', '#9ad0ec', '#ffd6a5', '#c3aed6', '#f4978e', '#84c5be', '#ffe08a', '#f6bd60', '#90be6d'];
const ROOFS = ['#c0392b', '#3d5a80', '#6a4c93', '#2a9d8f', '#e76f51', '#355070', '#8e44ad', '#d35400', '#b5446e'];
const TRIMS = ['#fff3dc', '#3d5a80', '#2a2d43', '#ffffff', '#f2c14e', '#e84a5f'];
const AWN = ['#e84a5f', '#2a9d8f', '#3d5a80', '#f2a541', '#6a4c93', '#43aa8b'];
const WALL_FABS = [FAB.FELT, FAB.FELT, FAB.FLEECE, FAB.WEAVE, FAB.KNIT, FAB.TWILL, FAB.CORD];

export const nodeKey = (i, j) => i * 64 + j;

// Chunk meshes pick their index run just before each draw (see Town.build), or none at all when the chunk's
// box is off screen (main pass) or outside the shadow box (shadow pass): three's own test uses the bounding
// sphere, which is loose round a 120 m chunk. A start past the end makes three skip the draw.
// Static town geometry lives on the GPU only: once a buffer is uploaded its CPU copy is dropped (about 20 MB
// of JavaScript memory). Nothing reads it back (collision uses the town's own spatial hash); a lost WebGL
// context reloads the page instead of re-uploading (render.js). geometry.userData.bytes keeps the size.
function releaseAfterUpload(geo) {
  let bytes = geo.index ? geo.index.array.byteLength : 0;
  const drop = function () { this.array = null; };
  for (const a of Object.values(geo.attributes)) { bytes += a.array.byteLength; a.onUpload(drop); }
  if (geo.index) geo.index.onUpload(drop);
  geo.userData.bytes = bytes;
}
function chunkRange() { const u = this.userData, c = u.chunk, r = c.lod ? u.lod1 : u.lod0; if (c.inView) this.geometry.setDrawRange(r[0], r[1]); else this.geometry.setDrawRange(1e9, 0); }
function chunkShadowRange() { const u = this.userData, r = u.shadow; if (u.chunk.inShadow) this.geometry.setDrawRange(r[0], r[1]); else this.geometry.setDrawRange(1e9, 0); }

export class Town {
  constructor(seed = 7) {
    this.seed = seed;
    this.rng = new RNG(seed);
    this.solid = new SpatialHash(16);     // static colliders
    this.features = new SpatialHash(16);  // ramps, bridges, mounds, ponds (ground height)
    this.props = [];                      // breakable props {type, x, z, rot}
    this.ao = [];                         // footprints for the baked contact-shadow map
    this.landmarks = [];                  // {name, x, z} for the map and races
    this.anim = [];                       // moving decorations (ferris wheel, flags)
    this.policeSpawn = null;
    this.layout();
  }

  // ---------------------------------------------------------------- layout
  layout() {
    const cells = this.cells = [];
    for (let bi = 0; bi < N; bi++) {
      cells.push([]);
      for (let bj = 0; bj < N; bj++) {
        const d = Math.max(Math.abs(bi - 4.5), Math.abs(bj - 4.5));
        cells[bi].push({ bi, bj, type: d <= 1.5 ? 'down' : d <= 2.5 ? 'mid' : 'sub' });
      }
    }
    const set = (bi, bj, type) => { cells[bi][bj].type = type; };
    for (let bi = 0; bi < N; bi++) set(bi, RIVER_ROW, 'river');
    for (const [bi, bj] of [[6, 2], [7, 2], [6, 3], [7, 3]]) set(bi, bj, 'park');
    set(4, 4, 'plaza'); set(5, 4, 'hall'); set(3, 3, 'police'); set(2, 4, 'fire'); set(8, 7, 'fair'); set(1, 8, 'watertower'); set(6, 8, 'school');
    set(0, 6, 'river');

    // road network
    const nodes = this.nodes = new Map();
    const segs = this.segs = [];
    const removed = new Set();
    const rm = (i0, j0, i1, j1) => { removed.add(nodeKey(i0, j0) + ':' + nodeKey(i1, j1)); };
    rm(7, 2, 7, 3); rm(7, 3, 7, 4); rm(6, 3, 7, 3); rm(7, 3, 8, 3); // park interior
    for (let i = 0; i <= N; i++) if (!BRIDGES.includes(i)) rm(i, RIVER_ROW, i, RIVER_ROW + 1);
    const node = (i, j) => {
      const k = nodeKey(i, j);
      let n = nodes.get(k);
      if (!n) { n = { k, i, j, x: LX(i), z: LX(j), adj: [], segs: [], phase: hash2(i * 3 + 1, j * 5 + 2) * 18 }; nodes.set(k, n); }
      return n;
    };
    const addSeg = (i0, j0, i1, j1) => {
      if (removed.has(nodeKey(i0, j0) + ':' + nodeKey(i1, j1))) return;
      const a = node(i0, j0), b = node(i1, j1);
      const s = { a, b, axis: i0 === i1 ? 'z' : 'x', len: P, bridge: i0 === i1 && j0 === RIVER_ROW && BRIDGES.includes(i0) };
      segs.push(s); a.adj.push(b); b.adj.push(a); a.segs.push(s); b.segs.push(s);
    };
    for (let j = 0; j <= N; j++) for (let i = 0; i < N; i++) addSeg(i, j, i + 1, j);
    for (let i = 0; i <= N; i++) for (let j = 0; j < N; j++) addSeg(i, j, i, j + 1);
    for (const n of nodes.values()) n.deg = n.adj.length;
  }

  // ---------------------------------------------------------------- physics queries
  // Height of the drivable surface at (x, z) and what it is: road, walk, grass, water, ramp, bridge, pond.
  groundAt(x, z, out = { h: 0, type: 'road' }) {
    // features first: bridges, ramps, mounds, pond
    const fs = this.features.query(x, z, x, z, this._fq || (this._fq = []));
    let best = null, bh = -1e9;
    for (const f of fs) {
      if (x < f.minX || x > f.maxX || z < f.minZ || z > f.maxZ) continue;
      const h = f.height(x, z);
      if (h > bh) { bh = h; best = f; }
    }
    this._fq.length = 0;
    if (best) { out.h = bh; out.type = best.type; return out; }
    if (Math.abs(x) > EDGE || Math.abs(z) > EDGE) { out.h = CURB; out.type = 'grass'; return out; }
    // grid: on a road strip?
    const fx = x / P + N / 2, fz = z / P + N / 2;
    const ri = Math.round(fx), rj = Math.round(fz);
    const dx = Math.abs(x - LX(ri)), dz = Math.abs(z - LX(rj));
    const inTown = fx > -0.1 && fx < N + 0.1 && fz > -0.1 && fz < N + 0.1;
    if (inTown && (dx < HR && ri >= 0 && ri <= N && this.roadAlongZ(ri, z) || dz < HR && rj >= 0 && rj <= N && this.roadAlongX(rj, x))) { out.h = 0; out.type = 'road'; return out; }
    // the river, all the way out under the verge to the hedge (bridges and the jump ramp were caught above)
    if (z > RIVER_Z0 && z < RIVER_Z1) { out.h = WATER_Y - 2; out.type = 'water'; return out; }
    const bi = Math.floor(fx), bj = Math.floor(fz);
    if (bi >= 0 && bi < N && bj >= 0 && bj < N) {
      const c = this.cells[bi][bj];
      if (c.type === 'park') { out.h = CURB; out.type = 'grass'; return out; }
    }
    out.h = CURB; out.type = inTown ? 'walk' : 'grass';
    return out;
  }
  // is there road along the x-line of index ri at this z? (i.e. a z-axis segment)
  roadAlongZ(ri, z) {
    const fz = z / P + N / 2;
    if (fz < -0.1 || fz > N + 0.1) return false;
    const j0 = clamp(Math.floor(fz), 0, N - 1);
    if (Math.abs(z - LX(Math.round(fz))) < HR) return this.nodes.has(nodeKey(ri, Math.round(fz))); // junction square
    return !!this.segBetween(ri, j0, ri, j0 + 1);
  }
  roadAlongX(rj, x) {
    const fx = x / P + N / 2;
    if (fx < -0.1 || fx > N + 0.1) return false;
    const i0 = clamp(Math.floor(fx), 0, N - 1);
    if (Math.abs(x - LX(Math.round(fx))) < HR) return this.nodes.has(nodeKey(Math.round(fx), rj));
    return !!this.segBetween(i0, rj, i0 + 1, rj);
  }
  segBetween(i0, j0, i1, j1) {
    const a = this.nodes.get(nodeKey(i0, j0)); if (!a) return null;
    const bk = nodeKey(i1, j1);
    for (const s of a.segs) if (s.a.k === bk || s.b.k === bk) return s;
    return null;
  }
  nearestNode(x, z) {
    let best = null, bd = 1e18;
    for (const n of this.nodes.values()) { const d = (n.x - x) ** 2 + (n.z - z) ** 2; if (d < bd) { bd = d; best = n; } }
    return best;
  }
  // traffic light: 'g', 'a' or 'r' for traffic moving along `axis` through node n at time t
  signal(n, axis, t) {
    if (n.deg < 3) return 'g';
    let ph = (t + n.phase) % 18; if (axis === 'z') ph = (ph + 9) % 18;
    return ph < 7.5 ? 'g' : ph < 9 ? 'a' : 'r';
  }

  addBox(minX, minZ, maxX, maxZ, top = 30, kind = 'building') {
    const o = { minX, minZ, maxX, maxZ, top, kind, shape: 'box' };
    this.solid.insert(o, minX, minZ, maxX, maxZ);
    return o;
  }
  addCircle(x, z, r, top = 10, kind = 'tree') {
    const o = { x, z, r, top, kind, shape: 'circle', minX: x - r, minZ: z - r, maxX: x + r, maxZ: z + r };
    this.solid.insert(o, x - r, z - r, x + r, z + r);
    return o;
  }
  addFeature(f) { this.features.insert(f, f.minX, f.minZ, f.maxX, f.maxZ); return f; }

  // ---------------------------------------------------------------- geometry
  build(scene, mat, quality = 'high') {
    this.detail = quality === 'high' ? 1 : 0.6;
    const chunks = new Map();
    const get = (x, z) => {
      const cx = Math.floor((x + EDGE + 60) / CHUNK), cz = Math.floor((z + EDGE + 60) / CHUNK);
      const k = cx * 100 + cz;
      let c = chunks.get(k);
      if (!c) {
        // every shape is sewn twice: the full chunk and its far-detail copy (plushchunks.js)
        c = { key: k, ground: new DualBuilder(), solid: new DualBuilder(CURB), pieces: [], lod: 0, mesh: null };
        c.ground.chunk = c.solid.chunk = c;
        chunks.set(k, c);
      }
      return c;
    };
    this._get = get;
    this.buildRoads(get);
    for (let bi = 0; bi < N; bi++) for (let bj = 0; bj < N; bj++) this.buildCell(this.cells[bi][bj], get);
    this.buildRiver(get);
    this.buildOutskirts(get);
    this.buildSignals(get);
    this.buildRamps(get);
    // One mesh per chunk holding both levels of detail; its index runs are ground0, solid0, solid1, ground1.
    // The main pass draws ground0 + solid0 (LOD0) or solid1 + ground1 (LOD1); the shadow pass always draws
    // solid1, the far-detail buildings, as the shadow casters (the ground casts none).
    this.meshes = [];
    const sewn = [];
    let ext = 0;
    for (const c of chunks.values()) {
      const all = new PlushBuilder();
      const g0 = c.ground.lod0, s0 = c.solid.lod0, s1 = c.solid.lod1, g1 = c.ground.lod1;
      all.append(g0); all.append(s0); const iS0 = all.idx.length;
      all.append(s1); const iS1 = all.idx.length;
      all.append(g1); const iEnd = all.idx.length;
      const verts = [g0.vcount + s0.vcount, s1.vcount + g1.vcount, s1.vcount]; // LOD0, LOD1, shadow casters
      c.ground = c.solid = null; // the builders' arrays are no longer needed
      if (!iEnd) { c.box = new THREE.Box3(); continue; }
      ext = Math.max(ext, all.halfExtent());
      sewn.push({ c, all, iS0, iS1, iEnd, verts });
    }
    // 16-bit positions on one grid for the whole town (PlushBuilder.buildPacked): the biggest chunk sets the
    // step, and every chunk's centre sits on the grid, so neighbouring chunks share their grid points.
    const step = (ext + 1) / 32767;
    for (const { c, all, iS0, iS1, iEnd, verts } of sewn) {
      const { geo, center, scale } = all.buildPacked(step);
      releaseAfterUpload(geo);
      const m = new THREE.Mesh(geo, mat);
      m.name = 'chunk';
      m.receiveShadow = true; m.castShadow = iS1 > iS0;
      m.position.set(center[0], center[1], center[2]); m.scale.setScalar(scale);
      m.matrixAutoUpdate = false; m.updateMatrix();
      m.userData = { chunk: c, lod0: [0, iS0], lod1: [iS0, iEnd - iS0], shadow: [iS0, iS1 - iS0], verts, tris: [iS0 / 3, (iEnd - iS0) / 3] };
      m.onBeforeRender = chunkRange; m.onBeforeShadow = chunkShadowRange;
      scene.add(m); this.meshes.push(m); c.mesh = m;
      c.box = geo.boundingBox.clone().applyMatrix4(m.matrix);
      for (const p of c.pieces) c.box.expandByPoint(new THREE.Vector3(p.m[12], p.m[13], p.m[14]));
      c.box.expandByScalar(4);
    }
    this.chunks = [...chunks.values()];
    this.pieces = new PieceSet(scene, mat.userData.tinted || mat, this.chunks);
    this.pieces.fill(this.chunks);
    this.buildAnimated(scene, mat);
    return this;
  }

  // roads: intersections, segments with markings, bridges
  buildRoads(get) {
    const asphalt = (pp) => style({ color: '#5e5b66', fab: FAB.CORD, pat: PAT.ROAD, pp, seam: SEAM.NONE, scale: 1.4 });
    for (const n of this.nodes.values()) {
      const b = get(n.x, n.z).ground;
      b.flat({ x0: n.x - HR, z0: n.z - HR, x1: n.x + HR, z1: n.z + HR, y: 0, seg: 12, style: style({ color: '#5e5b66', fab: FAB.CORD, seam: SEAM.NONE, scale: 1.4 }) });
      // a big felt button "manhole" in busy junctions
      if (n.deg === 4 && (n.i + n.j) % 3 === 0) b.cyl({ r: 1.1, h: 0.06, rr: 0.03, n: 14, style: style({ color: '#6e7184', fab: FAB.VINYL, seam: SEAM.NONE }), cap: style({ color: '#6e7184', fab: FAB.VINYL, pat: PAT.DOTS, pp: [0.7, 0.12, 0, 0], seam: SEAM.NONE }), m: TRS(n.x, 0.0, n.z) });
    }
    for (const s of this.segs) {
      const a = s.a, b2 = s.b;
      const cwA = a.deg >= 3 ? 1 : 0, cwB = b2.deg >= 3 ? 1 : 0;
      const pp = [cwA, cwB, 1, a.deg >= 3 || b2.deg >= 3 ? 1 : 0];
      if (s.bridge) { this.buildBridge(s, get); continue; }
      const B = get((a.x + b2.x) / 2, (a.z + b2.z) / 2).ground;
      if (s.axis === 'x') B.flat({ x0: a.x + HR, z0: a.z - HR, x1: b2.x - HR, z1: a.z + HR, y: 0, seg: 16, along: 'x', flipAcross: true, style: asphalt(pp) });
      else B.flat({ x0: a.x - HR, z0: a.z + HR, x1: a.x + HR, z1: b2.z - HR, y: 0, seg: 16, along: 'z', flipAcross: true, style: asphalt(pp) });
    }
  }

  buildBridge(s, get) {
    const x = s.a.x, z0 = s.a.z + HR, z1 = s.b.z - HR, L = z1 - z0, H = 2.6;
    const hAt = (z) => H * Math.sin(Math.PI * clamp((z - z0) / L, 0, 1));
    this.addFeature({ type: 'bridge', minX: x - HR, maxX: x + HR, minZ: z0, maxZ: z1, height: (px, pz) => hAt(pz) });
    const B = get(x, (z0 + z1) / 2);
    const segN = 12;
    const road = style({ color: '#5e5b66', fab: FAB.CORD, pat: PAT.ROAD, pp: [0, 0, 2, 0], seam: SEAM.NONE, scale: 1.4 });
    const deck = style({ color: '#c98b5e', fab: FAB.CORD, seam: SEAM.STITCHED });
    const rail = style({ color: '#f2c14e', fab: FAB.FELT, seam: SEAM.STITCHED });
    for (let k = 0; k < segN; k++) {
      const za = z0 + (L * k) / segN, zb = z0 + (L * (k + 1)) / segN;
      const ha = hAt(za), hb = hAt(zb);
      // road surface as a quad strip; panel coords so markings flow along the bridge
      B.ground.quad({ pts: [[x + HR, ha + 0.02, za], [x - HR, ha + 0.02, za], [x - HR, hb + 0.02, zb], [x + HR, hb + 0.02, zb]].map((p) => p), st: [[za - z0, ROAD], [za - z0, 0], [zb - z0, 0], [zb - z0, ROAD]].map(([a, c]) => [a, ROAD - c]), panel: [L, ROAD], style: road, n: [0, 1, 0] });
      const zm = (za + zb) / 2, hm = (ha + hb) / 2, pitch = Math.atan2(hb - ha, zb - za);
      B.solid.box({ w: ROAD + 1.4, h: 0.9, d: (zb - za) + 0.25, r: 0.3, puff: 0, seg: 4, style: deck, m: TRS(x, hm - 0.57, zm, 0, -pitch), bottom: true });
      for (const sx of [-1, 1]) B.solid.box({ w: 0.55, h: 1.0, d: (zb - za) + 0.1, r: 0.22, puff: 0.08, seg: 3, style: rail, m: TRS(x + sx * (HR + 0.4), hm + 0.5, zm, 0, -pitch) });
    }
    // piers in the water
    for (const zz of [z0 + L * 0.3, z0 + L * 0.7]) B.solid.cyl({ r: 1.6, h: 5, rr: 0.5, n: 14, style: style({ color: '#9aa4c6', fab: FAB.KNIT, seam: SEAM.CREASE }), m: TRS(x, WATER_Y + 1.2, zz) });
    for (const sx of [-1, 1]) this.addBox(x + sx * (HR + 0.4) - 0.35, z0, x + sx * (HR + 0.4) + 0.35, z1, 4, 'rail');
  }

  // A city block: its raised felt slab (sidewalks), then whatever stands on it.
  buildCell(c, get) {
    const x0 = LX(c.bi), z0 = LX(c.bj), x1 = LX(c.bi + 1), z1 = LX(c.bj + 1);
    const cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
    const C = get(cx, cz);
    const rng = new RNG(this.seed * 977 + c.bi * 31 + c.bj * 7);
    if (c.type === 'river') return; // river row is built separately
    const sx0 = x0 + HR, sz0 = z0 + HR, sx1 = x1 - HR, sz1 = z1 - HR; // slab (sidewalk outer edge)
    const lx0 = sx0 + WALK, lz0 = sz0 + WALK, lx1 = sx1 - WALK, lz1 = sz1 - WALK; // lot
    const parkMerge = c.type === 'park';
    if (parkMerge) { this.buildParkPiece(c, get, rng); return; }
    const walkCol = c.type === 'sub' ? '#e3d9c8' : c.type === 'down' ? '#d2cbc4' : '#ddd3c6';
    C.ground.box({ w: sx1 - sx0, h: 0.5, d: sz1 - sz0, r: 0.24, puff: 0.05, seg: 12, style: style({ color: walkCol, fab: FAB.FELT, seam: SEAM.STITCHED, scale: 1.3 }), m: TRS(cx, CURB - 0.25, cz) });
    // sidewalk furniture: lamp posts (breakable), hydrant
    this.sidewalkProps(c, sx0, sz0, sx1, sz1, rng);
    const plots = [[lx0, lz0, cx, cz], [cx, lz0, lx1, cz], [lx0, cz, cx, lz1], [cx, cz, lx1, lz1]];
    const frontOf = (px0, pz0, px1, pz1) => {
      // face the street nearest this plot (prefer the longer frontage)
      const ds = [[pz0 - lz0, Math.PI], [lz1 - pz1, 0], [px0 - lx0, -Math.PI / 2], [lx1 - px1, Math.PI / 2]];
      ds.sort((a, b) => a[0] - b[0]);
      return rng.chance(0.75) ? ds[0][1] : ds[1][1];
    };
    switch (c.type) {
      case 'plaza': this.buildPlaza(C, cx, cz, lx0, lz0, lx1, lz1, rng); break;
      case 'hall': this.buildHall(C, cx, cz, rng); break;
      case 'fair': this.buildFair(C, cx, cz, lx0, lz0, lx1, lz1, rng); break;
      case 'watertower': {
        this.buildWaterTower(C, cx - 6, cz - 6);
        for (const p of [plots[1], plots[2], plots[3]]) this.buildHousePlot(C, p, frontOf(...p), rng);
        break;
      }
      case 'police': case 'fire': case 'school': {
        const name = c.type === 'police' ? 'POLICE' : c.type === 'fire' ? 'FIRE STATION' : 'SCHOOL';
        const colr = c.type === 'police' ? '#3d5a80' : c.type === 'fire' ? '#d64545' : '#f2c14e';
        this.buildCivic(C, cx, cz, lx1 - lx0 - 4, lz1 - lz0 - 10, name, colr, rng);
        if (c.type === 'police') this.policeSpawn = { x: cx, z: z1, h: 0 };
        break;
      }
      case 'down': {
        if (rng.chance(0.3)) {
          const big = rng.range(26, 32);
          this.buildTower(C, cx, cz, big, big, frontOf(lx0, lz0, lx1, lz1), rng, rng.int(7, 11));
        } else for (const p of plots) this.buildTower(C, (p[0] + p[2]) / 2, (p[1] + p[3]) / 2, rng.range(14, 18), rng.range(14, 18), frontOf(...p), rng, rng.int(4, 9));
        break;
      }
      case 'mid': {
        for (const p of plots) {
          if (rng.chance(0.12)) { this.buildMiniPark(C, p, rng); continue; }
          this.buildShop(C, (p[0] + p[2]) / 2, (p[1] + p[3]) / 2, rng.range(13, 17.5), rng.range(12, 17), frontOf(...p), rng, rng.int(2, 4));
        }
        break;
      }
      default: for (const p of plots) this.buildHousePlot(C, p, frontOf(...p), rng);
    }
  }

  sidewalkProps(c, sx0, sz0, sx1, sz1, rng) {
    const inset = 1.0;
    const edges = [[sx0 + 6, sz0 + inset, sx1 - 6, sz0 + inset, 0], [sx0 + 6, sz1 - inset, sx1 - 6, sz1 - inset, Math.PI], [sx0 + inset, sz0 + 6, sx0 + inset, sz1 - 6, Math.PI / 2], [sx1 - inset, sz0 + 6, sx1 - inset, sz1 - 6, -Math.PI / 2]];
    for (const [ax, az, bx, bz, rot] of edges) {
      const len = Math.hypot(bx - ax, bz - az), n = Math.max(1, Math.round(len / 17));
      for (let k = 0; k <= n; k++) {
        const t = k / n; const x = ax + (bx - ax) * t, z = az + (bz - az) * t;
        if (k % 2 === 0) this.props.push({ type: 'lamp', x, z, rot });
        else if (c.type !== 'sub' && rng.chance(0.35)) this.props.push({ type: rng.chance(0.5) ? 'bin' : 'news', x, z, rot });
      }
      if (rng.chance(0.5)) { const t = rng.range(0.2, 0.8); this.props.push({ type: 'hydrant', x: ax + (bx - ax) * t + (rng.chance(0.5) ? 0.8 : -0.8), z: az + (bz - az) * t, rot }); }
    }
  }

  // ---- buildings
  wallStyle(rng, colr, bay = 3, fh = 3.3, wf = 0.5, hf = 0.55) {
    const fab = rng.pick(WALL_FABS);
    const pat = rng.chance(0.18) ? PAT.BRICKS : PAT.WINDOWS;
    if (pat === PAT.BRICKS) return { s: style({ color: colr, fab: FAB.FELT, pat: PAT.WINDOWS, pp: [bay, fh, wf, hf], seam: SEAM.STITCHED }), bricks: true };
    return { s: style({ color: colr, fab, pat, pp: [bay, fh, wf, hf], seam: SEAM.STITCHED }) };
  }

  footprint(x, z, w, d, rot, h, kind = 'building') {
    const sw = Math.abs(Math.sin(rot)) > 0.5;
    const hw = (sw ? d : w) / 2, hd = (sw ? w : d) / 2;
    this.addBox(x - hw, z - hd, x + hw, z + hd, h, kind);
    this.ao.push({ x0: x - hw, z0: z - hd, x1: x + hw, z1: z + hd, h });
  }

  buildHousePlot(C, p, rot, rng) {
    const [px0, pz0, px1, pz1] = p;
    const cx = (px0 + px1) / 2, cz = (pz0 + pz1) / 2;
    const S = C.solid;
    // lawn
    C.ground.box({ w: px1 - px0 - 0.6, h: 0.16, d: pz1 - pz0 - 0.6, r: 0.08, puff: 0.06, seg: 8, style: style({ color: rng.pick(['#7cc46e', '#86c96a', '#6fbf73']), fab: FAB.TERRY, seam: SEAM.STITCHED, scale: 1.2 }), m: TRS(cx, CURB - 0.05, cz) });
    const w = rng.range(8.5, 11), d = rng.range(7.5, 9.5);
    const fx = Math.sin(rot), fz = Math.cos(rot);
    const hx = cx - fx * 1.5, hz = cz - fz * 1.5; // set back from the street
    const floors = rng.chance(0.4) ? 2 : 1, fh = 3.0, H = floors * fh;
    const wallC = rng.pick(WALLS), roofC = rng.pick(ROOFS);
    const ws = this.wallStyle(rng, wallC, 2.7, fh, 0.42, 0.48);
    S.box({ w, h: H, d, r: 0.35, puff: 0.2, seg: 6, style: ws.s, faces: { py: false }, m: TRS(hx, CURB + H / 2, hz, rot) });
    const along = w >= d;
    S.roof({ w: along ? w : d, d: along ? d : w, h: rng.range(2.4, 3.4), t: 0.45, over: 0.55, style: style({ color: roofC, fab: rng.chance(0.5) ? FAB.FELT : FAB.KNIT, pat: PAT.SHINGLES, pp: [0.9, 0.55, 0.22, 0], seam: SEAM.CREASE }), gable: style({ color: wallC, fab: FAB.FELT, seam: SEAM.NONE }), ridge: style({ color: roofC, fab: FAB.KNIT, seam: SEAM.NONE }), m: TRS(hx, CURB + H, hz, rot + (along ? 0 : Math.PI / 2)) });
    // door + knob, on the street side (local +z)
    const door = new THREE.Matrix4().multiplyMatrices(TRS(hx, CURB, hz, rot), TRS(0, 1.1, d / 2 + 0.05));
    S.box({ w: 1.3, h: 2.2, d: 0.3, r: 0.05, puff: 0, seg: 4, style: style({ color: rng.pick(['#8e44ad', '#2a9d8f', '#c0392b', '#3d5a80', '#6d4c41']), fab: FAB.CORD, seam: SEAM.STITCHED }), m: door });
    S.sphere({ r: 0.1, w: 4, h: 3, style: style({ color: '#f2c14e', fab: FAB.VINYL, seam: SEAM.NONE }), m: door.clone().multiply(TRS(0.4, 0, 0.18)) });
    // chimney
    if (rng.chance(0.6)) S.box({ w: 0.9, h: 2.4, d: 0.9, r: 0.05, puff: 0, seg: 4, style: style({ color: '#c96a4a', fab: FAB.FELT, pat: PAT.BRICKS, pp: [0.5, 0.25, 0.2, 0], seam: SEAM.NONE }), m: new THREE.Matrix4().multiplyMatrices(TRS(hx, CURB + H, hz, rot), TRS(w * 0.25, 1.9, -d * 0.15)) });
    this.footprint(hx, hz, w, d, rot, H + 3);
    // yard: pompom trees, mailbox, picket fence along the street with a gap for the path
    const ox = cx + fx * (Math.abs(fx) > 0.5 ? (px1 - px0) / 2 - 0.8 : 0), oz = cz + fz * (Math.abs(fz) > 0.5 ? (pz1 - pz0) / 2 - 0.8 : 0);
    const rx = Math.cos(rot), rz = -Math.sin(rot);
    const span = Math.abs(fx) > 0.5 ? pz1 - pz0 : px1 - px0;
    for (let s = -span / 2 + 1.2; s < span / 2 - 1; s += 2.0) {
      if (Math.abs(s) < 1.6) continue;
      this.props.push({ type: 'fence', x: ox + rx * s, z: oz + rz * s, rot });
    }
    this.props.push({ type: 'mailbox', x: ox + rx * 2.4 - fx * 0.2, z: oz + rz * 2.4 - fz * 0.2, rot });
    for (let k = 0; k < 2; k++) {
      const side = k === 0 ? -1 : 1;
      if (rng.chance(0.75)) this.tree(S, ox + rx * side * rng.range(4.5, 7) - fx * rng.range(2.2, 3.4), oz + rz * side * rng.range(4.5, 7) - fz * rng.range(2.2, 3.4), rng);
    }
  }

  // Trees are instanced near the camera (plushchunks.js); the chunk keeps where each one stands.
  // The random numbers are drawn in the same order as when trees were sewn into the chunks.
  tree(S, x, z, rng, kind) {
    kind = kind || (rng.chance(0.25) ? 'pine' : 'pom');
    const list = S.chunk.pieces;
    if (kind === 'pine') {
      const h = rng.range(6, 8.5);
      const g = rng.pick(['#3f8f5a', '#4c9a63', '#2f7d55']);
      const yaws = [rng.range(0, 6), rng.range(0, 6), rng.range(0, 6)];
      Pieces.pine(list, S.lod1, x, z, g, yaws);
      this.addCircle(x, z, 0.6, h, 'tree');
      this.ao.push({ cx: x, cz: z, r: 2.2 });
      return;
    }
    const h = rng.range(3.2, 4.6);
    const g = rng.pick(['#5fb85a', '#6cc25e', '#4ea84a', '#88c057', '#7cc46e']);
    const R = rng.range(2.0, 2.8);
    let top = null;
    if (rng.chance(0.6)) { const tx = x + rng.range(-1.2, 1.2); top = [tx, z + rng.range(-1.2, 1.2)]; }
    const apples = [];
    if (rng.chance(0.3)) for (let k = 0; k < 4; k++) { // felt apples / blossoms
      const a = rng.range(0, 6.28), e = rng.range(-0.3, 0.9);
      const c = rng.pick(['#e84a5f', '#ffd166', '#f7a1c4']);
      apples.push([x + Math.cos(a) * Math.cos(e) * R, CURB + h + R * 0.6 + Math.sin(e) * R, z + Math.sin(a) * Math.cos(e) * R, c]);
    }
    Pieces.pom(list, S.lod1, x, z, h, g, R, top, apples);
    this.addCircle(x, z, 0.7, h + R, 'tree');
    this.ao.push({ cx: x, cz: z, r: R * 0.9 });
  }

  awningAndSign(S, x, z, rot, w, d, h0, rng, signIdx) {
    const base = TRS(x, CURB, z, rot);
    const ac = rng.pick(AWN);
    const aw = Math.min(w - 2, 11);
    S.box({ w: aw, h: 0.32, d: 2.4, r: 0.14, puff: 0.12, seg: 2, style: style({ color: ac, fab: FAB.WEAVE, pat: PAT.STRIPES, pp: [0.55, ...col('#fff3dc')], seam: SEAM.CREASE }), m: base.clone().multiply(TRS(0, h0 - 0.15, d / 2 + 1.05, 0, 0.33)) });
    // scalloped valance: a row of felt pompoms
    for (let k = 0; k < Math.floor(aw / 1.1); k++) S.sphere({ r: 0.24, w: 5, h: 3, style: style({ color: ac, fab: FAB.FELT, seam: SEAM.NONE }), m: base.clone().multiply(TRS(-aw / 2 + 0.55 + k * 1.1, h0 - 0.65, d / 2 + 2.25)) });
    const signW = Math.min(w - 3, 9);
    S.box({ w: signW, h: 1.4, d: 0.36, r: 0.15, puff: 0.06, seg: 2, style: style({ color: rng.pick(['#3d5a80', '#2a2d43', '#6a4c93', '#264653', '#8e2a40']), fab: FAB.FELT, seam: SEAM.STITCHED }), faces: { pz: style({ color: rng.pick(['#3d5a80', '#2a2d43', '#6a4c93', '#264653', '#8e2a40']), fab: FAB.FELT, pat: PAT.SIGN, pp: [signIdx, 0, 0, 0], seam: SEAM.NONE }) }, m: base.clone().multiply(TRS(0, h0 + 0.95, d / 2 + 0.2)) });
  }

  buildShop(C, x, z, w, d, rot, rng, floors) {
    const S = C.solid;
    const gh = 3.8, uh = (floors - 1) * 3.3, H = gh + uh;
    const wallC = rng.pick(WALLS);
    const ground = style({ color: rng.pick(TRIMS.slice(0, 4)), fab: FAB.WEAVE, pat: PAT.WINDOWS, pp: [4.4, gh, 0.74, 0.6], seam: SEAM.STITCHED });
    S.box({ w: w + 0.3, h: gh, d: d + 0.3, r: 0.35, puff: 0.15, seg: 4, style: ground, faces: { py: false }, m: TRS(x, CURB + gh / 2, z, rot) });
    const ws = this.wallStyle(rng, wallC, 3.0, 3.3, 0.5, 0.55);
    S.box({ w, h: uh, d, r: 0.45, puff: 0.22, seg: 4, style: ws.s, faces: { py: style({ color: wallC, fab: FAB.FELT, seam: SEAM.STITCHED }) }, m: TRS(x, CURB + gh + uh / 2, z, rot) });
    // parapet rim
    S.box({ w: w + 0.5, h: 0.55, d: d + 0.5, r: 0.22, puff: 0.1, seg: 4, style: style({ color: rng.pick(TRIMS), fab: FAB.KNIT, seam: SEAM.STITCHED }), faces: { py: style({ color: '#a7a9b8', fab: FAB.FELT, seam: SEAM.NONE }) }, m: TRS(x, CURB + H + 0.2, z, rot) });
    this.awningAndSign(S, x, z, rot, w, d, gh, rng, rng.int(0, 31));
    if (rng.chance(0.6)) S.box({ w: 2.2, h: 1.4, d: 1.6, r: 0.25, puff: 0.1, seg: 2, style: style({ color: '#b8bccb', fab: FAB.VINYL, pat: PAT.STRIPES, pp: [0.25, ...col('#9a9eb0')], seam: SEAM.CREASE }), m: new THREE.Matrix4().multiplyMatrices(TRS(x, CURB + H + 0.4, z, rot), TRS(rng.range(-w / 4, w / 4), 0.7, rng.range(-d / 4, 0))) });
    this.footprint(x, z, w + 0.3, d + 0.3, rot, H + 1);
  }

  buildTower(C, x, z, w, d, rot, rng, floors) {
    const S = C.solid;
    const gh = 4.2, fh = 3.4;
    const wallC = rng.pick(WALLS), wall2 = rng.pick(WALLS);
    const base = style({ color: rng.pick(TRIMS.slice(0, 4)), fab: FAB.WEAVE, pat: PAT.WINDOWS, pp: [4.6, gh, 0.76, 0.62], seam: SEAM.STITCHED });
    S.box({ w: w + 0.4, h: gh, d: d + 0.4, r: 0.4, puff: 0.15, seg: 5, style: base, faces: { py: false }, m: TRS(x, CURB + gh / 2, z, rot) });
    let y = CURB + gh;
    const sections = floors > 6 ? 2 : 1;
    let cw = w, cd = d;
    let fl = floors - 1;
    for (let s = 0; s < sections; s++) {
      const n = s === sections - 1 ? fl : Math.ceil(fl * 0.6);
      fl -= n;
      const h = n * fh;
      const pat = rng.chance(0.2) ? PAT.QUILT : PAT.WINDOWS;
      const st = pat === PAT.QUILT ? style({ color: s ? wall2 : wallC, fab: FAB.FLEECE, pat: PAT.QUILT, pp: [2.2, 0, 0, 0], seam: SEAM.STITCHED })
        : style({ color: s ? wall2 : wallC, fab: rng.pick(WALL_FABS), pat: PAT.WINDOWS, pp: [3.0, fh, rng.range(0.45, 0.62), rng.range(0.5, 0.62)], seam: SEAM.STITCHED });
      S.box({ w: cw, h, d: cd, r: 0.55, puff: 0.3, seg: 5, style: st, faces: { py: style({ color: '#a7a9b8', fab: FAB.FELT, seam: SEAM.STITCHED }) }, m: TRS(x, y + h / 2, z, rot) });
      y += h;
      S.box({ w: cw + 0.6, h: 0.6, d: cd + 0.6, r: 0.25, puff: 0.12, seg: 5, style: style({ color: rng.pick(TRIMS), fab: FAB.KNIT, seam: SEAM.STITCHED }), m: TRS(x, y + 0.1, z, rot) });
      cw -= rng.range(2, 4); cd -= rng.range(2, 4);
    }
    this.awningAndSign(S, x, z, rot, w, d, gh, rng, rng.int(0, 31));
    // crown: water tank or antenna with a pompom
    const top = TRS(x, y + 0.4, z, rot);
    if (rng.chance(0.5)) {
      for (const [a, b] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) S.cyl({ r: 0.12, h: 2, rr: 0.04, n: 6, style: style({ color: '#6d4c41', fab: FAB.CORD, seam: SEAM.NONE }), m: top.clone().multiply(TRS(a * 1.1, 1, b * 1.1)) });
      S.cyl({ r: 1.7, h: 2.4, rr: 0.4, n: 14, style: style({ color: '#c98b5e', fab: FAB.CORD, seam: SEAM.CREASE }), m: top.clone().multiply(TRS(0, 3.1, 0)) });
      S.sphere({ r: 1.8, sy: 0.55, w: 12, h: 6, topOnly: true, style: style({ color: '#8e5a3c', fab: FAB.KNIT, seam: SEAM.NONE }), m: top.clone().multiply(TRS(0, 4.25, 0)) });
    } else {
      S.cyl({ r: 0.14, h: 6, rr: 0.05, n: 6, style: style({ color: '#d0d3de', fab: FAB.VINYL, seam: SEAM.NONE }), m: top.clone().multiply(TRS(0, 3, 0)) });
      S.sphere({ r: 0.55, w: 10, h: 7, style: style({ color: '#e84a5f', fab: FAB.TERRY, seam: SEAM.NONE }), m: top.clone().multiply(TRS(0, 6.2, 0)) });
    }
    this.footprint(x, z, w + 0.4, d + 0.4, rot, y + 2);
  }

  buildCivic(C, x, z, w, d, name, colr, rng) {
    const S = C.solid, H = 9;
    const rot = 0;
    S.box({ w, h: H, d, r: 0.5, puff: 0.25, seg: 5, style: style({ color: colr, fab: FAB.FELT, pat: PAT.WINDOWS, pp: [3.6, 4.2, 0.55, 0.5], seam: SEAM.STITCHED }), faces: { py: style({ color: '#a7a9b8', fab: FAB.FELT, seam: SEAM.STITCHED }) }, m: TRS(x, CURB + H / 2, z, rot) });
    S.box({ w: w + 0.6, h: 0.7, d: d + 0.6, r: 0.3, puff: 0.12, seg: 5, style: style({ color: '#fff3dc', fab: FAB.KNIT, seam: SEAM.STITCHED }), m: TRS(x, CURB + H + 0.15, z, rot) });
    const idx = SHOP_NAMES.indexOf(name);
    const sw = Math.min(w - 4, 14);
    S.box({ w: sw, h: 2.0, d: 0.4, r: 0.2, puff: 0.08, seg: 2, style: style({ color: '#2a2d43', fab: FAB.FELT, seam: SEAM.STITCHED }), faces: { pz: style({ color: '#2a2d43', fab: FAB.FELT, pat: PAT.SIGN, pp: [idx, 0, 0, 0], seam: SEAM.NONE }) }, m: TRS(x, CURB + H - 1.4, z + d / 2 + 0.2) });
    if (name === 'FIRE STATION') for (const ox of [-5, 0, 5]) S.box({ w: 4, h: 4.2, d: 0.3, r: 0.15, puff: 0.05, seg: 2, style: style({ color: '#f0f0f0', fab: FAB.WEAVE, pat: PAT.STRIPES, pp: [0.35, ...col('#cfd3dc')], seam: SEAM.STITCHED }), m: TRS(x + ox, CURB + 2.1, z + d / 2 + 0.1, 0, 0, Math.PI / 2) });
    if (name === 'SCHOOL') {
      S.box({ w: 3, h: 4, d: 3, r: 0.3, puff: 0.12, seg: 2, style: style({ color: '#e84a5f', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(x, CURB + H + 2.4, z) });
      S.roof({ w: 3.6, d: 3.6, h: 2, t: 0.35, over: 0.3, style: style({ color: '#3d5a80', fab: FAB.FELT, pat: PAT.SHINGLES, pp: [0.6, 0.4, 0.2, 0], seam: SEAM.CREASE }), gable: style({ color: '#e84a5f' }), ridge: false, m: TRS(x, CURB + H + 4.4, z) });
    }
    if (name === 'POLICE') {
      // a lighthouse-style blue lamp on the roof
      S.cyl({ r: 0.9, h: 1.6, rr: 0.3, n: 12, style: style({ color: '#4a7fe0', fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(x, CURB + H + 1.3, z) });
    }
    this.footprint(x, z, w, d, rot, H + 1);
    for (const sx of [-1, 1]) this.tree(S, x + sx * (w / 2 - 1), z + d / 2 + 3.2, rng, 'pom');
  }

  buildMiniPark(C, p, rng) {
    const [px0, pz0, px1, pz1] = p;
    const cx = (px0 + px1) / 2, cz = (pz0 + pz1) / 2;
    C.ground.box({ w: px1 - px0 - 1, h: 0.18, d: pz1 - pz0 - 1, r: 0.08, puff: 0.08, seg: 8, style: style({ color: '#79c26c', fab: FAB.TERRY, seam: SEAM.STITCHED, scale: 1.2 }), m: TRS(cx, CURB + 0.03, cz) });
    for (let k = 0; k < 3; k++) this.tree(C.solid, cx + rng.range(-5, 5), cz + rng.range(-5, 5), rng);
    this.props.push({ type: 'bench', x: cx, z: cz + 3, rot: 0 });
  }

  buildPlaza(C, cx, cz, lx0, lz0, lx1, lz1, rng) {
    C.ground.box({ w: lx1 - lx0 + 0.2, h: 0.12, d: lz1 - lz0 + 0.2, r: 0.05, puff: 0.03, seg: 10, style: style({ color: '#e9b8a0', fab: FAB.FELT, pat: PAT.COBBLE, pp: [1.3, 0, 0, 0], seam: SEAM.STITCHED }), m: TRS(cx, CURB + 0.01, cz) });
    const S = C.solid;
    // the Big Button fountain
    S.cyl({ r: 7.5, h: 1.0, rr: 0.45, n: 28, style: style({ color: '#8fd6e8', fab: FAB.FLEECE, seam: SEAM.STITCHED }), cap: style({ color: '#7cc8e0', fab: FAB.VINYL, pat: PAT.WATER, seam: SEAM.NONE }), m: TRS(cx, CURB + 0.5, cz) });
    S.cyl({ r: 4.2, h: 1.0, rr: 0.4, n: 24, style: style({ color: '#e84a5f', fab: FAB.VINYL, seam: SEAM.NONE }), cap: style({ color: '#e84a5f', fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(cx, CURB + 1.5, cz) });
    for (const [a, b] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) S.cyl({ r: 0.55, h: 0.1, rr: 0.03, n: 10, style: style({ color: '#7a1f2d', fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(cx + a * 1.3, CURB + 2.02, cz + b * 1.3) });
    for (const s of [1, -1]) S.box({ w: 3.7, h: 0.22, d: 0.3, r: 0.1, puff: 0, seg: 2, style: style({ color: '#fff3dc', fab: FAB.KNIT, seam: SEAM.NONE }), m: TRS(cx, CURB + 2.12, cz, s * Math.PI / 4) });
    this.addCircle(cx, cz, 7.6, 2.2, 'fountain');
    this.ao.push({ cx, cz, r: 8 });
    this.anim.push({ type: 'fountain', x: cx, z: cz, y: CURB + 2.2 });
    this.landmarks.push({ name: 'Big Button Fountain', x: cx, z: cz });
    for (const [a, b] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) {
      this.tree(S, cx + a * 15, cz + b * 15, rng, 'pom');
      this.props.push({ type: 'bench', x: cx + a * 11, z: cz + b * 11, rot: Math.atan2(-a, -b) });
    }
    for (let k = 0; k < 8; k++) { const a = (k / 8) * Math.PI * 2 + 0.4; this.props.push({ type: 'planter', x: cx + Math.cos(a) * 10, z: cz + Math.sin(a) * 10, rot: 0 }); }
  }

  buildHall(C, cx, cz, rng) {
    const S = C.solid;
    const w = 30, d = 18, H = 11, z = cz - 4;
    S.box({ w, h: H, d, r: 0.6, puff: 0.3, seg: 5, style: style({ color: '#fff1d6', fab: FAB.FELT, pat: PAT.WINDOWS, pp: [3.4, 5.2, 0.42, 0.55], seam: SEAM.STITCHED }), faces: { py: style({ color: '#c9b9a6', fab: FAB.FELT }) }, m: TRS(cx, CURB + H / 2, z) });
    // columns and steps
    for (let k = 0; k < 6; k++) S.cyl({ r: 0.75, h: H - 1, rr: 0.25, n: 12, style: style({ color: '#fffaf0', fab: FAB.CORD, seam: SEAM.CREASE }), m: TRS(cx - 11 + k * 4.4, CURB + (H - 1) / 2 + 0.5, z + d / 2 + 2.4) });
    S.box({ w: 26, h: 0.9, d: 4.6, r: 0.3, puff: 0.12, seg: 4, style: style({ color: '#e8dccb', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(cx, CURB + 0.45, z + d / 2 + 2.4) });
    S.box({ w: 27, h: 1, d: 5.4, r: 0.3, puff: 0.12, seg: 4, style: style({ color: '#f2c14e', fab: FAB.KNIT, seam: SEAM.STITCHED }), m: TRS(cx, CURB + H + 0.1, z + d / 2 + 2.4) });
    S.roof({ w: 27, d: 5.4, h: 2.6, t: 0.4, over: 0.1, style: style({ color: '#3d5a80', fab: FAB.FELT, seam: SEAM.STITCHED }), gable: style({ color: '#fff1d6', fab: FAB.FELT, seam: SEAM.NONE }), ridge: false, m: TRS(cx, CURB + H + 0.6, z + d / 2 + 2.4, Math.PI / 2 * 0) });
    const idx = SHOP_NAMES.indexOf('FLUFFINGTON HALL');
    S.box({ w: 14, h: 1.8, d: 0.4, r: 0.2, puff: 0.06, seg: 2, style: style({ color: '#6a4c93', fab: FAB.FELT }), faces: { pz: style({ color: '#6a4c93', fab: FAB.FELT, pat: PAT.SIGN, pp: [idx, 0, 0, 0], seam: SEAM.NONE }) }, m: TRS(cx, CURB + H - 1.8, z + d / 2 + 0.25) });
    // clock tower with four working clocks and a dome
    const tx = cx, tz = z - 1, th = 13;
    S.box({ w: 7, h: th, d: 7, r: 0.45, puff: 0.2, seg: 4, style: style({ color: '#e8735a', fab: FAB.FELT, pat: PAT.BRICKS, pp: [1.1, 0.55, 0.2, 0], seam: SEAM.STITCHED }), m: TRS(tx, CURB + H + th / 2, tz) });
    const clock = style({ color: '#6a4c93', fab: FAB.FELT, pat: PAT.CLOCK, seam: SEAM.STITCHED });
    S.box({ w: 8, h: 6.5, d: 8, r: 0.5, puff: 0.15, seg: 3, style: clock, faces: { py: style({ color: '#6a4c93' }) }, m: TRS(tx, CURB + H + th + 3.2, tz) });
    S.sphere({ r: 4.6, sy: 0.9, w: 16, h: 8, topOnly: true, gores: 8, style: style({ color: '#2a9d8f', fab: FAB.FLEECE, seam: SEAM.STITCHED }), m: TRS(tx, CURB + H + th + 6.4, tz) });
    S.sphere({ r: 0.8, w: 10, h: 7, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(tx, CURB + H + th + 11, tz) });
    this.footprint(cx, z, w, d, 0, H + th + 8);
    this.addBox(cx - 13, z + d / 2, cx + 13, z + d / 2 + 4.8, 2, 'steps');
    this.ao.push({ x0: cx - 13, z0: z + d / 2, x1: cx + 13, z1: z + d / 2 + 4.8, h: 3 });
    this.landmarks.push({ name: 'Town Hall', x: cx, z });
    for (const sx of [-1, 1]) this.tree(S, cx + sx * 18, cz + 14, rng, 'pom');
  }

  buildWaterTower(C, x, z) {
    const S = C.solid;
    for (const [a, b] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) S.cyl({ r: 0.4, h: 14, rr: 0.12, n: 8, style: style({ color: '#c98b5e', fab: FAB.CORD, seam: SEAM.CREASE }), m: TRS(x + a * 3.2, CURB + 7, z + b * 3.2) });
    S.cyl({ r: 5.4, h: 6.5, rr: 1.2, n: 24, seamAround: true, style: style({ color: '#7fc8f0', fab: FAB.KNIT, seam: SEAM.STITCHED, scale: 1.4 }), m: TRS(x, CURB + 17, z) });
    S.sphere({ r: 5.6, sy: 0.55, w: 20, h: 7, topOnly: true, gores: 8, style: style({ color: '#e84a5f', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(x, CURB + 20.2, z) });
    S.sphere({ r: 0.7, w: 10, h: 7, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(x, CURB + 23.5, z) });
    for (const [a, b] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) this.addCircle(x + a * 3.2, z + b * 3.2, 0.5, 14, 'pole');
    this.ao.push({ cx: x, cz: z, r: 5 });
    this.landmarks.push({ name: 'Water Tower', x, z });
  }

  buildFair(C, cx, cz, lx0, lz0, lx1, lz1, rng) {
    C.ground.box({ w: lx1 - lx0, h: 0.14, d: lz1 - lz0, r: 0.06, puff: 0.05, seg: 10, style: style({ color: '#f4d6a0', fab: FAB.BURLAP, seam: SEAM.STITCHED }), m: TRS(cx, CURB + 0.01, cz) });
    const S = C.solid;
    // ferris wheel frame (the wheel itself turns; see buildAnimated)
    const wx = cx + 6, wz = cz + 4, hub = 17;
    for (const sz of [-1, 1]) for (const sx of [-1, 1]) {
      const m = TRS(wx + sx * 4.5, CURB + hub / 2, wz + sz * 2.6, 0, 0, sx * 0.26);
      S.cyl({ r: 0.45, h: hub + 1.5, rr: 0.15, n: 8, style: style({ color: '#f2f2f2', fab: FAB.CORD, seam: SEAM.CREASE }), m });
    }
    S.cyl({ r: 0.9, h: 6.4, rr: 0.3, n: 12, style: style({ color: '#f2c14e', fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(wx, CURB + hub, wz, 0, Math.PI / 2) });
    this.addBox(wx - 6, wz - 3.4, wx + 6, wz + 3.4, 30, 'fair');
    this.ao.push({ x0: wx - 6, z0: wz - 3, x1: wx + 6, z1: wz + 3, h: 6 });
    this.anim.push({ type: 'wheel', x: wx, y: CURB + hub, z: wz, r: 13 });
    this.landmarks.push({ name: 'Ferris Wheel', x: wx, z: wz });
    // striped tents
    const tents = [[cx - 12, cz - 10, '#e84a5f'], [cx - 12, cz + 8, '#2a9d8f'], [cx + 10, cz - 12, '#6a4c93']];
    for (const [tx, tz, tc] of tents) {
      S.cyl({ r: 4, h: 3, rr: 0.4, n: 16, seamAround: true, style: style({ color: '#fff3dc', fab: FAB.WEAVE, seam: SEAM.STITCHED }), cap: false, m: TRS(tx, CURB + 1.5, tz) });
      S.sphere({ r: 4.6, sy: 0.75, w: 16, h: 6, topOnly: true, gores: 8, style: style({ color: tc, fab: FAB.WEAVE, seam: SEAM.STITCHED }), m: TRS(tx, CURB + 3, tz) });
      S.sphere({ r: 0.45, w: 8, h: 5, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(tx, CURB + 6.6, tz) });
      this.addCircle(tx, tz, 4.1, 6, 'tent');
      this.ao.push({ cx: tx, cz: tz, r: 4.5 });
    }
    for (let k = 0; k < 6; k++) this.props.push({ type: 'cone', x: cx + rng.range(-16, 16), z: cz + rng.range(10, 17), rot: rng.range(0, 6) });
  }

  // park cells: lawn, paths, pond, trees, a gazebo and a jump hill
  buildParkPiece(c, get, rng) {
    const x0 = LX(c.bi), z0 = LX(c.bj), x1 = LX(c.bi + 1), z1 = LX(c.bj + 1);
    const pk = { x0: LX(6) + HR, z0: LX(2) + HR, x1: LX(8) - HR, z1: LX(4) - HR };
    const pcx = (pk.x0 + pk.x1) / 2, pcz = (pk.z0 + pk.z1) / 2;
    // this cell's quarter of the park, clipped to the park bounds
    const qx0 = Math.max(x0, pk.x0), qz0 = Math.max(z0, pk.z0), qx1 = Math.min(x1, pk.x1), qz1 = Math.min(z1, pk.z1);
    const C = get((qx0 + qx1) / 2, (qz0 + qz1) / 2);
    C.ground.box({ w: qx1 - qx0, h: 0.5, d: qz1 - qz0, r: 0.24, puff: 0.06, seg: 12, style: style({ color: '#78c46a', fab: FAB.TERRY, seam: SEAM.NONE, scale: 1.3 }), m: TRS((qx0 + qx1) / 2, CURB - 0.25, (qz0 + qz1) / 2) });
    if (c.bi !== 6 || c.bj !== 2) return; // the rest is placed once
    this.parkBuilt = true;
    const Cc = get(pcx, pcz);
    // felt paths: a cross through the middle and a ring round the pond
    const path = style({ color: '#f0d9a8', fab: FAB.FELT, seam: SEAM.STITCHED });
    Cc.ground.box({ w: pk.x1 - pk.x0 - 2, h: 0.12, d: 7, r: 0.05, puff: 0.04, seg: 10, style: path, m: TRS(pcx, CURB + 0.02, pcz) });
    Cc.ground.box({ w: 7, h: 0.12, d: pk.z1 - pk.z0 - 2, r: 0.05, puff: 0.04, seg: 10, style: path, m: TRS(pcx, CURB + 0.021, pcz) });
    // pond (shallow: you can splash through it)
    const pr = 15, px = pcx + 24, pz = pcz + 24;
    Cc.ground.cyl({ r: pr + 1.2, h: 0.5, rr: 0.25, n: 32, style: style({ color: '#d9c8a8', fab: FAB.FELT, seam: SEAM.STITCHED }), cap: style({ color: '#4fa3d8', fab: FAB.SATIN, pat: PAT.WATER, seam: SEAM.NONE }), m: TRS(px, CURB - 0.05, pz) });
    this.addFeature({ type: 'pond', minX: px - pr, maxX: px + pr, minZ: pz - pr, maxZ: pz + pr, height: (x, z) => ((x - px) ** 2 + (z - pz) ** 2 < pr * pr ? CURB + 0.15 : -1e9) });
    this.anim.push({ type: 'ducks', x: px, z: pz, r: pr * 0.6, y: CURB + 0.25 });
    // jump hill
    const hx = pcx - 26, hz = pcz - 24, hr = 13, hh = 3.6;
    Cc.solid.sphere({ r: hr, sy: hh / hr, w: 24, h: 8, topOnly: true, style: style({ color: '#86cc6e', fab: FAB.TERRY, pat: PAT.QUILT, pp: [3, 0, 0, 0], seam: SEAM.NONE }), m: TRS(hx, CURB - 0.02, hz) });
    this.addFeature({ type: 'hill', minX: hx - hr, maxX: hx + hr, minZ: hz - hr, maxZ: hz + hr, height: (x, z) => { const d2 = ((x - hx) ** 2 + (z - hz) ** 2) / (hr * hr); return d2 < 1 ? CURB + hh * Math.sqrt(1 - d2) : -1e9; } });
    // gazebo
    const gx = pcx + 26, gz = pcz - 26;
    for (let k = 0; k < 6; k++) { const a = (k / 6) * Math.PI * 2; Cc.solid.cyl({ r: 0.3, h: 3.6, rr: 0.1, n: 8, style: style({ color: '#fff3dc', fab: FAB.CORD, seam: SEAM.NONE }), m: TRS(gx + Math.cos(a) * 4, CURB + 2, gz + Math.sin(a) * 4) }); this.addCircle(gx + Math.cos(a) * 4, gz + Math.sin(a) * 4, 0.35, 4, 'pole'); }
    Cc.solid.cyl({ r: 5, h: 0.6, rr: 0.25, n: 18, style: style({ color: '#c98b5e', fab: FAB.CORD, seam: SEAM.STITCHED }), m: TRS(gx, CURB + 0.3, gz) });
    Cc.solid.sphere({ r: 5.6, sy: 0.6, w: 18, h: 6, topOnly: true, gores: 6, style: style({ color: '#e84a5f', fab: FAB.WEAVE, pat: PAT.STRIPES, pp: [0.9, ...col('#fff3dc')], seam: SEAM.STITCHED }), m: TRS(gx, CURB + 3.8, gz) });
    this.landmarks.push({ name: 'Park', x: pcx, z: pcz });
    // trees and benches
    for (let k = 0; k < 34; k++) {
      const x = rng.range(pk.x0 + 4, pk.x1 - 4), z = rng.range(pk.z0 + 4, pk.z1 - 4);
      if (Math.abs(x - pcx) < 6 || Math.abs(z - pcz) < 6) continue;
      if ((x - px) ** 2 + (z - pz) ** 2 < (pr + 4) ** 2 || (x - hx) ** 2 + (z - hz) ** 2 < (hr + 3) ** 2 || (x - gx) ** 2 + (z - gz) ** 2 < 64) continue;
      this.tree(Cc.solid, x, z, rng);
    }
    for (const [bx, bz, r] of [[pcx + 6, pcz - 14, Math.PI / 2], [pcx - 6, pcz + 14, -Math.PI / 2], [pcx - 14, pcz + 6, 0], [pcx + 14, pcz - 6, Math.PI]]) this.props.push({ type: 'bench', x: bx, z: bz, rot: r });
    for (let k = 0; k < 10; k++) this.props.push({ type: 'flower', x: rng.range(pk.x0 + 6, pk.x1 - 6), z: rng.range(pk.z0 + 6, pk.z1 - 6), rot: 0 });
    // the park's outer sidewalk ring
    const walk = style({ color: '#ddd3c6', fab: FAB.FELT, seam: SEAM.STITCHED, scale: 1.3 });
    const W = WALK;
    Cc.ground.box({ w: pk.x1 - pk.x0, h: 0.1, d: W, r: 0.04, puff: 0.02, seg: 12, style: walk, m: TRS(pcx, CURB + 0.01, pk.z0 + W / 2) });
    Cc.ground.box({ w: pk.x1 - pk.x0, h: 0.1, d: W, r: 0.04, puff: 0.02, seg: 12, style: walk, m: TRS(pcx, CURB + 0.01, pk.z1 - W / 2) });
    Cc.ground.box({ w: W, h: 0.1, d: pk.z1 - pk.z0, r: 0.04, puff: 0.02, seg: 12, style: walk, m: TRS(pk.x0 + W / 2, CURB + 0.011, pcz) });
    Cc.ground.box({ w: W, h: 0.1, d: pk.z1 - pk.z0, r: 0.04, puff: 0.02, seg: 12, style: walk, m: TRS(pk.x1 - W / 2, CURB + 0.011, pcz) });
  }

  buildRiver(get) {
    const wstyle = style({ color: '#2f7aa6', fab: FAB.SATIN, pat: PAT.WATER, seam: SEAM.NONE });
    const bank = style({ color: '#9aa4c6', fab: FAB.FELT, pat: PAT.BRICKS, pp: [1.4, 0.7, 0.18, 0], seam: SEAM.NONE });
    const prom = style({ color: '#d9cfc0', fab: FAB.FELT, seam: SEAM.STITCHED, scale: 1.3 });
    for (let x = -HALF - 60; x < HALF + 60; x += 60) {
      const C = get(x + 30, (RIVER_Z0 + RIVER_Z1) / 2);
      C.ground.flat({ x0: x, z0: RIVER_Z0, x1: x + 60, z1: RIVER_Z1, y: WATER_Y, seg: 15, st: 'world', style: wstyle });
      for (const [zb, dir] of [[RIVER_Z0, 1], [RIVER_Z1, -1]]) {
        C.ground.box({ w: 60, h: 3.2, d: 0.8, r: 0.3, puff: 0.1, seg: 10, style: bank, m: TRS(x + 30, WATER_Y + 0.15, zb - dir * 0.4) });
        // promenade between road and river (outside the town it is a grassy bank)
        const inTown = x >= -HALF && x + 60 <= HALF;
        const pz0 = dir > 0 ? RIVER_Z0 - WALK : RIVER_Z1, pz1 = dir > 0 ? RIVER_Z0 : RIVER_Z1 + WALK;
        C.ground.box({ w: 60, h: 0.5, d: pz1 - pz0, r: 0.2, puff: 0.04, seg: 10, style: inTown ? prom : style({ color: '#78c46a', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(x + 30, CURB - 0.25, (pz0 + pz1) / 2) });
      }
    }
    // railings along the water (breakable fence posts) except at bridges and the jump ramp
    for (let x = -HALF + 2; x < HALF; x += 2.2) {
      if (BRIDGES.some((i) => Math.abs(x - LX(i)) < HR + 1.5)) continue;
      if (Math.abs(x - LX(4)) < 6) continue;
      this.props.push({ type: 'rail', x, z: RIVER_Z0 - 0.6, rot: 0 });
      this.props.push({ type: 'rail', x, z: RIVER_Z1 + 0.6, rot: Math.PI });
    }
    this.landmarks.push({ name: 'River', x: 0, z: (RIVER_Z0 + RIVER_Z1) / 2 });
  }

  buildRamps(get) {
    // the river jump: a big stunt ramp at the end of the street that has no bridge
    const ramps = [
      { x: LX(4), z0: LX(RIVER_ROW) + HR - 0.5, len: 7, h: 2.8, w: 9, dir: 1 },
      { x: LX(0) - 3, z0: LX(2) + HR + 14, len: 8, h: 2.2, w: 5, dir: 1 },
      { x: LX(10) + 3, z0: LX(8) - HR - 14, len: 8, h: 2.2, w: 5, dir: -1 }
    ];
    const rs = style({ color: '#f2c14e', fab: FAB.FELT, pat: PAT.STRIPES, pp: [0.8, ...col('#2a2d43')], seam: SEAM.STITCHED });
    for (const r of ramps) {
      const C = get(r.x, r.z0);
      const z0 = r.z0, z1 = r.z0 + r.len * r.dir;
      const zmin = Math.min(z0, z1), zmax = Math.max(z0, z1);
      const base = 0;
      const hAt = (x, z) => { const t = clamp((z - z0) / (z1 - z0), 0, 1); return base + 0.05 + t * r.h; };
      this.addFeature({ type: 'ramp', minX: r.x - r.w / 2, maxX: r.x + r.w / 2, minZ: zmin, maxZ: zmax, height: hAt });
      // wedge geometry: sloped top + sides
      const top = [[r.x - r.w / 2, base + 0.05, z0], [r.x + r.w / 2, base + 0.05, z0], [r.x + r.w / 2, base + r.h, z1], [r.x - r.w / 2, base + r.h, z1]];
      if (r.dir < 0) top.reverse();
      C.solid.quad({ pts: r.dir > 0 ? [top[1], top[0], top[3], top[2]] : top, panel: [r.w, Math.hypot(r.len, r.h)], st: [[r.w, 0], [0, 0], [0, Math.hypot(r.len, r.h)], [r.w, Math.hypot(r.len, r.h)]], style: rs });
      for (const sx of [-1, 1]) {
        const xx = r.x + sx * r.w / 2;
        C.solid.box({ w: 0.6, h: r.h, d: r.len, r: 0.25, puff: 0.08, seg: 3, style: style({ color: '#2a2d43', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(xx, base + r.h / 2 - 0.4, (z0 + z1) / 2, 0, -Math.atan2(r.h, r.len) * r.dir * 0.0) });
      }
      C.solid.box({ w: r.w + 0.6, h: r.h + 0.05, d: 0.7, r: 0.25, puff: 0.08, seg: 3, style: style({ color: '#2a2d43', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(r.x, base + (r.h + 0.05) / 2, z1 + r.dir * 0.3) });
    }
    this.landmarks.push({ name: 'River Jump', x: LX(4), z: LX(RIVER_ROW) + HR + 3 });
  }

  buildSignals(get) {
    for (const n of this.nodes.values()) {
      if (n.deg < 3) continue;
      const px = n.x + HR + 1.4, pz = n.z + HR + 1.4;
      const C = get(n.x, n.z);
      Pieces.signal(C.pieces, C.solid.lod1, px, pz, n.phase); // instanced near the camera (plushchunks.js)
      this.addCircle(px, pz, 0.35, 6, 'pole');
    }
  }

  buildOutskirts(get) {
    // green verge outside the outer roads, the hedge wall and the patchwork countryside beyond
    const grass = style({ color: '#7cc46e', fab: FAB.TERRY, seam: SEAM.NONE, scale: 1.4 });
    const o0 = HALF + HR, o1 = EDGE;
    const strips = [[-o1, -o1, o1, -o0], [-o1, o0, o1, o1], [-o1, -o0, -o0, o0], [o0, -o0, o1, o0]];
    for (const [x0, z0, x1, z1] of strips) {
      for (let x = x0; x < x1 - 0.1; x += 60) for (let z = z0; z < z1 - 0.1; z += 60) {
        const xa = x, xb = Math.min(x + 60, x1), za = z, zb = Math.min(z + 60, z1);
        if (za < RIVER_Z1 + 10 && zb > RIVER_Z0 - 10 && (xa < -HALF || xb > HALF)) {
          // river passes under the verge: leave the water channel open
          const parts = [[za, RIVER_Z0 - WALK], [RIVER_Z1 + WALK, zb]];
          for (const [p0, p1] of parts) if (p1 - p0 > 0.5 && p0 >= za - 0.1 && p1 <= zb + 0.1) get((xa + xb) / 2, (p0 + p1) / 2).ground.box({ w: xb - xa, h: 0.5, d: p1 - p0, r: 0.2, puff: 0.05, seg: 12, style: grass, m: TRS((xa + xb) / 2, CURB - 0.25, (p0 + p1) / 2) });
          continue;
        }
        get((xa + xb) / 2, (za + zb) / 2).ground.box({ w: xb - xa, h: 0.5, d: zb - za, r: 0.2, puff: 0.05, seg: 12, style: grass, m: TRS((xa + xb) / 2, CURB - 0.25, (za + zb) / 2) });
      }
    }
    // trees along the verge
    const rng = new RNG(this.seed + 99);
    for (let k = 0; k < 120; k++) {
      const side = k % 4, t = rng.range(-EDGE + 8, EDGE - 8), off = rng.range(o0 + 8, o1 - 9);
      const x = side === 0 ? t : side === 1 ? t : side === 2 ? -off : off;
      const z = side === 0 ? -off : side === 1 ? off : t;
      if (z > RIVER_Z0 - 12 && z < RIVER_Z1 + 12) continue;
      this.tree(get(x, z).solid, x, z, rng);
    }
    // hedge wall: chunky plush hedges all round
    const hedge = style({ color: '#4e9a52', fab: FAB.TERRY, pat: PAT.QUILT, pp: [2.4, 0, 0, 0], seam: SEAM.NONE, scale: 0.9 });
    for (const s of [-1, 1]) for (let t = -EDGE; t < EDGE; t += 24) {
      const len = Math.min(24, EDGE - t);
      // north/south walls
      get(t + len / 2, s * (EDGE + 3)).solid.box({ w: len + 0.5, h: 5, d: 6, r: 1.6, puff: 0.6, seg: 5, style: hedge, m: TRS(t + len / 2, CURB + 2.2, s * (EDGE + 3)) });
      // east/west walls, with the river flowing through a felt culvert
      const zc = t + len / 2;
      if (zc > RIVER_Z0 - 6 && zc < RIVER_Z1 + 6) continue;
      get(s * (EDGE + 3), zc).solid.box({ w: 6, h: 5, d: len + 0.5, r: 1.6, puff: 0.6, seg: 5, style: hedge, m: TRS(s * (EDGE + 3), CURB + 2.2, zc) });
    }
    // the hedge stops cars even in mid-air: at 180 mph a jump could otherwise clear it and leave town
    for (const s of [-1, 1]) {
      this.addBox(-EDGE - 6, s > 0 ? EDGE : -EDGE - 6, EDGE + 6, s > 0 ? EDGE + 6 : -EDGE, 60, 'hedge');
      this.addBox(s > 0 ? EDGE : -EDGE - 6, -EDGE - 6, s > 0 ? EDGE + 6 : -EDGE, EDGE + 6, 60, 'hedge');
    }
    // the countryside: patchwork quilt hills
    const far = new PlushBuilder();
    const pw = style({ color: '#ffffff', fab: FAB.WEAVE, pat: PAT.PATCHWORK, pp: [34, 0, 0, 0], seam: SEAM.NONE, scale: 4 });
    const R0 = EDGE + 6, R1 = 1100;
    for (const [x0, z0, x1, z1] of [[-R1, -R1, R1, -R0], [-R1, R0, R1, R1], [-R1, -R0, -R0, R0], [R0, -R0, R1, R0]]) far.flat({ x0, z0, x1, z1, y: -0.05, seg: 110, st: 'world', style: pw });
    const hr = new RNG(5);
    // the hills are only scenery (no collision), so none may reach over the hedge onto the roads
    const clearOf = EDGE + 26;
    for (let k = 0; k < 26; k++) {
      const a = (k / 26) * Math.PI * 2 + hr.range(-0.1, 0.1), d0 = hr.range(480, 760), r = hr.range(70, 150);
      let dist = d0;
      const ca = Math.abs(Math.cos(a)), sa = Math.abs(Math.sin(a));
      while (Math.hypot(Math.max(0, ca * dist - clearOf), Math.max(0, sa * dist - clearOf)) < r) dist += 5;
      far.sphere({ r, sy: hr.range(0.18, 0.4), w: 18, h: 6, topOnly: true, style: style({ color: hr.pick(['#ffffff', '#f4f0e0', '#e8f4dc']), fab: FAB.WEAVE, pat: PAT.PATCHWORK, pp: [30, 0, 0, 0], seam: SEAM.NONE, scale: 4 }), m: TRS(Math.cos(a) * dist, -2, Math.sin(a) * dist) });
    }
    this.farGeo = far.build();
  }

  // Moving pieces: the ferris wheel and the country backdrop mesh.
  buildAnimated(scene, mat) {
    const farMesh = new THREE.Mesh(this.farGeo, mat);
    farMesh.receiveShadow = false; farMesh.matrixAutoUpdate = false; farMesh.updateMatrix();
    scene.add(farMesh); this.meshes.push(farMesh);
    this.animObjs = [];
    for (const a of this.anim) {
      if (a.type !== 'wheel') continue;
      // the wheel, and a far-detail copy shown beyond the level's LOD0 radius (updateLOD)
      const sew = (far) => {
        const b = new PlushBuilder();
        if (far) b.lean = b.far = true;
        const rim = style({ color: '#e84a5f', fab: FAB.FELT, seam: SEAM.STITCHED });
        for (const sz of [-1.6, 1.6]) {
          b.geometry(new THREE.TorusGeometry(a.r, 0.35, far ? 5 : 8, far ? 24 : 48), rim, TRS(0, 0, sz), 6);
          for (let k = 0; k < 12; k++) {
            const ang = (k / 12) * Math.PI * 2;
            b.box({ w: 0.28, h: a.r, d: 0.28, r: 0.1, puff: 0, seg: 6, style: style({ color: '#fff3dc', fab: FAB.CORD, seam: SEAM.NONE }), m: TRS(0, 0, sz, 0, 0, ang).multiply(TRS(0, a.r / 2, 0)) });
          }
        }
        for (let k = 0; k < 12; k++) {
          const ang = (k / 12) * Math.PI * 2;
          b.sphere({ r: 0.45, w: 8, h: 5, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(Math.sin(ang) * a.r, Math.cos(ang) * a.r, 1.9) });
          b.sphere({ r: 0.45, w: 8, h: 5, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(Math.sin(ang) * a.r, Math.cos(ang) * a.r, -1.9) });
        }
        const w = new THREE.Mesh(b.build(), mat);
        w.position.set(a.x, a.y, a.z); w.castShadow = true;
        scene.add(w);
        return w;
      };
      const wheel = sew(false), wheelFar = sew(true);
      wheelFar.visible = false;
      // gondolas stay level as the wheel turns
      const gb = new PlushBuilder();
      gb.box({ w: 2.2, h: 1.6, d: 2.0, r: 0.4, puff: 0.15, seg: 1, style: style({ color: '#ffffff', fab: FAB.FLEECE, seam: SEAM.STITCHED, tint: 1 }), m: TRS(0, -1.4, 0) });
      gb.sphere({ r: 1.4, sy: 0.5, w: 10, h: 4, topOnly: true, style: style({ color: '#fff3dc', fab: FAB.WEAVE, pat: PAT.STRIPES, pp: [0.4, ...col('#e84a5f')], seam: SEAM.NONE }), m: TRS(0, -0.35, 0) });
      const gMesh = new THREE.InstancedMesh(gb.build(true), mat.userData.tinted || mat, 12);
      const cols = ['#e84a5f', '#2a9d8f', '#f2c14e', '#6a4c93', '#7fc8f0', '#f4978e'];
      for (let k = 0; k < 12; k++) gMesh.setColorAt(k, new THREE.Color(cols[k % cols.length]));
      gMesh.castShadow = true; scene.add(gMesh);
      this.animObjs.push({ a, wheel, wheelFar, gMesh, m4: new THREE.Matrix4() });
    }
  }

  update(dt, t) {
    for (const o of this.animObjs || []) {
      const ang = t * 0.12;
      o.wheel.rotation.z = ang; o.wheelFar.rotation.z = ang;
      for (let k = 0; k < 12; k++) {
        const a = (k / 12) * Math.PI * 2 + ang;
        // the wheel turns about z: a spoke at angle a (from +y) ends at (-sin a, cos a)
        o.m4.makeTranslation(o.a.x - Math.sin(a) * o.a.r, o.a.y + Math.cos(a) * o.a.r, o.a.z);
        o.gMesh.setMatrixAt(k, o.m4);
      }
      o.gMesh.instanceMatrix.needsUpdate = true;
    }
  }

  // Level of detail per chunk: the full chunk (and its instanced trees and traffic lights) within r0 metres
  // of the camera or inside the shadow box round the focus (half-size span); the far-detail copy beyond,
  // with 10 m of hysteresis. Returns true when the set changed.
  updateLOD(cam, focus, r0, span, cull) {
    if (!this.chunks) return false;
    let changed = false;
    const near = [];
    for (const c of this.chunks) {
      const b = c.box;
      c.inView = !cull || cull.viewBox(b); c.inShadow = !cull || cull.shadowBox(b);
      const dc = Math.hypot(Math.max(b.min.x - cam.x, 0, cam.x - b.max.x), Math.max(b.min.z - cam.z, 0, cam.z - b.max.z));
      const df = Math.hypot(Math.max(b.min.x - focus.x, 0, focus.x - b.max.x), Math.max(b.min.z - focus.z, 0, focus.z - b.max.z));
      const lod = dc < r0 + (c.lod === 0 ? 10 : 0) || df < span ? 0 : 1;
      if (lod !== c.lod) { c.lod = lod; changed = true; }
      if (c.lod === 0) near.push(c);
    }
    if (changed) this.pieces.fill(near);
    for (const o of this.animObjs || []) {
      const d = Math.hypot(o.a.x - cam.x, o.a.z - cam.z), far = d > r0 + (o.wheel.visible ? 10 : 0);
      o.wheel.visible = !far; o.wheelFar.visible = far;
    }
    return changed;
  }

  // Baked contact shadows: a top-down map darkened round everything that stands on the ground.
  makeAOMap() {
    const S = 1024, span = (EDGE + 30) * 2, k = S / span, off = -(EDGE + 30);
    const c = document.createElement('canvas'); c.width = c.height = S;
    const g = c.getContext('2d');
    g.fillStyle = '#fff'; g.fillRect(0, 0, S, S);
    const far = 10000;
    g.shadowOffsetX = far; g.fillStyle = '#000';
    for (const a of this.ao) {
      if (a.r !== undefined) {
        g.shadowColor = 'rgba(0,0,0,0.42)'; g.shadowBlur = Math.max(2, a.r * k * 1.1);
        g.beginPath(); g.arc((a.cx - off) * k - far, (a.cz - off) * k, a.r * k * 0.7, 0, Math.PI * 2); g.fill();
      } else {
        const blur = 3 + Math.min(a.h, 40) * 0.18 * k;
        g.shadowColor = 'rgba(0,0,0,0.62)'; g.shadowBlur = blur;
        g.fillRect((a.x0 - off) * k - far, (a.z0 - off) * k, (a.x1 - a.x0) * k, (a.z1 - a.z0) * k);
      }
    }
    const t = new THREE.CanvasTexture(c);
    t.flipY = false; t.colorSpace = THREE.NoColorSpace; t.minFilter = THREE.LinearFilter; t.generateMipmaps = false;
    return { tex: t, xform: new THREE.Vector4(off, off, 1 / span, 0) };
  }
}
