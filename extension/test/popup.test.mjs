import {test} from 'node:test';
import assert from 'node:assert/strict';
import vm from 'node:vm';
import {build} from 'esbuild';
function controls(overrides={}) {
 return Object.fromEntries(['status','choices','cancel','check','recover','result-title','next','result-symbol','result','details','shortcut','shortcut-keys','shortcut-unassigned'].map(id=>[id,{disabled:false,hidden:false,open:false,textContent:'',dataset:{},setAttribute(name,value){this[name]=value},replaceChildren(){},append(){},...overrides}]));
}

test('popup reports the active capture shortcut or its unassigned state',async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 for(const binding of ['Ctrl+Shift+Y','Alt+Shift+U','',null]){
  const elements=controls();
  elements.shortcut.hidden=true;
  vm.runInNewContext(bundle.outputFiles[0].text,{
   document:{querySelector:s=>elements[s.slice(1)],querySelectorAll:()=>[]},
   chrome:{
    runtime:{async sendMessage(){return {status:'ready',message:'Open a page',destinations:[]}}},
    commands:{async getAll(){
     if(binding===null)throw Error('Unavailable');
     return [{name:'other',shortcut:'Alt+Z'},{name:'capture-selection',shortcut:binding}];
    }}
   }
  });
  for(let i=0;i<5;i++)await Promise.resolve();
  assert.equal(elements.shortcut.hidden,binding===null);
  if(binding!==null){
   assert.equal(elements['shortcut-keys'].textContent,binding);
   assert.equal(elements['shortcut-keys'].hidden,!binding);
   assert.equal(elements['shortcut-unassigned'].hidden,!!binding);
  }
 }
});
test('popup follows an in-flight save with status-only requests',async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 const elements=controls();
 const messages=[],timers=[];let calls=0;
 vm.runInNewContext(bundle.outputFiles[0].text,{
  document:{querySelector:s=>elements[s.slice(1)],querySelectorAll:()=>[elements.cancel,elements.check],createElement:()=>({})},
  chrome:{runtime:{async sendMessage(message){messages.push(message);return ++calls===1?{status:'saving',message:'Saving',destinations:[]}:{status:'confirmed',message:'Saved locally',destinations:[]}}}},
  setTimeout:fn=>{timers.push(fn);return timers.length},clearTimeout:()=>{}
 });
 for(let i=0;i<5;i++)await Promise.resolve();
 assert.equal(elements.check.disabled,true);assert.equal(timers.length,1);
 timers.shift()();for(let i=0;i<5;i++)await Promise.resolve();
 assert.equal(elements.status.textContent,'Saved locally');assert.equal(elements.check.disabled,false);assert.equal(timers.length,0);
 assert.deepEqual(messages.map(m=>m.type),['state','state']);
});

test('open chooser follows expiry without replacing focused destination buttons',async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 let replacements=0;
 const buttons=[];
 const elements=controls({replaceChildren(){replacements++;buttons.length=0},append(button){buttons.push(button)}});
 const messages=[],timers=[];let calls=0;
 vm.runInNewContext(bundle.outputFiles[0].text,{
  document:{querySelector:s=>s==='details'?elements.details:elements[s.slice(1)],querySelectorAll:()=>[elements.cancel,elements.check,...buttons],createElement:()=>({disabled:false})},
  chrome:{runtime:{async sendMessage(message){messages.push(message);return ++calls<3?{status:'needsDestination',message:'Choose a configured destination within two minutes.',destinations:[{id:'inbox',label:'Inbox'}]}:{status:'rejected',message:'Expired',destinations:[]}}}},
  setTimeout:fn=>{timers.push(fn);return timers.length},clearTimeout:()=>{}
 });
 const flush=async()=>{for(let i=0;i<8;i++)await Promise.resolve()};await flush();
 assert.equal(elements.cancel.hidden,false);const originalButton=buttons[0];assert.equal(timers.length,1);
 assert.equal(elements.next.hidden,false);
 assert.match(elements.next.textContent,/within two minutes/);
 assert.equal(elements.details.open,false);
 elements.details.open=true;
 timers.shift()();await flush();assert.equal(buttons[0],originalButton);assert.equal(replacements,1);
 assert.equal(elements.details.open,true);
 timers.shift()();await flush();assert.equal(elements.status.textContent,'Expired');assert.equal(buttons.length,0);
 assert.equal(elements.cancel.hidden,true);assert.equal(timers.length,0);assert.deepEqual(messages.map(m=>m.type),['state','state','state']);
});

test('connection check disables controls and follows status without sending again',async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 const elements=controls();
 const messages=[],timers=[];let calls=0;
 vm.runInNewContext(bundle.outputFiles[0].text,{
  document:{querySelector:s=>elements[s.slice(1)],querySelectorAll:()=>[elements.cancel,elements.check],createElement:()=>({})},
  chrome:{runtime:{async sendMessage(message){messages.push(message);return ++calls===1?{status:'checking',message:'Checking',destinations:[]}:{status:'ready',message:'Connected',destinations:[]}}}},
  setTimeout:fn=>{timers.push(fn);return timers.length},clearTimeout:()=>{}
 });
 for(let i=0;i<8;i++)await Promise.resolve();assert.equal(elements.check.disabled,true);
 timers.shift()();for(let i=0;i<8;i++)await Promise.resolve();assert.equal(elements.check.disabled,false);
 assert.equal(elements.status.textContent,'Connected');assert.deepEqual(messages.map(m=>m.type),['state','state']);
});

for(const uncertain of ['unknown','partial'])test(`${uncertain} has immediate inspection guidance and recovery queries never resend`,async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 const elements=controls(),messages=[];
 const guidance='Inspect the note before capturing again; BeamKeep will not retry.';
 vm.runInNewContext(bundle.outputFiles[0].text,{
  document:{querySelector:s=>elements[s.slice(1)],querySelectorAll:()=>[elements.cancel,elements.check,elements.recover],createElement:()=>({})},
  chrome:{runtime:{async sendMessage(message){messages.push(message);return {status:uncertain,message:guidance,destinations:[],lastOperationId:'12345678-1234-4234-8234-123456789abc'}}}},
  setTimeout:()=>{throw Error('Uncertain writes must not poll or retry')},clearTimeout:()=>{}
 });
 for(let i=0;i<8;i++)await Promise.resolve();
 assert.equal(elements.next.hidden,false);assert.match(elements.next.textContent,/Open the note before capturing again/);
 assert.equal(elements.status.textContent,guidance);assert.equal(elements.recover.hidden,false);assert.equal(elements.check.hidden,true);
 assert.notEqual(elements['result-symbol'].href,'#icon-check');
 elements.recover.onclick();for(let i=0;i<8;i++)await Promise.resolve();
 assert.equal(JSON.stringify(messages),'[{"type":"state"},{"type":"status"}]');
});

test('historic confirmation keeps its full caveat and visible local scope',async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 const elements=controls();
 const guidance='Original local receipt; later edits and sync are separate.';
 vm.runInNewContext(bundle.outputFiles[0].text,{
  document:{querySelector:s=>elements[s.slice(1)],querySelectorAll:()=>[],createElement:()=>({})},
  chrome:{runtime:{async sendMessage(){return {status:'confirmed',message:guidance,destinations:[],lastOperationId:'12345678-1234-4234-8234-123456789abc'}}}},setTimeout:()=>{},clearTimeout:()=>{}
 });
 for(let i=0;i<8;i++)await Promise.resolve();
 assert.equal(elements['result-title'].textContent,'Saved locally');assert.match(elements.next.textContent,/Sync not checked/);
 assert.equal(elements.status.textContent,guidance);assert.equal(elements['result-symbol'].href,'#icon-check');
});

test('popup transport loss never leaves a success symbol or offers capture',async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 const elements=controls();
 vm.runInNewContext(bundle.outputFiles[0].text,{
  document:{querySelector:s=>elements[s.slice(1)],querySelectorAll:()=>[elements.check,elements.recover],createElement:()=>({})},
  chrome:{runtime:{async sendMessage(){throw Error('disconnected')}}},setTimeout:()=>{},clearTimeout:()=>{}
 });
 for(let i=0;i<8;i++)await Promise.resolve();
 assert.equal(elements['result-title'].textContent,'Unavailable');assert.equal(elements['result-symbol'].href,'#icon-warning');
 assert.equal(elements.check.disabled,true);assert.equal(elements.recover.hidden,true);assert.equal(elements.next.hidden,false);
});

test('Connect remains visible on ready, confirmed, and rejected even after a capture, while hidden on uncertain or busy states',async()=>{
 const bundle=await build({entryPoints:['src/popup.ts'],bundle:true,write:false,format:'iife',platform:'browser'});
 const opId='12345678-1234-4234-8234-123456789abc';
 for(const [status,expectedHidden,withOp] of [
  ['ready',false,false],
  ['confirmed',false,true],
  ['rejected',false,true],
  ['unknown',true,true],
  ['partial',true,true],
  ['needsDestination',true,true],
  ['saving',true,true],
  ['checking',true,false]
 ]){
  const elements=controls();
  vm.runInNewContext(bundle.outputFiles[0].text,{
   document:{querySelector:s=>s==='details'?elements.details:elements[s.slice(1)],querySelectorAll:()=>[elements.cancel,elements.check,elements.recover],createElement:()=>({})},
   chrome:{runtime:{async sendMessage(){return {status,message:'State',destinations:status==='needsDestination'?[{id:'d',label:'D'}]:[],...(withOp?{lastOperationId:opId}:{})}}}},
   setTimeout:()=>1,clearTimeout:()=>{}
  });
  for(let i=0;i<8;i++)await Promise.resolve();
  assert.equal(elements.check.hidden,expectedHidden,`status=${status} withOp=${withOp}`);
  const expectedDetailsOpen=status==='rejected' || status==='unknown' || status==='partial';
  assert.equal(elements.details.open,expectedDetailsOpen,`details.open for ${status}`);
 }
});
