-- NoteTasker 1.4: run once in YOUR Supabase project's SQL Editor.
-- Private per-user data; the app uses only a public publishable/anon key.
begin;
create table if not exists public.notetasker_heads (
 user_id uuid primary key references auth.users(id) on delete cascade,
 revision bigint not null default 0
);
create table if not exists public.notetasker_items (
 user_id uuid not null references auth.users(id) on delete cascade,
 id text not null check (id ~ '^[a-f0-9]{32}$'),
 version bigint not null check (version > 0),
 payload text not null default '' check (octet_length(payload) <= 1000000),
 deleted boolean not null default false,
 primary key(user_id,id)
);
create index if not exists notetasker_changes on public.notetasker_items(user_id,version);
alter table public.notetasker_heads enable row level security;
alter table public.notetasker_items enable row level security;
revoke all on public.notetasker_heads from anon,authenticated;
revoke all on public.notetasker_items from anon,authenticated;
grant select on public.notetasker_items to authenticated;
drop policy if exists notetasker_read_own on public.notetasker_items;
create policy notetasker_read_own on public.notetasker_items for select to authenticated using (user_id=(select auth.uid()));
create or replace function public.notetasker_write(p_id text,p_expected bigint,p_payload text,p_deleted boolean)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare u uuid := auth.uid(); r public.notetasker_items%rowtype; sequence_number bigint;
begin
 if u is null then raise exception 'Authentication required' using errcode='42501'; end if;
 if p_id is null or p_id !~ '^[a-f0-9]{32}$' or p_expected is null or p_expected<0 or p_deleted is null or p_payload is null or octet_length(p_payload)>1000000 then raise exception 'Invalid payload'; end if;
 -- The per-user lock stays held until COMMIT. Pull cursors therefore cannot
 -- skip a lower revision that commits after a higher revision for this user.
 insert into public.notetasker_heads(user_id) values(u) on conflict do nothing;
 select revision into sequence_number from public.notetasker_heads where user_id=u for update;
 select * into r from public.notetasker_items where user_id=u and id=p_id;
 if (found and r.version<>p_expected) or (not found and p_expected<>0) then
  if r.id is null then raise exception 'Unknown base revision'; end if;
  return jsonb_build_object('accepted',false,'id',r.id,'version',r.version,'payload',r.payload,'deleted',r.deleted);
 end if;
 sequence_number:=sequence_number+1;
 update public.notetasker_heads set revision=sequence_number where user_id=u;
 insert into public.notetasker_items(user_id,id,version,payload,deleted) values(u,p_id,sequence_number,case when p_deleted then '' else p_payload end,p_deleted)
 on conflict(user_id,id) do update set version=excluded.version,payload=excluded.payload,deleted=excluded.deleted
 returning * into r;
 return jsonb_build_object('accepted',true,'id',r.id,'version',r.version,'payload',r.payload,'deleted',r.deleted);
end $$;
revoke all on function public.notetasker_write(text,bigint,text,boolean) from public,anon;
grant execute on function public.notetasker_write(text,bigint,text,boolean) to authenticated;
insert into storage.buckets(id,name,public,file_size_limit,allowed_mime_types)
 values('notetasker','notetasker',false,26214400,array['image/png'])
 on conflict(id) do update set public=false,file_size_limit=26214400,allowed_mime_types=array['image/png'];
drop policy if exists notetasker_images_read on storage.objects;
drop policy if exists notetasker_images_insert on storage.objects;
drop policy if exists notetasker_images_update on storage.objects;
create policy notetasker_images_read on storage.objects for select to authenticated using (bucket_id='notetasker' and (storage.foldername(name))[1]=(select auth.uid())::text);
create policy notetasker_images_insert on storage.objects for insert to authenticated with check (bucket_id='notetasker' and (storage.foldername(name))[1]=(select auth.uid())::text);
create policy notetasker_images_update on storage.objects for update to authenticated using (bucket_id='notetasker' and (storage.foldername(name))[1]=(select auth.uid())::text) with check (bucket_id='notetasker' and (storage.foldername(name))[1]=(select auth.uid())::text);
commit;
