# NoteTasker release procedure

Headless publication from the task root:
- `work/Release-NoteTasker.ps1 -Action Validate` checks access without exposing credentials.
- `work/Release-NoteTasker.ps1 -Action DeployFunction` deploys the prepared push bundle through the Management API.
- `work/Release-NoteTasker.ps1 -Action UploadWindows -Version 2.6.0` verifies the signed local artifacts, publishes the immutable versioned binary, verifies its download, then publishes and verifies latest.json.

The scoped PAT is supplied by the user and retained only as a Windows DPAPI-encrypted SecureString under `%LOCALAPPDATA%/NoteTaskerRelease`. Never include it, API key values, pairing files, or private signing keys in source or release archives. API key values are read into memory only. No browser control is required for release publication. Sites continues to use its source helper and native publishing tools.

Publish both Windows and iOS/PWA with the same version on each release.
1. Build Windows, run self-test and updater sandbox tests, check package FileVersion. Keep personal data out of artifacts.
2. Hash versioned exe with SHA-256, sign payload using the DPAPI key retained outside source. Never rotate the pinned public key silently; retain the signing key with appropriate backup.
3. Upload Windows versioned exe first, then signed latest.json to the private notetasker-releases/windows bucket. Authenticated clients have read-only release access; uploads remain admin-only. Verify authenticated download hash and anonymous denial.
4. Bump PWA version and service worker cache. Run Node and browser QA, including edit/navigation regression and existing Web Push tests.
5. Publish owner-private Site through Sites workflow. Verify deployed version. Do not mark release complete unless both sides are available.
6. Native updater defaults to signed auto-download at startup and every six hours; installs on explicit tray Exit or Update and restart. Existing versions before 2.3 need the one-time updater executable.

The native installer backs up data and previous exe before replacement, checks downloaded hash again, waits for process exit, and rolls back exe on failed move. No auth token/password/admin key is shipped with releases. The private release signature is independent of Windows Authenticode signing.
