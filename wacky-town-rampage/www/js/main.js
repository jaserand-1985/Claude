// Wacky Town Rampage: boot, the game loop and the glue between town, cars, townsfolk, modes,
// sound and screens.
import * as THREE from 'three';
import { Gfx } from './render.js';
import { makeFabricTexture, makeSignAtlas, createPlushMaterial, PLUSH_UNIFORMS } from './fabric.js';
import { Town } from './town.js';
import { Car, CARS, PLAYER_CARS, collideCars, DMG } from './vehicles.js';
import { tunedSpec } from './garage.js';
import { Props, FX } from './props.js';
import { Traffic } from './traffic.js';
import { Peds } from './peds.js';
import { Nav } from './nav.js';
import { Cops } from './cops.js';
import { Input } from './input.js';
import { ChaseCam, OrbitCam } from './camera.js';
import { Sfx } from './audio.js';
import { Minimap } from './minimap.js';
import { RaceMode, JoyrideMode, WorldMarks } from './modes.js';
import { UI, CAR_COLORS } from './ui.js';
import { TIERS, autoTier, gpuName, tierBelow } from './tiers.js';
import { Cull } from './cull.js';
import { Pacer, DynRes, PerfOverlay } from './perf.js';
import { Bench } from './bench.js';
import { watchForUpdates } from './appupdate.js';
import { $, store, clamp } from './util.js';

const DEFAULTS = { quality: 'auto', steering: 'buttons', sound: true, music: true, tod: 'day', units: 'mph', car: 'jumper', colors: {} };
const nextFrame = () => new Promise((r) => requestAnimationFrame(() => setTimeout(r, 0)));
const QS = new URLSearchParams(location.search);

// Automated browsers (the play-test and screenshot tools) keep today's choices: High, and no resolution
// changes, so their pictures stay comparable. ?dyn=1 turns the resolution controller on for them.
const AUTOMATED = navigator.webdriver === true;
let BUILD = 'dev';
const pickAuto = () => (AUTOMATED ? 'high' : autoTier(BUILD));
const tierParam = (v) => (v && TIERS[v] ? v : null);

class Game {
  constructor(gfx, mats, town, settings, ui) {
    this.gfx = gfx; this.scene = gfx.scene; this.mats = mats; this.town = town; this.settings = settings;
    this.nav = new Nav(town);
    const T = TIERS[gfx.quality];         // how many cars and townsfolk: fixed for the session
    this.props = new Props(town, this.scene, mats);
    this.fx = new FX(this.scene, mats);
    this.traffic = new Traffic(town, this.scene, mats, T.traffic);
    this.peds = new Peds(town, this.scene, mats, T.peds);
    this.marks = new WorldMarks(this.scene, mats);
    this.cops = new Cops(this);
    this.input = new Input($('touch'));
    this.input.mode = settings.steering;
    this.chase = new ChaseCam(gfx.camera, town);
    this.orbit = new OrbitCam(gfx.camera);
    this.sfx = new Sfx(); this.sfx.enabled = settings.sound; this.sfx.musicOn = settings.music;
    this.minimap = new Minimap($('map'), town);
    this.ui = ui; ui.g = this;
    this.cars = []; this.player = null; this.mode = null; this.preview = null;
    this.time = 0; this.state = 'boot'; this.flow = null;
    this.obstacles = [];
    this.sprays = [];
    this.focus = new THREE.Vector3(-30, 0, -30);
    this.headlight = new THREE.SpotLight(0xfff0c8, 0, 70, 0.6, 0.55, 1.1);
    this.headlight.castShadow = false;
    this.scene.add(this.headlight, this.headlight.target);
    // frame cap, resolution controller, perf overlay and bench drive
    this.gpu = gpuName(); this.build = BUILD;
    this.pacer = new Pacer(QS.has('fps') ? +QS.get('fps') : 60);
    this.cull = new Cull();
    if (QS.get('cull') === '0') this.cull.enabled = false;
    this.dyn = new DynRes(gfx);
    if (this.pacer.T) { this.dyn.target = this.pacer.T; this.dyn.reset(); }
    this.dyn.enabled = QS.has('dyn') ? QS.get('dyn') !== '0' : !AUTOMATED;
    this.dyn.onTierDown = () => this.tierDown();
    this.dyn.onCap30 = () => this.cap30();
    this.overlay = new PerfOverlay(this);
    this.bench = new Bench(this);
    this.autopilot = null;
    this.steppedDown = false;
    this._v = new THREE.Vector3();
    this.applyTod();
  }

  // ------------------------------------------------------------ cars
  addCar(type, color, spec) {
    const c = new Car(type, this.town, this.mats, color, spec);
    this.scene.add(c.group); this.cars.push(c);
    return c;
  }
  removeCar(c) {
    if (!c) return;
    this.scene.remove(c.group);
    c.body.children[0].geometry.dispose();
    if (c.tufts) c.tufts.dispose();
    const i = this.cars.indexOf(c); if (i >= 0) this.cars.splice(i, 1);
    if (this.player === c) this.player = null;
  }
  carColor(type) { return this.settings.colors[type] || CAR_COLORS[type][0]; }

  // ------------------------------------------------------------ flow
  go(where) {
    if (where === 'back') return this.back();
    if (where === 'title') return this.toTitle();
    if (where === 'settings') { this.prevScreen = this.ui.cur; this.ui.syncSettings(); this.ui.show('settings'); return; }
    if (where === 'joyride') { this.flow = { kind: 'joyride' }; return this.toGarage(); }
    if (where === 'race' || where === 'clock') { this.flow = { kind: where }; this.ui.courses(where); this.ui.show('courses'); this.state = 'menu'; return; }
  }
  back() {
    if (this.ui.cur === 'settings') {
      if (this.prevScreen === 'pause') { this.ui.show('pause'); return; }
      return this.ui.show(this.prevScreen || 'title');
    }
    if (this.ui.cur === 'garage') {
      this.clearPreview();
      if (this.flow && this.flow.kind !== 'joyride') { this.ui.show('courses'); this.state = 'menu'; this.orbitTitle(); return; }
      return this.toTitle();
    }
    this.toTitle();
  }
  pickCourse(c) { this.flow.course = c; this.toGarage(); }

  orbitTitle() { this.orbit.set(-30, 4, -30, 78, 34, 0.045); this.focus.set(-30, 0, -30); }
  toTitle() {
    this.endMode();
    this.clearPreview();
    this.state = 'menu';
    this.ui.hud(false);
    this.ui.show('title');
    this.orbitTitle();
    this.sfx.musicVolume(0.3);
  }
  toGarage() {
    this.state = 'garage';
    this.ui.show('garage');
    this.showPreview();
    this.sfx.showcase(this.settings.car);
  }
  showPreview() {
    this.clearPreview();
    const type = this.settings.car;
    this.preview = this.addCar(type, this.carColor(type));
    this.preview.place(-30, 0, -Math.PI / 2 + 0.5);
    this.orbit.set(-30, 1.0, 0, 8.2, 2.2, 0.22);
    this.focus.set(-30, 0, 0);
    this.ui.garage(type, this.carColor(type));
  }
  clearPreview() { if (this.preview) { this.removeCar(this.preview); this.preview = null; } }
  cycleCar(d) {
    const i = PLAYER_CARS.indexOf(this.settings.car);
    this.settings.car = PLAYER_CARS[(i + d + PLAYER_CARS.length) % PLAYER_CARS.length];
    this.saveSettings();
    this.showPreview();
    this.sfx.showcase(this.settings.car);
  }
  pickColor(c) { this.settings.colors[this.settings.car] = c; this.saveSettings(); const a = this.orbit.a; this.showPreview(); this.orbit.a = a; }

  launch() {
    this.clearPreview();
    const f = this.flow || { kind: 'joyride' };
    this.startMode(f.kind, f.course);
  }
  startMode(kind, course) {
    this.endMode();
    this.props.reset(); this.fx.clear();
    const type = this.settings.car;
    this.player = this.addCar(type, this.carColor(type), tunedSpec(type)); // with its garage upgrades
    this.mode = kind === 'joyride' ? new JoyrideMode(this) : RaceMode.make(this, course, kind);
    this.mode.start();
    this.focus.copy(this.player.pos);
    this.traffic.reset(this.player.pos.x, this.player.pos.z, null);
    this.peds.reset(this.player.pos.x, this.player.pos.z);
    this.clearNearStart();
    this.chase.reset(this.player);
    this.state = 'play';
    this.ui.show(null);
    this.ui.hud(true);
    this.sfx.musicVolume(kind === 'joyride' ? 0.22 : 0.16);
  }
  // no traffic parked on the starting grid
  clearNearStart() {
    const p = this.player.pos;
    for (const c of this.traffic.cars) if (c.state !== 'off' && (c.pos.x - p.x) ** 2 + (c.pos.z - p.z) ** 2 < 40 * 40) c.state = 'off';
  }
  endMode() {
    if (this.mode) { this.mode.cleanup(); this.mode = null; }
    this.cops.clear(); this.cops.enabled = false;
    if (this.player) { this.removeCar(this.player); this.player = null; }
    for (const c of [...this.cars]) if (c !== this.preview) this.removeCar(c);
    this.marks.hideAll();
    this.sfx.sirenLevel(0);
    this.input.enabled = true;
  }
  act(a) {
    switch (a) {
      case 'pause':
        if (this.state === 'play') { this.state = 'pause'; this.ui.show('pause'); this.sfx.drive(null, false, 0); this.sfx.sirenLevel(0); }
        else if (this.state === 'pause' && this.ui.cur === 'pause') this.act('resume');
        break;
      case 'resume': if (this.state === 'pause') { this.state = 'play'; this.ui.show(null); } break;
      case 'camera': if (this.state === 'play') { const m = this.chase.cycle(); this.ui.toast(['Chase cam', 'Far cam', 'Bumper cam'][m], 1200); } break;
      case 'horn': if (this.player && this.state === 'play') { this.sfx.horn(this.player.type); this.hornT = 0.6; } break;
      case 'ability': if (this.player && this.state === 'play' && this.input.enabled && !this.player.useAbility() && this.player.abil) this.sfx.click(); break;
      case 'reset': if (this.player && (this.state === 'play' || this.state === 'pause')) { this.unstickPlayer(); this.act('resume'); } break;
      case 'restart': { const k = this.mode ? this.mode.kind : 'joyride', c = this.mode ? this.mode.course : null; this.startMode(k, c); break; }
      case 'again': { const k = this.mode ? this.mode.kind : 'joyride', c = this.mode ? this.mode.course : null; this.startMode(k, c); break; }
      case 'settings': this.go('settings'); break;
      case 'quit': this.toTitle(); break;
    }
  }
  showResults(r) {
    this.state = 'results';
    this.ui.hud(false);
    this.ui.results(r);
  }
  unstickPlayer() {
    if (this.mode && this.mode.respawnMe) { this.mode.respawnMe(); return; } // a stunt track: back to the last checkpoint
    const P = this.player, n = this.town.nearestNode(P.pos.x, P.pos.z);
    const nb = n.adj[0];
    P.place(n.x, n.z, Math.atan2(nb.x - n.x, nb.z - n.z));
    this.chase.reset(P);
    this.fx.stuffing(n.x, 1, n.z, 12, 1);
  }

  setSetting(k, v) {
    const s = this.settings; s[k] = v; this.saveSettings();
    if (k === 'quality') {
      if (v === 'auto') store.set('autoDown', null);   // picking Auto again gives the GPU's own level another try
      this.setTier(v === 'auto' ? pickAuto() : v);
    }
    if (k === 'steering') this.input.mode = v;
    if (k === 'sound') this.sfx.setEnabled(v);
    if (k === 'music') this.sfx.setMusic(v);
    if (k === 'tod') this.applyTod();
    if (k === 'steering' && v === 'tilt' && typeof DeviceOrientationEvent !== 'undefined' && DeviceOrientationEvent.requestPermission) DeviceOrientationEvent.requestPermission().catch(() => {});
  }
  saveSettings() { store.set('settings', this.settings); }
  setTier(q, why) {
    const from = this.gfx.quality;
    if (q === from) return;
    this.gfx.applyQuality(q); this.applyTod();
    this.dyn.reset();
    if (this.bench.running) this.bench.noteTier(from, q, why || 'settings');
  }
  // Auto only, once a session: the pixel ratio is at this level's lowest and frames are still late.
  // The next start begins at the lower level too (until the next update, or until Auto is picked again).
  tierDown() {
    const from = this.gfx.quality, to = tierBelow(from);
    if (this.settings.quality !== 'auto' || this.steppedDown || to === from || !this.dyn.enabled) return false;
    this.steppedDown = true;
    this.setTier(to, 'auto');
    store.set('autoDown', { gpu: this.gpu, tier: to, build: this.build });
    this.ui.toast(`Switched graphics to ${TIERS[to].name.toUpperCase()} for a smoother ride (change it in Settings).`);
    return true;
  }
  // Low at its lowest pixel ratio and still late: a steady 30 beats a ragged 40.
  cap30() {
    if (this.pacer.fps !== 60) return;
    this.pacer.setFps(30);
    this.dyn.target = 1000 / 30;
    if (this.bench.running) this.bench.noteTier('60 fps', '30 fps', 'cap');
  }
  // after each drawn frame: ms since the previous one, and the main-thread time of update and render
  frame(ms, updMs, rndMs, now) {
    if (this.dyn.enabled) this.dyn.update(ms, ms / 1000, this.state === 'play' && !document.hidden);
    this.overlay.frame(ms, updMs, rndMs, now);
    this.bench.frame(ms, updMs + rndMs);
  }
  applyTod() {
    this.gfx.setTimeOfDay(this.settings.tod);
    PLUSH_UNIFORMS.uNight.value = this.gfx.night;
    this.headlight.intensity = this.gfx.night > 0.5 ? 60 : this.gfx.night > 0.2 ? 15 : 0;
  }

  // ------------------------------------------------------------ simulation
  update(dt) {
    const playing = this.state === 'play' || this.state === 'results';
    this.input.update(dt);
    for (const a of this.input.take()) this.act(a);
    const P = this.player;
    // what AI drivers dodge
    this.obstacles.length = 0;
    for (const c of this.cars) this.obstacles.push(c);
    for (const c of this.traffic.cars) if (c.state !== 'off') this.obstacles.push(c);
    if (P && playing) {
      const I = this.input, on = I.enabled && this.state === 'play';
      if (this.autopilot && this.state === 'play') this.autopilot.update(dt, this.obstacles);
      else {
        P.steer = on ? -I.steer : 0;
        P.throttle = on ? I.throttle : 0;
        P.brake = on ? I.brake : (this.state === 'results' && P.speed > 0.5 ? 0.5 : 0);
        P.handbrake = on && I.handbrake;
      }
    }
    if (this.mode && playing) this.mode.update(dt);
    if (playing) this.cops.update(dt);
    // physics in small steps: 120 a second, so a car at 180 mph moves under 0.7 m a step and can't skip a post
    const n = clamp(Math.ceil(dt * 120 - 0.01), 1, 8), h = dt / n;
    for (let s = 0; s < n; s++) {
      for (const c of this.cars) if (!c._sinkT && !c.wreckT && c !== this.preview) c.step(h);
      this.collide();
    }
    this.time += dt;
    if (P) this.focus.copy(P.pos);
    const cam = this.gfx.camera;
    const dyn = this.cars;
    this.traffic.update(dt, this.time, this.focus.x, this.focus.z, cam, dyn);
    const dangers = this._dangers || (this._dangers = []);
    dangers.length = 0;
    for (const c of dyn) dangers.push(c);
    for (const c of this.traffic.cars) if (c.state === 'loose') dangers.push(c);
    this.peds.update(dt, this.focus.x, this.focus.z, dangers);
    this.props.update(dt, cam.position);
    this.events(dt);
    this.fx.update(dt);
  }

  collide() {
    const cs = this.cars, T = this.traffic.cars;
    for (let i = 0; i < cs.length; i++) for (let j = i + 1; j < cs.length; j++) {
      if (cs[i].wreckT || cs[j].wreckT) continue;
      const J = collideCars(cs[i], cs[j]);
      if (J > 2.5) this.crash(cs[i], cs[j], J);
    }
    for (const c of cs) {
      if (c === this.preview || c.wreckT) continue;
      for (const t of T) {
        if (t.state === 'off') continue;
        const dx = t.pos.x - c.pos.x, dz = t.pos.z - c.pos.z;
        if (dx * dx + dz * dz > 100) continue;
        const J = collideCars(c, t);
        if (J > 0) {
          if (J / t.mass > 2.2 || t.state !== 'drive') { const was = t.state; this.traffic.knock(t); if (was === 'drive' && this.mode && this.mode.onKnock) this.mode.onKnock(t, c); }
          if (J > 2.5) this.crash(c, t, J);
        }
      }
      this.props.collide(c, (p, car, sp) => this.smash(p, car, sp));
    }
    // knocked-loose traffic bowls into other traffic and street furniture too
    for (const t of T) {
      if (t.state !== 'loose') continue;
      for (const o of T) {
        if (o === t || o.state === 'off') continue;
        const dx = o.pos.x - t.pos.x, dz = o.pos.z - t.pos.z;
        if (dx * dx + dz * dz > 100) continue;
        const J = collideCars(t, o);
        if (J / o.mass > 2.2) this.traffic.knock(o);
        if (J > 3) this.crash(t, o, J);
      }
      this.props.collide(t, (p, car, sp) => this.smash(p, car, sp));
    }
  }

  crash(a, b, J) {
    const x = (a.pos.x + b.pos.x) / 2, z = (a.pos.z + b.pos.z) / 2, y = (a.pos.y + b.pos.y) / 2 + 1;
    const me = a === this.player || b === this.player;
    const d = Math.hypot(x - this.focus.x, z - this.focus.z);
    if (d < 80) this.sfx.hit(me ? this.player.type : a.type, J * (me ? 1 : 0.6) * clamp(1 - d / 80, 0.2, 1));
    if (J > 5) this.fx.stuffing(x, y, z, Math.min(10, Math.round(J / 2)), 0.7);
    if (me) this.chase.bump(clamp(J / 30, 0, 0.6));
    // the knock each car takes: whoever drove into the other gets off a little lighter, the player a little lighter
    // still, and a bump with town traffic counts for less
    if (!a.takeHit && !b.takeHit) return;
    const nx = a.pos.x - b.pos.x, nz = a.pos.z - b.pos.z, nl = Math.hypot(nx, nz) || 1;
    const inA = Math.max(0, J / a.mass - (a.vel.x * nx + a.vel.z * nz) / nl), inB = Math.max(0, J / b.mass + (b.vel.x * nx + b.vel.z * nz) / nl);
    const share = inA + inB > 0.5 ? inA / (inA + inB) : 0.5;
    for (const [c, o, sh] of [[a, b, share], [b, a, 1 - share]]) {
      if (!c.takeHit) continue;
      c.lastHitBy = o; c.lastHitAt = this.time;
      c.takeHit(J / c.mass, x, z, { mul: (1.1 - 0.2 * sh) * (o.takeHit ? 1 : 0.6) * (c === this.player ? 0.7 : 1) });
    }
  }

  // A car took one knock too many: it bursts into stuffing and scraps of its own colour, then comes back fixed.
  wrecked(c, me, near) {
    const F = this.fx, P = this.player, y = c.pos.y + 1;
    F.stuffing(c.pos.x, y, c.pos.z, 34, 1.5);
    F.scraps(c.pos.x, y, c.pos.z, 12, '#' + c.color.getHexString(), 1.2);
    F.scraps(c.pos.x, y, c.pos.z, 4, '#2f3040', 1.1); // the wheels go too
    if (me || near > 0) this.sfx.wreck(me ? 1 : near);
    c.group.visible = false;
    if (me) { this.ui.big('Wrecked!', 'bad'); this.chase.bump(0.8); }
    // who gets the credit: whoever last knocked it about, if that was only a moment ago
    const by = c.lastHitBy && this.time - c.lastHitAt < 3 ? c.lastHitBy : null;
    const told = this.mode && this.mode.onWreck ? this.mode.onWreck(c, by) : false;
    if (!me && !told && P && by === P) this.ui.popup(this.cops.list.some((k) => k.car === c) ? 'COP WRECKED!' : 'WRECKED THEM!', '#ff8a3d');
  }
  unwreck(c, me) {
    c.wreckT = 0;
    const cop = this.cops.list.find((k) => k.car === c);
    if (cop) { this.removeCar(c); this.cops.list.splice(this.cops.list.indexOf(cop), 1); return; }
    c.repair(); c.group.visible = true;
    const racer = this.mode && this.mode.racers ? this.mode.racers.find((r) => r.car === c) : null;
    if (me && this.mode && this.mode.respawnMe) this.mode.respawnMe();
    else if (c.trk) c.trk.respawn();
    else if (!me && racer && racer.driver) racer.driver.unstick();
    else c.respawn();
    if (me) this.chase.reset(c);
    this.fx.stuffing(c.pos.x, c.pos.y + 1, c.pos.z, 12, 0.7);
  }

  // A special went off: its sound and sparkle, and for the Sprinkle Blast the shockwave itself.
  abilityFx(c, e, me) {
    const S = this.sfx, F = this.fx, d = Math.hypot(c.pos.x - this.focus.x, c.pos.z - this.focus.z);
    if (me || d < 70) S.ability(e.kind, me ? 1 : clamp(1 - d / 70, 0.1, 1));
    if (e.kind === 'jump') { F.stuffing(c.pos.x, c.pos.y + 0.3, c.pos.z, 8, 0.7, '#e8e4dc'); if (me) this.chase.bump(0.15); }
    else if (e.kind === 'nitro') { if (me) { this.chase.bump(0.2); this.ui.popup('NITRO!', '#ff8a3d'); } }
    else if (e.kind === 'grip') { F.sparkle(c.pos.x, c.pos.y + 1, c.pos.z, 16, '#90be6d'); if (me) this.ui.popup('SUPER GRIP!', '#90be6d'); }
    else if (e.kind === 'shock') { const p = Math.max(e.p ?? 1, 0.3); this.blast(c, 17 * e.k * p, 24 * e.k * p); }
  }
  // Sprinkle Blast: everything within r of the car gets shoved away from it, harder the closer it is.
  blast(src, r, power) {
    const F = this.fx, P = this.player, me = src === P, x = src.pos.x, z = src.pos.z;
    for (let k = 0; k < 40; k++) {
      const a = (k / 40) * Math.PI * 2, v = 14 + Math.random() * 6;
      F.spawn('star', x + Math.cos(a) * 2, src.pos.y + 0.8, z + Math.sin(a) * 2, Math.cos(a) * v, 2 + Math.random() * 2, Math.sin(a) * v, 0.3, ['#e84a5f', '#f2c14e', '#7fc8f0', '#90be6d', '#f7a1c4'][k % 5], 0.7, 2.5, 3);
    }
    F.stuffing(x, src.pos.y + 1, z, 16, 1.4);
    if (me) this.chase.bump(0.5);
    const push = (o, mass) => {
      const dx = o.pos.x - x, dz = o.pos.z - z, d = Math.hypot(dx, dz);
      if (d > r || d < 0.01) return 0;
      const f = power * (1 - d / r) / Math.max(0.6, mass);
      o.vel.x += (dx / d) * f; o.vel.z += (dz / d) * f;
      o.yawRate += (Math.random() - 0.5) * f * 0.5;
      return f;
    };
    for (const c of this.cars) {
      if (c === src || c === this.preview || c._sinkT || c.wreckT) continue;
      const f = push(c, c.mass);
      if (f > 0) { c.onGround = false; c.vy = Math.min(9, 2 + f * 0.3); c.air = 0; c.lastHitBy = src; c.lastHitAt = this.time; c.takeHit(f * 0.9, x, z, { mul: 0.8 }); }
    }
    for (const t of this.traffic.cars) {
      if (t.state === 'off') continue;
      const was = t.state;
      if (push(t, t.mass) > 0) { this.traffic.knock(t); if (was === 'drive' && this.mode && this.mode.onKnock) this.mode.onKnock(t, src); }
    }
    const q = [];
    this.props.hash.query(x - r, z - r, x + r, z + r, q);
    for (const p of q) {
      if (p.state !== 0) continue;
      const dx = p.x - x, dz = p.z - z, d = Math.hypot(dx, dz);
      if (d > r) continue;
      const v = power * (1 - d / r) * 0.8 + 6, shove = { vel: { x: (dx / (d || 1)) * v, z: (dz / (d || 1)) * v }, mass: 99, squashV: 0 };
      this.props.launch(p, shove, v);
      this.smash(p, src, v);
    }
    for (const p of this.peds.list) {
      if (p.state !== 'walk' && p.state !== 'return') continue;
      const dx = p.x - x, dz = p.z - z, d = Math.hypot(dx, dz);
      if (d > r) continue;
      const v = 10 * (1 - d / r) + 4;
      this.peds.bonk(p, { vel: { x: (dx / (d || 1)) * v, z: (dz / (d || 1)) * v } });
      const ev = this.peds.events[this.peds.events.length - 1];
      if (ev && ev.t === 'bonk') { ev.car = src; ev.blast = true; } // so the mode counts it (gently)
    }
  }

  smash(p, car, sp) {
    const def = p.def;
    this.fx.stuffing(p.x, p.y + 1, p.z, 8 + Math.round(def.mass * 8), 0.8 + sp / 40);
    this.fx.scraps(p.x, p.y + 1, p.z, 5, p.type === 'lamp' ? '#3a3f55' : p.type === 'hydrant' ? '#e84a5f' : p.type === 'mailbox' ? '#3d7fd9' : '#fff3dc');
    if (def.spray) this.sprays.push({ x: p.x, z: p.z, y: p.y, t: 5 });
    const d = Math.hypot(p.x - this.focus.x, p.z - this.focus.z);
    if (d < 70) this.sfx.smash(def.mass > 0.4);
    if (this.mode && this.mode.onSmash) this.mode.onSmash(p, car);
    if (car === this.player) this.chase.bump(0.12);
  }

  events(dt) {
    const S = this.sfx, F = this.fx, fx = this.focus;
    for (const c of this.cars) {
      const me = c === this.player;
      const d = Math.hypot(c.pos.x - fx.x, c.pos.z - fx.z), near = clamp(1 - d / 70, 0, 1);
      for (const e of c.events) {
        if (e.t === 'hit') {
          if (me || near > 0) S.hit(c.type, e.s * (me ? 1 : near * 0.6));
          if (c.takeHit) c.takeHit(e.s, e.x, e.z, e.y != null ? { y: e.y } : undefined);
          if (e.s > 6) F.stuffing(e.x, c.pos.y + 1, e.z, Math.min(8, Math.round(e.s / 3)), 0.6);
          if (me) this.chase.bump(clamp(e.s / 35, 0, 0.5));
        } else if (e.t === 'land') {
          if (e.s > 4 && (me || near > 0)) S.land(c.type, e.s * (me ? 1 : near));
          // a very hard landing bursts a seam somewhere
          if (e.s > 15 && !c.trk && c.takeHit) { const a = Math.random() * 6.283; c.takeHit(DMG.min + (e.s - 15) * 1.5, c.pos.x + Math.sin(a) * 3, c.pos.z + Math.cos(a) * 3, { noDent: true }); }
          if (e.s > 6) F.stuffing(c.pos.x, c.pos.y + 0.3, c.pos.z, 6, 0.6, '#e8e4dc');
          if (me) { this.chase.bump(clamp(e.s / 40, 0, 0.4)); if (this.mode && this.mode.onLand) this.mode.onLand(c, e); }
        } else if (e.t === 'rip') { // a seam split: stuffing puffs out
          if (me || near > 0) S.rip(me ? 1 : near);
          F.stuffing(c.pos.x, c.pos.y + 1, c.pos.z, 6, 0.5);
        } else if (e.t === 'wreck') {
          this.wrecked(c, me, near);
        } else if (e.t === 'ability') {
          this.abilityFx(c, e, me);
        } else if (e.t === 'pad') { // a speed pad on a stunt track
          if (me) { S.ability('nitro', 0.5); this.ui.popup('BOOST!', '#ffd23f'); this.chase.bump(0.12); }
        } else if (e.t === 'splash' && !c._sinkT) {
          c._sinkT = 1.3;
          F.splash(c.pos.x, -1.3, c.pos.z, 30, 1.2);
          if (me || near > 0) S.splash();
          if (me) this.ui.big('Splash!', 'bad');
        }
      }
      c.events.length = 0;
      if (c._sinkT) {
        c._sinkT -= dt;
        c.pos.y -= dt * 1.5; c.vel.set(0, 0, 0);
        if (c._sinkT <= 0) {
          c._sinkT = 0;
          if (me) { c.respawn(); this.chase.reset(c); F.stuffing(c.pos.x, c.pos.y + 1, c.pos.z, 10, 0.6); }
          else {
            const cop = this.cops.list.find((k) => k.car === c);
            const racer = this.mode && this.mode.racers ? this.mode.racers.find((r) => r.car === c) : null;
            if (cop) { this.removeCar(c); this.cops.list.splice(this.cops.list.indexOf(cop), 1); }
            else if (racer && racer.driver) racer.driver.unstick();
            else c.respawn();
          }
        }
      }
      if (c.wreckT) {
        c.wreckT -= dt; c.vel.set(0, 0, 0);
        if (c.wreckT <= 0) this.unwreck(c, me);
      } else if (c.dmg > 0.6 && Math.random() < (c.dmg - 0.6) * 0.5) {
        // a badly battered car sheds stuffing as it goes
        F.spawn('puff', c.pos.x + (Math.random() - 0.5) * c.W, c.pos.y + c.H * 0.6, c.pos.z + (Math.random() - 0.5) * c.W, c.vel.x * 0.3, 1 + Math.random(), c.vel.z * 0.3, 0.2 + Math.random() * 0.15, '#fffdf6', 0.9, 2.5, 1.5);
      }
      // nitro flames and super-grip sparkles while a special runs
      if (c.abil && c.abil.active > 0 && Math.random() < 0.8) {
        const fx = Math.sin(c.heading), fz = Math.cos(c.heading), bx = c.pos.x - fx * c.L * 0.55, bz = c.pos.z - fz * c.L * 0.55;
        if (c.abil.kind === 'nitro') for (const sx of [-0.45, 0.45]) F.spawn('puff', bx + fz * sx, c.pos.y + 0.6, bz - fx * sx, c.vel.x - fx * 9 + (Math.random() - 0.5) * 1.5, 0.4, c.vel.z - fz * 9 + (Math.random() - 0.5) * 1.5, 0.22 + Math.random() * 0.16, Math.random() < 0.5 ? '#ff8a3d' : '#ffd23f', 0.2, 2.5, 0);
        else if (c.abil.kind === 'grip' && c.onGround) { const sx = (Math.random() < 0.5 ? -1 : 1) * c.W * 0.45; F.spawn('star', c.pos.x + fz * sx, c.pos.y + 0.2, c.pos.z - fx * sx, 0, 1.2, 0, 0.22, '#90be6d', 0.4, 2, 0); }
      }
      // tyre smoke when drifting hard
      if (c.onGround && c.slip > 6 && Math.abs(c.speed) > 6 && Math.random() < 0.5) {
        const bx = c.pos.x - Math.sin(c.heading) * c.L * 0.4, bz = c.pos.z - Math.cos(c.heading) * c.L * 0.4;
        F.smoke(bx, c.pos.y + 0.3, bz);
      }
    }
    for (const e of this.traffic.events) {
      const d = Math.hypot(e.x - fx.x, e.z - fx.z);
      if (e.t === 'honk') S.honk(d, e.kind);
      else if (e.t === 'thud' && d < 60) S.thump(e.s * 0.5 * (1 - d / 60));
      else if (e.t === 'splash') { F.splash(e.x, -1.3, e.z, 24, 1); if (d < 80) S.splash(); }
    }
    this.traffic.events.length = 0;
    for (const e of this.peds.events) {
      const d = Math.hypot(e.x - fx.x, e.z - fx.z);
      if (d > 45) continue;
      if (e.t === 'eek') S.eek(e.voice);
      else if (e.t === 'bonk') { S.squeak(e.voice); F.stuffing(e.x, 1.2, e.z, 6, 0.5); if (this.mode && this.mode.onBonk) this.mode.onBonk(e, e.car); }
      else if (e.t === 'flop') S.thump(3);
    }
    this.peds.events.length = 0;
    // dizzy stars over bonked townsfolk and dazed cars
    this.starT = (this.starT || 0) - dt;
    if (this.starT <= 0) {
      this.starT = 0.12;
      for (const p of this.peds.list) if (p.state === 'dizzy' && (p.x - fx.x) ** 2 + (p.z - fx.z) ** 2 < 3600) { const a = this.time * 6; F.spawn('star', p.x + Math.cos(a) * 0.5, p.y + 1.1, p.z + Math.sin(a) * 0.5, 0, 0.5, 0, 0.28, '#ffd23f', 0.5, 2, 0); }
      for (const c of this.traffic.cars) if (c.state === 'dazed' && c.t < 5 && (c.pos.x - fx.x) ** 2 + (c.pos.z - fx.z) ** 2 < 3600) { const a = this.time * 5; F.spawn('star', c.pos.x + Math.cos(a) * 1.2, c.pos.y + 2.8, c.pos.z + Math.sin(a) * 1.2, 0, 0.3, 0, 0.4, '#ffd23f', 0.6, 2, 0); }
    }
    // knocked-over hydrants spray for a while
    for (let i = this.sprays.length - 1; i >= 0; i--) {
      const s = this.sprays[i]; s.t -= dt;
      if (s.t <= 0) { this.sprays.splice(i, 1); continue; }
      if (Math.random() < 0.7) F.spawn('puff', s.x, s.y + 0.4, s.z, (Math.random() - 0.5) * 1.5, 8 + Math.random() * 3, (Math.random() - 0.5) * 1.5, 0.3 + Math.random() * 0.2, Math.random() < 0.5 ? '#9fd8f7' : '#ffffff', 1.2, 0.5, 12);
    }
  }

  // ------------------------------------------------------------ rendering
  render(dt, now) {
    const G = this.gfx, cam = G.camera, P = this.player;
    if (P && (this.state === 'play' || this.state === 'pause')) this.chase.update(this.state === 'pause' ? 0 : dt, P, G.baseFov);
    else if (P && this.state === 'results') { this.orbit.set(P.pos.x, P.pos.y + 1, P.pos.z, 11, 4, 0.25); this.orbit.update(dt, G.baseFov); }
    else this.orbit.update(dt, G.baseFov);
    for (const c of this.cars) c.sync(dt);
    if (this.preview) { this.preview.group.rotation.y = -Math.PI / 2 + 0.5 + Math.sin(this.time * 0.6) * 0.04; }
    const cp = cam.position;
    const f = this.focus;
    const wantOff = this.state === 'garage';
    if (wantOff !== !!(cam.view && cam.view.enabled)) {
      if (wantOff) { const w = innerWidth, h = innerHeight; cam.setViewOffset(w, h, -w * 0.2, 0, w, h); }
      else cam.clearViewOffset();
    }
    G.followShadow(this._v.set(f.x, 0, f.z));
    // draw only what is on screen or in the shadow box (cull.js); full chunks near the camera and
    // wherever shadows fall, far-detail copies beyond (plushchunks.js)
    const T = TIERS[G.quality] || TIERS.medium;
    this.cull.begin(cam, G);
    if (this.props.radius !== T.propR) { this.props.radius = T.propR; this.props.dirty = true; }
    this.props.smallShadows(T.smallPropShadows);
    this.traffic.render(cp, this.cull); this.peds.render(cp, this.cull); this.props.render(cp, this.cull);
    this.town.updateLOD(cp, f, T.lod0, G.shadowSpan * 1.5, this.cull);
    this.town.pieces.cull(this.cull);
    this.town.update(dt, this.time);
    PLUSH_UNIFORMS.uTime.value = this.time;
    if (P && this.headlight.intensity > 0) {
      const fx = Math.sin(P.heading), fz = Math.cos(P.heading);
      this.headlight.position.set(P.pos.x + fx * 1.5, P.pos.y + 1.6, P.pos.z + fz * 1.5);
      this.headlight.target.position.set(P.pos.x + fx * 25, P.pos.y, P.pos.z + fz * 25);
      this.headlight.target.updateMatrixWorld();
    }
    // keep the car itself in the sharp band of the tilt-shift blur
    let focusY = 0.36, blur = 0.75;
    if (P && this.state !== 'menu') {
      this._v.copy(P.pos).project(cam);
      focusY = clamp((this._v.y + 1) / 2, 0.15, 0.7);
      blur = this.state === 'play' ? 0.55 : 0.9;
    } else if (this.state === 'garage') { focusY = 0.42; blur = 1.1; }
    G.render(dt, focusY, blur);
    // HUD, map and engine sound
    if (this.state === 'play' && P) {
      this.ui.updateHud(now, this.mode ? this.mode.hud() : null, P.speed, this.cops.enabled ? this.cops : null);
      this.mapT = (this.mapT || 0) + dt;
      if (this.mapT > 1 / 30) { this.mapT = 0; this.minimap.draw(P, this.mode ? this.mode.mapMarks() : [], this.time); }
    }
    this.sfx.drive(P, (this.state === 'play' || this.state === 'results') && !(P && P.wreckT), dt); // no engine while in bits
    this.sfx.sirenLevel(this.state === 'play' ? this.cops.siren() : 0);
  }

  // fast-forward without drawing (used by the automated play-tests)
  sim(sec, step = 1 / 30) {
    const n = Math.round(sec / step);
    for (let i = 0; i < n; i++) {
      if (this.state !== 'pause') this.update(step);
      if (this.player && this.state === 'play') this.chase.update(step, this.player, this.gfx.baseFov);
    }
  }
}

// ------------------------------------------------------------ boot
async function boot() {
  // load time, step by step from the page's start (shown on the bench card, kept for the last few starts)
  const steps = [];
  const mark = (name) => steps.push([name, Math.round(performance.now())]);
  const settings = Object.assign({}, DEFAULTS, store.get('settings', {}));
  settings.colors = settings.colors || {};
  const ui = new UI({ sfx: { init() {}, click() {} }, go() {}, act() {} });
  ui.loading(0.05, 'Threading needles...');
  // the build stamp the APK workflow writes: shown in Settings and in bench results, and Auto's memory of a
  // step-down lasts until the next build
  const buildP = Promise.race([
    fetch('build.txt', { cache: 'no-store' }).then((r) => (r.ok ? r.text() : '')).then((t) => { t = t.trim(); if (t && t.length < 40 && !/[<>]/.test(t)) BUILD = t; }),
    new Promise((r) => setTimeout(r, 1500))
  ]).catch(() => {});
  try { await Promise.all([document.fonts.load('40px "Luckiest Guy"'), document.fonts.load('600 20px "Fredoka"'), buildP]); } catch (e) { /* fonts are optional */ }
  mark('interface');
  if (settings.quality !== 'auto' && !TIERS[settings.quality]) settings.quality = 'auto';
  const quality = tierParam(QS.get('q')) || (settings.quality === 'auto' ? pickAuto() : settings.quality);
  const gfx = new Gfx($('c'), quality);
  ui.loading(0.15, 'Weaving the fabrics...'); await nextFrame();
  PLUSH_UNIFORMS.uFabTex.value = makeFabricTexture(gfx.r);
  PLUSH_UNIFORMS.uSignTex.value = makeSignAtlas();
  mark('fabrics');
  const mats = { plain: createPlushMaterial(), tint: createPlushMaterial({ tint: true }) };
  mats.plain.userData.tinted = mats.tint;
  ui.loading(0.3, 'Stitching Fluffington together...'); await nextFrame();
  const town = new Town(7);
  town.build(gfx.scene, mats.plain, quality);
  const ao = town.makeAOMap();
  PLUSH_UNIFORMS.uAOMap.value = ao.tex; PLUSH_UNIFORMS.uAOXform.value.copy(ao.xform);
  mark('town');
  ui.loading(0.6, 'Stuffing the townsfolk with cotton...'); await nextFrame();
  const game = new Game(gfx, mats, town, settings, ui);
  window.__wtr = game;
  game.build = BUILD;
  ui.setVersion(BUILD);
  watchForUpdates(BUILD);   // (the Android app only: a note when a newer release is out)
  game.traffic.reset(-30, -30, null);
  game.peds.reset(-30, -30);
  game.orbitTitle();
  ui.loading(0.8, 'Warming up the engines...'); await nextFrame();
  mark('game');
  try { await gfx.r.compileAsync(gfx.scene, gfx.camera); } catch (e) { /* older browsers: compile on first draw */ }
  mark('shaders');
  ui.loading(1, 'Ready!');
  ui.syncSettings();
  // unlock audio on the first touch anywhere
  const unlock = () => { game.sfx.init(); removeEventListener('pointerdown', unlock); removeEventListener('keydown', unlock); };
  addEventListener('pointerdown', unlock); addEventListener('keydown', unlock);
  // the Windows app says when it has downloaded a newer release (desktop/main.js); it installs when the game closes
  addEventListener('wacky-update', (e) => ui.toast(`Version ${e.detail} is downloaded. It installs when you close the game.`, 7000));
  document.addEventListener('visibilitychange', () => {
    if (document.hidden) { if (game.state === 'play') game.act('pause'); game.sfx.suspend(true); } else game.sfx.suspend(false);
  });
  addEventListener('resize', () => game.minimap.resize());
  let last = performance.now();
  const info = gfx.r.info;
  const loop = (now) => {
    // ask for the next frame first: an error in this one still shows in the console, but can't stop the game
    requestAnimationFrame(loop);
    // a timestamp no later than the last frame's (browsers do hand those over) would be a frame with no time in it
    if (now <= last || !game.pacer.due(now)) return;
    const ms = now - last, dt = Math.min(0.1, ms / 1000); last = now;
    info.reset();                       // counts cover every pass of the frame (autoReset is off)
    const t0 = performance.now();
    if (game.state !== 'pause') game.update(dt);
    const t1 = performance.now();
    game.render(dt, now);
    game.frame(ms, t1 - t0, performance.now() - t1, now);
    if (!game.load) {
      mark('first frame');
      const earlier = store.get('loads', []);
      game.load = { ms: steps[steps.length - 1][1], steps, earlier: earlier.map((e) => e.ms) };
      store.set('loads', [{ ms: game.load.ms, build: BUILD }, ...earlier].slice(0, 6));
    }
  };
  game.state = 'menu';
  // deep links for testing: ?play=joyride|race|clock&course=0&car=zippy
  if (QS.get('play')) {
    const kind = QS.get('play');
    if (QS.get('car')) settings.car = QS.get('car');
    const { COURSES } = await import('./modes.js');
    game.flow = { kind, course: COURSES[+(QS.get('course') || 0)] };
    game.startMode(kind, game.flow.course);
  } else game.toTitle();
  if (QS.get('perf') === '1') game.overlay.set(true);
  if (QS.get('bench')) game.bench.start(QS.get('bench') === 'long' ? 'long' : 'short', +(QS.get('benchsec') || 0));
  requestAnimationFrame(loop);
  window.__ready = true;
}

boot().catch((e) => {
  console.error(e);
  const m = document.getElementById('loadMsg');
  if (m) m.textContent = 'Oops, something came unstitched: ' + (e && e.message ? e.message : e);
});
