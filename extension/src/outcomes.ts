// Pure core (redesign Phase 6): what the worker shows for a native response. No browser
// APIs, no state. Uncertain or malformed outcomes never read as saved, and nothing here
// can schedule a retry.
import type {Response} from './protocol';
import {rejectionGuidance} from './guidance';

export interface Outcome {status:string;message:string}

// Every capture response except needsDestination with choices, which the worker handles
// itself because it keeps the pending selection.
export function captureOutcome(response:Response):Outcome {
 if(response.status==='needsDestination' || response.status==='rejected' && response.errorCode==='SETUP_REQUIRED')
  return {status:'rejected',message:'Open BeamKeep for Windows and add a destination, then select the text again. Nothing was saved.'};
 if(response.status==='confirmed')
  return {status:'confirmed',message:`Saved locally${response.destinationLabel?` to ${response.destinationLabel}`:''}. Cloud sync is separate.`};
 if(response.status==='partial')
  return {status:'partial',message:'Only part of the save completed. Inspect the destination before capturing again.'};
 if(response.status==='unknown' || response.status==='ready')
  return {status:'unknown',message:'Save outcome unknown. Inspect the destination before capturing again; BeamKeep will not retry.'};
 return {status:'rejected',message:rejectionGuidance(response.errorCode)};
}

// A receipt lookup describes the earlier write only with local-filesystem evidence.
export function statusOutcome(r:Response):Outcome {
 if(r.status==='confirmed' && r.evidenceScope==='localFilesystem')
  return {status:'confirmed',message:'The last save was verified locally. This receipt describes the original write; later edits and cloud sync are separate.'};
 // A protocol-level rejection of STATUS does not describe the earlier write.
 if(r.status==='rejected' && r.evidenceScope==='localFilesystem')
  return {status:'rejected',message:'The last save was rejected before writing. Select the text again after fixing the destination.'};
 if(r.status==='partial')
  return {status:'partial',message:'The last save was only partly completed. Inspect the destination before capturing again.'};
 return {status:'unknown',message:'The last save could not be confirmed. Inspect the destination before capturing again; BeamKeep will not retry.'};
}
