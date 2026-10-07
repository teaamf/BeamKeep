import {test} from 'node:test';import assert from 'node:assert/strict';import {readFile,readdir} from 'node:fs/promises';
// Product invariant I6: the only channel out of the extension is the native host. A new
// network API, remote URL or cross-extension message must be reviewed, then allowed here.
const root=new URL('../',import.meta.url);
const sources=[...(await readdir(new URL('src/',root))).filter(f=>f.endsWith('.ts')).map(f=>`src/${f}`),'popup.html'];
const bundled=(await readdir(new URL('dist/',root)).catch(()=>[])).filter(f=>/\.(js|html)$/.test(f)).map(f=>`dist/${f}`);
const forbidden=[/\bfetch\s*\(/,/XMLHttpRequest/,/WebSocket/,/EventSource/,/sendBeacon/,/importScripts/,/RTCPeerConnection/,
 /runtime\.connect\s*\(/,/runtime\.sendMessage\s*\(\s*['"`]/,/runtime\.connectNative\s*\(\s*(?!HOST\s*\))/,/sendNativeMessage/];
test('the only native host is BeamKeep',async()=>{
 assert.match(await readFile(new URL('src/background.ts',root),'utf8'),/^const HOST='com\.beamkeep\.host';$/m);
});
test('extension source and bundle use no network or cross-extension channel',async()=>{
 assert.ok(sources.length>=4);
 for(const file of [...sources,...bundled]){
  const text=await readFile(new URL(file,root),'utf8');
  for(const pattern of forbidden) assert.doesNotMatch(text,pattern,`${file}: ${pattern}`);
 }
});
test('extension pages reference no remote URL',async()=>{
 for(const file of [...sources,...bundled]){
  const urls=(await readFile(new URL(file,root),'utf8')).match(/https?:\/\/[^\s"'`)<>]+/g)??[];
  // The SVG namespace identifier is not fetched; protocol code validates captured page URLs as data.
  assert.deepEqual(urls.filter(u=>u!=='http://www.w3.org/2000/svg'),[],file);
 }
});
