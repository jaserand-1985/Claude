// Keyboard, touch, tilt and gamepad controls, smoothed into steer / throttle / brake / drift.
// steer: +1 means turn right (the car turns the other way round internally).
import { clamp } from './util.js';

const STEER_KEYS = { ArrowLeft: -1, KeyA: -1, ArrowRight: 1, KeyD: 1 };

export class Input {
  constructor(touchRoot) {
    this.keys = new Set();
    this.steer = 0; this.throttle = 0; this.brake = 0; this.handbrake = false; this.horn = false;
    this.mode = 'buttons';            // 'buttons' or 'tilt'
    this.tiltSteer = 0; this.tiltOK = false;
    this.ptr = new Map();             // pointerId -> control name
    this.held = { left: false, right: false, gas: false, brake: false, drift: false, horn: false, ability: false };
    this.actions = [];                // one-shot actions: 'pause', 'camera', 'reset', 'horn', 'ability'
    this.enabled = true;
    this.lastDevice = 'keys';

    addEventListener('keydown', (e) => {
      if (e.repeat) { if (STEER_KEYS[e.code] || /Arrow|Key[WASD]|Space/.test(e.code)) e.preventDefault(); return; }
      this.keys.add(e.code); this.lastDevice = 'keys';
      if (e.code === 'Escape' || e.code === 'KeyP') this.actions.push('pause');
      if (e.code === 'KeyC') this.actions.push('camera');
      if (e.code === 'KeyR') this.actions.push('reset');
      if (e.code === 'KeyH' || e.code === 'KeyE') this.actions.push('horn');
      if (e.code === 'KeyQ' || e.code === 'KeyN') this.actions.push('ability');
      if (/Arrow|Space/.test(e.code)) e.preventDefault();
    });
    addEventListener('keyup', (e) => this.keys.delete(e.code));
    addEventListener('blur', () => { this.keys.clear(); this.ptr.clear(); this.refreshHeld(); });

    if (touchRoot) this.bindTouch(touchRoot);
    addEventListener('deviceorientation', (e) => this.onTilt(e));
  }

  bindTouch(root) {
    const which = (x, y) => {
      const el = document.elementFromPoint(x, y);
      const c = el && el.closest('[data-ctl]');
      return c ? c.dataset.ctl : null;
    };
    const down = (e) => {
      const c = which(e.clientX, e.clientY);
      if (!c) return;
      e.preventDefault();
      this.lastDevice = 'touch';
      this.ptr.set(e.pointerId, c);
      if (c === 'horn') this.actions.push('horn');
      if (c === 'ability') this.actions.push('ability');
      this.refreshHeld();
    };
    const move = (e) => {
      if (!this.ptr.has(e.pointerId)) return;
      const old = this.ptr.get(e.pointerId);
      if (old === 'horn' || old === 'ability') return;
      const c = which(e.clientX, e.clientY);
      // fingers may slide between the steering pads and between the pedals
      if (c && c !== old && c !== 'horn' && c !== 'ability') { this.ptr.set(e.pointerId, c); this.refreshHeld(); }
    };
    const up = (e) => { if (this.ptr.delete(e.pointerId)) this.refreshHeld(); };
    root.addEventListener('pointerdown', down, { passive: false });
    addEventListener('pointermove', move, { passive: true });
    addEventListener('pointerup', up); addEventListener('pointercancel', up);
  }

  refreshHeld() {
    for (const k in this.held) this.held[k] = false;
    for (const c of this.ptr.values()) this.held[c] = true;
    // paint the pressed state
    document.querySelectorAll('[data-ctl]').forEach((el) => el.classList.toggle('on', !!this.held[el.dataset.ctl]));
  }

  onTilt(e) {
    if (e.beta == null) return;
    this.tiltOK = true;
    // landscape: turning the phone like a steering wheel changes beta
    const ang = (screen.orientation && screen.orientation.angle) ?? (window.orientation || 0);
    let v = ang === 90 ? e.beta : ang === 270 || ang === -90 ? -e.beta : e.gamma;
    const dz = 2.5;
    v = Math.abs(v) < dz ? 0 : v - Math.sign(v) * dz;
    this.tiltSteer = clamp(v / 22, -1, 1);
  }

  pad() {
    const gp = navigator.getGamepads ? [...navigator.getGamepads()].find((g) => g && g.connected) : null;
    if (!gp) return null;
    const b = (i) => (gp.buttons[i] ? gp.buttons[i].value : 0);
    const ax = gp.axes[0] || 0;
    const p = { steer: Math.abs(ax) < 0.12 ? 0 : ax, gas: Math.max(b(7), b(0)), brake: Math.max(b(6), b(1)), drift: b(2) > 0.5 || b(5) > 0.5, horn: b(3) > 0.5, abil: b(4) > 0.5, start: b(9) > 0.5 };
    if (p.steer || p.gas || p.brake || p.drift) this.lastDevice = 'pad';
    if (p.start && !this._padStart) this.actions.push('pause');
    if (p.horn && !this._padHorn) this.actions.push('horn');
    if (p.abil && !this._padAbil) this.actions.push('ability');
    this._padStart = p.start; this._padHorn = p.horn; this._padAbil = p.abil;
    return p;
  }

  // call once per frame
  update(dt) {
    const K = this.keys, H = this.held;
    const pad = this.pad();
    let target = 0, digital = false;
    if (K.has('ArrowLeft') || K.has('KeyA') || H.left) { target -= 1; digital = true; }
    if (K.has('ArrowRight') || K.has('KeyD') || H.right) { target += 1; digital = true; }
    if (!digital && this.mode === 'tilt' && this.tiltOK && this.lastDevice === 'touch') target = this.tiltSteer;
    if (pad && pad.steer) target = pad.steer;
    if (digital) {
      // ramp in, snap back: quick but not twitchy
      const rate = Math.sign(target) !== Math.sign(this.steer) && this.steer !== 0 ? 9 : 4.2;
      const d = target - this.steer;
      this.steer += clamp(d, -rate * dt, rate * dt);
    } else if (target === 0) {
      const d = -this.steer; this.steer += clamp(d, -8 * dt, 8 * dt);
    } else this.steer = target;
    const gas = K.has('ArrowUp') || K.has('KeyW') || H.gas;
    const brk = K.has('ArrowDown') || K.has('KeyS') || H.brake;
    this.throttle = gas ? 1 : pad ? pad.gas : 0;
    this.brake = brk ? 1 : pad ? pad.brake : 0;
    this.handbrake = K.has('Space') || K.has('ShiftLeft') || H.drift || !!(pad && pad.drift);
    this.horn = K.has('KeyH') || H.horn;
    if (!this.enabled) { this.throttle = 0; this.brake = 0; this.handbrake = false; }
  }

  take() { const a = this.actions; this.actions = []; return a; }
}
