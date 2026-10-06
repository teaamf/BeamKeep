const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {chromium}=require('C:/Users/__/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const root=path.resolve(__dirname,'..'),out=path.join(root,'artifacts/ui-review-2026-10-05');
(async()=>{
 const browser=await chromium.launch({headless:true,executablePath:path.join(root,'.tools/chrome/chrome-win64/chrome.exe')});
 try{
  const page=await browser.newPage({viewport:{width:1080,height:900}}),errors=[];page.on('pageerror',error=>errors.push(error.message));
  await page.goto('file:///'+path.join(root,'output/ui/BeamKeep-Visual-Guide.html').replaceAll('\\','/'));
  await page.evaluate(()=>document.querySelectorAll('figure img').forEach(img=>img.loading='eager'));
  await page.waitForFunction(()=>[...document.querySelectorAll('figure img')].every(img=>img.complete&&img.naturalWidth>0));
  assert.equal(await page.locator('section').count(),5);assert.equal(await page.locator('figure img').count(),10);
  await page.locator('.zoom').first().click();assert.equal(await page.locator('dialog').evaluate(d=>d.open),true);
  await page.keyboard.press('Escape');assert.equal(await page.locator('dialog').evaluate(d=>d.open),false);
  const widths=[];
  for(const width of [1080,840,360]){await page.setViewportSize({width,height:900});assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true,'Guide overflow at '+width);widths.push(width);}
  await page.locator('nav a[href="#results"]').click();assert.equal(await page.evaluate(()=>location.hash),'#results');
  assert.deepEqual(errors,[]);
  await page.setViewportSize({width:1080,height:900});await page.evaluate(()=>scrollTo(0,0));
  await page.screenshot({path:path.join(out,'guide-layout.png')});
  fs.writeFileSync(path.join(out,'guide-validation.json'),JSON.stringify({sections:5,images:10,decoded:true,zoomAndEscape:true,navigation:true,widths,noHorizontalOverflow:true},null,2));
  console.log('PASS visual guide: 10 decoded images, five sections, keyboard-close zoom, navigation and three responsive widths.');
 }finally{await browser.close();}
})().catch(error=>{console.error(error);process.exitCode=1});
