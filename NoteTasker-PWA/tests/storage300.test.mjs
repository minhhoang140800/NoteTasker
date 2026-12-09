import test from 'node:test';
import assert from 'node:assert/strict';
import {loadState,get,put} from '../dist/storage.js';

test('legacy blob migrates to records and remains as backup',async()=>{
  const stores=new Map(['kv','images','records','push-notices'].map(name=>[name,new Map()]));
  const old=globalThis.indexedDB;
  const db={objectStoreNames:{contains:name=>stores.has(name)},createObjectStore:name=>stores.set(name,new Map()),close(){},transaction(name){const map=stores.get(name);const tx={error:null,objectStore(){return {get(key){const r={};queueMicrotask(()=>{r.result=map.get(key);r.onsuccess?.();});return r;},getAllKeys(){const r={};queueMicrotask(()=>{r.result=[...map.keys()];r.onsuccess?.();});return r;},put(value,key){map.set(key,value);queueMicrotask(()=>tx.oncomplete?.());return {};}};}};return tx;}};
  globalThis.indexedDB={open(){const r={result:db};queueMicrotask(()=>r.onsuccess?.());return r;}};
  try{
    const record={note:{Id:'a'.repeat(32),Title:'old'},version:4,dirty:false};
    const legacy={cursor:4,records:{[record.note.Id]:record},notices:[],seen:[],groups:[]};
    stores.get('kv').set('fixture:state',legacy);
    const migrated=await loadState('fixture');
    assert.deepEqual(migrated.records[record.note.Id],record);
    assert.deepEqual(await get('fixture:'+record.note.Id,'records'),record);
    assert.equal(await get('fixture:state'),legacy);
    assert.equal((await loadState('fixture')).cursor,4);
  }finally{globalThis.indexedDB=old;}
});
