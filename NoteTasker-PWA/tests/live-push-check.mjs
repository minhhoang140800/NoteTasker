import {XMLParser,XMLValidator} from 'fast-xml-parser';
import {readTask,reminders} from '../supabase/functions/notetasker-push/reminders.js';
import {createECDH,randomBytes,randomUUID} from 'node:crypto';
let input='';for await(const part of process.stdin)input+=part;const credentials=JSON.parse(input);
const project='https://cqyxzvcunzisyseaxisp.supabase.co',key='sb_publishable_G8JFJEywpxFjYtX7TXPMeg_u4cFh0sy';
const login=await fetch(project+'/auth/v1/token?grant_type=password',{method:'POST',headers:{apikey:key,'Content-Type':'application/json'},body:JSON.stringify(credentials),signal:AbortSignal.timeout(20000)});
const session=await login.json();if(!login.ok)throw Error('Account login HTTP '+login.status);
const h={Authorization:'Bearer '+session.access_token,'Content-Type':'application/json'};
const call=async body=>{const r=await fetch(project+'/functions/v1/notetasker-push',{method:body?'POST':'GET',headers:h,body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(25000)});return {status:r.status,data:await r.json()};};
const config=await call();console.log(JSON.stringify({login:login.status,config:config.status,publicKeyReady:!!config.data.publicKey,tickAt:config.data.tickAt}));
const liveRows=await (await fetch(project+'/rest/v1/notetasker_items?select=payload,deleted&limit=1000',{headers:{...h,apikey:key}})).json();let parseFailures=0,activeTasks=0;const parser=new XMLParser({ignoreAttributes:true,parseTagValue:false,trimValues:false});for(const row of liveRows){if(row.deleted)continue;try{const n=readTask(row.payload,parser,XMLValidator);if(!n.IsNote&&!n.Done){activeTasks++;reminders(n,new Date());}}catch{parseFailures++;}}console.log(JSON.stringify({liveRecords:liveRows.length,activeTasks,parseFailures}));
const protectedRows=await fetch(project+'/rest/v1/notetasker_push_devices?select=id',{headers:{...h,apikey:key}});console.log(JSON.stringify({directDeviceTableBlocked:protectedRows.status===401||protectedRows.status===403,status:protectedRows.status}));
const curve=createECDH('prime256v1');curve.generateKeys();const endpoint='https://web.push.apple.com/QA-notetasker-'+randomUUID();
try{
 const registered=await call({action:'register',subscription:{endpoint,keys:{p256dh:curve.getPublicKey().toString('base64url'),auth:randomBytes(16).toString('base64url')}}});console.log(JSON.stringify({syntheticRegistration:registered.status}));
 const sent=await call({action:'test',endpoint});console.log(JSON.stringify({syntheticProviderProbe:sent.status,code:sent.data.code||null}));
}finally{const cleaned=await call({action:'unregister',endpoint});console.log(JSON.stringify({syntheticRegistrationRemoved:cleaned.status}));}
