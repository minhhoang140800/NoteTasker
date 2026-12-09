import {PROJECT} from './sync.js';
const endpoint=PROJECT+'/functions/v1/notetasker-push';
let client=null,config=null,registration=null;
const isIOS=()=>/iP(hone|ad|od)/.test(navigator.userAgent)||(navigator.platform==='MacIntel'&&navigator.maxTouchPoints>1);
const standalone=()=>navigator.standalone||matchMedia('(display-mode: standalone)').matches;
export const Push={text:'Đang kiểm tra thông báo…',enabled:false,busy:false,changed:()=>{},
 available(){return !isIOS()||standalone();},
 async call(action,data={}){
  if(!client)throw Error('Đăng nhập để bật thông báo.');await client.ensure();
  const r=await fetch(endpoint,{method:action?'POST':'GET',headers:{Authorization:'Bearer '+client.session.access_token,'Content-Type':'application/json'},body:action?JSON.stringify({action,...data}):undefined,signal:AbortSignal.timeout(20000)});
  let value;try{value=await r.json();}catch{throw Error('Máy chủ thông báo chưa sẵn sàng.');}
  if(!r.ok)throw Error(value.error||'Máy chủ thông báo chưa sẵn sàng.');return value;
 },
 async refresh(remote){
  client=remote;this.enabled=false;
  if(!client){this.text='Đăng nhập để nhận nhắc việc trên thiết bị này.';this.changed();return;}
  if(!this.available()){this.text='Mở từ biểu tượng NoteTasker trên iPhone để bật thông báo.';this.changed();return;}
  if(!('serviceWorker' in navigator)||!('PushManager' in window)||!('Notification' in window)){this.text='Thiết bị này chưa hỗ trợ Web Push.';this.changed();return;}
  try{
   config=await this.call();registration=await navigator.serviceWorker.ready;
   const sub=await registration.pushManager.getSubscription();
   if(sub&&Notification.permission==='granted'){await this.call('register',{subscription:sub.toJSON()});this.enabled=true;}
   const healthy=config.tickAt&&Date.now()-Date.parse(config.tickAt)<180000;
   this.text=(this.enabled?'Đã bật cho thiết bị này. ':'Chưa bật cho thiết bị này. ')+(healthy?'Máy chủ kiểm tra lịch mỗi phút.':'Lịch máy chủ chưa chạy gần đây; cần kiểm tra trước khi dùng.');
  }catch(e){this.text=e.message;}this.changed();
 },
 async enable(){
  if(this.busy)return;this.busy=true;this.changed();
  try{
   if(!client)throw Error('Đăng nhập để bật thông báo.');
   if(!this.available())throw Error('Hãy mở từ biểu tượng NoteTasker trên iPhone.');
   if(!('Notification' in window)||!('PushManager' in window))throw Error('Thiết bị này chưa hỗ trợ Web Push.');
   // Ask directly from the tap, before any network or service-worker wait.
   const permission=await Notification.requestPermission();
   if(permission!=='granted')throw Error('Chưa được cấp quyền. Kiểm tra quyền thông báo của NoteTasker trong Cài đặt iPhone.');
   config=await this.call();registration=await navigator.serviceWorker.ready;
   const bytes=Uint8Array.from(atob(config.publicKey.replaceAll('-','+').replaceAll('_','/').padEnd(Math.ceil(config.publicKey.length/4)*4,'=')),c=>c.charCodeAt(0));
   let sub=await registration.pushManager.getSubscription();
   if(sub?.options.applicationServerKey&&String(new Uint8Array(sub.options.applicationServerKey))!==String(bytes)){await sub.unsubscribe();sub=null;}
   sub ||= await registration.pushManager.subscribe({userVisibleOnly:true,applicationServerKey:bytes});
   await this.call('register',{subscription:sub.toJSON()});this.enabled=true;this.text='Đã bật thông báo. Bấm “Gửi thử” để kiểm tra trên thiết bị.';
  }catch(e){this.text=e.message;throw e;}finally{this.busy=false;this.changed();}
 },
 async disable(){
  const r=await navigator.serviceWorker.getRegistration();const sub=await r?.pushManager?.getSubscription();
  if(sub){const url=sub.endpoint;if(!await sub.unsubscribe())throw Error('Chưa tắt được thông báo trên thiết bị. Hãy thử lại.');try{await this.call('unregister',{endpoint:url});}catch{/* A revoked endpoint can no longer receive messages; server removes it on 410. */}}
  this.enabled=false;this.text='Đã tắt thông báo trên thiết bị này.';this.changed();
 },
 async test(){const r=await navigator.serviceWorker.ready,sub=await r.pushManager.getSubscription();if(!sub)throw Error('Bật thông báo trước khi gửi thử.');await this.call('test',{endpoint:sub.endpoint});this.text='Máy chủ đã gửi thông báo thử. Hãy kiểm tra thông báo của iPhone.';this.changed();},
 async detach(){await this.disable();client=null;config=null;}
};
