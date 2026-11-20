$ErrorActionPreference = 'Stop'
$taskRuntime = Join-Path $PSScriptRoot 'runtime\1.3.1\tic80.exe'
$taskCartridge = Join-Path $PSScriptRoot 'dist\hanse.tic'
if (-not (Test-Path -LiteralPath $taskRuntime)) { throw 'Portable TIC-80-Laufzeit fehlt; siehe README.' }
if (-not (Test-Path -LiteralPath $taskCartridge)) { throw 'Cartridge fehlt; zuerst build.ps1 ausfuehren.' }
$taskFilesystem = Join-Path $PSScriptRoot 'runtime\user'
New-Item -ItemType Directory -Force -Path $taskFilesystem | Out-Null
& $taskRuntime $taskCartridge '--soft' '--skip' '--scale=4' "--fs=$taskFilesystem"
if ($LASTEXITCODE -ne 0) { throw "TIC-80 wurde mit Fehlercode $LASTEXITCODE beendet." }
