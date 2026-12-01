// Loads a Unity WebGL build in headless Chromium (Galaxy A53-sized viewport, touch), waits for
// the engine to start, taps "Launch ball" and saves before/after screenshots + console log.
// usage: node ci/browser-check.js <url> <outdir>
const { chromium } = require('playwright');
(async () => {
  const [url, out] = process.argv.slice(2);
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const p = await b.newPage({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 1, hasTouch: true, isMobile: true,
    userAgent: 'Mozilla/5.0 (Linux; Android 14; SM-A536B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Mobile Safari/537.36' });
  const log = []; let failed = [];
  p.on('console', m => log.push(m.type() + ': ' + m.text()));
  p.on('pageerror', e => log.push('pageerror: ' + e.message));
  p.on('requestfailed', r => failed.push(r.url()));
  const t0 = Date.now();
  const resp = await p.goto(url, { waitUntil: 'load' });
  let started = false;
  for (let i = 0; i < 150 && !started; i++) {
    await p.waitForTimeout(1000);
    started = await p.evaluate(() => { const b = document.querySelector('#unity-loading-bar'); return !!b && getComputedStyle(b).display === 'none'; });
  }
  const startSeconds = (Date.now() - t0) / 1000;
  await p.waitForTimeout(2500);
  await p.screenshot({ path: out + '/browser-1-started.png' });
  // IMGUI scales by Screen.width/700 (>=1). "Launch ball" button is at (16..166, 52..106) in GUI units.
  const c = await p.$('#unity-canvas'); const r = await c.boundingBox();
  const scale = Math.max(1, r.width / 700);
  await p.touchscreen.tap(r.x + 90 * scale, r.y + 79 * scale);
  await p.waitForTimeout(2500);
  await p.screenshot({ path: out + '/browser-2-after-launch.png' });
  const result = { url, http: resp.status(), engineStarted: started, startSeconds, failedRequests: failed,
    errors: log.filter(l => /error|exception/i.test(l) && !/AudioContext/.test(l)).slice(0, 20) };
  require('fs').writeFileSync(out + '/browser-check.json', JSON.stringify(result, null, 2));
  require('fs').writeFileSync(out + '/browser-console.txt', log.join('\n'));
  console.log(JSON.stringify(result));
  await b.close();
  process.exit(started && resp.status() === 200 ? 0 : 1);
})();
