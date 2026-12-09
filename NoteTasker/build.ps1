$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
# 3.0: app sources and test sources are built separately. NoteTasker.exe ships without tests;
# NoteTasker.Tests.exe contains the same app code plus the self-test suite (--self-test, --render-preview, --benchmark).
$app = @('Core.cs','DeleteJournal.cs','ThemeShortcut.cs','AppUpdates.cs','ReleaseUI.cs','V2UI.cs','BrandIcons.cs','VisualUI.cs','UI.cs','ScheduleUI.cs','Features.cs','ModernUI.cs','Sync.cs','StickyImport.cs','DataUI.cs','Program.cs')
$tests = @('ModernTests.cs','RedesignTests.cs','V2Tests.cs','Release240Tests.cs','SyncTests.cs','UpdateTests.cs','Release300Tests.cs')
$common = @('/nologo','/target:winexe','/platform:x86','/optimize+','/utf8output','/win32icon:NoteTasker.ico',
 '/resource:sounds\pop.wav,NoteTasker.Sound.Pop','/resource:sounds\complete.wav,NoteTasker.Sound.Complete',
 '/resource:NoteTasker.ico,NoteTasker.AppIcon','/resource:Apply-Update.ps1,NoteTasker.UpdateScript','/win32manifest:app.manifest',
 '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xml.dll','/r:System.Core.dll','/r:System.Net.Http.dll','/r:System.Web.Extensions.dll','/r:System.Security.dll')
& $compiler @common '/out:NoteTasker.exe' @app
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
& $compiler @common '/define:SELFTEST' '/out:NoteTasker.Tests.exe' @app @tests
if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
} finally { Pop-Location }
