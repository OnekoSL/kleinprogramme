param([switch]$TestOnly)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet run --project tests\Salvenkommando.Tests -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Die Spielregeltests sind fehlgeschlagen.' }
    if (-not $TestOnly) {
        dotnet publish src\Salvenkommando.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o release
        if ($LASTEXITCODE -ne 0) { throw 'Das Erstellen der Windows-Version ist fehlgeschlagen.' }
        Copy-Item -LiteralPath 'README.md' -Destination 'release\Anleitung.md'
        Write-Output "Fertig: $PSScriptRoot\release\Salvenkommando.exe"
    }
} finally { Pop-Location }
