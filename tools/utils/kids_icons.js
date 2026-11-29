// Silly Tide's Android launcher icons and splash screens, drawn on a canvas in the game's own font (Bungee) and written as
// android/kids/res/**.png. The Android workflow copies them over android/app/src/main/res for the Silly Tide app.
//   node tools/utils/kids_icons.js        (run from the repo root; needs playwright, which the playtest scripts use too)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const ROOT = path.resolve(__dirname, '../..'), OUT = path.join(ROOT, 'android/kids/res');
const font = fs.readFileSync(path.join(ROOT, 'www/fonts/bungee-400.woff2')).toString('base64');
const ICONS = { mdpi: 48, hdpi: 72, xhdpi: 96, xxhdpi: 144, xxxhdpi: 192 }; // the adaptive foreground is 2.25x these
const SPLASH = { '': [480, 320], 'land-mdpi': [480, 320], 'land-hdpi': [800, 480], 'land-xhdpi': [1280, 720], 'land-xxhdpi': [1600, 960], 'land-xxxhdpi': [1920, 1280],
  'port-mdpi': [320, 480], 'port-hdpi': [480, 800], 'port-xhdpi': [720, 1280], 'port-xxhdpi': [960, 1600], 'port-xxxhdpi': [1280, 1920] };
const BG = '#2f74d8';

const PAGE = `<!doctype html><style>@font-face{font-family:Bungee;src:url(data:font/woff2;base64,${font}) format('woff2')}</style><body><script>
const TAU = Math.PI * 2;
function star(g, x, y, r, col, rot = 0) { g.save(); g.translate(x, y); g.rotate(rot); g.beginPath();
  for (let i = 0; i < 10; i++) { const a = i * TAU / 10 - Math.PI / 2, q = i % 2 ? r * .45 : r; g.lineTo(Math.cos(a) * q, Math.sin(a) * q); }
  g.closePath(); g.fillStyle = col; g.fill(); g.lineWidth = r * .16; g.strokeStyle = 'rgba(0,0,0,.25)'; g.stroke(); g.restore(); }
function hen(g, cx, cy, R) { // a dazed cartoon hen: white head, red comb and wattle, orange beak, big eyes, dizzy stars overhead
  g.lineJoin = 'round';
  g.fillStyle = '#ff3b3b'; for (const [dx, dy, r] of [[-.36, -.9, .26], [0, -1.02, .3], [.36, -.9, .26]]) { g.beginPath(); g.arc(cx + dx * R, cy + dy * R, r * R, 0, TAU); g.fill(); }
  const gr = g.createRadialGradient(cx - R * .3, cy - R * .35, R * .1, cx, cy, R * 1.05); gr.addColorStop(0, '#ffffff'); gr.addColorStop(1, '#e4e8f0');
  g.fillStyle = gr; g.beginPath(); g.arc(cx, cy, R, 0, TAU); g.fill(); g.lineWidth = R * .06; g.strokeStyle = '#1d2a6b'; g.stroke();
  g.fillStyle = '#ff8aa8'; for (const s of [-1, 1]) { g.beginPath(); g.ellipse(cx + s * R * .55, cy + R * .3, R * .16, R * .1, 0, 0, TAU); g.fill(); }
  for (const s of [-1, 1]) { const ex = cx + s * R * .34, ey = cy - R * .12;
    g.fillStyle = '#ffffff'; g.beginPath(); g.arc(ex, ey, R * .24, 0, TAU); g.fill(); g.lineWidth = R * .05; g.strokeStyle = '#1d2a6b'; g.stroke();
    g.strokeStyle = '#1d2a6b'; g.lineWidth = R * .07; g.lineCap = 'round'; g.beginPath(); // swirly dazed eyes
    for (let a = 0; a < TAU * 1.6; a += .2) { const r = R * .02 + a * R * .016; g.lineTo(ex + Math.cos(a * s) * r, ey + Math.sin(a * s) * r); } g.stroke(); }
  g.fillStyle = '#ff9d1c'; g.beginPath(); g.moveTo(cx - R * .2, cy + R * .14); g.lineTo(cx + R * .2, cy + R * .14); g.lineTo(cx, cy + R * .46); g.closePath(); g.fill();
  g.lineWidth = R * .045; g.strokeStyle = '#a8540a'; g.stroke();
  g.fillStyle = '#ff3b3b'; g.beginPath(); g.ellipse(cx + R * .02, cy + R * .6, R * .1, R * .14, 0, 0, TAU); g.fill();
  star(g, cx - R * .95, cy - R * 1.05, R * .22, '#ffd23f', -.3); star(g, cx + R * 1.0, cy - R * .95, R * .2, '#ffffff', .4); star(g, cx + R * .15, cy - R * 1.55, R * .17, '#ff8ad8', .1);
}
function stripes(g, x, y, w, h) { g.save(); g.beginPath(); g.rect(x, y, w, h); g.clip(); g.fillStyle = '#ffffff'; g.fillRect(x, y, w, h); g.fillStyle = '#ffd23f';
  for (let k = -h; k < w + h; k += h * 1.6) { g.beginPath(); g.moveTo(x + k, y + h); g.lineTo(x + k + h * .8, y + h); g.lineTo(x + k + h * 1.6, y); g.lineTo(x + k + h * .8, y); g.closePath(); g.fill(); } g.restore(); }
function icon(S, shape) { // shape: 'square' (rounded), 'round', or 'fg' (the adaptive icon's foreground: transparent, art in the middle 66%)
  const c = document.createElement('canvas'); c.width = c.height = S; const g = c.getContext('2d');
  if (shape === 'fg') { hen(g, S * .5, S * .56, S * .2); return c.toDataURL(); }
  g.save(); g.beginPath(); if (shape === 'round') g.arc(S / 2, S / 2, S / 2, 0, TAU); else g.roundRect(S * .04, S * .04, S * .92, S * .92, S * .16); g.clip();
  g.fillStyle = '${BG}'; g.fillRect(0, 0, S, S); stripes(g, 0, S * .8, S, S * .1); hen(g, S * .5, S * .5, S * .25); g.restore(); return c.toDataURL();
}
function splash(w, h) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'); g.fillStyle = '${BG}'; g.fillRect(0, 0, w, h);
  const fs = Math.min(w * .13, h * .16), bw = Math.min(w * .82, fs * 6.6), x0 = (w - bw) / 2;
  stripes(g, x0, h / 2 - fs * 1.35, bw, fs * .22); stripes(g, x0, h / 2 + fs * 1.13, bw, fs * .22);
  g.save(); g.translate(w / 2, h / 2); g.rotate(-.03); g.font = fs + 'px Bungee'; g.textAlign = 'center'; g.textBaseline = 'middle';
  g.fillStyle = '#262f86'; g.fillText('SILLY TIDE', 0, fs * .2); g.fillStyle = '#ff5c8a'; g.fillText('SILLY TIDE', 0, fs * .1); g.fillStyle = '#ffffff'; g.fillText('SILLY TIDE', 0, 0); g.restore();
  return c.toDataURL();
}
</script>`;

(async () => {
  const browser = await chromium.launch(), page = await browser.newPage();
  await page.setContent(PAGE); await page.evaluate(() => document.fonts.load('40px Bungee'));
  const save = (rel, url) => { const f = path.join(OUT, rel); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, Buffer.from(url.split(',')[1], 'base64')); console.log(rel); };
  for (const [d, S] of Object.entries(ICONS)) {
    save(`mipmap-${d}/ic_launcher.png`, await page.evaluate(S => icon(S, 'square'), S));
    save(`mipmap-${d}/ic_launcher_round.png`, await page.evaluate(S => icon(S, 'round'), S));
    save(`mipmap-${d}/ic_launcher_foreground.png`, await page.evaluate(S => icon(S, 'fg'), Math.round(S * 2.25)));
  }
  for (const [d, [w, h]] of Object.entries(SPLASH)) save(`drawable${d ? '-' + d : ''}/splash.png`, await page.evaluate(([w, h]) => splash(w, h), [w, h]));
  fs.mkdirSync(path.join(OUT, 'values'), { recursive: true });
  fs.writeFileSync(path.join(OUT, 'values/ic_launcher_background.xml'), `<?xml version="1.0" encoding="utf-8"?>\n<resources>\n    <color name="ic_launcher_background">${BG.toUpperCase()}</color>\n</resources>\n`);
  fs.writeFileSync(path.join(OUT, 'values/strings.xml'), `<?xml version='1.0' encoding='utf-8'?>\n<resources>\n    <string name="app_name">Silly Tide</string>\n    <string name="title_activity_main">Silly Tide</string>\n    <string name="package_name">com.sillytide.game</string>\n    <string name="custom_url_scheme">com.sillytide.game</string>\n</resources>\n`);
  await browser.close();
})();
