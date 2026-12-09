@echo off
chcp 65001 >nul
title Cap nhat NoteTasker tu GitHub

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12;" ^
  "$ErrorActionPreference = 'Stop';" ^
  "$repo = 'minhhoang140800/NoteTasker';" ^
  "$target = $null;" ^
  "$proc = Get-Process -Name NoteTasker -ErrorAction SilentlyContinue | Select-Object -First 1;" ^
  "if ($proc -and $proc.Path) { $target = $proc.Path }" ^
  "if (-not $target) {" ^
  "  try {" ^
  "    $reg = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name NoteTasker -ErrorAction SilentlyContinue).NoteTasker;" ^
  "    if ($reg -match '\"([^\"]+NoteTasker\.exe)\"') { if (Test-Path $matches[1]) { $target = $matches[1] } }" ^
  "  } catch {}" ^
  "}" ^
  "if (-not $target) {" ^
  "  $local = Join-Path '%~dp0' 'NoteTasker.exe';" ^
  "  if (Test-Path $local) { $target = $local }" ^
  "}" ^
  "if (-not $target) { Write-Host 'Khong tim thay NoteTasker.exe dang chay hoac trong thu muc nay.' -ForegroundColor Red; exit 1 }" ^
  "Write-Host ('Tim thay NoteTasker tai: ' + $target) -ForegroundColor Cyan;" ^
  "Write-Host 'Dang kiem tra ban moi nhat tren GitHub...';" ^
  "$rel = Invoke-RestMethod -Uri ('https://api.github.com/repos/' + $repo + '/releases/latest') -Headers @{ 'User-Agent' = 'NoteTasker-Updater' };" ^
  "$asset = $rel.assets | Where-Object { $_.name -like '*.exe' } | Select-Object -First 1;" ^
  "if (-not $asset) { Write-Host 'Khong tim thay file .exe trong GitHub Release moi nhat.' -ForegroundColor Red; exit 1 }" ^
  "Write-Host ('Dang tai ' + $asset.name + ' (' + $rel.tag_name + ')...') -ForegroundColor Yellow;" ^
  "$tmp = $target + '.tmp';" ^
  "Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tmp -UseBasicParsing;" ^
  "if ((Get-Item $tmp).Length -lt 100000) { Remove-Item $tmp -Force; throw 'File tai ve khong hop le.' }" ^
  "Write-Host 'Dang dong NoteTasker cu...';" ^
  "Get-Process -Name NoteTasker -ErrorAction SilentlyContinue | Stop-Process -Force;" ^
  "Start-Sleep -Milliseconds 800;" ^
  "if (Test-Path $target) { Copy-Item -LiteralPath $target -Destination ($target + '.bak') -Force }" ^
  "Move-Item -LiteralPath $tmp -Destination $target -Force;" ^
  "$ver = (Get-Item $target).VersionInfo.FileVersion;" ^
  "Write-Host ('Cap nhat thanh cong len phien ban ' + $ver + '!') -ForegroundColor Green;" ^
  "Start-Process -FilePath $target;"

echo.
pause
