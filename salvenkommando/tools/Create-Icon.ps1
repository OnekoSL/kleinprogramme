$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$assetDirectory = Join-Path $PSScriptRoot '..\src\Salvenkommando.App\Assets'
New-Item -ItemType Directory -Force -Path $assetDirectory | Out-Null
$bitmap = New-Object System.Drawing.Bitmap(64, 64)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#102B39'))
$pen = New-Object System.Drawing.Pen([System.Drawing.ColorTranslator]::FromHtml('#6DE1CE'), 4)
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$graphics.DrawEllipse($pen, 27, 9, 10, 10)
$graphics.DrawLine($pen, 32, 19, 32, 52)
$graphics.DrawLine($pen, 21, 27, 43, 27)
$graphics.DrawArc($pen, 13, 21, 38, 32, 0, 180)
$graphics.DrawLine($pen, 9, 41, 13, 37)
$graphics.DrawLine($pen, 13, 37, 18, 41)
$graphics.DrawLine($pen, 46, 41, 51, 37)
$graphics.DrawLine($pen, 51, 37, 55, 41)
$icon = [System.Drawing.Icon]::FromHandle($bitmap.GetHicon())
$stream = [System.IO.File]::Create((Join-Path $assetDirectory 'salvenkommando.ico'))
try { $icon.Save($stream) } finally { $stream.Dispose(); $icon.Dispose(); $pen.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
