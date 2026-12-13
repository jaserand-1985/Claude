// Runs in the browser, beside the game's modules copied into a temporary folder by dump_ao_js.mjs. The town is built as town.js's
// build does, then makeAOMap bakes the contact-shadow map onto a canvas. The canvas's pixels are left on window for the dumper.
import * as THREE from './three.js';
import { Town } from './town.js';

try {
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');
  const map = town.makeAOMap();
  const canvas = map.tex.image;
  const size = canvas.width;
  const pixels = canvas.getContext('2d').getImageData(0, 0, size, size).data;
  // the red channel: the map is grey, so one channel is the brightness
  const red = new Uint8Array(size * size);
  for (let i = 0; i < red.length; i++) red[i] = pixels[4 * i];
  let binary = '';
  for (let i = 0; i < red.length; i += 0x8000) binary += String.fromCharCode(...red.subarray(i, i + 0x8000));
  window.__ao = {
    size,
    footprints: town.ao.length,
    xform: [map.xform.x, map.xform.y, map.xform.z, map.xform.w],
    base64: btoa(binary),
  };
} catch (error) {
  window.__aoError = String((error && error.stack) || error);
}
