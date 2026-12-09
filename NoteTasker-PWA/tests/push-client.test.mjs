import test from 'node:test';import assert from 'node:assert/strict';import {Push} from '../dist/push.js';
test('permission requested directly, subscription binds to current account, revoke is safe offline',async()=>{
 const events=[];let sub=null;const config={publicKey:Buffer.alloc(65,1).toString('base64url'),tickAt:new Date().toISOString()};
 const registration={pushManager:{getSubscription:async()=>sub,subscribe:async()=>{events.push('subscribe');return sub={endpoint:'https://web.push.apple.com/synthetic',toJSON:()=>({endpoint:'synthetic',keys:{}}),unsubscribe:async()=>{events.push('unsubscribe');sub=null;return true;}};}}};
 Object.defineProperty(globalThis,'window',{value:{PushManager:{}},configurable:true});Object.defineProperty(globalThis,'Notification',{value:{permission:'default',requestPermission:async()=>{events.push('permission');return 'granted';}},configurable:true});
 window.Notification=Notification;Object.defineProperty(navigator,'serviceWorker',{value:{ready:Promise.resolve(registration),getRegistration:async()=>registration},configurable:true});
 globalThis.fetch=async(_url,options)=>{events.push(options.method);return Response.json(options.method==='GET'?config:{ok:true});};
 const remote={session:{access_token:'synthetic'},ensure:async()=>events.push('ensure')};await Push.refresh(remote);events.length=0;
 await Push.enable();assert.equal(events[0],'permission');assert.ok(events.includes('subscribe'));assert.equal(Push.enabled,true);
 globalThis.fetch=async()=>{throw Error('offline');};await Push.detach();assert.equal(Push.enabled,false);assert.ok(events.includes('unsubscribe'));
});


