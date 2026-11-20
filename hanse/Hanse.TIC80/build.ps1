param([switch]$AssembleOnly)
$ErrorActionPreference = 'Stop'
$taskArguments = @((Join-Path $PSScriptRoot 'tools\build.py'))
if ($AssembleOnly) { $taskArguments += '--assemble-only' }
& python @taskArguments
if ($LASTEXITCODE -ne 0) { throw 'TIC-80 Build fehlgeschlagen.' }
