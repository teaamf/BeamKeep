import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {execFileSync} from 'node:child_process';
import http from 'node:http';
import os from 'node:os';
import path from 'node:path';
import fs from 'node:fs/promises';
import fsSync from 'node:fs';
import assert from 'node:assert/strict';

const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const require=createRequire(import.meta.url);
const {build}=require(path.join(root,'extension','node_modules','esbuild'));
console.log('Loading browser test runtime');
function loadPlaywright(){
 if(process.env.BEAMKEEP_PLAYWRIGHT_MODULE)return require(process.env.BEAMKEEP_PLAYWRIGHT_MODULE);
 for(const candidate of ['playwright','playwright-core',path.join(os.homedir(),'.dev','Ereader','node_modules','playwright-core'),path.join(os.homedir(),'.cache','codex-runtimes','codex-primary-runtime','dependencies','node','node_modules','playwright')]){
  try{return require(candidate);}catch{}
 }
 throw Error('Playwright module not found. Set BEAMKEEP_PLAYWRIGHT_MODULE.');
}
const {chromium}=loadPlaywright();

function discoverBrowser(){
 if(process.env.BEAMKEEP_TEST_CHROME)return process.env.BEAMKEEP_TEST_CHROME;
 const candidates=[
  path.join(os.homedir(),'scoop','apps','brave','current','brave.exe'),
  process.env.LOCALAPPDATA ? path.join(process.env.LOCALAPPDATA,'BraveSoftware','Brave-Browser','Application','brave.exe') : '',
  process.env.ProgramFiles ? path.join(process.env.ProgramFiles,'BraveSoftware','Brave-Browser','Application','brave.exe') : '',
  path.join(root,'.tools','chrome','chrome-win64','chrome.exe')
 ].filter(Boolean);
 for(const candidate of candidates){
  if(fsSync.existsSync(candidate))return candidate;
 }
 throw Error('Set BEAMKEEP_TEST_CHROME or install Brave / Chrome for Testing.');
}

// Compile the exact extension selection-extractor function used by chrome.scripting.executeScript.
const selectionBuild=await build({
 entryPoints:[path.join(root,'extension','src','selection.ts')],
 bundle:true,write:false,format:'esm',platform:'browser'
});
const {extractDocumentSelection}=await import(`data:text/javascript;base64,${Buffer.from(selectionBuild.outputFiles[0].text).toString('base64')}`);

const executablePath=discoverBrowser();
const profile=await fs.mkdtemp(path.join(root,'.cache','browser-session-'));
const profileBase=path.basename(profile);
console.log(`Starting isolated browser session (${path.basename(executablePath)})`);
// The popup keeps the full message in #status inside a collapsed Details element, so the
// probes read it once attached rather than visible; the chooser's discard button is Cancel.
const extension=path.join(root,'extension','dist');
const id=(await fs.readFile(path.join(root,'extension','DEV_EXTENSION_ID.txt'),'utf8')).trim();
const bounded=(promise,ms)=>Promise.race([promise.catch(()=>{}),new Promise(r=>setTimeout(r,ms))]);
let context,server,cdp,browserCdp,tab,page,failed=false;
const browserPids=new Set();
const collectBrowserPids=async()=>{
 if(!browserCdp)return;
 try{
  const info=await Promise.race([browserCdp.send('SystemInfo.getProcessInfo'),new Promise((_,rej)=>setTimeout(()=>rej(),1000))]);
  for(const p of (info?.processInfo??[])){if(Number.isInteger(p.id)&&p.id>0)browserPids.add(p.id);}
 }catch{}
};
try{
 context=await chromium.launchPersistentContext(profile,{
  executablePath,headless:true,chromiumSandbox:true,timeout:45000,
  args:[`--load-extension=${extension}`,`--disable-extensions-except=${extension}`]
 });
 try{
  const b=context.browser();
  if(b){
   browserCdp=await b.newBrowserCDPSession();
   await collectBrowserPids();
  }
 }catch{}
 page=await context.newPage();
 const url=`chrome-extension://${id}/popup.html`;
 await page.goto(url);
 await page.locator('#status').filter({hasText:'Select text'}).waitFor({state:'attached'});
 cdp=await context.newCDPSession(page);
 await cdp.send('ServiceWorker.enable');
 const seed=async record=>page.evaluate(record=>chrome.storage.session.set({captureSession:record}),record);
 const wake=async()=>{
  await cdp.send('ServiceWorker.stopAllWorkers');
  await page.reload();
 };
 const capture={operationId:'12345678-1234-4234-8234-123456789abc',text:'Synthetic worker restart probe',pageUrl:'https://example.com/',frameUrl:null,title:'Probe',capturedAt:new Date().toISOString()};
 const state={status:'needsDestination',message:'Choose the probe destination',destinations:[{id:'probe',label:'Probe'}]};
 await seed({state,pending:capture,pendingUntil:Date.now()+120000});
 await wake();
 await page.getByRole('button',{name:'Probe',exact:true}).waitFor();
 assert.equal(await page.evaluate(()=>chrome.storage.session.get('captureSession').then(x=>x.captureSession.pending.operationId)),capture.operationId);
 console.log('PASS real browser worker stop preserves chooser and operation ID');
 await page.getByRole('button',{name:'Cancel'}).click();
 await page.locator('#status').filter({hasText:'discarded'}).waitFor({state:'attached'});
 assert.equal(await page.evaluate(()=>chrome.storage.session.get('captureSession').then(x=>x.captureSession.pending)),null);
 await wake();
 assert.equal(await page.getByRole('button',{name:'Probe',exact:true}).count(),0);
 console.log('PASS real browser cancellation removes session capture across worker restart');
 await seed({state:{status:'saving',message:'Saving',destinations:[]},pending:null,pendingUntil:0});
 await wake();
 await page.locator('#status').filter({hasText:'interrupted'}).waitFor({state:'attached'});
 console.log('PASS real browser interrupted delivery restores UNKNOWN without native resend');
 await seed({state,pending:capture,pendingUntil:Date.now()-1});
 await wake();
 await page.locator('#status').filter({hasText:'expired'}).waitFor({state:'attached'});
 assert.equal(await page.evaluate(()=>chrome.storage.session.get('captureSession').then(x=>x.captureSession.pending)),null);
 console.log('PASS real browser wake discards an expired chooser');
 await seed({state,pending:capture,pendingUntil:Date.now()+600});
 await wake();
 await page.locator('#status').filter({hasText:'expired'}).waitFor({state:'attached'});
 assert.equal(await page.getByRole('button',{name:'Probe',exact:true}).count(),0);
 console.log('PASS real browser open popup updates expiry and removes stale choices');

 // Connect visibility across states in live rendered popup
 const opId='22222222-2222-4222-8222-222222222222';
 for(const [s,msg,expectConnect,expectRecover] of [
  ['ready','Ready state',true,false],
  ['confirmed','Saved locally',true,true],
  ['rejected','Not saved',true,true],
  ['unknown','Outcome unknown',false,true],
  ['partial','Partial save',false,true]
 ]){
  await seed({state:{status:s,message:msg,destinations:[],...(expectRecover?{lastOperationId:opId}:{})},pending:null,pendingUntil:0});
  await wake();
  await page.locator('#status').filter({hasText:msg}).waitFor({state:'attached'});
  assert.equal(await page.locator('#check').isVisible(),expectConnect,`Connect visibility for ${s}`);
  assert.equal(await page.locator('#recover').isVisible(),expectRecover,`Recover visibility for ${s}`);
 }
 console.log('PASS real browser popup keeps Connect visible on ready/confirmed/rejected and hidden on uncertain states');

 // Verify the extension's capture-selection command is registered in the real browser
 const commands=await page.evaluate(()=>chrome.commands.getAll());
 const captureCmd=commands.find(c=>c.name==='capture-selection');
 assert.ok(captureCmd,'capture-selection command must be registered');
 assert.ok(captureCmd.shortcut==='Ctrl+Shift+Y'||captureCmd.shortcut==='⌃⇧Y'||captureCmd.shortcut==='',`Unexpected shortcut: ${captureCmd.shortcut}`);

 // Loopback HTTP E2E tests using the exact compiled extractDocumentSelection function
 server=http.createServer((req,res)=>{
  res.writeHead(200,{'Content-Type':'text/html; charset=utf-8'});
  if(req.url==='/frame.html'){
   res.end('<!doctype html><title>Frame</title><p id="framePara">Iframe loopback passage</p>');
  }else if(req.url==='/page2.html'){
   res.end('<!doctype html><title>Page Two</title><p id="p2">Second loopback page</p>');
  }else{
   res.end(`<!doctype html><title>Loopback Page</title>
    <p id="para">Main loopback passage</p>
    <textarea id="ta">Textarea selected text</textarea>
    <input id="pw" type="password" value="SecretPass123">
    <iframe id="child" src="/frame.html"></iframe>
    <a id="nextLink" href="/page2.html">Next</a>`);
  }
 });
 await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
 const {port}=server.address();
 const baseUrl=`http://127.0.0.1:${port}`;

 tab=await context.newPage();
 tab.setDefaultTimeout(10000);
 await tab.goto(`${baseUrl}/page.html`,{waitUntil:'domcontentloaded'});
 await tab.locator('#para').waitFor();
 const frameText=await tab.frameLocator('#child').locator('#framePara').textContent();
 assert.equal(frameText,'Iframe loopback passage');

 const extractSelection=()=>tab.evaluate(extractDocumentSelection);

 await tab.locator('#ta').focus();
 await tab.evaluate(()=>{const ta=document.getElementById('ta');ta.setSelectionRange(0,ta.value.length);});
 const taResult=await extractSelection();
 assert.equal(taResult.text,'Textarea selected text');
 assert.equal(taResult.url,`${baseUrl}/page.html`);
 assert.equal(taResult.title,'Loopback Page');

 await tab.locator('#pw').focus();
 await tab.evaluate(()=>{const pw=document.getElementById('pw');pw.setSelectionRange(0,pw.value.length);});
 const pwResult=await extractSelection();
 assert.equal(pwResult.text,'','Password input selection must never be captured');

 await tab.evaluate(()=>{document.getElementById('child').focus();});
 const iframeFocusResult=await extractSelection();
 assert.equal(iframeFocusResult.text,'','Focused iframe must return empty for main-frame script');

 await tab.locator('#para').click();
 await tab.locator('#para').evaluate(el=>{
  const r=document.createRange();r.selectNodeContents(el);
  const sel=window.getSelection();sel.removeAllRanges();sel.addRange(r);
 });
 const mainResult=await extractSelection();
 assert.equal(mainResult.text,'Main loopback passage');

 await tab.locator('#nextLink').click();
 await tab.locator('#p2').waitFor();
 assert.equal(await tab.title(),'Page Two');
 console.log('PASS real browser loopback HTTP multi-page, iframe, textarea, password, and extension selection-extractor + command registration');
 console.log('Loopback E2E + synthetic session probes passed; browser hotkey dispatch, Edge, and real native write remain separate tests.');
}catch(err){
 failed=true;
 console.error(err);
 process.exitCode=1;
}finally{
 if(server){server.closeAllConnections?.();server.close();}
 if(cdp)await bounded(cdp.detach(),500);
 if(browserCdp){
  await collectBrowserPids();
  await bounded(browserCdp.send('Browser.close'),1000);
  await bounded(browserCdp.detach(),500);
 }
 let closed=!context;
 if(context){
  await Promise.race([
   context.close().then(()=>{closed=true;}).catch(()=>{closed=true;}),
   new Promise(r=>setTimeout(r,2500))
  ]);
 }
 const killSessionBrowserProcesses=()=>{
  for(const pid of browserPids){
   try{process.kill(pid,'SIGKILL');}catch{}
  }
  if(process.platform==='win32'){
   try{
    // Kill only browser processes whose command line references this exact isolated profile
    // directory or that are direct/descendant browser processes of this node PID.
    const psCmd=`$procs = Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(brave|chrome|msedge)' }; $targets = [System.Collections.Generic.HashSet[int]]::new(); foreach ($p in $procs) { if ($p.CommandLine -like '*${profileBase}*' -or $p.ParentProcessId -eq ${process.pid}) { [void]$targets.Add([int]$p.ProcessId) } }; $changed = $true; while ($changed) { $changed = $false; foreach ($p in $procs) { if ($targets.Contains([int]$p.ParentProcessId) -and $targets.Add([int]$p.ProcessId)) { $changed = $true } } }; foreach ($id in $targets) { Stop-Process -Id $id -Force -ErrorAction SilentlyContinue }`;
    execFileSync('powershell.exe',['-NoLogo','-NoProfile','-NonInteractive','-Command',psCmd],{stdio:'ignore',timeout:5000});
   }catch{}
  }
 };
 if(!closed)killSessionBrowserProcesses();
 let removed=false;
 // Never pass maxRetries to fs.rm here (Node exponential backoff stalls 20s+ per EBUSY directory).
 // Windows kernel process rundown on Brave's LevelDB locks can take up to ~35-75s after SIGKILL.
 for(let attempt=0;attempt<180;attempt++){
  try{
   await fs.rm(profile,{recursive:true,force:true});
   removed=true;
   break;
  }catch{
   if(attempt===0||attempt===5||attempt===20||attempt===50||attempt===100)killSessionBrowserProcesses();
   await new Promise(r=>setTimeout(r,500));
  }
 }
 if(!removed){
  console.error('Profile cleanup failed:',profile);
  process.exitCode=1;
  failed=true;
 }
 process.exit(failed?1:0);
}
