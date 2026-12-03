// Self-contained page extractor injected via chrome.scripting.executeScript for Ctrl+Shift+Y.
// Must remain closure-free so Chromium can serialize func.toString() into the target tab.
export function extractDocumentSelection():{text:string;url:string;title:string}{
 const active=document.activeElement;
 if(active instanceof HTMLIFrameElement || active instanceof HTMLInputElement && active.type==='password')
  return {text:'',url:location.href,title:document.title};
 const text=active instanceof HTMLTextAreaElement || active instanceof HTMLInputElement && ['text','search','url','email','tel'].includes(active.type)
  ?active.value.slice(active.selectionStart??0,active.selectionEnd??0):window.getSelection()?.toString()??'';
 return {text,url:location.href,title:document.title};
}
