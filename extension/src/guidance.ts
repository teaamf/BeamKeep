// Rejection guidance keyed by host error codes (src/BeamKeep.Core/ErrorCodes.cs; a contract
// test keeps every key in that catalog). Fixed wording only: never page text, URLs or paths.
// Response error codes are validated as [A-Z0-9_] before lookup, so no prototype key can match.
export const guidance:Readonly<Record<string,string>>=Object.freeze({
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
});
export function rejectionGuidance(errorCode:string|null|undefined):string {
 return guidance[errorCode??'']??'Capture was not saved. Check the companion app and destination configuration.';
}
