begin;
do $verify$
declare u uuid; d uuid; first_claim uuid; duplicate_claim uuid;
begin
 select id into u from auth.users order by created_at limit 1;
 if u is null then raise exception 'Create an app account first'; end if;
 if has_table_privilege('authenticated','public.notetasker_push_devices','SELECT') or has_table_privilege('anon','public.notetasker_push_devices','SELECT') then raise exception 'Device table must remain private'; end if;
 if has_function_privilege('authenticated','public.notetasker_push_claim(uuid,text,text)','EXECUTE') then raise exception 'Browser may not claim deliveries'; end if;
 insert into public.notetasker_push_devices(user_id,endpoint,p256dh,auth) values(u,'https://fcm.googleapis.com/QA-only-'||gen_random_uuid(),'synthetic','synthetic') returning id into d;
 first_claim:=public.notetasker_push_claim(d,repeat('0',32),'QA-only');
 duplicate_claim:=public.notetasker_push_claim(d,repeat('0',32),'QA-only');
 if first_claim is null or duplicate_claim is not null then raise exception 'Delivery lease did not deduplicate'; end if;
 update public.notetasker_push_deliveries set status='sent' where id=first_claim;
 if public.notetasker_push_claim(d,repeat('0',32),'QA-only') is not null then raise exception 'Sent delivery was reclaimed'; end if;
end $verify$;
rollback;
select 'PASS: RLS, delivery lease and sent-event deduplication; synthetic data rolled back' as result;
