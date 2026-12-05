// Which instanced copies to draw each frame: those on screen and those inside the sun's shadow box.
// Instanced meshes are filled in two runs, shadow box first, so the shadow pass can draw just that first
// run (shadowPrefix: onBeforeShadow sets the count, onAfterShadow puts it back) and the main pass draws
// both. Copies that are neither on screen nor in the shadow box are left out of both passes.
import * as THREE from 'three';

const _pm = new THREE.Matrix4(), _sp = new THREE.Sphere();

export class Cull {
  constructor() {
    this.frustum = new THREE.Frustum();
    this.box = { x: 0, y: 0, z: 0, rx: 1, ry: 0, rz: 0, ux: 0, uy: 1, uz: 0, span: 1e9 };
    this.enabled = true;
    this.version = 0;           // changes whenever the view or the shadow box moves
    this._last = new Float32Array(36);
  }

  // Call once a frame after the camera and the shadow box have moved (gfx.followShadow).
  begin(camera, gfx) {
    camera.updateMatrixWorld();
    _pm.multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse);
    this.frustum.setFromProjectionMatrix(_pm);
    const s = gfx.shadowBox;
    if (s) Object.assign(this.box, s);
    // did anything move since last frame?
    const cur = this._cur || (this._cur = new Float32Array(36));
    cur.set(_pm.elements, 0);
    const b = this.box; cur.set([b.x, b.y, b.z, b.rx, b.ry, b.rz, b.ux, b.uy, b.uz, b.span, this.enabled ? 1 : 0], 16);
    for (let i = 0; i < 27; i++) if (cur[i] !== this._last[i]) { this.version++; this._last.set(cur); break; }
  }

  // Sphere at (x, y, z) with radius r: on screen?
  view(x, y, z, r) {
    if (!this.enabled) return true;
    _sp.center.set(x, y, z); _sp.radius = r;
    return this.frustum.intersectsSphere(_sp);
  }

  // Box3 on screen?
  viewBox(box) { return !this.enabled || this.frustum.intersectsBox(box); }

  // Box3 inside the shadow box? (its corners projected on the shadow box's two axes)
  shadowBox(box) {
    if (!this.enabled) return true;
    const b = this.box;
    let r0 = Infinity, r1 = -Infinity, u0 = Infinity, u1 = -Infinity;
    for (let k = 0; k < 8; k++) {
      const x = (k & 1 ? box.max.x : box.min.x) - b.x, y = (k & 2 ? box.max.y : box.min.y) - b.y, z = (k & 4 ? box.max.z : box.min.z) - b.z;
      const r = x * b.rx + y * b.ry + z * b.rz, u = x * b.ux + y * b.uy + z * b.uz;
      if (r < r0) r0 = r; if (r > r1) r1 = r; if (u < u0) u0 = u; if (u > u1) u1 = u;
    }
    return r1 > -b.span && r0 < b.span && u1 > -b.span && u0 < b.span;
  }

  // ...inside the shadow box (seen from the sun, so any height)?
  shadow(x, y, z, r) {
    if (!this.enabled) return true;
    const b = this.box, dx = x - b.x, dy = y - b.y, dz = z - b.z;
    return Math.abs(dx * b.rx + dy * b.ry + dz * b.rz) < b.span + r && Math.abs(dx * b.ux + dy * b.uy + dz * b.uz) < b.span + r;
  }
}

// Let the shadow pass draw only the first userData.shadowCount instances.
export function shadowPrefix(mesh) {
  mesh.userData.shadowCount = 0;
  mesh.onBeforeShadow = function () { this.userData.mainCount = this.count; this.count = Math.min(this.count, this.userData.shadowCount); };
  mesh.onAfterShadow = function () { this.count = this.userData.mainCount; };
  return mesh;
}

// Bounding radius of a model about its own origin (so a copy can be tested at its position).
export function modelRadius(geo) {
  if (!geo.boundingSphere) geo.computeBoundingSphere();
  return geo.boundingSphere.center.length() + geo.boundingSphere.radius;
}

// Two-run fill helper: collect copies into the shadow run or the screen-only run, then write them out.
// put(i, item) writes one copy at instance index i; returns [count, shadowCount].
export class TwoRuns {
  constructor() { this.a = []; this.b = []; }
  clear() { this.a.length = 0; this.b.length = 0; }
  add(item, inShadow) { (inShadow ? this.a : this.b).push(item); }
  write(mesh, put) {
    let i = 0;
    for (const it of this.a) put(i++, it);
    const sc = i;
    for (const it of this.b) put(i++, it);
    mesh.count = i; mesh.userData.shadowCount = sc;
    if (i) {
      mesh.instanceMatrix.clearUpdateRanges(); mesh.instanceMatrix.addUpdateRange(0, i * 16); mesh.instanceMatrix.needsUpdate = true;
      if (mesh.instanceColor) { mesh.instanceColor.clearUpdateRanges(); mesh.instanceColor.addUpdateRange(0, i * 3); mesh.instanceColor.needsUpdate = true; }
    }
    return i;
  }
}
