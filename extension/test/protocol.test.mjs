import {test} from 'node:test';import assert from 'node:assert/strict';import {build} from 'esbuild';
const output=await build({entryPoints:['src/protocol.ts'],bundle:true,write:false,format:'esm',platform:'node'});
const {validResponse,allowedChoice,validCapture}=await import(`data:text/javascript;base64,${Buffer.from(output.outputFiles[0].text).toString('base64')}`);
test('response must correlate both request and capture operation',()=>{const r={protocolVersion:1,requestId:'a',operationId:'b',status:'confirmed'};assert.equal(validResponse(r,'a','b'),true);assert.equal(validResponse(r,'other','b'),false);assert.equal(validResponse(r,'a','other'),false);assert.equal(validResponse({...r,destinations:[{id:'x',label:5}]},'a','b'),false);});
test('chooser accepts only exact configured identifiers',()=>{assert.equal(allowedChoice([{id:'notes',label:'Notes'}],'notes'),true);for(const id of ['C:\\notes','Notes','../notes',null])assert.equal(allowedChoice([{id:'notes',label:'Notes'}],id),false);});
test('response rejects unknown fields, oversized labels and duplicate destinations',()=>{const r={protocolVersion:1,requestId:'a',operationId:'b',status:'confirmed'};assert.equal(validResponse({...r,body:'private'},'a','b'),false);assert.equal(validResponse({...r,destinationLabel:'x'.repeat(201)},'a','b'),false);assert.equal(validResponse({...r,destinations:[{id:'a',label:'A'},{id:'a',label:'B'}]},'a','b'),false);assert.equal(validResponse({...r,errorCode:'contains raw data'},'a','b'),false);assert.equal(validResponse({...r,errorCode:'SETUP_REQUIRED'},'a','b'),false);assert.equal(validResponse({protocolVersion:1,requestId:'a',status:'ready',operationId:{private:'data'}},'a'),false);});
test('capture rejects empty, unsafe schemes, and oversized multibyte text',()=>{const c={operationId:'11111111-1111-4111-8111-111111111111',text:'hello',pageUrl:'https://example.com',frameUrl:null,title:'Example',capturedAt:'2026-09-08T08:00:00.000Z'};assert.equal(validCapture(c),true);assert.equal(validCapture({...c,text:'  '}),false);assert.equal(validCapture({...c,pageUrl:'file:///secret'}),false);assert.equal(validCapture({...c,text:'€'.repeat(170000)}),false);});

test('capture validates host limits and retains opaque frame provenance',()=>{
 const c={operationId:'11111111-1111-4111-8111-111111111111',text:'hello',pageUrl:'https://example.com',frameUrl:null,title:'Example',capturedAt:'2026-09-08T08:00:00.000Z'};
 for(const patch of [{text:'a'.repeat(100001)},{text:'€'.repeat(90000)},{title:'a'.repeat(2049)},{title:null},{operationId:'00000000-0000-0000-0000-000000000000'},{capturedAt:'invalid'},{pageUrl:'https://user:pass@example.com'},{pageUrl:'https://example.com/\npath'},{text:'a\0b'}])assert.equal(validCapture({...c,...patch}),false,JSON.stringify(Object.keys(patch)));
 assert.equal(validCapture({...c,text:'a'.repeat(100000)}),true);
 assert.equal(validCapture({...c,frameUrl:'about:blank'}),true);
 assert.equal(validCapture({...c,frameUrl:'about:\nblank'}),false);
});
