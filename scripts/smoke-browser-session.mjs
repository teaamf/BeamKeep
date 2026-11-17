import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
import fs from 'node:fs/promises';
import assert from 'node:assert/strict';

const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const require=createRequire(import.meta.url);
console.log('Loading browser test runtime');
const {chromium}=require(process.env.BEAMKEEP_PLAYWRIGHT_MODULE || 'playwright');
const executablePath=process.env.BEAMKEEP_TEST_CHROME;
if(!executablePath)throw Error('Set BEAMKEEP_TEST_CHROME to an installed Chrome for Testing executable.');
const profile=await fs.mkdtemp(path.join(root,'.cache','browser-session-'));
console.log('Starting isolated Chrome session');
// The popup keeps the full message in #status inside a collapsed Details element, so the
// probes read it once attached rather than visible; the chooser's discard button is Cancel.
const extension=path.join(root,'extension','dist');
const id=(await fs.readFile(path.join(root,'extension','DEV_EXTENSION_ID.txt'),'utf8')).trim();
const context=await chromium.launchPersistentContext(profile,{
 executablePath,headless:true,chromiumSandbox:true,timeout:30000,
 args:[`--load-extension=${extension}`,`--disable-extensions-except=${extension}`]
});
try{
 const page=await context.newPage();
 const url=`chrome-extension://${id}/popup.html`;
 await page.goto(url);
 await page.locator('#status').filter({hasText:'Select text'}).waitFor({state:'attached'});
 const cdp=await context.newCDPSession(page);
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
 console.log('PASS real Chrome worker stop preserves chooser and operation ID');
 await page.getByRole('button',{name:'Cancel'}).click();
 await page.locator('#status').filter({hasText:'discarded'}).waitFor({state:'attached'});
 assert.equal(await page.evaluate(()=>chrome.storage.session.get('captureSession').then(x=>x.captureSession.pending)),null);
 await wake();
 assert.equal(await page.getByRole('button',{name:'Probe',exact:true}).count(),0);
 console.log('PASS real Chrome cancellation removes session capture across worker restart');
 await seed({state:{status:'saving',message:'Saving',destinations:[]},pending:null,pendingUntil:0});
 await wake();
 await page.locator('#status').filter({hasText:'interrupted'}).waitFor({state:'attached'});
 console.log('PASS real Chrome interrupted delivery restores UNKNOWN without native resend');
 await seed({state,pending:capture,pendingUntil:Date.now()-1});
 await wake();
 await page.locator('#status').filter({hasText:'expired'}).waitFor({state:'attached'});
 assert.equal(await page.evaluate(()=>chrome.storage.session.get('captureSession').then(x=>x.captureSession.pending)),null);
 console.log('PASS real Chrome wake discards an expired chooser');
 await seed({state,pending:capture,pendingUntil:Date.now()+600});
 await wake();
 await page.locator('#status').filter({hasText:'expired'}).waitFor({state:'attached'});
 assert.equal(await page.getByRole('button',{name:'Probe',exact:true}).count(),0);
 console.log('PASS real Chrome open popup updates expiry and removes stale choices');
 console.log('Synthetic session-state probes only: native note delivery and Edge are outside this test.');
}finally{await context.close();}
