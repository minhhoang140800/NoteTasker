import {next} from './calendar.js';
const OFFSET=7*3600000;
const wallDate=s=>!s||String(s).startsWith('0001')?null:new Date(String(s).slice(0,19)+'Z');
const scalar=(x,fallback='')=>typeof x==='string'||typeof x==='number'?String(x):fallback;
export function readTask(xml,parser,validator){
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
export function reminders(n,now=new Date(),lookback=600000){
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
export function subscriptionInput(input){
 const endpoint=String(input?.endpoint||'');let u;try{u=new URL(endpoint);}catch{throw Error('Invalid push endpoint');}
 const host=u.hostname.toLowerCase();
 if(u.protocol!=='https:'||u.username||u.password||u.port||u.hash||endpoint.length>3000||!(host.endsWith('.push.apple.com')||host==='fcm.googleapis.com'||host==='updates.push.services.mozilla.com'||host.endsWith('.notify.windows.com')))throw Error('Unsupported push provider');
 const keys=input.keys||{};const valid=(s,bytes)=>typeof s==='string'&&/^[A-Za-z0-9_-]+$/.test(s)&&Math.floor(s.length*6/8)===bytes;
 if(!valid(keys.p256dh,65)||!valid(keys.auth,16))throw Error('Invalid push keys');
 return {endpoint,keys:{p256dh:keys.p256dh,auth:keys.auth}};
}

export function canRepeatDelivery(prior,now=new Date()){const at=Date.parse(prior?.sent_at||"");return Number.isFinite(at)&&+now-at>=900000;}

export function notificationContent(n){return {title:String(n.Title||n.Body||'NoteTasker').slice(0,140),body:String(n.Body||n.Title||'').slice(0,400)};}
