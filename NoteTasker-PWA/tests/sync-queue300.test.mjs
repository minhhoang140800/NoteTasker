import test from 'node:test';
import assert from 'node:assert/strict';
import {Sync} from '../dist/sync.js';
import {note} from '../dist/model.js';

test('a broken local record does not block a later sync write', async()=>{
  const first=note(true,'broken'),second=note(true,'healthy');
  const state={records:{},cursor:0,notices:[],seen:[],groups:[]};
  for(const n of [first,second])state.records[n.Id]={note:n,version:0,dirty:true,deleted:false,seq:1};
  const sent=[];
  const remote={pull:async()=>[],write:async(id)=>{sent.push(id);if(id===first.Id)throw Error('Payload quá lớn');return {accepted:true,id,version:1};}};
  const sync=new Sync('test',remote,state);
  sync.persist=async()=>{};
  const result=await sync.run();
  assert.equal(result.ok,true);
  assert.deepEqual(sent,[first.Id,second.Id]);
  assert.equal(state.records[first.Id].dirty,true);
  assert.equal(state.records[second.Id].dirty,false);
  assert.match(state.stuck[first.Id].reason,/Payload quá lớn/);
});

test('delete versus remote edit keeps only the edited task',async()=>{
  const task=note(false,'Call tomorrow');
  const state={records:{[task.Id]:{note:task,version:1,dirty:true,deleted:true,seq:2}},cursor:1};
  const sync=new Sync('test',null,state);
  const original=globalThis.DOMParser;
  globalThis.DOMParser=class{parseFromString(xml){return {querySelector:()=>null,documentElement:{localName:'Note',children:[...xml.matchAll(/<(\w+)>([^<]*)<\/\1>/g)].map(m=>({localName:m[1],textContent:m[2],children:[]}))}};}};
  try{assert.equal(await sync.apply({id:task.Id,version:2,deleted:false,payload:(await import('../dist/model.js')).pack(task)}),true);}finally{globalThis.DOMParser=original;}
  assert.equal(state.records[task.Id].deleted,false);
  assert.equal(Object.keys(state.records).length,1);
  assert.equal(state.records[task.Id].note.IsNote,false);
});
