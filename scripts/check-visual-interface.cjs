// Browser-rendered popup fixtures, not Native Messaging or stable qualification.
const fs = require('node:fs'), path = require('node:path'), http = require('node:http'), assert = require('node:assert/strict');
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
    {
      name: 'ready',
      fixture: { status: 'ready', message: 'Select text, then use the context menu or your assigned capture shortcut.', destinations: [] },
      expectedStatus: 'Select text, then use the context menu or your assigned capture shortcut.',
      detailsOpen: false,
      checkVisible: true,
      checkDisabled: false
    },
    {
      name: 'chooser',
      fixture: { status: 'needsDestination', message: 'Choose a destination. This choice expires after two minutes.', destinations: [{ id: 'log', label: 'Research log' }, { id: 'clips', label: 'Clippings' }] },
      expectedStatus: 'Choose a destination. This choice expires after two minutes.',
      detailsOpen: false,
      checkVisible: false,
      checkDisabled: false,
      nextPattern: /expires after two minutes/
    },
    {
      name: 'confirmed',
      fixture: { status: 'confirmed', message: 'The last save was verified locally. This receipt describes the original write; later edits and cloud sync are separate.', destinations: [], lastOperationId: id },
      expectedStatus: 'The last save was verified locally. This receipt describes the original write; later edits and cloud sync are separate.',
      detailsOpen: false,
      checkVisible: true,
      checkDisabled: false
    },
    {
      name: 'rejected',
      fixture: { status: 'rejected', message: 'The destination is missing or unavailable. Check it in BeamKeep for Windows. Nothing was saved.', destinations: [], lastOperationId: id },
      expectedStatus: 'The destination is missing or unavailable. Check it in BeamKeep for Windows. Nothing was saved.',
      detailsOpen: true,
      checkVisible: true,
      checkDisabled: false,
      nextPattern: /See Details for the next step/
    },
    {
      name: 'unknown',
      fixture: { status: 'unknown', message: 'Save outcome unknown. Inspect the destination before capturing again; BeamKeep will not retry.', destinations: [], lastOperationId: id },
      expectedStatus: 'Save outcome unknown. Inspect the destination before capturing again; BeamKeep will not retry.',
      detailsOpen: true,
      checkVisible: false,
      checkDisabled: false,
      nextPattern: /Open the note before capturing again/
    },
    {
      name: 'partial',
      fixture: { status: 'partial', message: 'The last save was only partly completed. Inspect the destination before capturing again.', destinations: [], lastOperationId: id },
      expectedStatus: 'The last save was only partly completed. Inspect the destination before capturing again.',
      detailsOpen: true,
      checkVisible: false,
      checkDisabled: false,
      nextPattern: /Open the note before capturing again/
    },
    {
      name: 'unavailable',
      rejectMessage: true,
      expectedStatus: 'Extension unavailable. Reopen this popup.',
      detailsOpen: true,
      checkVisible: true,
      checkDisabled: true,
      expectedTitle: 'Unavailable',
      expectedNext: 'Reopen this popup.'
    }
  ];
  const results = [];
  try {
    for (const forcedColors of ['none', 'active']) {
      const context = await browser.newContext({ viewport: { width: 400, height: 1000 }, reducedMotion: 'reduce', forcedColors });
      for (const item of fixtures) {
        const { name, fixture, rejectMessage, expectedStatus, detailsOpen, checkVisible, checkDisabled, nextPattern, expectedTitle, expectedNext } = item;
        const page = await context.newPage(), errors = []; page.on('pageerror', error => errors.push(error.message));
        if (rejectMessage) {
          await page.addInitScript(() => { window.chrome = { runtime: { sendMessage: async () => { throw new Error('Extension unavailable'); } } }; });
        } else {
          await page.addInitScript(state => {
            window.chrome = {
              runtime: { sendMessage: async () => state },
              commands: { getAll: async () => [{ name: 'capture-selection', shortcut: 'Ctrl+Shift+Y' }] }
            };
          }, fixture);
        }
        await page.goto('http://127.0.0.1:' + server.address().port + '/popup.html');
        await page.waitForFunction(() => document.querySelector('#status').textContent.length > 0);
        assert.deepEqual(errors, []);
        assert.equal(await page.evaluate(() => { const ids = [...document.querySelectorAll('[id]')].map(e => e.id); return ids.length === new Set(ids).size; }), true, 'Duplicate element identity');
        const layout = await page.evaluate(() => ({ width: document.body.clientWidth, scroll: document.body.scrollWidth, controls: [...document.querySelectorAll('button')].filter(b => !b.hidden).map(b => ({ label: b.textContent.trim(), height: b.getBoundingClientRect().height })) }));
        assert.equal(layout.scroll, layout.width, name + ' overflows horizontally');
        assert.ok(layout.controls.every(b => b.height >= 44), name + ' has a small click target');
        assert.equal(await page.locator('details').evaluate(d => d.open), detailsOpen, name + ' details.open mismatch');
        assert.equal(await page.locator('#check').isVisible(), checkVisible, name + ' #check visibility mismatch');
        if (checkVisible) {
          assert.equal(await page.locator('#check').isDisabled(), checkDisabled, name + ' #check disabled mismatch');
        }
        if (nextPattern) {
          assert.equal(await page.locator('#next').isVisible(), true);
          assert.match(await page.locator('#next').textContent(), nextPattern);
        }
        if (expectedTitle) {
          assert.equal(await page.locator('#result-title').textContent(), expectedTitle);
        }
        if (expectedNext) {
          assert.equal(await page.locator('#next').isVisible(), true);
          assert.equal(await page.locator('#next').textContent(), expectedNext);
          assert.equal(await page.locator('#recover').isVisible(), false);
          assert.equal(await page.locator('#cancel').isVisible(), false);
        }
        await page.locator('body').screenshot({ path: path.join(out, 'screenshots/popup-' + name + (forcedColors === 'active' ? '-contrast' : '') + '.png') });
        if (!detailsOpen) await page.locator('summary').click();
        assert.equal(await page.locator('#status').isVisible(), true);
        assert.equal(await page.locator('#status').textContent(), expectedStatus);
        results.push({ fixture: name, forcedColors, controls: layout.controls.length, fullGuidancePreserved: true, detailsAutoExpanded: detailsOpen, connectVisible: checkVisible });
        await page.close();
      }
      const page = await context.newPage();
      await page.addInitScript(() => { window.chrome = { runtime: { sendMessage: async () => ({ status: 'needsDestination', message: 'Choose', destinations: [{ id: 'long', label: 'A'.repeat(200) }] }) } }; });
      await page.goto('http://127.0.0.1:' + server.address().port + '/popup.html');
      await page.locator('.destination').waitFor();
      assert.equal(await page.evaluate(() => document.body.scrollWidth === document.body.clientWidth), true, '200-character destination overflows');
      const keyboardPage = await context.newPage();
      await keyboardPage.addInitScript(() => {
        window.stateRequests = 0;
        window.chooserActions = [];
        window.chrome = {
          commands: { getAll: async () => [{ name: 'capture-selection', shortcut: 'Alt+Shift+U' }] },
          runtime: { sendMessage: async message => {
            if (message.type !== 'state') {
              window.chooserActions.push(message);
              return message.type === 'cancel'
                ? { status: 'ready', message: 'Pending selection discarded.', destinations: [] }
                : { status: 'confirmed', message: 'Saved locally', destinations: [] };
            }
            window.stateRequests++;
            return window.expireChoice
              ? { status: 'rejected', message: 'Expired', destinations: [] }
              : { status: 'needsDestination', message: 'Choose a configured destination within two minutes.', destinations: [{ id: 'notes', label: 'Notes' }, { id: 'log', label: 'Log' }] };
          } }
        };
      });
      await keyboardPage.goto('http://127.0.0.1:' + server.address().port + '/popup.html');
      const choice = keyboardPage.getByRole('button', { name: 'Notes', exact: true });
      await choice.waitFor();
      await keyboardPage.locator('#shortcut-keys').waitFor();
      assert.equal(await keyboardPage.locator('#shortcut-keys').textContent(), 'Alt+Shift+U');
      await keyboardPage.keyboard.press('Tab');
      assert.equal(await choice.evaluate(el => document.activeElement === el), true, 'first Tab should reach the destination');
      const log = keyboardPage.getByRole('button', { name: 'Log', exact: true });
      await keyboardPage.keyboard.press('ArrowDown');
      assert.equal(await log.evaluate(el => document.activeElement === el), true, 'Down Arrow should move to the next destination');
      assert.equal(await log.evaluate(el => el.matches(':focus-visible')), true, 'arrow navigation should retain the keyboard focus indicator');
      await keyboardPage.locator('body').screenshot({ path: path.join(out, 'screenshots/popup-chooser-keyboard' + (forcedColors === 'active' ? '-contrast' : '') + '.png') });
      await keyboardPage.keyboard.press('ArrowUp');
      assert.equal(await choice.evaluate(el => document.activeElement === el), true, 'Up Arrow should move to the previous destination');
      assert.deepEqual(await keyboardPage.evaluate(() => window.chooserActions), [], 'moving focus should not send a capture');
      const stateRequests = await keyboardPage.evaluate(() => window.stateRequests);
      await keyboardPage.waitForFunction(count => window.stateRequests > count, stateRequests);
      assert.equal(await choice.evaluate(el => document.activeElement === el), true, 'unchanged polling should preserve destination focus');
      await keyboardPage.evaluate(() => { window.expireChoice = true; });
      await keyboardPage.waitForFunction(() => document.activeElement.id === 'result-title');
      await keyboardPage.keyboard.press('Tab');
      assert.equal(await keyboardPage.locator('summary').evaluate(el => document.activeElement === el), true, 'Tab should reach the explanation after expiration');
      await keyboardPage.reload();
      await choice.waitFor();
      await keyboardPage.keyboard.press('Tab');
      await keyboardPage.keyboard.press('ArrowDown');
      await keyboardPage.keyboard.press('Enter');
      await keyboardPage.getByRole('heading', { name: 'Saved locally', exact: true }).waitFor();
      assert.deepEqual(await keyboardPage.evaluate(() => window.chooserActions), [{ type: 'choose', id: 'log' }]);

      await keyboardPage.reload();
      await choice.waitFor();
      await keyboardPage.keyboard.press('Tab');
      await keyboardPage.keyboard.press('Escape');
      await keyboardPage.getByRole('heading', { name: 'Ready', exact: true }).waitFor();
      assert.deepEqual(await keyboardPage.evaluate(() => window.chooserActions), [{ type: 'cancel' }]);
      assert.equal(await keyboardPage.locator('#result-title').evaluate(el => document.activeElement === el), true, 'focus should move to the result after cancelling');
      await keyboardPage.keyboard.press('Escape');
      assert.deepEqual(await keyboardPage.evaluate(() => window.chooserActions), [{ type: 'cancel' }], 'Escape should only cancel an open chooser');
      await context.close();
    }
    fs.writeFileSync(path.join(out, 'popup-visual-checks.json'), JSON.stringify({ browser: browser.version(), browserKind: 'Chrome for Testing', nativeDelivery: false, stableQualification: false, results, longNamesFit: true, keyboardFocusAfterExpiry: true, keyboardChoiceAndCancel: true, reassignedShortcutDisplayed: true }, null, 2));
    console.log(`PASS ${results.length} rendered popup fixtures, normal/forced colors, keyboard choice and cancellation, visible focus, recovery details, 44px targets and long-name layout. Synthetic UI evidence only.`);
  } finally { await browser.close(); server.close(); }
})().catch(error => { console.error(error); server.close(); process.exitCode = 1; });
