// Limits come from the shared protocol v1 contract corpus at build time; never mirror them by hand.
import limits from '../../contracts/native-protocol-v1/limits.json';
const ERROR_CODE=new RegExp(`^[A-Z0-9_]{1,${limits.maxErrorCodeChars}}$`);
export interface Capture {operationId:string;text:string;pageUrl:string;frameUrl:string|null;title:string;capturedAt:string}
export interface Destination {id:string;label:string}
// Native protocol v1 wire values; BeamKeep.Core.ProtocolStatus is the C# counterpart.
export const STATUSES=['ready','confirmed','needsDestination','rejected','partial','unknown'] as const;
export type Status = typeof STATUSES[number];
export interface Response {protocolVersion:1;requestId:string;status:Status;errorCode?:string|null;destinationLabel?:string|null;operationId?:string|null;destinations?:Destination[]|null;evidenceScope?:'localFilesystem'}
export function validResponse(value:unknown,requestId:string,operationId?:string):value is Response {
 if (!value || typeof value !== 'object') return false;
 const r=value as Response;
 const keys=new Set(['protocolVersion','requestId','status','errorCode','destinationLabel','operationId','destinations','evidenceScope']);
 if(Object.keys(value).some(key=>!keys.has(key)))return false;
 return r.protocolVersion===1 && r.requestId===requestId && (STATUSES as readonly string[]).includes(r.status) &&
  (operationId ? r.operationId===operationId : r.operationId==null) &&
  (r.status!=='confirmed' || r.errorCode==null && r.destinations==null) &&
  (r.status!=='needsDestination' || r.errorCode==null && Array.isArray(r.destinations)) &&
  (r.evidenceScope===undefined || r.evidenceScope==='localFilesystem' && ['confirmed','rejected','partial','unknown'].includes(r.status)) &&
  (r.destinationLabel==null || typeof r.destinationLabel==='string' && r.destinationLabel.length<=limits.maxDestinationLabelChars) &&
  (r.errorCode==null || typeof r.errorCode==='string' && ERROR_CODE.test(r.errorCode)) &&
  (r.destinations==null || (Array.isArray(r.destinations) && r.destinations.length<=limits.maxDestinations && new Set(r.destinations.map(d=>d?.id)).size===r.destinations.length && r.destinations.every(d=>d && Object.keys(d).every(key=>key==='id'||key==='label') && typeof d.id==='string' && d.id.length>0 && d.id.length<=limits.maxDestinationIdChars && typeof d.label==='string' && d.label.length<=limits.maxDestinationLabelChars)));
}
export function allowedChoice(destinations:Destination[],id:unknown):id is string {return typeof id==='string' && destinations.some(d=>d.id===id);}
export function validCapture(capture:Capture):boolean {
 try {
  const page=new URL(capture.pageUrl);
  const encoder=new TextEncoder();
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(capture.operationId) &&
   capture.operationId!=='00000000-0000-0000-0000-000000000000' &&
   typeof capture.text==='string' && capture.text.trim().length>0 && capture.text.length<=limits.maxCaptureTextChars && !capture.text.includes('\0') && encoder.encode(capture.text).length<=limits.maxSelectionUtf8Bytes &&
   typeof capture.title==='string' && capture.title.length<=limits.maxTitleChars && !capture.title.includes('\0') &&
   capture.pageUrl.length<=limits.maxUrlChars && !/[\u0000-\u001f\u007f-\u009f\\]/.test(capture.pageUrl) &&
   ['http:','https:'].includes(page.protocol) && !page.username && !page.password &&
   (capture.frameUrl===null || typeof capture.frameUrl==='string' && capture.frameUrl.length<=limits.maxUrlChars && !/[\u0000-\u001f\u007f-\u009f]/.test(capture.frameUrl)) &&
   typeof capture.capturedAt==='string' && Number.isFinite(Date.parse(capture.capturedAt)) &&
   encoder.encode(JSON.stringify(capture)).length<500000;
 } catch{return false;}
}
