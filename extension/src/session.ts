// Pure core (redesign Phase 6): validation of state restored from chrome.storage.session.
// Restored data is untrusted; anything unexpected is discarded rather than delivered.
import {STATUSES,validResponse} from './protocol';

export const validOperationId=(id:unknown):id is string=>typeof id==='string' && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id) && id!=='00000000-0000-0000-0000-000000000000';

export function validSavedState(s:any):boolean {
 return !!(s && [...STATUSES,'saving','checking'].includes(s.status) &&
  Object.keys(s).every(key=>['status','message','destinations','lastOperationId','checkKind'].includes(key)) &&
  (s.lastOperationId===undefined || validOperationId(s.lastOperationId)) &&
  (s.checkKind===undefined || s.checkKind==='handshake' || s.checkKind==='status') &&
  typeof s.message==='string' && s.message.length<=1000 && Array.isArray(s.destinations) &&
  validResponse({protocolVersion:1,requestId:'state',status:'ready',destinations:s.destinations},'state'));
}
