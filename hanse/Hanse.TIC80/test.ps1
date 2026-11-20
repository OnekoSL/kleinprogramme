param([switch]$Native)
$ErrorActionPreference = 'Stop'
& python (Join-Path $PSScriptRoot 'tests\run.py')
if ($LASTEXITCODE -ne 0) { throw 'Lua-Regelpruefungen fehlgeschlagen.' }
if ($Native) {
    & python (Join-Path $PSScriptRoot 'tests\runtime.py')
    if ($LASTEXITCODE -ne 0) { throw 'TIC-80-Laufzeitpruefungen fehlgeschlagen.' }
}
