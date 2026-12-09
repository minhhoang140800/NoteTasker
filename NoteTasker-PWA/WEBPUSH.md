# NoteTasker PWA 2.2.0 — Web Push

The Supabase project is `cqyxzvcunzisyseaxisp` in Singapore. Windows 2.1.0 already writes the compatible XML model; it does not need to stay running after a task reports synced.

## Deployed components

- `notetasker-push` Edge Function: authenticates browser requests with Supabase Auth, registers/revokes per-device subscriptions, and sends rate-limited test messages. Cron uses an independent random secret in Supabase Vault and Edge secrets. No service role key is included in the app or deployment assets.
- `notetasker-webpush-minute`: pg_cron runs every minute through pg_net. The function checks the current task version before sending, skips completed/deleted tasks, supports UTC+7 schedules, advance reminders, snooze, weekly/monthly/yearly/lunar/nth-weekday recurrence, and continues recurring reminders without waiting for an open client to advance them.
- Separate private device/delivery/heartbeat tables. Authenticated/anonymous clients cannot directly read subscriptions or claim deliveries. Delivery leases and unique occurrence keys prevent overlapping cron jobs from sending the same occurrence concurrently. Expired provider endpoints are removed; transient failures retry within the ten-minute catch-up window. Stale notifications expire after five minutes at the push service.
- PWA Settings: enable notifications, send a test, disable for this device, and show scheduler health. Permission is requested directly from the tap. Logging out revokes the browser subscription even if the network is unavailable.

## Use on iPhone

Update the PWA in Settings. Open NoteTasker from its Home Screen icon, sign in, select Settings → Bật thông báo, accept the iOS prompt, then select Gửi thử. Close the app and create a task at least 2–3 minutes ahead on either device; wait for “Đã đồng bộ” on the creating device.

The scheduler checks once per minute; this is not an exact-second alarm. iOS notification permissions, Focus, connectivity and push service delivery affect arrival. A task that has never left an offline/closed device cannot be known to the server. This feature does not make a suspended iOS PWA execute continuous background sync.

## Verification

Node tests cover client permission timing/revocation, XML parsing, malicious endpoints, UTC+7 due times, advance/snooze and recurrence. Server recurrence matches 600 Windows schedule fixtures and 3,653 lunar dates using UTC arithmetic independent of the host timezone. Deno type checks pass. Browser QA covers sync integrity and phone-sized UI.

Live verification uses the authorized NoteTasker account without editing its notes: config authentication, direct-table RLS denial, temporary synthetic registration/unregistration and an Apple provider probe. The deliberately fake endpoint is rejected by Apple with HTTP 400; this verifies the server reached the provider, not that an iPhone received a notification. A real device must grant permission and confirm receipt of Gửi thử.

## Source and keys

`supabase/WEBPUSH.sql` is additive and does not modify notes or the existing sync RPC. `supabase/CRON-TEMPLATE.sql` contains placeholders only. Signing and cron keys are outside the repository under `work/private-webpush/`; retain them privately and do not rotate the signing key casually because existing devices would need re-enrollment. The generated single-file bundle is for Supabase's editor; edit the source modules and regenerate it with bundle-push.py. Replace editor contents using Select All/Paste and verify the full buffer before deploying.
