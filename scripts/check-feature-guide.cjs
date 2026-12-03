// Read-only DOM validation of the local documentation artifact in its own demo browser.
const fs=require('fs'),path=require('path');
function loadPlaywright(){
 if(process.env.BEAMKEEP_PLAYWRIGHT_MODULE)return require(process.env.BEAMKEEP_PLAYWRIGHT_MODULE);
 const os=require('node:os');
 for(const candidate of [
  'playwright',
  'playwright-core',
  path.join(os.homedir(),'.cache','codex-runtimes','codex-primary-runtime','dependencies','node','node_modules','playwright'),
  path.join(os.homedir(),'.dev','Ereader','node_modules','playwright-core')
 ]){
  try{return require(candidate);}catch{}
 }
 throw Error('Playwright module not found. Set BEAMKEEP_PLAYWRIGHT_MODULE.');
}
const {chromium}=loadPlaywright();
(async()=>{
 const browser=await chromium.connectOverCDP('http://127.0.0.1:9228');
 const page=await browser.contexts()[0].newPage();
 const root=path.resolve(__dirname,'..');
 await page.goto('file:///'+path.join(root,'output/pdf/BeamKeep-Feature-Guide.html').replaceAll('\\','/'));
 const imageCount=await page.locator('figure img').count();
 await page.evaluate(()=>document.querySelectorAll('figure img').forEach(i=>i.loading='eager'));
 await page.waitForFunction(()=>[...document.querySelectorAll('figure img')].every(i=>i.complete&&i.naturalWidth>0),null,{timeout:10000});
 const sectionCount=await page.locator('section').count();
 if(sectionCount!==16||imageCount!==12) throw new Error(`Unexpected guide coverage: ${sectionCount} sections, ${imageCount} images`);
 await page.locator('.screenshot').first().click();
 if(!await page.locator('dialog').evaluate(d=>d.open))throw new Error('Screenshot zoom failed');
 await page.locator('#close-image').click();
 const widths=[];
 for(const width of [1200,720,390]){
  await page.setViewportSize({width,height:900});
  const layout=await page.evaluate(()=>({viewport:innerWidth,content:document.documentElement.scrollWidth}));
  if(layout.content>layout.viewport)throw new Error('Guide overflow at '+width);
  widths.push(layout);
 }
 await page.locator('nav a[href="#page-7"]').click();
 await page.waitForFunction(()=>Math.abs(document.querySelector('#page-7').getBoundingClientRect().top)<=30,null,{timeout:5000});
 const result={sections:sectionCount,screenshots:imageCount,imageDecoding:true,zoom:true,widths,navigation:true};
 fs.writeFileSync(path.join(root,'artifacts/design-review/web-guide-validation.json'),JSON.stringify(result,null,2));
 console.log(JSON.stringify(result));
 await page.close();await browser.close();
})().catch(e=>{console.error(e);process.exit(1)});
