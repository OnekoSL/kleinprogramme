param([switch]$Test, [int]$Campaigns = 200)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $cc65Root = $env:KAISER_CC65_DIR
    if (!$cc65Root) { $cc65Root = Join-Path $PSScriptRoot 'tools\cc65' }
    $viceRoot = $env:KAISER_VICE_DIR
    if (!$viceRoot) { $viceRoot = Join-Path $PSScriptRoot 'tools\vice' }

    $compiler = Join-Path $cc65Root 'bin\cl65.exe'
    $simulator = Join-Path $cc65Root 'bin\sim65.exe'
    $diskTool = Join-Path $viceRoot 'bin\c1541.exe'
    $requiredTools = @($compiler, $diskTool)
    if ($Test) { $requiredTools += $simulator }
    foreach ($requiredTool in $requiredTools) {
        if (!(Test-Path -LiteralPath $requiredTool -PathType Leaf)) {
            throw "Werkzeug fehlt: $requiredTool. Siehe docs/ENTWICKLUNG.md."
        }
    }

    New-Item -ItemType Directory -Force -Path build,dist | Out-Null
    $core = @('src\rules.c','src\ai.c','src\save.c')
    & $compiler -t c64 -Oirs -I src -Wl '-D,__STACKSIZE__=$1000' -m build\kaiser3.map -Ln build\kaiser3.lbl -o dist\kaiser3.prg @core src\disk.c src\main.c
    if ($LASTEXITCODE -ne 0) { throw 'C64-Build fehlgeschlagen.' }
    $labels = Get-Content -LiteralPath build\kaiser3.lbl
    $startMatch = [regex]::Match(($labels -join "`n"), '(?m)^al\s+([0-9A-Fa-f]+)\s+\.__BSS_RUN__')
    $sizeMatch = [regex]::Match(($labels -join "`n"), '(?m)^al\s+([0-9A-Fa-f]+)\s+\.__BSS_SIZE__')
    if (!$startMatch.Success -or !$sizeMatch.Success) { throw 'BSS-Symbole fehlen.' }
    $bssEnd = [Convert]::ToInt32($startMatch.Groups[1].Value,16) + [Convert]::ToInt32($sizeMatch.Groups[1].Value,16)
    $gap = 0xD000 - $bssEnd
    if ($gap -lt 4096) { throw "Weniger als 4 KB Stackabstand: $gap" }
    "BSS end: 0x$($bssEnd.ToString('X4')); gap to stack top: $gap bytes" | Tee-Object -FilePath build\memory.txt
    & $diskTool -format 'kaiser iii,k3' d64 dist\KaiserIII.d64 -write dist\kaiser3.prg 'kaiser iii' -list
    if ($LASTEXITCODE -ne 0) { throw 'D64-Erzeugung fehlgeschlagen.' }
    $artifactHashes = Get-FileHash -LiteralPath dist\kaiser3.prg,dist\KaiserIII.d64 -Algorithm SHA256
    $artifactHashes | Format-Table | Out-String | Set-Content -LiteralPath build\artifacts.txt
    $artifactHashes | ForEach-Object {
        $_.Hash.ToLowerInvariant() + '  ' + [System.IO.Path]::GetFileName($_.Path)
    } | Set-Content -LiteralPath dist\SHA256SUMS -Encoding ascii
    if ($Test) {
        & $compiler -t sim6502 -Oirs -I src -m build\tests.map -o build\tests.prg @core tests\test.c
        if ($LASTEXITCODE -ne 0) { throw 'Test-Build fehlgeschlagen.' }
        & $simulator build\tests.prg "$Campaigns" | Tee-Object -FilePath build\tests.txt
        if ($LASTEXITCODE -ne 0) { throw 'Tests fehlgeschlagen.' }
    }
} finally { Pop-Location }
