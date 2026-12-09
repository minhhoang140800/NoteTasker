# NoteTasker PWA 3.0.0 (đang phát triển)

Các thay đổi đã kiểm tra: nhận diện ngày giờ chặt hơn, Enter xuống dòng trong nội dung, hoàn tác xoá trong 8 giây, IndexedDB lưu từng mục và Web Push dò lại tối đa 6 giờ. `result.md` ghi rõ các phần chưa hoàn thành trước khi phát hành.

Mobile web companion for NoteTasker Windows 2.4.0. Buildless HTML/CSS/ES modules, no third-party scripts, fonts, analytics, or runtime dependencies. Install on iPhone with Safari → Share → Add to Home Screen. iOS 16.4 or later is the intended minimum; testing here uses a desktop browser at phone widths, not physical iOS hardware.

## Features

- Six light/dark/system themes, Lilac by default. Inline multiline notes with autosave, independent blank titles, H1/H2/bullets, pasted/picked PNG/JPEG images, groups, pinned notes, three-line previews.
- Note ordering with touch drag handles in Sắp xếp note. Chọn nhiều mục or long press enters selection; batch pin/delete. Notes edited or created later return above manual ranks, after pinned items.
- Tasks, completed tasks, calendar with Vietnamese UTC+7 lunar dates and day agenda, recurrence editor, reminder history while the app is open, common Vietnamese/English date expressions.
- IndexedDB data and image cache, account-isolated offline journal, service-worker app shell. Login restores local account data while offline; changes queue until the network returns.
- Uses the same preconfigured Supabase public endpoint and publishable key as Windows. The Singapore project must have the supplied SQL setup. Server RLS is the access boundary. Passwords are never persisted. Session tokens are saved in IndexedDB, never included in exports or the service-worker cache.

## Wire compatibility

`notetasker_items` contains the original .NET XML Note payload. Writes use `notetasker_write` with compare-and-swap versions. Unknown XML elements, unedited RTF, image references, 64-bit manual ranks and seven-decimal DateTime values are retained. New mobile XML is accepted by the Windows serializer. Recurring history IDs use the same SHA-256 prefix and .NET tick values as Windows. Concurrent edits retain a conflict copy. An upload acknowledgement cannot clear text edited during a pending request.

RTF display on mobile is simplified to text, common headings and bullets. An unedited body retains its original RTF exactly. Editing complex imported RTF on mobile regenerates a simpler RTF representation; use Windows for complex formatting. Image attachments remain separate PNG files in the existing private bucket.

## Server reminders

Web Push is implemented by the authenticated Supabase Edge Function and a one-minute pg_cron job. See [WEBPUSH.md](WEBPUSH.md) for setup, validation and delivery limits. The PWA exposes enable/test/disable controls and scheduler health in Settings. Real iPhone delivery still requires a Home Screen installation, permission and an on-device test. Suspended clients do not continuously sync; tasks must reach the server before closing their creating app.

## Development and tests

Run `node preview.mjs` from this directory. Preview binds only 127.0.0.1:4173. Run `node --test tests/model.test.mjs`. Open `/__qa/browser.html` for transport/IndexedDB/XML tests and `/__qa/ui.html` for real app interaction tests in a phone-width iframe. Tests use only synthetic records and mocked remotes; no user account is created or logged in.

Fixtures compare 3,653 Vietnamese lunar dates and 600 recurrence cases with the compiled Windows 2.0 implementation. Local browser tests exercise XML compatibility, account separation, attachments, offline changes, conflicts, editing during upload, and editor flush hooks. UI tests cover multiline autosave, duplicate flush prevention, empty title, selection and responsive calendar/settings. `/__qa` is a preview-server route; these files are not included in deployed static assets.

## Hosting

Only `dist/` is deployed. `.openai/hosting.json` retains the Sites project identity and static configuration. The initial Site remains owner-private: ChatGPT sign-in can precede the separate NoteTasker/Supabase login. No user notes, photos, passwords, tokens or local runtime data are in the source/deployment archive. The configured Supabase publishable key is intentionally public and grants no privileged server access.

To host elsewhere, publish the contents of `dist/` at the HTTPS origin root, serve JS as JavaScript and `.webmanifest` as JSON/manifest JSON. No build or server-side environment variables are required. Do not cache authenticated Supabase responses in a proxy or service worker. Keep account data protected by existing Supabase RLS policies.

## Lunar attribution

Vietnamese lunar calculation adapted from Ho Ngoc Duc's published algorithms. Copyright (c) 2006 Ho Ngoc Duc. All Rights Reserved. Permission to use, copy, modify, and redistribute this software and its documentation for personal, non-commercial use is hereby granted provided that this copyright notice and appropriate documentation appears in all copies.

Source: https://www.informatik.uni-leipzig.de/~duc/amlich/calrules.html


## 2.0.1 sync interaction repair

Sync buttons now have at least 46px touch height, explicit labels, a persistent live status line, busy feedback, account item counts and a modal for manual failures. Concurrent sync taps join the active request and receive its result rather than silently returning. Authentication/HTTP failures and offline state remain distinguishable; no credentials or note content are logged. Manual sync from demo offers sign-in instead of silently doing nothing. Service-worker update checks run on boot; Settings refreshes when an update becomes ready. No backend notification sender was activated by this update.

Verification: existing 8 model/schedule suites pass; browser tests now have 30 assertions and UI tests 15 assertions, including touch geometry, demo feedback, duplicate sync taps, start/finish state and auth errors. Live account/iPhone-device sync remains unverified without the user's device/session.

## 2.1.0 project migration

Targets the Singapore project. Old sessions are retained under legacy-session but never sent to the new project. Sign in again with the same email; clone the old IndexedDB account into a project-qualified namespace, copy attachments before committing state, reset versions/cursor, queue live records, and retain the entire old namespace. A different email never imports another account. Existing target state prevents repeated imports. Installation instructions were removed from login and Settings.

Validation: 1,565 Windows checks; real local snapshot of 26 records migrated in an isolated copy with identical per-record state hashes. Real account login and read-only schema query succeeded; the new server had zero rows at inspection. Production records were not changed during validation. The later 2.2.0 release adds server Web Push; see WEBPUSH.md.


## 2.3.0 coordinated release
Persistent settings sections, immediate deletion, first-line headlines, boundary arrow keys, image copy/full viewer and stale composer-blur render guard. Desktop 2.3 introduces signed automatic updates; future releases publish the Windows signed package/manifest and PWA together under the same version. Existing iPhone Web Push registrations remain unchanged.

Home Screen icon fix (2.3.0 icon2): apple-touch-icon uses an opaque 180px PNG in public branding-only storage. Manifest icons use the same branding bucket to allow OS fetches without Site cookies. Site audience, user image storage, Windows release bucket, application version and Push registration remain unchanged. Do not upload user data to notetasker-branding.

## 2.4.0
History-backed navigation flushes edits before back; touch edge swipe returns one screen, excludes editing/dragging/modals and vertical gestures. Five-minute device/account-local deletion undo persists in IndexedDB, snapshots rich content/images/schedules and never overwrites a present record. Ctrl/Cmd+Z outside text inputs and an accessible Undo button restore a batch through the normal CAS sync journal. Expiry is checked on action and periodically in the UI. Six branded SVG/header/favicon variants and public PNG installation icons; iOS Home Screen icon replacement requires user re-add, not an automatic API. Theme-specific install manifests keep id / and encode initial theme once.
