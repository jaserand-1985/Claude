// node tools/play.js <scenario.js> <outdir> [W] [H]
// Loads the game in headless Chromium, then runs the scenario: an async function body that gets
// (page, shot, log) and drives the game through window.__wtr.
const { chromium } = require('playwright');
const fs = require('fs');
const [, , SCEN, OUT = '/tmp', W = '915', H = '412', PORT = '8791', DPR = '1'] = process.argv;
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--autoplay-policy=no-user-gesture-required'] });
  const page = await browser.newPage({ viewport: { width: +W, height: +H }, deviceScaleFactor: +DPR, hasTouch: true, isMobile: false });
  const logs = [];
  page.on('pageerror', (e) => logs.push('pageerror ' + e.message + '\n' + (e.stack || '').split('\n').slice(0, 4).join('\n')));
  page.on('console', (m) => { if (m.type() === 'error' || m.type() === 'warning' || m.text().startsWith('LOG')) logs.push(m.type() + ' ' + m.text().slice(0, 800)); });
  const shot = async (name) => { await page.screenshot({ path: `${OUT}/${name}.png` }); logs.push('shot ' + name); };
  const log = (...a) => logs.push(a.join(' '));
  const body = fs.readFileSync(SCEN, 'utf8');
  const fn = new Function('page', 'shot', 'log', 'PORT', `return (async () => { ${body} })();`);
  const t0 = Date.now();
  try { await fn(page, shot, log, PORT); } catch (e) { logs.push('scenario error ' + e.message); }
  logs.push(`done in ${((Date.now() - t0) / 1000).toFixed(1)}s`);
  console.log(logs.join('\n'));
  await browser.close();
})();
