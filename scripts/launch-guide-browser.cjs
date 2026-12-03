const fs=require('fs'),http=require('http'),path=require('path');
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
const root=path.resolve(__dirname,'..'),out=path.join(root,'artifacts/design-review');
const server=http.createServer((req,res)=>{res.setHeader('Content-Type','text/html; charset=utf-8');res.end(`<!doctype html><html><head><meta charset="utf-8"><title>BeamKeep guide - Research reading</title><style>body{font:22px/1.65 "Segoe UI",sans-serif;color:#192f3b;background:#f3f6f7;margin:0}main{max-width:850px;margin:40px auto;background:white;padding:42px;border-radius:12px}small{font-size:14px;color:#516471}h1{font-size:36px;line-height:1.2}p{margin:28px 0}</style></head><body><main><small>SYNTHETIC ARTICLE / REAL BROWSER CAPTURE</small><h1>Reading evidence with care</h1><p id="excerpt">Keep a quotation together with its source. When you return to your notes, check the original context before using a claim.</p><p>BeamKeep can save this passage as a separate clipping, send it to one research log, or group it with other passages from this page.</p></main></body></html>`);}).listen(8778,'127.0.0.1');
(async()=>{const ctx=await chromium.launchPersistentContext(path.join(out,'ChromeGuide'),{headless:false,executablePath:path.join(root,'.tools/chrome/chrome-win64/chrome.exe'),args:['--remote-debugging-port=9228','--load-extension='+path.join(root,'extension/dist'),'--disable-extensions-except='+path.join(root,'extension/dist'),'--no-first-run','--window-size=1280,940'],viewport:{width:1200,height:790}});await ctx.pages()[0].goto('http://127.0.0.1:8778/reading');fs.writeFileSync(path.join(out,'browser-ready.txt'),'ready');setInterval(async()=>{if(fs.existsSync(path.join(out,'stop-browser.txt'))){await ctx.close();server.close();process.exit(0);}},1000);})().catch(e=>{console.error(e);server.close();process.exit(1)});
