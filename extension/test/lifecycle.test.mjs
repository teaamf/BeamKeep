import {test} from 'node:test';
import assert from 'node:assert/strict';
import vm from 'node:vm';
import {randomUUID} from 'node:crypto';
import {build} from 'esbuild';
const bundle=await build({entryPoints:['src/background.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
function harness(shared={data:{},now:Date.now(),failStorage:false}){
 const event=()=>({listeners:[],addListener(fn){this.listeners.push(fn)},emit(...args){return this.listeners.map(fn=>fn(...args))}});
 const timers=new Map();let serial=0;const ports=[];let popupCount=0;
 class Clock extends Date {static now(){return shared.now}}
 const copy=v=>JSON.parse(JSON.stringify(v));
 const session={async setAccessLevel(){},async get(){if(shared.failStorage)throw Error();return copy(shared.data)},
  async set(data){if(shared.failStorage)throw Error();Object.assign(shared.data,copy(data))}};
 const chrome={
  runtime:{id:'test',getURL:p=>`chrome-extension://test/${p}`,onInstalled:event(),onMessage:event(),
   connectNative(){const port={onDisconnect:event(),onMessage:event(),sent:[],postMessage(m){this.sent.push(m)},disconnect(){this.onDisconnect.emit()}};ports.push(port);return port}},
  storage:{session},alarms:{onAlarm:event(),async create(){},async clear(){}},
  contextMenus:{onClicked:event()},commands:{onCommand:event()},
  action:{setBadgeText:async()=>{},setTitle:async()=>{},openPopup:async()=>{popupCount++}},tabs:{query:async()=>[]}
 };
 vm.runInNewContext(bundle.outputFiles[0].text,{chrome,crypto:{randomUUID},TextEncoder,URL,Date:Clock,
  setTimeout(fn,ms){timers.set(++serial,{fn,at:shared.now+ms});return serial},clearTimeout(id){timers.delete(id)}});
 const flush=async()=>{for(let i=0;i<60;i++)await Promise.resolve()};
 const message=(msg,sender={id:'test',url:chrome.runtime.getURL('popup.html')})=>new Promise(resolve=>{
  const results=chrome.runtime.onMessage.emit(msg,sender,resolve);
  if(!results.includes(true))resolve(undefined);
 });
 return {chrome,ports,message,flush,shared,get popupCount(){return popupCount},
  async capture(){chrome.contextMenus.onClicked.emit({menuItemId:'capture',selectionText:'private selection',pageUrl:'https://example.com'},{title:'Example'});await flush()},
  respond(status,extra={}){const p=ports.at(-1),r=p.sent[0];p.onMessage.emit({protocolVersion:1,requestId:r.requestId,operationId:r.capture?.operationId??r.operationId,status,...extra})},
  restart(){timers.clear();return harness(shared)},
  async advance(ms){shared.now+=ms;for(const [id,t] of [...timers])if(t.at<=shared.now){timers.delete(id);t.fn()}await flush()},
  async alarm(){chrome.alarms.onAlarm.emit({name:'beamkeep-choice-expiry'});await flush()}
 };
}
const status=async h=>(await h.message({type:'state'})).status;
async function chooser(h){await h.capture();h.respond('needsDestination',{destinations:[{id:'inbox',label:'Inbox'}]});await h.flush()}

test('lost native connection reports unknown and never retries',async()=>{
 const h=harness();await h.capture();h.ports[0].onDisconnect.emit();await h.flush();
 assert.equal(await status(h),'unknown');await h.advance(300000);assert.equal(h.ports.length,1);assert.equal(h.ports[0].sent.length,1);
});
test('native timeout reports unknown and ignores a late receipt',async()=>{
 const h=harness();await h.capture();await h.advance(20000);h.respond('confirmed');await h.flush();
 assert.equal(await status(h),'unknown');assert.equal(h.ports.length,1);
});
test('chooser expiry prevents later delivery without user recapture',async()=>{
 const h=harness();await chooser(h);assert.equal(await status(h),'needsDestination');await h.advance(120000);
 await h.message({type:'choose',id:'inbox'});assert.equal(h.ports.length,1);assert.equal(await status(h),'rejected');
 assert.equal(h.shared.data.captureSession.pending,null);
});
test('choice preserves operation identity and rejects untrusted popup sender',async()=>{
 const h=harness();await chooser(h);await h.message({type:'choose',id:'inbox'},{id:'test',url:'https://example.com'});
 assert.equal(h.ports.length,1);const choice=h.message({type:'choose',id:'inbox'});await h.flush();assert.equal(h.ports.length,2);
 assert.equal(h.ports[0].sent[0].capture.operationId,h.ports[1].sent[0].capture.operationId);
 assert.equal(h.ports[1].sent[0].destinationId,'inbox');h.respond('confirmed');await choice;assert.equal(await status(h),'confirmed');
});
test('cancelled chooser cannot deliver retained selection, even after restart',async()=>{
 const h=harness();await chooser(h);await h.message({type:'cancel'});await h.message({type:'choose',id:'inbox'});
 assert.equal(h.ports.length,1);assert.equal(await status(h),'ready');assert.equal(h.shared.data.captureSession.pending,null);
 const restarted=h.restart();await restarted.message({type:'choose',id:'inbox'});assert.equal(restarted.ports.length,0);
});
test('successful capture keeps research focus and clears all session text',async()=>{
 const h=harness();await h.capture();assert.equal(JSON.stringify(h.shared.data).includes('private selection'),false);
 h.respond('confirmed',{destinationLabel:'Inbox'});await h.flush();assert.equal(await status(h),'confirmed');
 assert.equal(h.popupCount,0);assert.equal(JSON.stringify(h.shared.data).includes('private selection'),false);
});
test('empty destination list gives actionable setup feedback',async()=>{
 const h=harness();await h.capture();h.respond('needsDestination',{destinations:[]});await h.flush();
 const state=await h.message({type:'state'});assert.equal(state.status,'rejected');assert.match(state.message,/add a destination/);assert.equal(h.ports.length,1);
});
test('worker restart restores chooser without delivery and keeps original deadline',async()=>{
 const h=harness();await chooser(h);const operation=h.ports[0].sent[0].capture.operationId;
 await h.advance(45000);const restarted=h.restart();assert.equal(await status(restarted),'needsDestination');assert.equal(restarted.ports.length,0);
 const choice=restarted.message({type:'choose',id:'inbox'});await restarted.flush();assert.equal(restarted.ports[0].sent[0].capture.operationId,operation);
 restarted.respond('confirmed');await choice;assert.equal(restarted.shared.data.captureSession.pending,null);
});
test('expired chooser is cleared on wake even if its worker timer never ran',async()=>{
 const h=harness();await chooser(h);const restarted=h.restart();h.shared.now+=120000;await restarted.alarm();
 assert.equal(await status(restarted),'rejected');await restarted.message({type:'choose',id:'inbox'});
 assert.equal(restarted.ports.length,0);assert.equal(restarted.shared.data.captureSession.pending,null);
});
test('worker restart during a save reports unknown and never sends again',async()=>{
 const h=harness();await h.capture();const restarted=h.restart();assert.equal(await status(restarted),'unknown');
 assert.equal(restarted.ports.length,0);await restarted.message({type:'choose',id:'inbox'});assert.equal(restarted.ports.length,0);
});
test('session-storage failure refuses delivery instead of losing recovery state',async()=>{
 const h=harness();await h.flush();h.shared.failStorage=true;await h.capture();
 assert.equal(h.ports.length,0);assert.equal(await status(h),'unknown');
});
test('duplicate destination clicks issue exactly one delivery',async()=>{
 const h=harness();await chooser(h);const first=h.message({type:'choose',id:'inbox'}),second=h.message({type:'choose',id:'inbox'});
 await h.flush();assert.equal(h.ports.length,2);h.respond('confirmed');await Promise.all([first,second]);assert.equal(h.ports.length,2);
});
test('new browser session starts with no retained chooser and resets feedback',async()=>{
 const h=harness();await chooser(h);const fresh=harness();assert.equal(await status(fresh),'ready');assert.equal(fresh.ports.length,0);
});
test('malformed session chooser is discarded rather than delivered',async()=>{
 const h=harness({now:Date.now(),failStorage:false,data:{captureSession:{state:{status:'needsDestination',message:'Choose',destinations:[{id:'inbox',label:'Inbox'}]},pending:{text:'malformed'},pendingUntil:Date.now()+60000}}});
 assert.equal(await status(h),'rejected');assert.equal(h.shared.data.captureSession.pending,null);assert.equal(h.ports.length,0);
});
test('connection check has a busy state and blocks a concurrent capture',async()=>{
 const h=harness();const check=h.message({type:'handshake'});await h.flush();assert.equal(await status(h),'checking');
 await h.capture();assert.equal(h.ports.length,1);h.respond('ready');await check;assert.equal(await status(h),'ready');
});

test('an uncertain result cannot be hidden by setup guidance or a stale cancel',async()=>{
 const h=harness();await h.capture();h.respond('unknown',{errorCode:'SETUP_REQUIRED'});await h.flush();
 assert.equal(await status(h),'unknown');await h.message({type:'cancel'});assert.equal(await status(h),'unknown');
 assert.doesNotMatch((await h.message({type:'state'})).message,/Nothing was saved/);
});
test('known pre-write rejections get specific guidance, and the same codes stay uncertain when unknown',async()=>{
 for(const [code,pattern] of [['JOURNAL_BUSY',/Another save is still being recorded/],['DISK_FULL',/drive is full/],['PERMISSION_DENIED',/denied access/]]){
  const h=harness();await h.capture();h.respond('rejected',{errorCode:code});await h.flush();
  const rejected=await h.message({type:'state'});
  assert.equal(rejected.status,'rejected',code);assert.match(rejected.message,pattern,code);assert.match(rejected.message,/Nothing was saved/,code);
  const u=harness();await u.capture();u.respond('unknown',{errorCode:code});await u.flush();
  const unknown=await u.message({type:'state'});
  assert.equal(unknown.status,'unknown',code);assert.doesNotMatch(unknown.message,/Nothing was saved/,code);
  assert.equal(h.ports.length+u.ports.length,2,code);
 }
});
test('shortcut captures the document snapshot returned by injection after navigation',async()=>{
 const h=harness();h.chrome.tabs.query=async()=>[{id:1,url:'https://example.com/old',title:'Old'}];
 h.chrome.scripting={executeScript:async()=>[{frameId:0,result:{text:'New passage',url:'https://example.com/new',title:'New'}}]};
 h.chrome.commands.onCommand.emit('capture-selection');await h.flush();
 assert.equal(h.ports[0].sent[0].capture.pageUrl,'https://example.com/new');
 assert.equal(h.ports[0].sent[0].capture.frameUrl,null);
 assert.equal(h.ports[0].sent[0].capture.title,'New');
});
test('another chooser response never extends the original selection deadline',async()=>{
 const h=harness();await chooser(h);const deadline=h.shared.data.captureSession.pendingUntil;await h.advance(45000);
 const choice=h.message({type:'choose',id:'inbox'});await h.flush();h.respond('needsDestination',{destinations:[{id:'inbox',label:'Inbox'}]});await choice;
 assert.equal(h.shared.data.captureSession.pendingUntil,deadline);await h.advance(75000);assert.equal(await status(h),'rejected');
});
test('lost reply can be queried by operation ID without retaining or replaying content',async()=>{
 const h=harness();await h.capture();const operation=h.ports[0].sent[0].capture.operationId;h.ports[0].onDisconnect.emit();await h.flush();
 const check=h.message({type:'status'});await h.flush();await h.capture();const second=h.message({type:'status'});await h.flush();
 assert.equal(h.ports.length,2);assert.deepEqual(Object.keys(h.ports[1].sent[0]).sort(),['operation','operationId','protocolVersion','requestId']);
 assert.equal(h.ports[1].sent[0].operationId,operation);assert.equal(JSON.stringify(h.shared.data).includes('private selection'),false);
 h.respond('confirmed',{evidenceScope:'localFilesystem'});await Promise.all([check,second]);assert.equal(await status(h),'confirmed');
 assert.match((await h.message({type:'state'})).message,/original write/);
});
test('rejected status query does not prove the earlier delivery was rejected',async()=>{
 const h=harness();await h.capture();h.ports[0].onDisconnect.emit();await h.flush();
 const check=h.message({type:'status'});await h.flush();h.respond('rejected',{errorCode:'UNSUPPORTED_PROTOCOL'});await check;
 assert.equal(await status(h),'unknown');assert.doesNotMatch((await h.message({type:'state'})).message,/rejected before writing/);
});
test('worker restart during receipt lookup preserves uncertainty and never sends content',async()=>{
 const h=harness();await h.capture();h.ports[0].onDisconnect.emit();await h.flush();void h.message({type:'status'});await h.flush();
 const restarted=h.restart();assert.equal(await status(restarted),'unknown');assert.match((await restarted.message({type:'state'})).message,/last-save check/);
 assert.equal(restarted.ports.length,0);assert.equal(JSON.stringify(restarted.shared.data).includes('private selection'),false);
});
test('unvalidated persisted metadata is discarded with uncertainty feedback',async()=>{
 const h=harness({now:Date.now(),failStorage:false,data:{captureSession:{state:{status:'saving',message:'Saving',destinations:[],lastOperationId:{secret:'body'},body:'unexpected'},pending:null,pendingUntil:0}}});
 assert.equal(await status(h),'unknown');assert.equal(JSON.stringify(await h.message({type:'state'})).includes('secret'),false);
 assert.equal(JSON.stringify(h.shared.data).includes('unexpected'),false);assert.equal(h.ports.length,0);
});
test('receipt timeout ignores late success and never replays the passage',async()=>{
 const h=harness();await h.capture();h.ports[0].onDisconnect.emit();await h.flush();const check=h.message({type:'status'});await h.flush();
 await h.advance(20000);h.respond('confirmed');await check;assert.equal(await status(h),'unknown');
 assert.equal(h.ports.length,2);assert.equal(h.ports.filter(p=>p.sent[0].operation==='capture').length,1);
});
