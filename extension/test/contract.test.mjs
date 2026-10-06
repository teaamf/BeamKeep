import {test} from 'node:test';import assert from 'node:assert/strict';import {build} from 'esbuild';import {readFile} from 'node:fs/promises';
// Cross-language native protocol contract. tests/BeamKeep.Windows.Tests/Contract.cs
// checks the host against the same corpus.
const output=await build({entryPoints:['src/protocol.ts'],bundle:true,write:false,format:'esm',platform:'node'});
const {validResponse,validCapture,STATUSES}=await import(`data:text/javascript;base64,${Buffer.from(output.outputFiles[0].text).toString('base64')}`);
const corpus=new URL('../../contracts/native-protocol-v1/',import.meta.url);
const limits=JSON.parse(await readFile(new URL('limits.json',corpus),'utf8'));
const responses=JSON.parse(await readFile(new URL('responses.json',corpus),'utf8'));
const OP='22222222-2222-4222-8222-222222222222';
const bind=value=>JSON.parse(JSON.stringify(value).replaceAll('"{requestId}"','"contract-request"').replaceAll('"{operationId}"',`"${OP}"`));
const accepts=c=>validResponse(bind(c.response),'contract-request',c.expectOperationId?OP:undefined);

test('extension statuses match the shared protocol contract',()=>{assert.deepEqual([...STATUSES],limits.statuses);});
test('every golden host response is accepted by the extension validator',()=>{for(const c of responses.valid)assert.equal(accepts(c),true,c.name);});
test('every invalid contract response is rejected by the extension validator',()=>{for(const c of responses.invalid)assert.equal(accepts(c),false,c.name);});
test('extension capture limits hold at each contract boundary',()=>{
 const c={operationId:OP,text:'a',pageUrl:'https://example.com/',frameUrl:null,title:'Title',capturedAt:'2026-10-06T12:00:00.000Z'};
 const url='https://example.com/'+'a'.repeat(limits.maxUrlChars-'https://example.com/'.length);
 const euros=Math.floor(limits.maxSelectionUtf8Bytes/3),bytes='€'.repeat(euros)+'a'.repeat(limits.maxSelectionUtf8Bytes-euros*3);
 for(const [name,atLimit,overLimit] of [
  ['text',{text:'a'.repeat(limits.maxCaptureTextChars)},{text:'a'.repeat(limits.maxCaptureTextChars+1)}],
  ['utf8',{text:bytes},{text:bytes+'a'}],
  ['title',{title:'a'.repeat(limits.maxTitleChars)},{title:'a'.repeat(limits.maxTitleChars+1)}],
  ['page',{pageUrl:url},{pageUrl:url+'a'}],
  ['frame',{frameUrl:url},{frameUrl:url+'a'}]]){
  assert.equal(validCapture({...c,...atLimit}),true,name+' at limit');
  assert.equal(validCapture({...c,...overLimit}),false,name+' over limit');
 }
});
test('extension response limits hold at each contract boundary',()=>{
 const ready={protocolVersion:1,requestId:'r',status:'ready'},done={protocolVersion:1,requestId:'r',status:'confirmed',operationId:OP};
 const list=n=>Array.from({length:n},(_,i)=>({id:'d'+i,label:'Place'}));
 for(const [name,atLimit,overLimit,operation] of [
  ['destinations',{...ready,destinations:list(limits.maxDestinations)},{...ready,destinations:list(limits.maxDestinations+1)}],
  ['destination id',{...ready,destinations:[{id:'a'.repeat(limits.maxDestinationIdChars),label:'Place'}]},{...ready,destinations:[{id:'a'.repeat(limits.maxDestinationIdChars+1),label:'Place'}]}],
  ['label',{...done,destinationLabel:'a'.repeat(limits.maxDestinationLabelChars)},{...done,destinationLabel:'a'.repeat(limits.maxDestinationLabelChars+1)},OP],
  ['error code',{...done,status:'rejected',errorCode:'A'.repeat(limits.maxErrorCodeChars)},{...done,status:'rejected',errorCode:'A'.repeat(limits.maxErrorCodeChars+1)},OP]]){
  assert.equal(validResponse(atLimit,'r',operation),true,name+' at limit');
  assert.equal(validResponse(overLimit,'r',operation),false,name+' over limit');
 }
});
