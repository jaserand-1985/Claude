// node tools/shot.js <url-path> <out.png> [width] [height]
// Screenshot a page of the game in headless Chromium (software WebGL).
const { chromium } = require('playwright');
const [, , PATH = 'test.html', OUT = '/tmp/shot.png', W = '915', H = '412', PORT = '8791'] = process.argv;
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const page = await browser.newPage({ viewport: { width: +W, height: +H }, deviceScaleFactor: 1 });
  const logs = [];
  page.on('pageerror', (e) => logs.push('pageerror ' + e.message));
  page.on('console', (m) => { if (m.type() === 'error' || m.type() === 'warning') logs.push(m.type() + ' ' + m.text().slice(0, 600)); });
  await page.goto(`http://localhost:${PORT}/${PATH}`);
  try { await page.waitForFunction(() => window.__ready === true, null, { timeout: 180000 }); } catch (e) { logs.push('timeout waiting for __ready'); }
  await page.waitForTimeout(300);
  await page.screenshot({ path: OUT });
  console.log(logs.join('\n') || 'no errors');
  await browser.close();
})();
