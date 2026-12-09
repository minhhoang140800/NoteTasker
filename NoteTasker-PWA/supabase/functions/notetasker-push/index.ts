import webpush from 'npm:web-push@3.6.7';
import {XMLParser,XMLValidator} from 'npm:fast-xml-parser@5.11.2';
import {readTask,reminders,subscriptionInput,canRepeatDelivery,notificationContent} from './reminders.js';

const env=(key:string)=>Deno.env.get(key)||'';
const base=env('SUPABASE_URL'),admin=env('SUPABASE_SERVICE_ROLE_KEY');
const publicKey=env('NOTETASKER_VAPID_PUBLIC'),privateKey=env('NOTETASKER_VAPID_PRIVATE');
const site='https://notetasker-mobile.creamyfir2.chatgpt.site';
const allowedOrigins=new Set([site,'https://notetasker-mobile.minhhoang140800.chatgpt.site']);
const parser=new XMLParser({ignoreAttributes:true,parseTagValue:false,trimValues:false,processEntities:true});
const cors={'Access-Control-Allow-Origin':site,'Access-Control-Allow-Headers':'authorization,apikey,content-type','Access-Control-Allow-Methods':'GET,POST,OPTIONS','Vary':'Origin'};
const json=(data:unknown,status=200)=>new Response(JSON.stringify(data),{status,headers:{...cors,'Content-Type':'application/json','Cache-Control':'no-store'}});
const query=(value:string)=>encodeURIComponent(value);
async function db(path:string,method='GET',body?:unknown,prefer?:string){
 const r=await fetch(base+'/rest/v1/'+path,{method,headers:{apikey:admin,Authorization:'Bearer '+admin,'Content-Type':'application/json',...(prefer?{Prefer:prefer}:{})},body:body===undefined?undefined:JSON.stringify(body),signal:AbortSignal.timeout(15000)});
 if(!r.ok)throw Error('DB-'+r.status);const text=await r.text();return text?JSON.parse(text):null;
}
async function user(req:Request){
 const token=req.headers.get('Authorization')||'';if(!/^Bearer [\w.-]+$/.test(token))throw Error('AUTH');
 const r=await fetch(base+'/auth/v1/user',{headers:{apikey:env('SUPABASE_ANON_KEY'),Authorization:token},signal:AbortSignal.timeout(10000)});
 if(!r.ok)throw Error('AUTH');const value=await r.json();if(!value.id)throw Error('AUTH');return value.id;
}
async function endpointHash(endpoint:string){return [...new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(endpoint)))].map(x=>x.toString(16).padStart(2,'0')).join('');}
async function topic(task:string,key:string){return (await endpointHash(task+':'+key)).slice(0,32);}
async function deliver(device:any,payload:any){
 // Revalidate stored endpoints as well: no caller-controlled arbitrary HTTP targets.
 const subscription=subscriptionInput({endpoint:device.endpoint,keys:{p256dh:device.p256dh,auth:device.auth}});
 return await webpush.sendNotification(subscription,JSON.stringify(payload),{TTL:300,urgency:'high',topic:await topic(payload.id||'test',payload.event||'test'),timeout:10000,vapidDetails:{subject:'mailto:minhhoang140800@gmail.com',publicKey,privateKey}});
}
async function allRows(path:string,max=5000){
 const out:any[]=[];for(let offset=0;offset<max;offset+=100){const rows=await db(path+'&limit=100&offset='+offset);out.push(...rows);if(rows.length<100)return out;}throw Error('SCAN-LIMIT');
}
async function tick(){
 const started=Date.now(),now=new Date();let sent=0,scanned=0,failed=0;const invalidDevices=new Set();
 const devices=await allRows('notetasker_push_devices?select=*&order=id.asc');
 const owners=[...new Set(devices.map(d=>d.user_id))];
 for(const owner of owners){
  const own=devices.filter(d=>d.user_id===owner);
  const rows=await allRows('notetasker_items?select=id,version,payload,deleted&deleted=eq.false&user_id=eq.'+query(String(owner))+'&order=id.asc');
  for(const row of rows){
   if(Date.now()-started>45000)throw Error('SCAN-TIMEOUT');scanned++;
   let task:any;try{task=readTask(row.payload,parser,XMLValidator);if(task.Id!==row.id)throw Error('ID');}catch{failed++;continue;}
   let events;try{events=reminders(task,now,21600000);}catch(e){failed++;console.error('reminders',task.Id,e);continue;}
   for(const event of events)for(const device of own){
    if(invalidDevices.has(device.id))continue;
    if(event.firstKey){const prior=await db('notetasker_push_deliveries?select=sent_at&device_id=eq.'+device.id+'&task_id=eq.'+row.id+'&occurrence=eq.'+query(event.firstKey)+'&status=eq.sent');if(!canRepeatDelivery(prior[0],new Date()))continue;}
    const claim=await db('rpc/notetasker_push_claim','POST',{p_device:device.id,p_task:row.id,p_occurrence:event.key});if(!claim)continue;
    try{
     // A completion/deletion/schedule change racing with this scan cancels the old event.
     const latest=await db('notetasker_items?select=payload,deleted&user_id=eq.'+query(String(owner))+'&id=eq.'+row.id);
     const fresh:any=latest[0]&&!latest[0].deleted?readTask(latest[0].payload,parser,XMLValidator):null;
     if(!fresh||!reminders(fresh,new Date(),21600000).some(e=>e.key===event.key)){
      await db('notetasker_push_deliveries?id=eq.'+claim,'PATCH',{status:'cancelled'});continue;
     }
     await deliver(device,{id:row.id,...notificationContent(fresh),event:event.key});
     await db('notetasker_push_deliveries?id=eq.'+claim,'PATCH',{status:'sent',sent_at:new Date().toISOString(),code:201});sent++;
    }catch(error:any){
     const code=Number(error.statusCode)||0;
     if(code===404||code===410){invalidDevices.add(device.id);await db('notetasker_push_devices?id=eq.'+device.id,'DELETE');}
     else{await db('notetasker_push_deliveries?id=eq.'+claim,'PATCH',{status:code===400||code===401||code===403?'failed':'retry',code,lease_until:new Date(0).toISOString(),retry_at:new Date(Date.now()+60000).toISOString()});}failed++;
    }
   }
  }
 }
 await db('notetasker_push_health?id=eq.1','PATCH',{tick_at:new Date().toISOString(),scanned,sent});
 // Prune only delivery metadata, never tasks or subscription credentials.
 await db('notetasker_push_deliveries?created_at=lt.'+query(new Date(Date.now()-30*86400000).toISOString()),'DELETE');
 return {ok:true,scanned,sent,failed};
}
export async function handle(req:Request){
 if(req.method==='OPTIONS')return new Response(null,{status:204,headers:cors});
 if(req.headers.get('Origin')&&!allowedOrigins.has(req.headers.get('Origin')||''))return json({error:'Origin not allowed'},403);
 try{
  if(!base||!admin||!publicKey||!privateKey)return json({error:'Máy chủ thông báo chưa cấu hình xong.'},503);
  if(req.method==='POST'&&req.headers.has('x-notetasker-cron')){
   const received=req.headers.get('x-notetasker-cron')||'',expected=env('NOTETASKER_CRON_SECRET');
   const a=await endpointHash(received),b=await endpointHash(expected);if(!expected||a!==b)return json({error:'Unauthorized'},401);
   return json(await tick());
  }
  const uid=await user(req);
  if(req.method==='GET'){
   const health=await db('notetasker_push_health?select=tick_at&id=eq.1');return json({publicKey,tickAt:health[0]?.tick_at||null});
  }
  if(req.method!=='POST')return json({error:'Method not allowed'},405);
  const text=await req.text();if(text.length>12000)return json({error:'Request too large'},413);
  const input=JSON.parse(text);
  if(input.action==='register'){
   const sub=subscriptionInput(input.subscription);
   // An endpoint can move between accounts only after that browser reauthorizes it.
   const saved=await db('notetasker_push_devices?on_conflict=endpoint','POST',{user_id:uid,endpoint:sub.endpoint,p256dh:sub.keys.p256dh,auth:sub.keys.auth,updated_at:new Date().toISOString()},'resolution=merge-duplicates,return=representation');
   return json({ok:true,deviceId:saved[0].id});
  }
  if(input.action==='unregister'){
   if(typeof input.endpoint!=='string'||input.endpoint.length>3000)return json({error:'Invalid endpoint'},400);
   await db('notetasker_push_devices?user_id=eq.'+query(uid)+'&endpoint=eq.'+query(input.endpoint),'DELETE');return json({ok:true});
  }
  if(input.action==='test'){
   if(typeof input.endpoint!=='string'||input.endpoint.length>3000)return json({error:'Invalid endpoint'},400);
   const devices=await db('notetasker_push_devices?user_id=eq.'+query(uid)+'&endpoint=eq.'+query(input.endpoint));
   if(!devices.length)return json({error:'Thiết bị chưa bật thông báo.'},404);
   const device=devices[0];if(device.last_test_at&&Date.now()-Date.parse(device.last_test_at)<30000)return json({error:'Chờ 30 giây trước khi gửi lại.'},429);
   await db('notetasker_push_devices?id=eq.'+device.id,'PATCH',{last_test_at:new Date().toISOString()});
   try{await deliver(device,{title:'NoteTasker đã kết nối',body:'Đây là thông báo thử từ máy chủ. Bạn có thể đóng app để kiểm tra nhắc việc.',id:'',event:'test:'+Date.now()});}
   catch(error:any){if(error.statusCode===404||error.statusCode===410){await db('notetasker_push_devices?id=eq.'+device.id,'DELETE');return json({error:'Đăng ký đã hết hạn. Hãy tắt rồi bật lại thông báo.'},410);}throw error;}
   return json({ok:true});
  }
  return json({error:'Unknown action'},400);
 }catch(error:any){
  const auth=error.message==='AUTH';console.error('push.failure',auth?'AUTH':error.statusCode||error.name);
  return json({error:auth?'Vui lòng đăng nhập lại NoteTasker.':'Chưa xử lý được thông báo. Hãy thử lại.',code:auth?'AUTH':'PUSH-ERROR'},auth?401:500);
 }
}
Deno.serve(async(req:Request)=>{const response=await handle(req);const origin=req.headers.get('Origin');if(origin&&allowedOrigins.has(origin))response.headers.set('Access-Control-Allow-Origin',origin);return response;});

