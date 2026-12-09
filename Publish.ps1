param(
  [string]$Version = "",
  [string]$Message = "",
  [switch]$NoPush
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$programCs = Join-Path $root 'NoteTasker\Program.cs'
$pwaAppJs  = Join-Path $root 'NoteTasker-PWA\dist\app.js'
$buildPs1  = Join-Path $root 'NoteTasker\build.ps1'
$builtExe  = Join-Path $root 'NoteTasker\NoteTasker.exe'
$outDir    = Join-Path $root 'dist-release'

# 1. Read current version from Program.cs
$progText = Get-Content -LiteralPath $programCs -Raw
if ($progText -notmatch 'AssemblyVersion\("(\d+\.\d+\.\d+)(?:\.\d+)?"\)') {
  throw "Khong doc duoc AssemblyVersion trong $programCs"
}
$curStr = $matches[1]
$curVer = [version]$curStr

# 2. Compare with latest GitHub release
$ghTag = ""
try {
  $ghTag = (gh release view --json tagName --jq .tagName 2>$null).Trim()
} catch { $ghTag = "" }

if ($Version) {
  $targetStr = $Version.TrimStart('v')
  if ($targetStr -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version phai co dang X.Y.Z (vi du: 3.1.1)"
  }
} else {
  $targetVer = $curVer
  if ($ghTag -match '^v?(\d+\.\d+\.\d+)$') {
    $ghVer = [version]$matches[1]
    if ($curVer -le $ghVer) {
      $targetVer = [version]::new($ghVer.Major, $ghVer.Minor, $ghVer.Build + 1)
    }
  }
  $targetStr = "$($targetVer.Major).$($targetVer.Minor).$($targetVer.Build)"
}

$tag = "v$targetStr"
Write-Host "Phien ban hien tai: $curStr | GitHub moi nhat: $(if($ghTag){$ghTag}else{'chua co'}) | Ban se publish: $targetStr ($tag)" -ForegroundColor Cyan

# 3. Sync version across project files
if ($targetStr -ne $curStr) {
  $progUpdated = $progText `
    -replace 'AssemblyVersion\("[^"]+"\)', "AssemblyVersion(`"$targetStr.0`")" `
    -replace 'AssemblyFileVersion\("[^"]+"\)', "AssemblyFileVersion(`"$targetStr.0`")"
  Set-Content -LiteralPath $programCs -Value $progUpdated -NoNewline

  if (Test-Path -LiteralPath $pwaAppJs) {
    $pwaText = Get-Content -LiteralPath $pwaAppJs -Raw
    $pwaUpdated = $pwaText -replace 'NoteTasker \d+\.\d+\.\d+ · PWA', "NoteTasker $targetStr · PWA"
    Set-Content -LiteralPath $pwaAppJs -Value $pwaUpdated -NoNewline
  }
  Write-Host "Da dong bo version -> $targetStr" -ForegroundColor Green
}

# 4. Build Windows release locally
Write-Host "Dang build NoteTasker $targetStr..." -ForegroundColor Yellow
& powershell -NoProfile -ExecutionPolicy Bypass -File $buildPs1
if ($LASTEXITCODE -ne 0) { throw "Build that bai (exit code $LASTEXITCODE)" }

# 5. Package exe, zip and sha256 locally
if (Test-Path -LiteralPath $outDir) { Remove-Item -LiteralPath $outDir -Recurse -Force }
New-Item -ItemType Directory -Path $outDir | Out-Null

$exeAsset = Join-Path $outDir "NoteTasker-$targetStr.exe"
$zipAsset = Join-Path $outDir "NoteTasker-$targetStr-Windows.zip"
$shaAsset = Join-Path $outDir "NoteTasker-$targetStr.sha256"

Copy-Item -LiteralPath $builtExe -Destination $exeAsset -Force

$stageDir = Join-Path $outDir 'stage'
New-Item -ItemType Directory -Path $stageDir | Out-Null
Copy-Item -LiteralPath $builtExe -Destination (Join-Path $stageDir 'NoteTasker.exe') -Force
foreach ($extra in @('Update-NoteTasker.bat', 'NoteTasker\HUONG-DAN.txt')) {
  $src = Join-Path $root $extra
  if (Test-Path -LiteralPath $src) {
    Copy-Item -LiteralPath $src -Destination (Join-Path $stageDir (Split-Path -Leaf $src)) -Force
  }
}
Compress-Archive -Path "$stageDir\*" -DestinationPath $zipAsset -Force
Remove-Item -LiteralPath $stageDir -Recurse -Force

$hashes = @(
  "$((Get-FileHash -LiteralPath $exeAsset -Algorithm SHA256).Hash.ToLowerInvariant())  $(Split-Path -Leaf $exeAsset)"
  "$((Get-FileHash -LiteralPath $zipAsset -Algorithm SHA256).Hash.ToLowerInvariant())  $(Split-Path -Leaf $zipAsset)"
)
Set-Content -LiteralPath $shaAsset -Value ($hashes -join "`n") -Encoding Ascii

Write-Host "Da dong goi tai: $outDir" -ForegroundColor Green
Get-ChildItem -LiteralPath $outDir | Format-Table Name, Length -AutoSize

if ($NoPush) {
  Write-Host "Che do -NoPush: da bo qua git push va GitHub Release." -ForegroundColor Yellow
  exit 0
}

# 6. Commit & push source (no binaries)
$commitMsg = if ($Message) { $Message } else { "chore(release): publish $tag" }
git -C $root add -A
$staged = git -C $root diff --cached --name-only
if ($staged) {
  git -C $root commit -m $commitMsg
  if ($LASTEXITCODE -ne 0) { throw "git commit that bai" }
}
git -C $root push origin main
if ($LASTEXITCODE -ne 0) { throw "git push that bai" }

# 7. Create or update GitHub Release immediately
$exists = $false
try {
  gh release view $tag 2>$null | Out-Null
  if ($LASTEXITCODE -eq 0) { $exists = $true }
} catch { $exists = $false }

$notes = if ($Message) { $Message } else { "Release NoteTasker $tag (Windows + PWA)" }
if ($exists) {
  Write-Host "Tag $tag da ton tai, dang upload de asset..." -ForegroundColor Yellow
  gh release upload $tag $exeAsset $zipAsset $shaAsset --clobber
} else {
  Write-Host "Dang tao GitHub Release $tag va upload asset..." -ForegroundColor Yellow
  gh release create $tag $exeAsset $zipAsset $shaAsset --title "NoteTasker $tag" --notes $notes
}
if ($LASTEXITCODE -ne 0) { throw "gh release that bai" }

Write-Host "Publish thanh cong $tag!" -ForegroundColor Green
