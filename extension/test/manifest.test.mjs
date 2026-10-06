import {test} from 'node:test';import assert from 'node:assert/strict';import {readFile} from 'node:fs/promises';
// Product invariants I1 and I6: capture is explicit and nothing is sent anywhere but the
// native host. Any new permission or page access must be reviewed, then updated here.
const manifest=JSON.parse(await readFile(new URL('../manifest.json',import.meta.url),'utf8'));
test('manifest requests only the reviewed explicit-capture permissions',()=>{
 assert.deepEqual([...manifest.permissions].sort(),['activeTab','alarms','contextMenus','nativeMessaging','scripting','storage']);
});
test('manifest grants no standing page, network or cross-extension access',()=>{
 for(const key of ['host_permissions','optional_permissions','optional_host_permissions','content_scripts','externally_connectable','web_accessible_resources','declarative_net_request'])
  assert.equal(manifest[key],undefined,key);
 assert.equal(manifest.manifest_version,3);
 assert.deepEqual(manifest.background,{service_worker:'background.js',type:'module'});
});
