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
const root=path.resolve(__dirname,'..'),out=path.join(root,'artifacts/production/live');
fs.mkdirSync(out,{recursive:true});
if(fs.existsSync(path.join(out,'browser-ready.json')))throw Error('Live fixture already exists; preserve its evidence.');
const server=http.createServer((req,res)=>{res.setHeader('Content-Type','text/html; charset=utf-8');res.end(`<!doctype html><html lang="en"><head><meta charset="utf-8"><title>BeamKeep recovery demonstration</title><style>body{font:22px/1.6 "Segoe UI",sans-serif;background:#f3f6f7;color:#192f3b}main{max-width:850px;margin:40px auto;padding:40px;background:white;border-radius:12px}h1{font-size:34px}small{font-size:14px}</style></head><body><main><small>SYNTHETIC RESEARCH / REAL LOCAL CAPTURE</small><h1>Keep evidence with its source</h1><p id="excerpt">Keep a research passage with its source. A local save receipt confirms the original write; later edits and cloud synchronization need separate evidence.</p><p>Select the passage, use BeamKeep, then choose Check last save in its popup. This checks the existing receipt without sending the passage again.</p></main></body></html>`);}).listen(8780,'127.0.0.1');
(async()=>{
 const context=await chromium.launchPersistentContext(path.join(out,'ChromeProfile'),{headless:false,executablePath:path.join(root,'.tools/chrome/chrome-win64/chrome.exe'),args:['--remote-debugging-port=9230','--load-extension='+path.join(root,'artifacts/package/BeamKeep/Extension'),'--disable-extensions-except='+path.join(root,'artifacts/package/BeamKeep/Extension'),'--no-first-run','--window-size=1280,940'],viewport:{width:1200,height:790}});
 await context.pages()[0].goto('http://127.0.0.1:8780/research');
 fs.writeFileSync(path.join(out,'browser-ready.json'),JSON.stringify({browser:context.browser().version(),source:'Chrome for Testing; not stable qualification',port:9230}));
 const timer=setInterval(async()=>{if(fs.existsSync(path.join(out,'stop-browser.txt'))){clearInterval(timer);await context.close();server.close();process.exit(0);}},1000);
})().catch(error=>{console.error(error);server.close();process.exit(1)});
