from pathlib import Path
p=Path('supabase/functions/notetasker-push')
calendar=(p/'calendar.js').read_text(encoding='utf-8').replace('export function ','function ')
reminders=(p/'reminders.js').read_text(encoding='utf-8').replace("import {next} from './calendar.js';",'').replace('export function ','function ')
index=(p/'index.ts').read_text(encoding='utf-8').replace("import {readTask,reminders,subscriptionInput,canRepeatDelivery,notificationContent} from './reminders.js';",'')
Path('supabase/notetasker-push-bundle.ts').write_text('// @ts-nocheck\n'+calendar+'\n'+reminders+'\n'+index,encoding='utf-8')
