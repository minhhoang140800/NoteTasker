create extension if not exists pg_cron;
create extension if not exists pg_net with schema extensions;
do $setup$
declare existing uuid;
begin
 select id into existing from vault.secrets where name='notetasker_push_cron' limit 1;
 if existing is null then
  perform vault.create_secret('REPLACE_WITH_CRON_SECRET_IN_SERVER_ONLY','notetasker_push_cron','NoteTasker Web Push scheduler');
 else
  perform vault.update_secret(existing,'REPLACE_WITH_CRON_SECRET_IN_SERVER_ONLY','notetasker_push_cron','NoteTasker Web Push scheduler');
 end if;
end $setup$;
select cron.schedule('notetasker-webpush-minute','* * * * *',$job$
 select net.http_post(
  url:='https://cqyxzvcunzisyseaxisp.supabase.co/functions/v1/notetasker-push',
  headers:=jsonb_build_object('Content-Type','application/json','apikey','sb_publishable_G8JFJEywpxFjYtX7TXPMeg_u4cFh0sy','x-notetasker-cron',(select decrypted_secret from vault.decrypted_secrets where name='notetasker_push_cron' limit 1)),
  body:='{}'::jsonb,timeout_milliseconds:=55000
 );
$job$);
select net.http_post(
 url:='https://cqyxzvcunzisyseaxisp.supabase.co/functions/v1/notetasker-push',
 headers:=jsonb_build_object('Content-Type','application/json','apikey','sb_publishable_G8JFJEywpxFjYtX7TXPMeg_u4cFh0sy','x-notetasker-cron',(select decrypted_secret from vault.decrypted_secrets where name='notetasker_push_cron' limit 1)),
 body:='{}'::jsonb,timeout_milliseconds:=55000
);
select jobname,schedule,active from cron.job where jobname='notetasker-webpush-minute';
