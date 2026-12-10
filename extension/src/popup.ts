import type {Destination} from './protocol';
import {present} from './presentation';
const status=document.querySelector<HTMLParagraphElement>('#status')!;
const title=document.querySelector<HTMLHeadingElement>('#result-title')!;
const next=document.querySelector<HTMLParagraphElement>('#next')!;
const symbol=document.querySelector<SVGUseElement>('#result-symbol')!;
const result=document.querySelector<HTMLElement>('#result')!;
const choices=document.querySelector<HTMLDivElement>('#choices')!;
const cancel=document.querySelector<HTMLButtonElement>('#cancel')!;
const check=document.querySelector<HTMLButtonElement>('#check')!;
const recover=document.querySelector<HTMLButtonElement>('#recover')!;
const details=document.querySelector<HTMLDetailsElement>('details');
const shortcut=document.querySelector<HTMLParagraphElement>('#shortcut')!;
const shortcutKeys=document.querySelector<HTMLElement>('#shortcut-keys')!;
const shortcutUnassigned=document.querySelector<HTMLElement>('#shortcut-unassigned')!;
let refreshTimer:ReturnType<typeof setTimeout>|undefined;
let displayedChoices='';

async function showCaptureShortcut(){
 // Keep the context-menu instructions available if the browser cannot report shortcuts.
 try {
  const commands=await chrome.commands.getAll();
  const binding=commands.find(command=>command.name==='capture-selection')?.shortcut;
  shortcutKeys.textContent=binding ?? '';
  shortcutKeys.hidden=!binding;
  shortcutUnassigned.hidden=!!binding;
  shortcut.hidden=false;
 }catch{}
}

async function update(message:{type:string;id?:string}){
 const focused=document.activeElement;
 const focusedButton=focused?.tagName==='BUTTON' ? focused as HTMLButtonElement : null;
 if(refreshTimer!==undefined)clearTimeout(refreshTimer);
 refreshTimer=undefined;
 if(message.type!=='state')for(const button of document.querySelectorAll('button'))button.disabled=true;
 let saving=false;
 let unavailable=false;
 try {
  const state=await chrome.runtime.sendMessage(message);
  saving=state.status==='saving' || state.status==='checking';
  const view=present(state);
  if(title.textContent!==view.title)title.textContent=view.title;
  if(next.textContent!==view.next)next.textContent=view.next;
  next.hidden=!view.next;
  symbol.setAttribute('href','#icon-'+view.icon);
  if(details && result.dataset.state!==state.status)
   details.open=state.status==='rejected' || state.status==='unknown' || state.status==='partial';
  result.dataset.state=state.status;
  if(status.textContent!==state.message)status.textContent=state.message;
  const signature=JSON.stringify(state.destinations);
  if(signature!==displayedChoices){
   displayedChoices=signature;choices.replaceChildren();
   for(const destination of state.destinations as Destination[]){const button=document.createElement('button');button.className='destination';button.textContent=destination.label;button.onclick=()=>void update({type:'choose',id:destination.id});choices.append(button);}
  }
  cancel.hidden=state.status!=='needsDestination';
  check.hidden=state.status==='needsDestination' || state.status==='unknown' || state.status==='partial' || saving;
  recover.hidden=!state.lastOperationId || state.status==='needsDestination';
  // Refresh expiry, cancellation and results in every open popup. Never resend content.
  if(saving || state.status==='needsDestination')refreshTimer=setTimeout(()=>void update({type:'state'}),saving?250:500);
 }catch{unavailable=true;choices.replaceChildren();displayedChoices='';cancel.hidden=true;recover.hidden=true;title.textContent='Unavailable';next.textContent='Reopen this popup.';next.hidden=false;symbol.setAttribute('href','#icon-warning');result.dataset.state='unknown';status.textContent='Extension unavailable. Reopen this popup.';if(details)details.open=true;}
 for(const button of document.querySelectorAll('button'))button.disabled=saving || unavailable;
 // A disappearing action must leave keyboard users at the result, with Tab moving
 // onward from there. Keep any focus the user moved elsewhere while awaiting a reply.
 if(focusedButton && (!focusedButton.isConnected || focusedButton.hidden || focusedButton.disabled) &&
    (document.activeElement===focusedButton || document.activeElement===document.body))title.focus();
}
cancel.onclick=()=>void update({type:'cancel'});
check.onclick=()=>void update({type:'handshake'});
recover.onclick=()=>void update({type:'status'});
document.onkeydown = event => {
 if (cancel.hidden || event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
 if (event.key === 'Escape') {
  event.preventDefault();
  if (!event.repeat) cancel.click();
  return;
 }
 if (event.key !== 'ArrowUp' && event.key !== 'ArrowDown') return;
 const buttons = Array.from(choices.querySelectorAll<HTMLButtonElement>('button:enabled'));
 const focused = buttons.findIndex(button => button === document.activeElement);
 if (focused === -1) return;
 event.preventDefault();
 const offset = event.key === 'ArrowDown' ? 1 : -1;
 buttons[(focused + offset + buttons.length) % buttons.length].focus();
};
void update({type:'state'});
void showCaptureShortcut();
