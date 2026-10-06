// Browser-rendered popup fixtures, not Native Messaging or stable qualification.
const fs = require('node:fs'), path = require('node:path'), http = require('node:http'), assert = require('node:assert/strict');
const { chromium } = require('C:/Users/__/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const root = path.resolve(__dirname, '..'), out = path.join(root, 'artifacts/ui-review-2026-10-05');
fs.mkdirSync(path.join(out, 'screenshots'), { recursive: true });
const assets = new Set(['popup.html', 'popup.css', 'popup.js']);
const server = http.createServer((req, res) => {
  const name = req.url.slice(1); if (!assets.has(name)) { res.writeHead(404); res.end(); return; }
  res.setHeader('Content-Type', name.endsWith('.html') ? 'text/html' : name.endsWith('.css') ? 'text/css' : 'application/javascript');
  res.end(fs.readFileSync(path.join(root, 'extension/dist', name)));
});
(async () => {
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  const browser = await chromium.launch({ headless: true, executablePath: path.join(root, '.tools/chrome/chrome-win64/chrome.exe') });
  const id = '12345678-1234-4234-8234-123456789abc';
  const fixtures = [
    ['ready', { status: 'ready', message: 'Select text, then use the context menu or Ctrl+Shift+Y.', destinations: [] }],
    ['chooser', { status: 'needsDestination', message: 'Choose a destination. This choice expires after two minutes.', destinations: [{ id: 'log', label: 'Research log' }, { id: 'clips', label: 'Clippings' }] }],
    ['unknown', { status: 'unknown', message: 'Save outcome unknown. Inspect the destination before capturing again; BeamKeep will not retry.', destinations: [], lastOperationId: id }],
    ['confirmed', { status: 'confirmed', message: 'The last save was verified locally. This receipt describes the original write; later edits and cloud sync are separate.', destinations: [], lastOperationId: id }],
    ['partial', { status: 'partial', message: 'The last save was only partly completed. Inspect the destination before capturing again.', destinations: [], lastOperationId: id }]
  ];
  const results = [];
  try {
    for (const forcedColors of ['none', 'active']) {
      const context = await browser.newContext({ viewport: { width: 400, height: 1000 }, reducedMotion: 'reduce', forcedColors });
      for (const [name, fixture] of fixtures) {
        const page = await context.newPage(), errors = []; page.on('pageerror', error => errors.push(error.message));
        await page.addInitScript(state => { window.chrome = { runtime: { sendMessage: async () => state } }; }, fixture);
        await page.goto('http://127.0.0.1:' + server.address().port + '/popup.html');
        await page.waitForFunction(() => document.querySelector('#status').textContent.length > 0);
        assert.deepEqual(errors, []);
        assert.equal(await page.evaluate(() => { const ids = [...document.querySelectorAll('[id]')].map(e => e.id); return ids.length === new Set(ids).size; }), true, 'Duplicate element identity');
        const layout = await page.evaluate(() => ({ width: document.body.clientWidth, scroll: document.body.scrollWidth, controls: [...document.querySelectorAll('button')].filter(b => !b.hidden).map(b => ({ label: b.textContent.trim(), height: b.getBoundingClientRect().height })) }));
        assert.equal(layout.scroll, layout.width, name + ' overflows horizontally');
        assert.ok(layout.controls.every(b => b.height >= 44), name + ' has a small click target');
        if (['unknown', 'partial'].includes(name)) {
          assert.equal(await page.locator('#next').isVisible(), true);
          assert.match(await page.locator('#next').textContent(), /Open the note before capturing again/);
          assert.equal(await page.locator('#check').isVisible(), false);
        }
        await page.locator('body').screenshot({ path: path.join(out, 'screenshots/popup-' + name + (forcedColors === 'active' ? '-contrast' : '') + '.png') });
        await page.locator('summary').click();
        assert.equal(await page.locator('#status').isVisible(), true);
        assert.equal(await page.locator('#status').textContent(), fixture.message);
        results.push({ fixture: name, forcedColors, controls: layout.controls.length, fullGuidancePreserved: true });
        await page.close();
      }
      const page = await context.newPage();
      await page.addInitScript(() => { window.chrome = { runtime: { sendMessage: async () => ({ status: 'needsDestination', message: 'Choose', destinations: [{ id: 'long', label: 'A'.repeat(200) }] }) } }; });
      await page.goto('http://127.0.0.1:' + server.address().port + '/popup.html');
      await page.locator('.destination').waitFor();
      assert.equal(await page.evaluate(() => document.body.scrollWidth === document.body.clientWidth), true, '200-character destination overflows');
      await context.close();
    }
    fs.writeFileSync(path.join(out, 'popup-visual-checks.json'), JSON.stringify({ browser: browser.version(), browserKind: 'Chrome for Testing', nativeDelivery: false, stableQualification: false, results, longNamesFit: true }, null, 2));
    console.log('PASS 10 rendered popup fixtures, normal/forced colors, full recovery details, 44px targets and long-name layout. Synthetic UI evidence only.');
  } finally { await browser.close(); server.close(); }
})().catch(error => { console.error(error); server.close(); process.exitCode = 1; });
