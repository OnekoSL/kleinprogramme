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
    $requiredTools = @($compiler, $diskTool, $simulator)
    foreach ($requiredTool in $requiredTools) {
        if (!(Test-Path -LiteralPath $requiredTool -PathType Leaf)) {
            throw "Werkzeug fehlt: $requiredTool. Siehe docs/ENTWICKLUNG.md."
        }
    }

    New-Item -ItemType Directory -Force -Path build,dist | Out-Null
    if (!(Get-Command node -ErrorAction SilentlyContinue)) { throw 'Node.js fehlt für die verlustfreie UI-Textkompression.' }
    node tools\pack-c64-text.mjs src\main.c build\main-packed.c build\ui-text-test.c
    if ($LASTEXITCODE -ne 0) { throw 'UI-Textkompression fehlgeschlagen.' }
    # Compile expected and packed text with the real C64 character map, then
    # run the decoder/formatter checks on sim65 before producing any artifact.
    & $compiler -t c64 -Ors -I src -c -o build\ui-text-test.o build\ui-text-test.c
    if ($LASTEXITCODE -ne 0) { throw 'C64-Texttest-Build fehlgeschlagen.' }
    & $compiler -t sim6502 -Ors -o build\ui-text-test.prg build\ui-text-test.o
    if ($LASTEXITCODE -ne 0) { throw 'Texttest-Link fehlgeschlagen.' }
    & $simulator build\ui-text-test.prg
    if ($LASTEXITCODE -ne 0) { throw 'C64-Text-/Formatvergleich fehlgeschlagen.' }
    'C64 character-map decoder and formatter comparisons PASS' | Tee-Object -FilePath build\ui-text-tests.txt
    $core = @('src\rules.c','src\ai.c','src\save.c')
    & $compiler -t c64 -Ors -I src -Wl '-D,__STACKSIZE__=$1000' -m build\kaiser3.map -Ln build\kaiser3.lbl -o dist\kaiser3.prg @core src\disk.c build\main-packed.c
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
        & $compiler -t sim6502 -Ors -I src -m build\tests.map -o build\tests.prg @core tests\test.c
        if ($LASTEXITCODE -ne 0) { throw 'Test-Build fehlgeschlagen.' }
        & $simulator build\tests.prg "$Campaigns" | Tee-Object -FilePath build\tests.txt
        if ($LASTEXITCODE -ne 0) { throw 'Tests fehlgeschlagen.' }
        & $compiler -t sim6502 -Ors -I src -o build\ai-tests.prg src\rules.c src\ai.c tests\test_ai.c
        if ($LASTEXITCODE -ne 0) { throw 'KI-Test-Build fehlgeschlagen.' }
        & $simulator build\ai-tests.prg | Tee-Object -FilePath build\ai-tests.txt
        if ($LASTEXITCODE -ne 0) { throw 'KI-Planungstests fehlgeschlagen.' }
        & $compiler -t sim6502 -Ors -I src -o build\actions-tests.prg src\rules.c src\ai.c tests\test_actions.c
        if ($LASTEXITCODE -ne 0) { throw 'Aktionstest-Build fehlgeschlagen.' }
        & $simulator build\actions-tests.prg | Tee-Object -FilePath build\actions-tests.txt
        if ($LASTEXITCODE -ne 0) { throw 'Aktionstests fehlgeschlagen.' }
    }
} finally { Pop-Location }
