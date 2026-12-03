const fs = require('node:fs'), path = require('node:path'), assert = require('node:assert/strict');
function loadPlaywright() {
  if (process.env.BEAMKEEP_PLAYWRIGHT_MODULE) return require(process.env.BEAMKEEP_PLAYWRIGHT_MODULE);
  const os = require('node:os');
  for (const candidate of [
    'playwright',
    'playwright-core',
    path.join(os.homedir(), '.cache', 'codex-runtimes', 'codex-primary-runtime', 'dependencies', 'node', 'node_modules', 'playwright'),
    path.join(os.homedir(), '.dev', 'Ereader', 'node_modules', 'playwright-core')
  ]) {
    try { return require(candidate); } catch {}
  }
  throw Error('Playwright module not found. Set BEAMKEEP_PLAYWRIGHT_MODULE.');
}
const { chromium } = loadPlaywright();
const root = path.resolve(__dirname, '..'), out = path.join(root, process.argv[2] || 'artifacts/ui-review-2026-12-01');
fs.mkdirSync(out, { recursive: true });
(async () => {
  const browser = await chromium.launch({ headless: true, executablePath: path.join(root, '.tools/chrome/chrome-win64/chrome.exe') });
  try {
    const page = await browser.newPage({ viewport: { width: 1080, height: 900 } }), errors = [];
    page.on('pageerror', error => errors.push(error.message));
    await page.goto('file:///' + path.join(root, 'output/ui/BeamKeep-Visual-Guide.html').replaceAll('\\', '/'));
    await page.evaluate(() => document.querySelectorAll('figure img').forEach(img => img.loading = 'eager'));
    await page.waitForFunction(() => [...document.querySelectorAll('figure img')].every(img => img.complete && img.naturalWidth > 0));
    assert.equal(await page.locator('section').count(), 7);
    assert.equal(await page.locator('figure img').count(), 21);
    await page.locator('.zoom').first().click();
    assert.equal(await page.locator('dialog').evaluate(d => d.open), true);
    await page.keyboard.press('Escape');
    assert.equal(await page.locator('dialog').evaluate(d => d.open), false);
    const widths = [];
    for (const width of [1080, 840, 360]) {
      await page.setViewportSize({ width, height: 900 });
      assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, 'Guide overflow at ' + width);
      widths.push(width);
    }
    await page.locator('nav a[href="#recovery"]').click();
    assert.equal(await page.evaluate(() => location.hash), '#recovery');
    assert.deepEqual(errors, []);
    await page.setViewportSize({ width: 1080, height: 900 });
    await page.evaluate(() => scrollTo(0, 0));
    await page.screenshot({ path: path.join(out, 'guide-layout.png') });
    fs.writeFileSync(path.join(out, 'guide-validation.json'), JSON.stringify({ sections: 7, images: 21, decoded: true, zoomAndEscape: true, navigation: true, widths, noHorizontalOverflow: true }, null, 2));
    console.log('PASS visual guide: 21 decoded images, seven sections, keyboard-close zoom, navigation and three responsive widths.');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
