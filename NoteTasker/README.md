# NoteTasker 3.0.0

Native x86 Windows Forms, .NET Framework 4.8+, Windows 10/11 for the
built-in winsqlite3.dll importer. No external runtime DLL, browser or installer.

Build with ./build.ps1. Standard Framework references include System.Net.Http,
System.Web.Extensions (JSON), System.Security (DPAPI), Windows Forms, Drawing,
XML and Core. Network classes are used only for optional Supabase sync.

Build produces NoteTasker.exe (release, no tests) and NoteTasker.Tests.exe (SELFTEST define).
Run NoteTasker.Tests.exe --self-test <absolute-report-path> for regression tests;
--render-preview <absolute-directory> for hidden screenshots;
--benchmark <absolute-directory> for hidden UI memory measurements;
--benchmark-sync <absolute-directory> for a hidden list UI with 1,000 tasks,
a local journal, simulated uploads and HTTP/JSON adapter initialization.

Sync journal and notes are persisted in the same atomic XML replacement.
Private Supabase RPC uses per-user CAS and a transaction-held revision lock.
Credentials are Windows-user DPAPI protected, never passwords or service keys.
See THIET-LAP-SUPABASE.sql and BAT-DONG-BO-VA-NHAP-STICKY-NOTES.txt.
No live service or account is provisioned by the build; tests use synthetic
local services and HTTP handlers. RLS SQL has not been run on a hosted project.

Sticky importer uses read-only SQLite source access and SQLite backup API,
previews data, and preserves backups. It does not read OneNote caches/PST or
implement continuous two-way sync with Microsoft. CSV/TXT are additional inputs.
No user Sticky Notes database is bundled or accessed by tests.

The app and lunar component are for personal, non-commercial use.
See HUONG-DAN.txt for the retained Ho Ngoc Duc lunar copyright/license notice.
iPhone and Android clients are not included.

1.5: preconfigured public Supabase project, email/password sign-in, top Note/Task tabs,
RichEdit multiline note windows with separate images and normalized RTF persistence,
context menus and vector pin glyph. See HUONG-DAN.txt for current end-user instructions.
Legacy setup guide remains as a reference; it is not required in the portable package.

1.5.1: owner-scoped context menu lifetime (no disposal in Closed), persistent
right detail column, inline multiline draft and right note editor, idempotent
double-click topmost windows, deletion closes all editors without resurrection.

1.6: warm amber/cream palette and multiresolution icon, compact matching inputs,
focus-expanded draft with auto-save/finish on outside focus, no add/image buttons,
Note groups (membership in optional backwards-compatible XML/hash field; empty
group registry local), gear settings, single-line content without duplicate title.
All PCs should use 1.6 to preserve the new group metadata.

1.7: white/lavender palette, compact tabs, resize invalidation on drawn controls,
adaptive main/detail layout, full-width calendar with five/six rows and day overflow,
full text hover and expanded selection, optional UTC edit timestamp in XML/hash,
empty-note durable deletion, owner-scoped menu lifecycle preserved, consistent
confirmation/menu styling and pin icons. No schema migration is required.

1.7.1: list-width equal tabs with matching hit regions; vector-drawn sidebar brand,
13 supersampled ICO frames embedded for exact-size title/tray icons at common DPIs.

2.3.0: coordinated Windows/PWA release. Persistent settings section navigation,
immediate deletion, boundary arrow behavior, independent first-line headlines,
live note previews, normalized task newlines, cached RichText reload state,
saved list/detail splitter ratio, image copy/full viewer. RSA/SHA256 signed
release metadata over authenticated SG storage, automatic verified downloads,
backup/install on exit and one-time standalone upgrade launcher.
See RELEASE-PROCEDURE.md for required dual-platform publication.

2.4.0: five-minute deletion snapshots are device-local in notes.xml, restored with original IDs and full content through the normal CAS journal; pending image references are protected during startup cleanup. Ctrl+Z outside text undo, plus Undo button. Runtime window/tray/brand icons follow theme; optional managed Desktop shortcut points at a nine-resolution theme ICO. The executable resource icon stays fixed and the signed executable is never modified to change theme.

3.0.0: text edits never re-parse a task schedule; stricter natural-language rules (hour must touch "h",
"nhạc"/"RAM"/"1/2 kg" excluded, "rằm" needs diacritics); Task tab always creates a task; live parse preview.
Enter is a newline in note/task bodies (Ctrl+Enter finishes). Emptied notes are deleted only on leave with
an empty title. Undo bar for ~10 s after deletion. Unticked recurring tasks remind at every later occurrence
(device-local LastOccurrence, excluded from the sync payload); unticking a recurring history entry undoes that
completion. Reminder queue popup with Complete / Snooze (10 min, 1 h, tomorrow) / Open. Sync skips and reports
items that cannot be sent instead of blocking the queue; conflict copies keep their kind. No per-run sync.ok
log; fatal errors log a stack. .updates pruned at startup; result.txt reported. List keyboard navigation,
bulk complete/reschedule/move, Ctrl+F, search filter, single-click tray, image file drop into notes.
Tests are excluded from the shipped exe. Wire format is unchanged and compatible with 2.6.x clients.
