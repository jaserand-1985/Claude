// A round felt minimap that turns with your car: roads, river, park, and markers for checkpoints,
// rivals, cops and golden buttons.
import { LX, N, P, HR, EDGE, BRIDGES } from './town.js';

export class Minimap {
  constructor(canvas, town) {
    this.cv = canvas; this.g = canvas.getContext('2d');
    this.town = town;
    this.k = 0.55;                    // map pixels per metre (base map)
    this.zoom = 1;
    const span = (EDGE + 20) * 2;
    this.S = Math.ceil(span * this.k);
    this.off = EDGE + 20;
    this.base = this.townBase = this.drawBase();
    this.ox = this.oz = this.off;
    this.resize();
  }
  // another picture to drive over (a stunt track's), with its own offsets; useTown() puts the town back
  setBase(canvas, ox, oz) { this.base = canvas; this.ox = ox; this.oz = oz; }
  useTown() { this.base = this.townBase; this.ox = this.oz = this.off; }
  resize() {
    const dpr = Math.min(2, window.devicePixelRatio || 1);
    const r = this.cv.getBoundingClientRect();
    const w = Math.max(60, Math.round(r.width || 120));
    this.cv.width = w * dpr; this.cv.height = w * dpr; this.dpr = dpr; this.w = w;
  }
  px(x) { return (x + this.off) * this.k; }
  drawBase() {
    const c = document.createElement('canvas'); c.width = c.height = this.S;
    const g = c.getContext('2d'), T = this.town, k = this.k;
    g.fillStyle = '#8cc97a'; g.fillRect(0, 0, this.S, this.S);
    // blocks
    for (const row of T.cells) for (const cell of row) {
      const x0 = this.px(LX(cell.bi) + HR), z0 = this.px(LX(cell.bj) + HR), w = (P - 2 * HR) * k;
      if (cell.type === 'river') continue;
      g.fillStyle = cell.type === 'park' ? '#74c26a' : cell.type === 'plaza' ? '#f0e2c8' : cell.type === 'down' ? '#d9cfe6' : cell.type === 'mid' ? '#f3dcc7' : cell.type === 'sub' ? '#e6efd2' : '#f6e7b8';
      g.beginPath(); g.roundRect(x0, z0, w, w, 4); g.fill();
    }
    // river
    g.fillStyle = '#4fa6e0';
    g.fillRect(0, this.px(LX(6) + HR + 4), this.S, (P - 2 * HR - 8) * k);
    // roads
    g.lineCap = 'square'; g.strokeStyle = '#5b5e70'; g.lineWidth = 2 * HR * k;
    for (const s of T.segs) { g.beginPath(); g.moveTo(this.px(s.a.x), this.px(s.a.z)); g.lineTo(this.px(s.b.x), this.px(s.b.z)); g.stroke(); }
    g.strokeStyle = 'rgba(255,240,200,0.55)'; g.lineWidth = 1; g.setLineDash([3, 3]);
    for (const s of T.segs) { g.beginPath(); g.moveTo(this.px(s.a.x), this.px(s.a.z)); g.lineTo(this.px(s.b.x), this.px(s.b.z)); g.stroke(); }
    g.setLineDash([]);
    // bridges
    g.fillStyle = '#c98b5e';
    for (const i of BRIDGES) g.fillRect(this.px(LX(i) - HR - 1), this.px(LX(6) + HR + 2), (2 * HR + 2) * k, (P - 2 * HR - 4) * k);
    // landmarks
    for (const l of T.landmarks) {
      if (l.name === 'River') continue;
      g.fillStyle = '#fff6e0'; g.strokeStyle = 'rgba(42,45,67,0.6)'; g.lineWidth = 1;
      g.fillRect(this.px(l.x) - 2.5, this.px(l.z) - 2.5, 5, 5); g.strokeRect(this.px(l.x) - 2.5, this.px(l.z) - 2.5, 5, 5);
    }
    // hedge border
    g.strokeStyle = '#3f8a45'; g.lineWidth = 6 * k; g.strokeRect(this.px(-EDGE), this.px(-EDGE), 2 * EDGE * k, 2 * EDGE * k);
    return c;
  }

  // car: the player's car; marks: [{x, z, kind, color}]
  draw(car, marks, t) {
    const g = this.g, w = this.w, dpr = this.dpr, R = w / 2;
    const scale = 1.25 * this.zoom; // screen px per base-map px
    g.setTransform(dpr, 0, 0, dpr, 0, 0);
    g.clearRect(0, 0, w, w);
    g.save();
    g.beginPath(); g.arc(R, R, R - 2, 0, Math.PI * 2); g.clip();
    g.fillStyle = '#7cbf6c'; g.fillRect(0, 0, w, w);
    const rot = car.heading - Math.PI;
    g.translate(R, R + R * 0.22); g.rotate(rot); g.scale(scale, scale);
    g.drawImage(this.base, -(car.pos.x + this.ox) * this.k, -(car.pos.z + this.oz) * this.k);
    g.restore();
    // markers, positioned by hand so off-map ones can sit on the rim
    const cs = Math.cos(rot), sn = Math.sin(rot), sk = scale * this.k;
    const cx = R, cy = R + R * 0.22;
    for (const m of marks) {
      const dx = (m.x - car.pos.x) * sk, dz = (m.z - car.pos.z) * sk;
      let x = dx * cs - dz * sn, y = dx * sn + dz * cs;
      const rr = Math.hypot(x + cx - R, y + cy - R), lim = R - 9;
      let rim = false;
      if (rr > lim) { const f = lim / rr; x = (x + cx - R) * f - (cx - R); y = (y + cy - R) * f - (cy - R); rim = true; }
      if (rim && (m.kind === 'button' || m.kind === 'rival')) continue;
      const X = cx + x, Y = cy + y;
      g.lineWidth = 2; g.strokeStyle = '#2a2d43';
      if (m.kind === 'cp' || m.kind === 'cp2') {
        const s = m.kind === 'cp' ? 7 : 4.5;
        g.fillStyle = m.kind === 'cp' ? '#ffd23f' : '#fff6e0';
        star(g, X, Y, s); g.fill(); g.stroke();
      } else if (m.kind === 'rival') {
        g.fillStyle = m.color || '#e84a5f'; g.beginPath(); g.arc(X, Y, 4.5, 0, Math.PI * 2); g.fill(); g.stroke();
      } else if (m.kind === 'cop') {
        g.fillStyle = Math.floor(t * 4) % 2 ? '#e84a5f' : '#3d7fd9'; g.beginPath(); g.arc(X, Y, 5, 0, Math.PI * 2); g.fill(); g.stroke();
      } else if (m.kind === 'button') {
        g.fillStyle = '#ffc928'; g.beginPath(); g.arc(X, Y, 3.2, 0, Math.PI * 2); g.fill(); g.lineWidth = 1; g.stroke();
      }
    }
    // you
    g.fillStyle = '#fff6e0'; g.strokeStyle = '#2a2d43'; g.lineWidth = 2;
    g.beginPath(); g.moveTo(cx, cy - 8); g.lineTo(cx + 6, cy + 6); g.lineTo(cx, cy + 3); g.lineTo(cx - 6, cy + 6); g.closePath(); g.fill(); g.stroke();
    // stitched rim
    g.strokeStyle = 'rgba(255,246,224,0.9)'; g.lineWidth = 2; g.setLineDash([4, 4]);
    g.beginPath(); g.arc(R, R, R - 5, 0, Math.PI * 2); g.stroke(); g.setLineDash([]);
  }
}

function star(g, x, y, r) {
  g.beginPath();
  for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + (i * Math.PI) / 5, rr = i % 2 ? r * 0.45 : r; g.lineTo(x + Math.cos(a) * rr, y + Math.sin(a) * rr); }
  g.closePath();
}
