// Renderer, lights, sky, image-based lighting and the post-processing chain
// (HDR render -> tilt-shift "toy model" blur -> soft bloom -> tone map -> colour grade).
import * as THREE from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { clamp } from './util.js';
import { TIERS } from './tiers.js';
import { PLUSH_UNIFORMS } from './fabric.js';

// The sky sits on the far plane and draws after everything opaque, so only the pixels it shows get shaded.
const SKY_VERT = 'varying vec3 vP; void main(){ vP = normalize(position); vec4 p = projectionMatrix * modelViewMatrix * vec4(position, 1.0); gl_Position = p.xyww; }';
const SKY_FRAG = /* glsl */`
uniform vec3 top, mid, hor, ground, sunDir, sunCol; uniform float night, clouds;
varying vec3 vP;
float hash2(vec2 p){ return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vnoise(vec2 p){
  vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
  return mix(mix(hash2(i), hash2(i + vec2(1.0, 0.0)), f.x), mix(hash2(i + vec2(0.0, 1.0)), hash2(i + vec2(1.0, 1.0)), f.x), f.y);
}
float cloudFbm(vec2 p){
  float v = 0.0, a = 0.5;
  for (int k = 0; k < 4; k++) { v += a * vnoise(p); p = p * 2.03 + vec2(3.1, 1.7); a *= 0.5; }
  return v;
}
void main(){
  vec3 d = normalize(vP); float h = d.y;
  vec3 c = mix(hor, mid, smoothstep(0.0, 0.22, h));
  c = mix(c, top, smoothstep(0.22, 0.85, h));
  c = mix(c, ground, smoothstep(0.0, -0.12, h));
  // soft cloud banks: a noise layer on the dome, thinning toward the horizon
  if (clouds > 0.0 && h > 0.0) {
    float n = cloudFbm(d.xz / (h + 0.1) * 1.1);
    float cover = smoothstep(0.46 - 0.1 * clouds, 0.72, n) * clouds * smoothstep(0.02, 0.3, h);
    c = mix(c, vec3(1.0, 0.985, 0.96) * (0.9 + 0.1 * n), cover * 0.9);
  }
  float s = max(dot(d, sunDir), 0.0);
  c += sunCol * (pow(s, 900.0) * 6.0 + pow(s, 40.0) * 0.35 + pow(s, 6.0) * 0.12);
  // a few twinkly felt stars at night
  vec3 q = floor(d * 140.0); float st = fract(sin(dot(q, vec3(12.9898, 78.233, 37.719))) * 43758.5453);
  c += night * step(0.9965, st) * smoothstep(0.02, 0.3, h) * vec3(1.0, 0.95, 0.8) * 1.5;
  gl_FragColor = vec4(c, 1.0);
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`;

export const TIME_OF_DAY = {
  day: { top: '#3f8fe0', mid: '#86bdf0', hor: '#f4e6d0', ground: '#b9c9a0', sun: '#fff1dc', sunI: 3.1, hemiSky: '#cde4ff', hemiGround: '#a89a78', hemiI: 0.7, env: 0.85, fog: '#cfe2ee', exp: 1.0, night: 0, sunDir: [0.55, 0.62, 0.42] },
  sunset: { top: '#4f6fc0', mid: '#d99aa8', hor: '#ffc68a', ground: '#a08a70', sun: '#ffc27a', sunI: 2.6, hemiSky: '#f0c8c0', hemiGround: '#806850', hemiI: 0.6, env: 0.7, fog: '#e8c0a8', exp: 1.05, night: 0.35, sunDir: [0.8, 0.22, -0.35] },
  night: { top: '#0a1430', mid: '#1c2c5c', hor: '#3a4a7a', ground: '#1a2230', sun: '#a8c0ff', sunI: 0.55, hemiSky: '#5a70b0', hemiGround: '#202838', hemiI: 0.55, env: 0.35, fog: '#22305a', exp: 1.15, night: 1, sunDir: [-0.4, 0.75, 0.3] }
};

export class Gfx {
  // quality: 'high', 'medium' or 'low' (see tiers.js)
  constructor(canvas, quality) {
    this.canvas = canvas;
    this.quality = quality;
    this.aa = (TIERS[quality] || TIERS.medium).antialias;  // the canvas's MSAA flag can only be set now, when the context is made
    this.dpr = 0; this.dprMin = 1; this.dprMax = 1;
    const r = this.r = new THREE.WebGLRenderer({ canvas, antialias: this.aa, powerPreference: 'high-performance', stencil: false });
    // The town's vertex buffers keep no CPU copy (town.js releaseAfterUpload), so a lost context can't be
    // rebuilt in place: start the page again once the GPU is back.
    canvas.addEventListener('webglcontextrestored', () => location.reload());
    r.info.autoReset = false;            // the game loop resets the counts once a frame, so they cover every pass
    r.outputColorSpace = THREE.SRGBColorSpace;
    r.toneMapping = THREE.NeutralToneMapping;
    r.toneMappingExposure = 1.0;
    r.shadowMap.enabled = true;
    r.shadowMap.type = THREE.PCFShadowMap;      // filtered by the plush shader's own 4 taps (makeShadowMap, fabric.js)
    this.scene = new THREE.Scene();
    this.camera = new THREE.PerspectiveCamera(58, 16 / 9, 0.3, 1100);
    this.camera.position.set(0, 30, 60);

    // sun + sky fill
    const sun = this.sun = new THREE.DirectionalLight(0xfff1dc, 3);
    sun.castShadow = true;
    sun.shadow.bias = -0.0004; sun.shadow.normalBias = 0.06;
    this.scene.add(sun, sun.target);
    this.hemi = new THREE.HemisphereLight(0xcde4ff, 0xa89a78, 0.7);
    this.scene.add(this.hemi);
    this.sunDir = new THREE.Vector3(0.55, 0.62, 0.42).normalize();

    // sky dome
    this.skyU = {
      top: { value: new THREE.Color() }, mid: { value: new THREE.Color() }, hor: { value: new THREE.Color() }, ground: { value: new THREE.Color() },
      sunDir: { value: this.sunDir }, sunCol: { value: new THREE.Color() }, night: { value: 0 }, clouds: { value: 0 }
    };
    const skyMat = new THREE.ShaderMaterial({ uniforms: this.skyU, vertexShader: SKY_VERT, fragmentShader: SKY_FRAG, side: THREE.BackSide, depthWrite: false, fog: false });
    this.sky = new THREE.Mesh(new THREE.SphereGeometry(1000, 32, 16), skyMat);
    this.sky.frustumCulled = false; this.sky.renderOrder = 10;
    this.scene.add(this.sky);
    this.scene.fog = new THREE.Fog(0xcfe2ee, 140, 620);
    this.pmrem = new THREE.PMREMGenerator(r);
    this.envRT = null;
    this.applyQuality(quality);
    this.setTimeOfDay('day');
    addEventListener('resize', () => this.resize());
    this.resize();
  }

  // a themed stunt park's own sky, clouds and haze, over the day's (null, or any time but day, gives the time of day's back)
  setSkyTint(tint) {
    const T = TIME_OF_DAY[this.tod] || TIME_OF_DAY.day;
    const park = !!tint && this.tod === 'day';
    const S = park ? { ...T, ...tint } : T;
    const U = this.skyU, TI = TIERS[this.quality] || TIERS.medium;
    U.top.value.set(S.top); U.mid.value.set(S.mid); U.hor.value.set(S.hor); U.ground.value.set(S.ground);
    U.night.value = S.night || 0;
    // clouds are left off on the low setting; a park's haze starts later, so its hills show past the road
    U.clouds.value = park && this.quality !== 'low' ? S.clouds || 0 : 0;
    this.scene.fog.color.set(S.fog);
    const fog = park && TI.parkFog ? TI.parkFog : TI.fog;
    this.scene.fog.near = fog[0]; this.scene.fog.far = fog[1];
  }

  setTimeOfDay(name) {
    const T = TIME_OF_DAY[name] || TIME_OF_DAY.day;
    this.tod = name;
    const U = this.skyU;
    U.top.value.set(T.top); U.mid.value.set(T.mid); U.hor.value.set(T.hor); U.ground.value.set(T.ground);
    U.sunCol.value.set(T.sun); U.night.value = T.night; U.clouds.value = 0;
    this.sunDir.set(...T.sunDir).normalize();
    this.sun.color.set(T.sun); this.sun.intensity = T.sunI;
    this.hemi.color.set(T.hemiSky); this.hemi.groundColor.set(T.hemiGround); this.hemi.intensity = T.hemiI;
    this.scene.fog.color.set(T.fog);
    this.r.toneMappingExposure = T.exp;
    this.night = T.night;
    // image-based lighting: render the sky into a prefiltered environment map
    const envScene = new THREE.Scene();
    const envSky = new THREE.Mesh(new THREE.SphereGeometry(10, 32, 16), new THREE.ShaderMaterial({ uniforms: this.skyU, vertexShader: SKY_VERT, fragmentShader: SKY_FRAG.replace('#include <tonemapping_fragment>', '').replace('#include <colorspace_fragment>', ''), side: THREE.BackSide, depthWrite: false }));
    envScene.add(envSky);
    if (this.envRT) this.envRT.dispose();
    this.envRT = this.pmrem.fromScene(envScene, 0.035);
    this.scene.environment = this.envRT.texture;
    this.scene.environmentIntensity = T.env;
    envSky.geometry.dispose(); envSky.material.dispose();
  }

  // The sun's shadow map, made here rather than by three so that its depth lands in a texture the plush
  // shader compares in hardware (fabric.js SHADOW_PARS); soft: High's wider filter.
  makeShadowMap(soft) {
    const sh = this.sun.shadow, n = sh.mapSize.x;
    if (sh.map) sh.map.dispose();
    const depth = new THREE.DepthTexture(n, n);
    depth.compareFunction = THREE.LessEqualCompare;
    depth.minFilter = depth.magFilter = THREE.LinearFilter;
    sh.map = new THREE.WebGLRenderTarget(n, n, { minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter, depthTexture: depth });
    sh.map.texture.name = 'sun.shadowMap';
    sh.camera.updateProjectionMatrix();
    PLUSH_UNIFORMS.uSunShadow.value = depth;
    PLUSH_UNIFORMS.uShadowTaps.value.set(soft ? 1.1 : 0.8, soft ? 0.35 : 0.27);
  }

  applyQuality(q) {
    const T = TIERS[q] || TIERS.medium;
    this.quality = TIERS[q] ? q : 'medium'; this.T = T;
    const sh = this.sun.shadow;
    sh.mapSize.set(T.shadow, T.shadow);
    this.makeShadowMap(T.soft);
    this.shadowSpan = T.shadowSpan;
    const c = sh.camera; c.left = -this.shadowSpan; c.right = this.shadowSpan; c.top = this.shadowSpan; c.bottom = -this.shadowSpan; c.near = 1; c.far = 400; c.updateProjectionMatrix();
    this.camera.far = T.far;
    this.scene.fog.near = T.fog[0]; this.scene.fog.far = T.fog[1];
    this.camera.updateProjectionMatrix();
    if (this.composer) { this.composer.renderTarget1.dispose(); this.composer.renderTarget2.dispose(); this.composer = null; }
    if (T.composer) this.buildComposer();
    this.dpr = 0;                        // start the new level at its own starting pixel ratio
    this.resize();
  }

  buildComposer() {
    const r = this.r, ext = r.extensions;
    const hdr = ext.has('EXT_color_buffer_float') || ext.has('EXT_color_buffer_half_float');
    const rt = new THREE.WebGLRenderTarget(1, 1, { type: hdr ? THREE.HalfFloatType : THREE.UnsignedByteType, samples: 4 });
    const comp = this.composer = new EffectComposer(r, rt);
    comp.addPass(new RenderPass(this.scene, this.camera));
    const tilt = (dir) => new ShaderPass({
      uniforms: { tDiffuse: { value: null }, dir: { value: new THREE.Vector2(...dir) }, focus: { value: 0.36 }, amount: { value: 2.6 }, res: { value: new THREE.Vector2(1, 1) } },
      vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }',
      fragmentShader: /* glsl */`
        uniform sampler2D tDiffuse; uniform vec2 dir, res; uniform float focus, amount; varying vec2 vUv;
        void main(){
          float up = smoothstep(0.24, 0.7, vUv.y - focus), dn = smoothstep(0.34, 0.62, focus - vUv.y);
          float b = (up + dn * 0.55) * amount;
          if (b < 0.05) { gl_FragColor = texture2D(tDiffuse, vUv); return; }
          vec4 s = vec4(0.0); float ws = 0.0;
          for (int i = -4; i <= 4; i++) { float fi = float(i); float w = exp(-fi * fi / 9.0); s += texture2D(tDiffuse, vUv + dir * fi * b / res) * w; ws += w; }
          gl_FragColor = s / ws;
        }`
    });
    this.tiltH = tilt([1, 0]); this.tiltV = tilt([0, 1]);
    comp.addPass(this.tiltH); comp.addPass(this.tiltV);
    this.bloom = new UnrealBloomPass(new THREE.Vector2(256, 256), 0.22, 0.55, hdr ? 0.95 : 0.85);
    comp.addPass(this.bloom);
    comp.addPass(new OutputPass());
    this.grade = new ShaderPass({
      uniforms: { tDiffuse: { value: null }, sat: { value: 1.07 }, vig: { value: 0.32 }, time: { value: 0 }, flash: { value: 0 } },
      vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }',
      fragmentShader: /* glsl */`
        uniform sampler2D tDiffuse; uniform float sat, vig, time, flash; varying vec2 vUv;
        float h(vec2 p){ return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
        void main(){
          vec3 c = texture2D(tDiffuse, vUv).rgb;
          float l = dot(c, vec3(0.299, 0.587, 0.114));
          c = mix(vec3(l), c, sat);
          c = (c - 0.5) * 1.04 + 0.5;
          c += vec3(0.012, 0.006, -0.004);              // warm toy-shop lift
          vec2 d = vUv - 0.5; c *= 1.0 - dot(d, d) * vig;
          c += (h(vUv * 913.0 + time) - 0.5) * 0.018;    // a whisper of film grain
          c = mix(c, vec3(1.0), flash);
          gl_FragColor = vec4(clamp(c, 0.0, 1.0), 1.0);
        }`
    });
    comp.addPass(this.grade);
  }

  // The pixel ratio range for this level and screen: the level's own range, never above the screen's
  // ratio, and lower on big screens (a desktop window has far more pixels than a phone).
  dprRange() {
    const dev = window.devicePixelRatio || 1, T = this.T;
    const w = this.canvas.clientWidth || innerWidth, h = this.canvas.clientHeight || innerHeight;
    const max = Math.min(dev, T.dpr[1]);
    const min = Math.max(0.5, Math.min(T.dpr[0], max) * Math.min(1, 1000 / Math.max(w, h, 1)));
    return [Math.min(min, max), max, Math.min(dev, T.start)];
  }

  resize() {
    const w = this.canvas.clientWidth || innerWidth, h = this.canvas.clientHeight || innerHeight;
    const [min, max, start] = this.dprRange();
    this.dprMin = min; this.dprMax = max;
    this.setSize(w, h, clamp(this.dpr || start, min, max));
    const a = w / h;
    this.camera.aspect = a;
    this.baseFov = clamp(64 - (a - 1.6) * 6, 52, 64);
    this.camera.updateProjectionMatrix();
  }

  // the resolution controller's knob; false when nothing changed
  setPixelRatio(d) {
    d = clamp(Math.round(d * 100) / 100, this.dprMin, this.dprMax);
    if (Math.abs(d - this.dpr) < 0.005) return false;
    this.setSize(this.canvas.clientWidth || innerWidth, this.canvas.clientHeight || innerHeight, d);
    return true;
  }

  setSize(w, h, dpr) {
    this.dpr = dpr;
    this.r.setDrawingBufferSize(w, h, dpr);   // one reallocation (setPixelRatio then setSize would make two)
    if (this.composer) {
      this.composer.setPixelRatio(dpr); this.composer.setSize(w, h);
      const rw = w * dpr, rh = h * dpr;
      this.tiltH.uniforms.res.value.set(rw, rh); this.tiltV.uniforms.res.value.set(rw, rh);
      this.bloom.resolution.set(rw / 2, rh / 2);
    }
  }

  // Keep the shadow map centred on what the camera looks at, snapped to shadow texels to stop shimmer.
  followShadow(target) {
    const d = this.sunDir, span = this.shadowSpan;
    const right = new THREE.Vector3().crossVectors(d, new THREE.Vector3(0, 1, 0)).normalize();
    const up = new THREE.Vector3().crossVectors(right, d).normalize();
    const texel = (span * 2) / this.sun.shadow.mapSize.x;
    const tr = Math.round(target.dot(right) / texel) * texel, tu = Math.round(target.dot(up) / texel) * texel, td = target.dot(d);
    const box = this.shadowBox || (this.shadowBox = {});
    Object.assign(box, { rx: right.x, ry: right.y, rz: right.z, ux: up.x, uy: up.y, uz: up.z, span });
    const t = right.multiplyScalar(tr).add(up.multiplyScalar(tu)).add(d.clone().multiplyScalar(td));
    box.x = t.x; box.y = t.y; box.z = t.z; // the shadow box, for culling (cull.js)
    this.sun.target.position.copy(t);
    this.sun.position.copy(t).addScaledVector(d, 200);
    this.sun.target.updateMatrixWorld();
  }

  render(dt, focusY = 0.36, blur = 1) {
    this.sky.position.copy(this.camera.position);
    if (this.composer) {
      this.tiltH.uniforms.focus.value = this.tiltV.uniforms.focus.value = focusY;
      this.tiltH.uniforms.amount.value = this.tiltV.uniforms.amount.value = 1.6 * blur;
      this.grade.uniforms.time.value = (this.grade.uniforms.time.value + dt * 7.3) % 100;
      this.composer.render(dt);
    } else {
      this.r.render(this.scene, this.camera);
    }
  }
}
