import webpush from 'web-push';import {randomBytes} from 'node:crypto';import {mkdir,writeFile,readFile} from 'node:fs/promises';
const path='../private-webpush/keys.json';await mkdir('../private-webpush',{recursive:true});
let keys;try{keys=JSON.parse(await readFile(path,'utf8'));}catch{keys={...webpush.generateVAPIDKeys(),cron:randomBytes(32).toString('hex')};await writeFile(path,JSON.stringify(keys),{mode:0o600});}
console.log('Web Push signing keys prepared; private values are not printed.');
