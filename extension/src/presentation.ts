// Presentation only. The complete native/session guidance remains in Details.
// An uncertain save always gets an immediate action, never a success symbol.
export function present(state:{status:string;message:string;checkKind?:string}) {
 switch(state.status){
  case 'confirmed':return {title:'Saved locally',next:'Local receipt · Sync not checked',icon:'check'};
  case 'unknown':return {title:'Check your note',next:'Save uncertain. Open the note before capturing again.',icon:'question'};
  case 'partial':return {title:'Partial save',next:'Open the note before capturing again.',icon:'warning'};
  case 'rejected':return {title:state.message.startsWith('Windows companion')?'Not connected':'Not saved',next:'See Details for the next step.',icon:'warning'};
  case 'needsDestination':return {title:'Where to?',next:`${state.message} Use the arrow keys to move, Enter to choose, or Esc to cancel.`,icon:'folder'};
  case 'saving':return {title:'Saving…',next:'',icon:'note'};
  case 'checking':return {title:state.checkKind==='status'?'Checking save…':'Connecting…',next:'',icon:'link'};
  case 'ready':return {title:state.message==='Windows companion is connected.'?'Connected':'Ready',next:'',icon:'selection'};
  default:return {title:'Check your note',next:'Save uncertain. Open the note before capturing again.',icon:'question'};
 }
}
