-- Additive Web Push setup. Does not change notes, images, accounts or sync RPCs.
begin;
create table if not exists public.notetasker_push_devices (
 id uuid primary key default gen_random_uuid(),
 user_id uuid not null references auth.users(id) on delete cascade,
 endpoint text not null unique, p256dh text not null, auth text not null,
 created_at timestamptz not null default now(), updated_at timestamptz not null default now(),
 last_test_at timestamptz
);
create index if not exists notetasker_push_device_owner on public.notetasker_push_devices(user_id);
create table if not exists public.notetasker_push_deliveries (
 id uuid primary key default gen_random_uuid(),
 device_id uuid not null references public.notetasker_push_devices(id) on delete cascade,
 task_id text not null, occurrence text not null,
 status text not null default 'sending' check(status in ('sending','sent','retry','cancelled','failed')),
 attempts int not null default 1, lease_until timestamptz not null default now()+interval '3 minutes',
 retry_at timestamptz not null default now(), sent_at timestamptz, code int,
 created_at timestamptz not null default now(), unique(device_id,task_id,occurrence)
);
create table if not exists public.notetasker_push_health (
 id int primary key check(id=1), tick_at timestamptz, scanned int not null default 0, sent int not null default 0
);
insert into public.notetasker_push_health(id) values(1) on conflict do nothing;
alter table public.notetasker_push_devices enable row level security;
alter table public.notetasker_push_deliveries enable row level security;
alter table public.notetasker_push_health enable row level security;
revoke all on public.notetasker_push_devices,public.notetasker_push_deliveries,public.notetasker_push_health from public,anon,authenticated;
grant all on public.notetasker_push_devices,public.notetasker_push_deliveries,public.notetasker_push_health to service_role;
create or replace function public.notetasker_push_claim(p_device uuid,p_task text,p_occurrence text)
returns uuid language sql security definer set search_path='' as $$
 insert into public.notetasker_push_deliveries(device_id,task_id,occurrence) values(p_device,p_task,p_occurrence)
 on conflict(device_id,task_id,occurrence) do update
 set status='sending',attempts=public.notetasker_push_deliveries.attempts+1,lease_until=now()+interval '3 minutes'
 where public.notetasker_push_deliveries.status in ('sending','retry')
 and public.notetasker_push_deliveries.lease_until<now()
 and public.notetasker_push_deliveries.retry_at<=now()
 and public.notetasker_push_deliveries.attempts<6
 returning id;
$$;
revoke all on function public.notetasker_push_claim(uuid,text,text) from public,anon,authenticated;
grant execute on function public.notetasker_push_claim(uuid,text,text) to service_role;
commit;
