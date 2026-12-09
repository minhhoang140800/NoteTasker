import {get,put} from './storage.js';
import {PROJECT} from './sync.js';
// Copy first, retaining the complete source account and its images for recovery.
export async function migrateLegacy(session,read=get,write=put){
 const target=PROJECT+'|'+session.user.id;
 if(await read(target+':state'))return false;
 const old=await read('legacy-session');
 if(!old?.user?.email||old.user.email.toLowerCase()!==session.user.email?.toLowerCase())return false;
 const source=await read(old.user.id+':state');if(!source)return false;
 const state=structuredClone(source);state.cursor=0;
 for(const [id,r] of Object.entries(state.records)){
  if(r.deleted){delete state.records[id];continue;}
  r.version=0;r.dirty=true;r.seq=(r.seq||0)+1;
  for(const name of r.note.Images){const image=await read(old.user.id+':'+name,'images');if(image)await write(target+':'+name,image,'images');}
 }
 await write(target+':state',state);return true;
}
