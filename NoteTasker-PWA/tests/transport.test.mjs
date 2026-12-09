import test from 'node:test';
import assert from 'node:assert/strict';
import {Remote,Sync} from '../dist/sync.js';
test('remote requests use global receiver, including refreshed credentials',async()=>{
 let calls=0,saved=0;
 const request=function(url){assert.equal(this,globalThis);calls++;return Promise.resolve(new Response(url.includes('refresh_token')?JSON.stringify({access_token:'fresh',expires_in:3600,user:{id:'test'}}):'[]',{status:200,headers:{'Content-Type':'application/json'}}));};
 const remote=new Remote({expires_at:0,refresh_token:'synthetic'},async()=>saved++,request);
 assert.deepEqual(await remote.pull(0),[]);assert.equal(calls,2);assert.equal(saved,1);
});
test('transport failure is classified separately from processing TypeError',async()=>{
 const remote=new Remote({expires_at:Date.now()+3600000},()=>{},async()=>{throw new TypeError('synthetic fetch failure');});
 await assert.rejects(remote.pull(0),e=>e.network&&e.diagnostic==='NET-TypeError');
 const engine=new Sync('synthetic',{pull:async()=>{throw new TypeError('synthetic processing failure');}},{records:{},cursor:0});
 const result=await engine.run();assert.equal(result.ok,false);assert.equal(engine.state.lastError.diagnostic,'PULL-TypeError');assert.doesNotMatch(result.message,/kết nối được máy chủ/);
});
