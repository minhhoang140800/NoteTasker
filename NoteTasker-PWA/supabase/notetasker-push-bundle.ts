// @ts-nocheck
const utc=(y,m,d,h=0,min=0)=>new Date(Date.UTC(y,m,d,h,min));
const date=s=>!s||s.startsWith('0001')?null:new Date(s.slice(0,19)+'Z');
// Vietnamese lunar calculation (UTC+7), adapted from Ho Ngoc Duc's published algorithms.
// Copyright (c) 2006 Ho Ngoc Duc. All Rights Reserved.
// Permission to use, copy, modify, and redistribute this software and its documentation
// for personal, non-commercial use is hereby granted provided that this copyright notice
// and appropriate documentation appears in all copies.
// Source: https://www.informatik.uni-leipzig.de/~duc/amlich/calrules.html
const I=Math.floor,S=x=>Math.sin(x*Math.PI/180);
function JD(d,m,y){const a=I((14-m)/12);y+=4800-a;m+=12*a-3;return d+I((153*m+2)/5)+365*y+I(y/4)-I(y/100)+I(y/400)-32045;}
function Moon(k){const t=k/1236.85,t2=t*t,t3=t2*t,j=2415020.75933+29.53058868*k+.0001178*t2-.000000155*t3+.00033*S(166.56+132.87*t-.009173*t2),m=359.2242+29.10535608*k-.0000333*t2-.00000347*t3,p=306.0253+385.81691806*k+.0107306*t2+.00001236*t3,f=21.2964+390.67050646*k-.0016528*t2-.00000239*t3,c=(.1734-.000393*t)*S(m)+.0021*S(2*m)-.4068*S(p)+.0161*S(2*p)-.0004*S(3*p)+.0104*S(2*f)-.0051*S(m+p)-.0074*S(m-p)+.0004*S(2*f+m)-.0004*S(2*f-m)-.0006*S(2*f+p)+.001*S(2*f-p)+.0005*S(2*p+m),dt=t< -11?.001+.000839*t+.0002261*t2-.00000845*t3-.000000081*t*t3:-.000278+.000265*t+.000262*t2;return I(j+c-dt+.5+7/24);}
function Sun(jd){const t=(jd-2451545.5-7/24)/36525,t2=t*t,m=357.52910+35999.05030*t-.0001559*t2-.00000048*t*t2;let l=280.46645+36000.76983*t+.0003032*t2+(1.914600-.004817*t-.000014*t2)*S(m)+(.019993-.000101*t)*S(2*m)+.000290*S(3*m);l*=Math.PI/180;l-=Math.PI*2*I(l/(Math.PI*2));return I(l/Math.PI*6);}
function Month11(y){const k=I((JD(31,12,y)-2415021)/29.530588853);let nm=Moon(k);if(Sun(nm)>=9)nm=Moon(k-1);return nm;}
function Leap(a){const k=I((a-2415021.076998695)/29.530588853+.5);let i=1,arc=Sun(Moon(k+1)),last;do{last=arc;arc=Sun(Moon(k+(++i)));}while(arc!==last&&i<14);return i-1;}
function lunar(d){const day=JD(d.getUTCDate(),d.getUTCMonth()+1,d.getUTCFullYear()),k=I((day-2415021.076998695)/29.530588853);let start=Moon(k+1);if(start>day)start=Moon(k);let a=Month11(d.getUTCFullYear()),b=a,y;if(a>=start){y=d.getUTCFullYear();a=Month11(y-1);}else{y=d.getUTCFullYear()+1;b=Month11(y);}const ld=day-start+1,diff=I((start-a)/29);let leap=0,m=diff+11;if(b-a>365){const off=Leap(a);if(diff>=off){m=diff+10;if(diff===off)leap=1;}}if(m>12)m-=12;if(m>=11&&diff<4)y--;return [ld,m,y,leap];}
function addDays(d,k){const c=new Date(d);c.setUTCDate(c.getUTCDate()+k);return c;}
function monthAt(anchor,offset){const d=new Date(anchor),day=d.getUTCDate();d.setUTCDate(1);d.setUTCMonth(d.getUTCMonth()+offset);d.setUTCDate(Math.min(day,utc(d.getUTCFullYear(),d.getUTCMonth()+1,0).getUTCDate()));return d;}
function next(n,after){const due=date(n.Due),anchor=date(n.Anchor)||due;if(!due)return null;if(n.Repeat==='weekdays'){let d=utc(after.getUTCFullYear(),after.getUTCMonth(),after.getUTCDate(),due.getUTCHours(),due.getUTCMinutes());if(d<=after)d=addDays(d,1);if(d<=due)d=addDays(due,1);while(d.getUTCDay()===0||d.getUTCDay()===6)d=addDays(d,1);return d;}if(n.Repeat==='daily'||n.Repeat==='weekly'){const step=n.Repeat==='daily'?1:7;let k=Math.max(1,Math.floor((after-due)/86400000/step)+1),d=addDays(due,k*step);while(d<=after)d=addDays(d,step);return d;}if(n.Repeat==='monthly'||n.Repeat==='yearly'){const step=n.Repeat==='monthly'?1:12;let k=1,d=monthAt(anchor,step);while(d<=after&&k<24000)d=monthAt(anchor,++k*step);return d;}if(n.Repeat.startsWith('lunar')){for(let i=0;i<3300;i++){const d=addDays(utc(after.getUTCFullYear(),after.getUTCMonth(),after.getUTCDate(),anchor.getUTCHours(),anchor.getUTCMinutes()),i),l=lunar(addDays(d,n.BeforeDays));if(d>after&&l[0]===n.LunarDay&&(!n.LunarMonth||l[1]===n.LunarMonth)&&(n.IncludeLeap||!l[3]))return d;}throw Error('Không tìm được lịch âm tiếp theo');}if(n.Repeat==='nth-weekday'){const days=n.MonthWeekdays.length?n.MonthWeekdays:[n.MonthWeekday];for(let m=0;m<120;m++)for(const d of days.map(day=>{let x=utc(after.getUTCFullYear(),after.getUTCMonth()+m,1,anchor.getUTCHours(),anchor.getUTCMinutes());if(n.MonthOrdinal===-1){x.setUTCMonth(x.getUTCMonth()+1);x.setUTCDate(0);x.setUTCDate(x.getUTCDate()-((x.getUTCDay()-day+7)%7));}else{x.setUTCDate(1+(day-x.getUTCDay()+7)%7+(n.MonthOrdinal-1)*7);if(x.getUTCMonth()!==((after.getUTCMonth()+m)%12))return null;}return x;}).filter(Boolean).sort((a,b)=>a-b))if(d>after)return d;throw Error('Không tìm được lịch tiếp theo');}return due;}


const OFFSET=7*3600000;
const wallDate=s=>!s||String(s).startsWith('0001')?null:new Date(String(s).slice(0,19)+'Z');
const scalar=(x,fallback='')=>typeof x==='string'||typeof x==='number'?String(x):fallback;
function readTask(xml,parser,validator){
 if(typeof xml!=='string'||xml.length>1100000||/<!DOCTYPE|<!ENTITY/i.test(xml)||validator.validate(xml)!==true)throw Error('Invalid XML');
 const raw=parser.parse(xml).Note;if(!raw||Array.isArray(raw))throw Error('Invalid note');
 const n={};for(const k of ['Id','Title','Body','Due','Anchor','Repeat','SnoozeUntil'])n[k]=scalar(raw[k]);
 for(const k of ['IsNote','Done','IncludeLeap','RetryMissed'])n[k]=scalar(raw[k],k==='IncludeLeap'||k==='RetryMissed'?'true':'false')==='true';
 for(const k of ['BeforeDays','ReminderMinutes','LunarDay','LunarMonth','MonthOrdinal','MonthWeekday']){n[k]=Number(scalar(raw[k],k==='MonthWeekday'?'-1':k==='MonthOrdinal'?'1':'0'));if(!Number.isFinite(n[k]))throw Error('Invalid schedule');}
 n.MonthWeekdays=[raw.MonthWeekdays?.int??[]].flat().map(Number);
 if(!/^[a-f0-9]{32}$/.test(n.Id)||n.ReminderMinutes<0||n.ReminderMinutes>525600||n.BeforeDays<0||n.BeforeDays>366||n.MonthWeekdays.some(x=>!Number.isInteger(x)||x<0||x>6))throw Error('Invalid schedule');
 if(!['none','daily','weekdays','weekly','monthly','yearly','lunar-month','lunar-year','nth-weekday'].includes(n.Repeat))throw Error('Invalid recurrence');
 return n;
}
// Do all recurrence arithmetic in UTC fields representing Vietnamese wall time,
// then convert to real UTC. Host timezone never affects the reminder.
function baseReminders(n,now=new Date(),lookback=600000){
 if(n.IsNote||n.Done)return [];
 const snooze=wallDate(n.SnoozeUntil),due=wallDate(n.Due);
 if(snooze){const at=new Date(+snooze-OFFSET);if(at>now)return [];if(at>+now-lookback)return [{key:'snooze:'+at.toISOString(),at,occurrence:at.toISOString()}];}
 if(!due||!Number.isFinite(+due))return [];
 const lead=n.ReminderMinutes*60000,start=new Date(+now-lookback+OFFSET+lead),end=new Date(+now+OFFSET+lead);
 let occurrence=due;const out=[];
 if(occurrence<=start&&n.Repeat!=='none')occurrence=next(n,start);
 for(let i=0;i<20&&occurrence&&occurrence<=end;i++){
  const at=new Date(+occurrence-OFFSET-lead);
  if(at>+now-lookback&&at<=now)out.push({key:at.toISOString(),at,occurrence:new Date(+occurrence-OFFSET).toISOString()});
  if(n.Repeat==='none')break;
  const value=next({...n,Due:occurrence.toISOString()},occurrence);if(!value||value<=occurrence)break;occurrence=value;
 }
 return out;
}
function reminders(n,now=new Date(),lookback=600000){
 const out=baseReminders(n,now,lookback);if(n.RetryMissed===false||n.IsNote||n.Done)return out;
 const snooze=wallDate(n.SnoozeUntil);
 for(const event of baseReminders(n,new Date(+now-900000),lookback+120000)){
  if(event.key.startsWith('snooze:'))continue;
  const occurrence=wallDate(event.occurrence.slice(0,19));const following=n.Repeat==='none'?null:next(n,new Date(+occurrence+OFFSET));
  const nextAt=following?+following-OFFSET-n.ReminderMinutes*60000:Infinity;
  if(snooze&&+snooze-OFFSET>=+event.at&&+snooze-OFFSET<nextAt)continue;
  out.push({...event,key:'repeat15:'+event.key,firstKey:event.key,at:new Date(+event.at+900000)});
 }
 return out;
}
function subscriptionInput(input){
 const endpoint=String(input?.endpoint||'');let u;try{u=new URL(endpoint);}catch{throw Error('Invalid push endpoint');}
 const host=u.hostname.toLowerCase();
 if(u.protocol!=='https:'||u.username||u.password||u.port||u.hash||endpoint.length>3000||!(host.endsWith('.push.apple.com')||host==='fcm.googleapis.com'||host==='updates.push.services.mozilla.com'||host.endsWith('.notify.windows.com')))throw Error('Unsupported push provider');
 const keys=input.keys||{};const valid=(s,bytes)=>typeof s==='string'&&/^[A-Za-z0-9_-]+$/.test(s)&&Math.floor(s.length*6/8)===bytes;
 if(!valid(keys.p256dh,65)||!valid(keys.auth,16))throw Error('Invalid push keys');
 return {endpoint,keys:{p256dh:keys.p256dh,auth:keys.auth}};
}

function canRepeatDelivery(prior,now=new Date()){const at=Date.parse(prior?.sent_at||"");return Number.isFinite(at)&&+now-at>=900000;}

function notificationContent(n){return {title:String(n.Title||n.Body||'NoteTasker').slice(0,140),body:String(n.Body||n.Title||'').slice(0,400)};}

import webpush from 'npm:web-push@3.6.7';
import {XMLParser,XMLValidator} from 'npm:fast-xml-parser@5.11.2';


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

