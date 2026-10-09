import {STATUSES,allowedChoice,validCapture,validResponse,type Capture,type Destination,type Response} from './protocol';

const HOST='com.beamkeep.host';
const SESSION_KEY='captureSession';
const EXPIRY_ALARM='beamkeep-choice-expiry';
const CHOICE_MS=120000;
interface State {status:string;message:string;destinations:Destination[];lastOperationId?:string;checkKind?:'handshake'|'status'}
let lastOperationId:string|undefined;
let checkKind:'handshake'|'status'|undefined;
const validOperationId=(id:unknown):id is string=>typeof id==='string' && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id) && id!=='00000000-0000-0000-0000-000000000000';
let pending:Capture|null=null;
let pendingUntil=0;
let pendingTimer:ReturnType<typeof setTimeout>|undefined;
let choices:Destination[]=[];
let busy=false;
let storageReady=true;
let persistence:Promise<void>=Promise.resolve();
let state:State={status:'ready',message:'Select text, then use the context menu or Ctrl+Shift+Y. Pending selections are cleared when the browser restarts.',destinations:[]};

function clearPending(){
 if(pendingTimer!==undefined)clearTimeout(pendingTimer);
 pendingTimer=undefined;pending=null;choices=[];pendingUntil=0;
 void chrome.alarms.clear(EXPIRY_ALARM).catch(()=>{});
}
function feedback(open=false){
 void chrome.action.setBadgeText({text:state.status==='confirmed'?'OK':state.status==='ready'?'':busy?'…':'!'}).catch(()=>{});
 void chrome.action.setTitle({title:`BeamKeep: ${state.message}`}).catch(()=>{});
 if(open && !['saving','checking','ready','confirmed'].includes(state.status))void chrome.action.openPopup().catch(()=>{});
}
function storageFailure(){
 storageReady=false;busy=false;clearPending();
 // Never claim a failed session transition cancelled or completed a delivery.
 if(state.status==='confirmed')state={...state,message:state.message+' Session recovery is unavailable; reload the extension before another capture.'};
 else state={status:'unknown',message:'Browser session recovery is unavailable. Inspect any previous save before capturing again, then reload the extension.',destinations:[]};
 feedback(true);
}
async function publish(status:string,message:string,destinations:Destination[]=[]){
 state={status,message,destinations,...(lastOperationId?{lastOperationId}:{}),...(status==='checking' && checkKind?{checkKind}:{})};
 try{
  // Session storage is browser memory only. Never use local/sync storage for capture text.
  const record={state,pending,pendingUntil};
  const write=persistence.then(()=>chrome.storage.session.set({[SESSION_KEY]:record}));
  persistence=write.catch(()=>{});
  await write;
 }catch{storageFailure();return;}
 feedback(true);
}
function armExpiry(){
 pendingTimer=setTimeout(()=>void expire(),Math.max(0,pendingUntil-Date.now()));
 // The alarm wakes a suspended worker to remove expired content. Delivery always
 // checks wall-clock expiry too, since browser alarms may run late.
 void chrome.alarms.create(EXPIRY_ALARM,{when:pendingUntil}).catch(()=>{});
}
async function expire(){
 if(pending && Date.now()>=pendingUntil){
  clearPending();
  await publish('rejected','The destination choice expired. Select the text again.');
 }
}
const initialized=(async()=>{
 try{
  await chrome.storage.session.setAccessLevel({accessLevel:'TRUSTED_CONTEXTS'});
  const saved=(await chrome.storage.session.get(SESSION_KEY))[SESSION_KEY];
  if(saved){
   const s=saved.state;
   const validState=s && [...STATUSES,'saving','checking'].includes(s.status) &&
    Object.keys(s).every(key=>['status','message','destinations','lastOperationId','checkKind'].includes(key)) &&
    (s.lastOperationId===undefined || validOperationId(s.lastOperationId)) &&
    (s.checkKind===undefined || s.checkKind==='handshake' || s.checkKind==='status') &&
    typeof s.message==='string' && s.message.length<=1000 && Array.isArray(s.destinations) &&
    validResponse({protocolVersion:1,requestId:'state',status:'ready',destinations:s.destinations},'state');
   if(validOperationId(s?.lastOperationId))lastOperationId=s.lastOperationId;
   if(!validState){clearPending();await publish('unknown','The previous capture state could not be restored. Inspect the destination before capturing again.');return;}
   state={status:s.status,message:s.message,destinations:s.destinations,...(lastOperationId?{lastOperationId}:{}),...(s.checkKind?{checkKind:s.checkKind}:{})};
   if(s.status==='saving'){
    clearPending();await publish('unknown','The capture was interrupted. Inspect the destination before capturing again; BeamKeep will not retry.');return;
   }
   if(s.status==='checking'){
    if(s.checkKind==='status'){
     clearPending();await publish('unknown','The last-save check was interrupted. Check last save again or inspect the destination; no passage was resent.');return;
    }
    clearPending();await publish('ready','The connection check was interrupted. Check the companion again.');return;
   }
   if(s.status==='needsDestination'){
    if(saved.pending && validCapture(saved.pending) && s.destinations.length>0 &&
      Number.isFinite(saved.pendingUntil) && saved.pendingUntil>Date.now() && saved.pendingUntil<=Date.now()+CHOICE_MS){
     pending=saved.pending;choices=s.destinations;pendingUntil=saved.pendingUntil;armExpiry();
    }else{
     clearPending();await publish('rejected','The destination choice expired or was unavailable. Select the text again.');return;
    }
   }else if(saved.pending){
    clearPending();await publish(s.status,s.message);return;
   }
  }
  feedback();
 }catch{storageFailure();}
})();
function request(operation:'handshake'|'capture'|'status',capture?:Capture,destinationId?:string,operationId?:string):Promise<Response>{
 const requestId=crypto.randomUUID();
 return new Promise(resolve=>{
  let port:chrome.runtime.Port|undefined;let done=false;
  const finish=(response:Response)=>{if(done)return;done=true;clearTimeout(timer);port?.disconnect();resolve(response);};
  const expectedOperation=capture?.operationId??operationId;
  const failure=()=>finish({protocolVersion:1,requestId,status:operation==='handshake'?'rejected':'unknown',errorCode:'CONNECTION_LOST',operationId:expectedOperation});
  const timer=setTimeout(failure,20000);
  try{
   port=chrome.runtime.connectNative(HOST);
   port.onDisconnect.addListener(()=>{void chrome.runtime.lastError;failure();});
   port.onMessage.addListener((r:unknown)=>{if(validResponse(r,requestId,expectedOperation))finish(r);else failure();});
   port.postMessage({protocolVersion:1,requestId,operation,...(capture?{capture}:{}),...(destinationId?{destinationId}:{}),...(operationId?{operationId}:{})});
  }catch{failure();}
 });
}
async function send(capture:Capture,destinationId?:string){
 const priorDeadline=pendingUntil;
 busy=true;clearPending();lastOperationId=capture.operationId;
 // Commit the in-flight marker and remove chooser text before native delivery.
 // A worker restarted here reports UNKNOWN and never replays this request.
 await publish('saving','Saving to your local destination…');
 if(!storageReady)return;
 const response=await request('capture',capture,destinationId);
 if(response.status==='needsDestination' && response.destinations?.length){
  pending=capture;choices=response.destinations;pendingUntil=priorDeadline || Date.now()+CHOICE_MS;
  if(pendingUntil<=Date.now()){clearPending();await publish('rejected','The destination choice expired. Select the text again.');busy=false;return;}
  await publish('needsDestination','Choose a configured destination within two minutes.',choices);
  if(storageReady)armExpiry();
 }else if(response.status==='needsDestination' || response.status==='rejected' && response.errorCode==='SETUP_REQUIRED'){
  await publish('rejected','Open BeamKeep for Windows and add a destination, then select the text again. Nothing was saved.');
 }else if(response.status==='confirmed'){
  await publish('confirmed',`Saved locally${response.destinationLabel?` to ${response.destinationLabel}`:''}. Cloud sync is separate.`);
 }else if(response.status==='partial'){
  await publish('partial','Only part of the save completed. Inspect the destination before capturing again.');
 }else if(response.status==='unknown' || response.status==='ready'){
  await publish('unknown','Save outcome unknown. Inspect the destination before capturing again; BeamKeep will not retry.');
 }else{
  const guidance:Record<string,string>={
   DESTINATION_BUSY:'The destination is busy. Wait for your note editor to finish saving, then capture again. Nothing was saved.',
   DESTINATION_UNAVAILABLE:'The destination is missing or unavailable. Check it in BeamKeep for Windows. Nothing was saved.',
   INVALID_NOTE_ENCODING:'The chosen note must be UTF-8 Markdown. Save a UTF-8 copy and choose it in BeamKeep for Windows. Nothing was saved.',
   NOTE_TOO_LARGE:'The chosen note has reached the 16 MiB limit. Choose a smaller note in BeamKeep for Windows. Nothing was saved.',
   DESTINATION_CHANGED:'The authorized folder has been replaced. Choose the intended destination again in BeamKeep for Windows. Nothing was saved.'
   ,JOURNAL_FULL:'The local recovery journal is full. Open BeamKeep help before capturing again. Nothing was saved.'
   ,JOURNAL_UNAVAILABLE:'Local recovery is unavailable. Repair BeamKeep before capturing again. Nothing was saved.'
   ,OPERATION_ID_REUSED:'This operation was already used with different content or a destination. Inspect your previous save.'
   ,JOURNAL_BUSY:'Another save is still being recorded. Wait a moment, then select the text again. Nothing was saved.'
   ,DISK_FULL:'The destination drive is full. Free some space, then select the text again. Nothing was saved.'
   ,PERMISSION_DENIED:'Windows denied access to the destination. Check its folder permissions in BeamKeep for Windows. Nothing was saved.'
  };
  await publish('rejected',guidance[response.errorCode??'']??'Capture was not saved. Check the companion app and destination configuration.');
 }
 busy=false;feedback();
}
async function available(){
 await initialized;
 await expire();
 if(!storageReady || busy || pending){feedback(true);return false;}
 return true;
}
async function capture(text:string,pageUrl:string,frameUrl:string|null,title:string){
 if(!await available())return;
 const item:Capture={operationId:crypto.randomUUID(),text,pageUrl,frameUrl,title,capturedAt:new Date().toISOString()};
 if(!validCapture(item)){
  await publish('rejected','This selection or its source details cannot be saved. Use an HTTP or HTTPS page and a smaller selection (up to 100,000 characters and 256 KiB of text).');return;
 }
 // available() awaited storage; recheck because another action may have started.
 if(busy || pending)return;
 await send(item);
}
chrome.runtime.onInstalled.addListener(()=>{
 chrome.contextMenus.removeAll(()=>chrome.contextMenus.create({id:'capture',title:'Save selection with BeamKeep',contexts:['selection']}));
});
chrome.contextMenus.onClicked.addListener((info,tab)=>{
 if(info.menuItemId==='capture')void capture(info.selectionText??'',info.pageUrl??tab?.url??'',info.frameUrl??null,tab?.title??'');
});
chrome.alarms.onAlarm.addListener(alarm=>{
 if(alarm.name===EXPIRY_ALARM)void initialized.then(()=>expire());
});
chrome.commands.onCommand.addListener(async command=>{
 if(command!=='capture-selection' || !await available())return;
 try{
  const [tab]=await chrome.tabs.query({active:true,currentWindow:true});
  if(tab?.id==null)throw Error();
  const results=await chrome.scripting.executeScript({target:{tabId:tab.id},func:()=>{
   const active=document.activeElement;
   if(active instanceof HTMLIFrameElement || active instanceof HTMLInputElement && active.type==='password')return {text:'',url:location.href,title:document.title};
   const text=active instanceof HTMLTextAreaElement || active instanceof HTMLInputElement && ['text','search','url','email','tel'].includes(active.type)
    ?active.value.slice(active.selectionStart??0,active.selectionEnd??0):window.getSelection()?.toString()??'';
   return {text,url:location.href,title:document.title};
  }});
  const result=results[0];
  if(!result?.result?.text.trim()){
   if(!busy && !pending)await publish('rejected','No selection found in this page. For an embedded frame, use its selection context menu.');return;
  }
  await capture(result.result.text,result.result.url,result.frameId===0?null:result.result.url,result.result.title);
 }catch{
  if(!busy && !pending)await publish('rejected','This page does not allow selection access. Try the selection context menu on a regular web page.');
 }
});
chrome.runtime.onMessage.addListener((message,sender,reply)=>{
 if(sender.id!==chrome.runtime.id || sender.url!==chrome.runtime.getURL('popup.html'))return;
 void (async()=>{
  await initialized;await expire();
  if(message?.type==='state'){reply(state);return;}
  if(message?.type==='cancel' && !busy && storageReady && pending && state.status==='needsDestination'){
   clearPending();await publish('ready','Pending selection discarded.');
  }else if(message?.type==='choose' && !busy && storageReady && pending && allowedChoice(choices,message.id)){
   const item=pending;
   await send(item,message.id);
  }else if(message?.type==='status' && !busy && !pending && storageReady && lastOperationId){
   busy=true;checkKind='status';await publish('checking','Checking the last local save without resending it…');
   if(storageReady){
    const r=await request('status',undefined,undefined,lastOperationId);
    if(r.status==='confirmed' && r.evidenceScope==='localFilesystem')await publish('confirmed','The last save was verified locally. This receipt describes the original write; later edits and cloud sync are separate.');
    // A protocol-level rejection of STATUS does not describe the earlier write.
    else if(r.status==='rejected' && r.evidenceScope==='localFilesystem')await publish('rejected','The last save was rejected before writing. Select the text again after fixing the destination.');
    else if(r.status==='partial')await publish('partial','The last save was only partly completed. Inspect the destination before capturing again.');
    else await publish('unknown','The last save could not be confirmed. Inspect the destination before capturing again; BeamKeep will not retry.');
    busy=false;feedback();
   }
  }else if(message?.type==='handshake' && !busy && !pending && storageReady){
   busy=true;checkKind='handshake';await publish('checking','Checking the Windows companion…');
   if(storageReady){
    const r=await request('handshake');
    await publish(r.status==='ready'?'ready':'rejected',r.status==='ready'?'Windows companion is connected.':'Windows companion is unavailable. Install or repair its browser registration.');
    busy=false;feedback();
   }
  }
  reply(state);
 })();
 return true;
});
