import {test} from 'node:test';import assert from 'node:assert/strict';import {build} from 'esbuild';
// Pure core of the worker (redesign Phase 6): response -> shown outcome, and restored-state validation.
const load=async entry=>{const out=await build({entryPoints:[entry],bundle:true,write:false,format:'esm',platform:'node'});
 return import(`data:text/javascript;base64,${Buffer.from(out.outputFiles[0].text).toString('base64')}`);};
const {captureOutcome,statusOutcome}=await load('src/outcomes.ts');
const {validSavedState,validOperationId}=await load('src/session.ts');
const r=(status,extra={})=>({protocolVersion:1,requestId:'q',status,...extra});

test('only a confirmed capture response is shown as saved; uncertain responses are unknown, never saved',()=>{
 assert.equal(captureOutcome(r('confirmed',{destinationLabel:'Research'})).status,'confirmed');
 assert.match(captureOutcome(r('confirmed',{destinationLabel:'Research'})).message,/to Research/);
 for(const s of ['unknown','ready'])assert.equal(captureOutcome(r(s)).status,'unknown');
 assert.equal(captureOutcome(r('partial')).status,'partial');
 for(const o of [r('unknown'),r('ready'),r('partial')])assert.match(captureOutcome(o).message,/Inspect the destination/);
 assert.equal(captureOutcome(r('rejected',{errorCode:'JOURNAL_FULL'})).status,'rejected');
 assert.match(captureOutcome(r('rejected',{errorCode:'NOT_A_LISTED_CODE'})).message,/Capture was not saved/);
});
test('setup guidance applies to a missing destination and to SETUP_REQUIRED only',()=>{
 for(const o of [r('needsDestination',{destinations:[]}),r('rejected',{errorCode:'SETUP_REQUIRED'})])
  assert.match(captureOutcome(o).message,/add a destination/);
 assert.doesNotMatch(captureOutcome(r('rejected',{errorCode:'DESTINATION_BUSY'})).message,/add a destination/);
});
test('a receipt lookup proves the earlier write only with local-filesystem evidence',()=>{
 assert.equal(statusOutcome(r('confirmed',{evidenceScope:'localFilesystem'})).status,'confirmed');
 assert.equal(statusOutcome(r('rejected',{evidenceScope:'localFilesystem'})).status,'rejected');
 // Without evidence, neither a confirmation nor a protocol-level rejection describes the write.
 assert.equal(statusOutcome(r('confirmed')).status,'unknown');
 assert.equal(statusOutcome(r('rejected',{errorCode:'INVALID_MESSAGE'})).status,'unknown');
 assert.equal(statusOutcome(r('partial')).status,'partial');
 for(const s of ['unknown','ready','needsDestination'])assert.equal(statusOutcome(r(s)).status,'unknown');
});
test('restored session state is accepted only in its exact validated shape',()=>{
 const ok={status:'needsDestination',message:'Choose',destinations:[{id:'a',label:'A'}],lastOperationId:'11111111-1111-4111-8111-111111111111',checkKind:'status'};
 assert.equal(validSavedState(ok),true);
 for(const bad of [null,undefined,{},{...ok,status:'done'},{...ok,extra:1},{...ok,lastOperationId:'x'},{...ok,checkKind:'other'},
  {...ok,message:'m'.repeat(1001)},{...ok,destinations:'a'},{...ok,destinations:[{id:'a',label:'A'},{id:'a',label:'B'}]}])
  assert.equal(validSavedState(bad),false);
 assert.equal(validOperationId('00000000-0000-0000-0000-000000000000'),false);
});
test('every outcome keeps its exact wording, and the guidance table is frozen',async()=>{
 const {guidance}=await load('src/guidance.ts');
 assert.ok(Object.isFrozen(guidance));
 const cases=[
  [captureOutcome(r('confirmed')),'confirmed','Saved locally. Cloud sync is separate.'],
  [captureOutcome(r('confirmed',{destinationLabel:'Research'})),'confirmed','Saved locally to Research. Cloud sync is separate.'],
  [captureOutcome(r('partial')),'partial','Only part of the save completed. Inspect the destination before capturing again.'],
  [captureOutcome(r('unknown')),'unknown','Save outcome unknown. Inspect the destination before capturing again; BeamKeep will not retry.'],
  [captureOutcome(r('ready')),'unknown','Save outcome unknown. Inspect the destination before capturing again; BeamKeep will not retry.'],
  [captureOutcome(r('rejected',{errorCode:'SETUP_REQUIRED'})),'rejected','Open BeamKeep for Windows and add a destination, then select the text again. Nothing was saved.'],
  [captureOutcome(r('rejected',{errorCode:'JOURNAL_FULL'})),'rejected','The local recovery journal is full. Open BeamKeep help before capturing again. Nothing was saved.'],
  [captureOutcome(r('rejected')),'rejected','Capture was not saved. Check the companion app and destination configuration.'],
  [statusOutcome(r('confirmed',{evidenceScope:'localFilesystem'})),'confirmed','The last save was verified locally. This receipt describes the original write; later edits and cloud sync are separate.'],
  [statusOutcome(r('rejected',{evidenceScope:'localFilesystem'})),'rejected','The last save was rejected before writing. Select the text again after fixing the destination.'],
  [statusOutcome(r('partial')),'partial','The last save was only partly completed. Inspect the destination before capturing again.'],
  [statusOutcome(r('unknown')),'unknown','The last save could not be confirmed. Inspect the destination before capturing again; BeamKeep will not retry.'],
 ];
 for(const [actual,status,message] of cases)assert.deepEqual(actual,{status,message});
});
