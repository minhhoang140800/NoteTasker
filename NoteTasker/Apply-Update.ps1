param([int]$AppPid,[string]$Target,[string]$Package,[string]$ExpectedHash,[switch]$Restart)
$ErrorActionPreference='Stop'
$targetPath=[IO.Path]::GetFullPath($Target)
$basePath=[IO.Path]::GetDirectoryName($targetPath)
$updateRoot=[IO.Path]::GetFullPath((Join-Path $basePath '.updates'))
$packagePath=[IO.Path]::GetFullPath($Package)
if([IO.Path]::GetFileName($targetPath) -ne 'NoteTasker.exe' -or -not $packagePath.StartsWith($updateRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or $ExpectedHash -notmatch '^[a-fA-F0-9]{64}$'){exit 2}
$resultPath=Join-Path $updateRoot 'result.txt'
$backupExe=Join-Path $updateRoot ('previous-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.exe')
$temporary=$targetPath+'.update-new'
try {
 $process=Get-Process -Id $AppPid -ErrorAction SilentlyContinue
 if($process){if($process.Path -ne $targetPath){throw 'Wrong process'};Wait-Process -Id $AppPid -Timeout 90}
 if((Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash -ne $ExpectedHash){throw 'Package integrity failed'}
 $dataPath=Join-Path $basePath 'data'
 $backupData=[IO.Path]::GetFullPath((Join-Path $updateRoot ('backups/'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'/data')))
 if(-not $backupData.StartsWith($updateRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Unsafe backup path'}
 if(Test-Path -LiteralPath $dataPath){New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($backupData)) -Force | Out-Null;Copy-Item -LiteralPath $dataPath -Destination $backupData -Recurse}
 Copy-Item -LiteralPath $packagePath -Destination $temporary
 Move-Item -LiteralPath $targetPath -Destination $backupExe
 try{Move-Item -LiteralPath $temporary -Destination $targetPath}catch{Move-Item -LiteralPath $backupExe -Destination $targetPath;throw}
 Set-Content -LiteralPath $resultPath -Value 'Updated successfully' -Encoding UTF8
 if($Restart){Start-Process -FilePath $targetPath -WorkingDirectory $basePath}
}catch{
 Set-Content -LiteralPath $resultPath -Value ('Update failed: '+$_.Exception.Message) -Encoding UTF8
 if($Restart -and (Test-Path -LiteralPath $targetPath)){Start-Process -FilePath $targetPath -WorkingDirectory $basePath}
 exit 1
}
