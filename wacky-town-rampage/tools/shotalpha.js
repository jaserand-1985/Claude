// node tools/shotalpha.js <url-path> <out.png> <size>  -- transparent screenshot of a square page
const { chromium } = require('playwright');
const [, , PATH, OUT, SIZE = '1024', PORT = '8791'] = process.argv;
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const page = await browser.newPage({ viewport: { width: +SIZE, height: +SIZE }, deviceScaleFactor: 1 });
  page.on('pageerror', (e) => console.log('pageerror', e.message));
  await page.goto(`http://localhost:${PORT}/${PATH}`);
  await page.waitForFunction(() => window.__ready === true, null, { timeout: 120000 });
  await page.waitForTimeout(200);
  await page.screenshot({ path: OUT, omitBackground: true });
  await browser.close();
})();
