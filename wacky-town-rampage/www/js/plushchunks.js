// Town chunks in two levels of detail, and the pieces drawn by instancing near the camera.
//
// DualBuilder sews every town shape twice: the full chunk (LOD0) and a far-detail copy (LOD1) with
// coarser rows and without small things (PlushBuilder.far, FAR in plushgeo.js). Both live in one mesh
// per chunk (Town.build): chunks near the camera or inside the shadow box draw LOD0, the rest LOD1, and
// the shadow pass always draws the far-detail buildings.
//
// Trees and traffic lights are not sewn into LOD0: each model is built once, the town records where
// each copy stands (and in which chunk), and PieceSet fills one InstancedMesh per model from the
// chunks showing LOD0. LOD1 carries simple sewn-in copies of them.
//
// Instanced trees use the tinted plush material. Their aTint carries 2 on top of the usual 0/1, which
// tells the plush shader that the panel coordinates scale with the instance and that the piece darkens
// near the pavement as baked town geometry does (fabric.js, VERT_COLOR and VERT_WPOS). Traffic lights
// carry their junction's phase in the red channel of the instance colour.
import * as THREE from 'three';
import { PlushBuilder, style, TRS, col } from './plushgeo.js';
import { FAB, PAT, SEAM } from './fabric.js';
import { shadowPrefix, modelRadius } from './cull.js';

export const CURB = 0.25;
export const POM_TRUNK_H = 3.9;  // the pompom tree trunk model's height; each copy is scaled to its own

const white = (o) => style({ color: '#ffffff', seam: SEAM.NONE, ...o });

// The models. Every one stands at the origin; y is height above the pavement unless noted.
export function buildModels() {
  const trunk = style({ color: '#8a5a3c', fab: FAB.CORD, seam: SEAM.CREASE, tint: 2 });
  const M = {};
  const mk = (fn) => { const b = new PlushBuilder(); fn(b); return b.build(true); };
  M.pomTrunk = mk((b) => b.cyl({ r: 0.38, h: POM_TRUNK_H, rr: 0.12, n: 7, style: trunk, m: TRS(0, POM_TRUNK_H / 2, 0) }));
  M.canopy = mk((b) => b.sphere({ r: 1, w: 11, h: 7, style: white({ fab: FAB.TERRY, scale: 0.75, tint: 3 }) }));
  M.canopyTop = mk((b) => b.sphere({ r: 1, w: 8, h: 5, style: white({ fab: FAB.TERRY, scale: 0.75, tint: 3 }) }));
  M.apple = mk((b) => b.sphere({ r: 0.24, w: 5, h: 3, style: white({ fab: FAB.FELT, tint: 3 }) }));
  M.pineBase = mk((b) => {
    b.cyl({ r: 0.35, h: 1.6, rr: 0.1, n: 8, style: { ...trunk }, m: TRS(0, 0.8, 0) });
    b.sphere({ r: 0.35, w: 8, h: 5, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE, tint: 2 }), m: TRS(0, 1.5 + 3 * 1.5 + 0.6, 0) });
  });
  M.pineLayer = mk((b) => b.sphere({ r: 1, sy: 0.75, w: 9, h: 5, topOnly: false, style: white({ fab: FAB.KNIT, scale: 0.7, tint: 3 }) }));
  // traffic light: y is world height here (the pavement is at CURB), so contact darkening is baked
  M.signal = mk((b) => {
    b.groundY = CURB;
    const pole = style({ color: '#3a3f55', fab: FAB.CORD, seam: SEAM.NONE });
    b.cyl({ r: 0.18, h: 4.6, rr: 0.06, n: 8, style: pole, m: TRS(0, CURB + 2.3, 0) });
    b.box({ w: 1.0, h: 2.4, d: 1.0, r: 0.25, puff: 0.08, seg: 2, style: style({ color: '#f2c14e', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(0, CURB + 5.4, 0) });
    // bulbs: east-west traffic looks at the +x/-x faces, north-south at +z/-z
    for (const [fx, fz, axis] of [[1, 0, 0], [-1, 0, 0], [0, 1, 1], [0, -1, 1]]) {
      for (let k = 0; k < 3; k++) {
        const y = CURB + 6.15 - k * 0.72;
        const m = TRS(fx * 0.52, y, fz * 0.52, Math.atan2(fx, fz), Math.PI / 2);
        const bulb = style({ color: '#ffffff', fab: FAB.VINYL, pat: PAT.SIGNAL, pp: [axis, k, 0, 0], seam: SEAM.NONE });
        b.cyl({ r: 0.26, h: 0.12, rr: 0, n: 8, style: bulb, cap: bulb, m });
      }
    }
  });
  return M;
}

const _m = new THREE.Matrix4(), _p = new THREE.Vector3(), _q = new THREE.Quaternion(), _s = new THREE.Vector3(), _e = new THREE.Euler(0, 0, 0, 'YXZ'), _c = new THREE.Color();

// One copy of a model: where it stands and its instance colour.
function piece(model, x, y, z, ry, sx, sy, sz, color) {
  _e.set(0, ry, 0); _q.setFromEuler(_e);
  _m.compose(_p.set(x, y, z), _q, _s.set(sx, sy, sz));
  return { model, m: Float32Array.from(_m.elements), c: color };
}

// What the town calls while it is built: the instanced copies for LOD0 (list) and simple sewn-in copies
// for LOD1 (far: the chunk's far-detail solid builder, with groundY at the pavement).
const TRUNK = style({ color: '#8a5a3c', fab: FAB.CORD, seam: SEAM.CREASE });
export const Pieces = {
  pom(list, far, x, z, h, colr, R, top, apples) {
    _c.set(colr); const c = [_c.r, _c.g, _c.b];
    list.push(piece('pomTrunk', x, CURB, z, 0, 1, h / POM_TRUNK_H, 1, null));
    list.push(piece('canopy', x, CURB + h + R * 0.6, z, 0, R, R, R, c));
    if (top) list.push(piece('canopyTop', top[0], CURB + h + R * 1.3, top[1], 0, R * 0.65, R * 0.65, R * 0.65, c));
    for (const a of apples) { _c.set(a[3]); list.push(piece('apple', a[0], a[1], a[2], 0, 1, 1, 1, [_c.r, _c.g, _c.b])); }
    const leaf = style({ color: colr, fab: FAB.TERRY, seam: SEAM.NONE, scale: 0.75 });
    far.cyl({ r: 0.38, h, rr: 0.12, n: 7, style: TRUNK, m: TRS(x, CURB + h / 2, z) });
    far.sphere({ r: R, w: 11, h: 7, style: leaf, m: TRS(x, CURB + h + R * 0.6, z) });
    if (top) far.sphere({ r: R * 0.65, w: 8, h: 5, style: leaf, m: TRS(top[0], CURB + h + R * 1.3, top[1]) });
  },
  pine(list, far, x, z, colr, yaws) {
    _c.set(colr); const c = [_c.r, _c.g, _c.b];
    list.push(piece('pineBase', x, CURB, z, 0, 1, 1, 1, null));
    const leaf = style({ color: colr, fab: FAB.KNIT, seam: SEAM.NONE, scale: 0.7 });
    far.cyl({ r: 0.35, h: 1.6, rr: 0.1, n: 8, style: TRUNK, m: TRS(x, CURB + 0.8, z) });
    for (let k = 0; k < 3; k++) {
      const r = (1 - k * 0.26) * 2.4, y = CURB + 1.5 + k * 1.5;
      list.push(piece('pineLayer', x, y + r * 0.4, z, yaws[k], r, r, r, c));
      far.sphere({ r, sy: 0.75, w: 9, h: 5, style: leaf, m: TRS(x, y + r * 0.4, z, yaws[k]) });
    }
  },
  signal(list, far, x, z, phase) {
    list.push(piece('signal', x, 0, z, 0, 1, 1, 1, [phase / 18, 0, 0]));
    far.cyl({ r: 0.18, h: 4.6, rr: 0.06, n: 8, style: style({ color: '#3a3f55', fab: FAB.CORD, seam: SEAM.NONE }), m: TRS(x, CURB + 2.3, z) });
    far.box({ w: 1.0, h: 2.4, d: 1.0, r: 0.25, puff: 0.08, seg: 2, style: style({ color: '#f2c14e', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(x, CURB + 5.4, z) });
    // bulbs as flat squares on each face: at this distance they are a few pixels across
    for (const [fx, fz, axis] of [[1, 0, 0], [-1, 0, 0], [0, 1, 1], [0, -1, 1]]) {
      for (let k = 0; k < 3; k++) {
        const y = CURB + 6.15 - k * 0.72, r = 0.26, cx = x + fx * 0.58, cz = z + fz * 0.58;
        const ux = fz * r, uz = -fx * r; // across the face, counter-clockwise seen from the front
        const bulb = style({ color: '#ffffff', fab: FAB.VINYL, pat: PAT.SIGNAL, pp: [axis, k, phase, 0], seam: SEAM.NONE });
        far.quad({ pts: [[cx - ux, y - r, cz - uz], [cx + ux, y - r, cz + uz], [cx + ux, y + r, cz + uz], [cx - ux, y + r, cz - uz]], n: [fx, 0, fz], panel: [2 * r, 2 * r], style: bulb });
      }
    }
  }
};

// Sews every shape into LOD0 and, unless it is smaller than SMALL metres, into the far-detail LOD1.
export const SMALL = 0.6;
export class DualBuilder {
  constructor(groundY = null) {
    this.lod0 = new PlushBuilder(); this.lod1 = new PlushBuilder();
    this.lod0.lean = this.lod1.lean = true; this.lod1.far = true;
    this.lod0.groundY = this.lod1.groundY = groundY;
    this.chunk = null;
  }
  get vcount() { return this.lod0.vcount; }
  box(o) { this.lod0.box(o); if (Math.max(o.w, o.h, o.d) >= SMALL) this.lod1.box(o); return this; }
  cyl(o) { this.lod0.cyl(o); if (Math.max(2 * o.r, o.h) >= SMALL) this.lod1.cyl(o); return this; }
  sphere(o) { this.lod0.sphere(o); if (2 * o.r * Math.max(o.sx ?? 1, o.sy ?? 1, o.sz ?? 1) >= SMALL) this.lod1.sphere(o); return this; }
  quad(o) { this.lod0.quad(o); this.lod1.quad(o); return this; }
  flat(o) { this.lod0.flat(o); this.lod1.flat(o); return this; }
  roof(o) { this.lod0.roof(o); this.lod1.roof(o); return this; }
}

// The instanced meshes. fill(chunks) picks the chunks whose pieces may show (those at LOD0); cull(cull)
// then writes the ones on screen or in the shadow box, shadow box first (cull.js).
export class PieceSet {
  constructor(scene, mat, chunks) {
    this.models = buildModels();
    const cap = {}, rad = {};
    for (const [name, geo] of Object.entries(this.models)) rad[name] = modelRadius(geo);
    for (const c of chunks) for (const p of c.pieces) {
      cap[p.model] = (cap[p.model] || 0) + 1;
      const e = p.m, sc = Math.max(Math.hypot(e[0], e[1], e[2]), Math.hypot(e[4], e[5], e[6]), Math.hypot(e[8], e[9], e[10]));
      p.r = rad[p.model] * sc;
    }
    this.meshes = {};
    for (const [name, geo] of Object.entries(this.models)) {
      if (!cap[name]) continue;
      const m = new THREE.InstancedMesh(geo, mat, cap[name]);
      m.name = 'pieces:' + name;
      m.count = 0; m.frustumCulled = false; m.castShadow = true; m.receiveShadow = true;
      m.setColorAt(0, _c.setRGB(1, 1, 1));
      m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); m.instanceColor.setUsage(THREE.DynamicDrawUsage);
      shadowPrefix(m);
      scene.add(m);
      this.meshes[name] = m;
      m.userData.runs = [[], []];
    }
    this.shown = null; this.near = []; this._ver = -1;
  }

  // These chunks' pieces may show (an array of chunk records); does nothing if the set is unchanged.
  fill(chunks) {
    const key = chunks.map((c) => c.key).join(',');
    if (key === this.shown) return false;
    this.shown = key; this.near = chunks.slice(); this._ver = -1;
    return true;
  }

  // Write the pieces on screen or in the shadow box (all of them without a cull).
  cull(cull) {
    if (cull && cull.version === this._ver) return;
    this._ver = cull ? cull.version : -1;
    for (const m of Object.values(this.meshes)) { m.userData.runs[0].length = 0; m.userData.runs[1].length = 0; }
    for (const c of this.near) for (const p of c.pieces) {
      const e = p.m;
      const inS = !cull || cull.shadow(e[12], e[13], e[14], p.r);
      if (!inS && !cull.view(e[12], e[13], e[14], p.r)) continue;
      this.meshes[p.model].userData.runs[inS ? 0 : 1].push(p);
    }
    for (const m of Object.values(this.meshes)) {
      const ma = m.instanceMatrix.array, ca = m.instanceColor.array;
      let i = 0;
      for (const run of m.userData.runs) {
        for (const p of run) {
          ma.set(p.m, i * 16);
          if (p.c) { ca[i * 3] = p.c[0]; ca[i * 3 + 1] = p.c[1]; ca[i * 3 + 2] = p.c[2]; } else { ca[i * 3] = ca[i * 3 + 1] = ca[i * 3 + 2] = 1; }
          i++;
        }
        if (run === m.userData.runs[0]) m.userData.shadowCount = i;
      }
      m.count = i;
      if (i) {
        m.instanceMatrix.clearUpdateRanges(); m.instanceMatrix.addUpdateRange(0, i * 16); m.instanceMatrix.needsUpdate = true;
        m.instanceColor.clearUpdateRanges(); m.instanceColor.addUpdateRange(0, i * 3); m.instanceColor.needsUpdate = true;
      }
    }
  }

  get modelVerts() { let v = 0; for (const g of Object.values(this.models)) v += g.attributes.position.count; return v; }
}
