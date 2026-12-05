param(
    [string]$OutDir = $PSScriptRoot
)

$ErrorActionPreference = 'Stop'

$srcDir  = $PSScriptRoot
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$icoPath = Join-Path $OutDir 'AwayScreenOff.ico'
$csPath  = Join-Path $srcDir 'AwayScreenOff.cs'
$exePath = Join-Path $OutDir 'AwayScreenOff.exe'
$csc     = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

# Generate a clean 64x64 / 32x32 ICO using System.Drawing if not present
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap 64, 64
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

# Rounded dark indigo background
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 14; $w = 60; $h = 60; $x = 2; $y = 2
$path.AddArc($x, $y, $r, $r, 180, 90)
$path.AddArc($x + $w - $r, $y, $r, $r, 270, 90)
$path.AddArc($x + $w - $r, $y + $h - $r, $r, $r, 0, 90)
$path.AddArc($x, $y + $h - $r, $r, $r, 90, 90)
$path.CloseFigure()

$bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point 0, 0),
    (New-Object System.Drawing.Point 64, 64),
    ([System.Drawing.Color]::FromArgb(255, 22, 28, 48)),
    ([System.Drawing.Color]::FromArgb(255, 11, 14, 26))
)
$g.FillPath($bgBrush, $path)
$borderPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(140, 110, 168, 254)), 2
$g.DrawPath($borderPen, $path)

# Crescent moon inside
$moonOuter = New-Object System.Drawing.Drawing2D.GraphicsPath
$moonOuter.AddEllipse(17, 15, 30, 30)
$moonRegion = New-Object System.Drawing.Region($moonOuter)
$moonCut = New-Object System.Drawing.Drawing2D.GraphicsPath
$moonCut.AddEllipse(26, 12, 26, 26)
$moonRegion.Exclude($moonCut)
$moonBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 147, 197, 253))
$g.FillRegion($moonBrush, $moonRegion)

# Small status dot (agent alive indicator)
$dotBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 52, 211, 153))
$g.FillEllipse($dotBrush, 42, 40, 8, 8)

$g.Dispose()
$bgBrush.Dispose(); $borderPen.Dispose(); $path.Dispose()
$moonOuter.Dispose(); $moonCut.Dispose(); $moonRegion.Dispose(); $moonBrush.Dispose(); $dotBrush.Dispose()

# Save as proper PNG-in-ICO container (supported natively since Windows Vista)
$pngStream = New-Object System.IO.MemoryStream
$bmp.Save($pngStream, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $pngStream.ToArray()
$pngStream.Dispose()
$bmp.Dispose()

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)   # Reserved
$bw.Write([uint16]1)   # Type 1 = ICO
$bw.Write([uint16]1)   # Image count = 1
$bw.Write([byte]64)    # Width
$bw.Write([byte]64)    # Height
$bw.Write([byte]0)     # Color count
$bw.Write([byte]0)     # Reserved
$bw.Write([uint16]1)   # Planes
$bw.Write([uint16]32)  # Bits per pixel
$bw.Write([uint32]$pngBytes.Length)
$bw.Write([uint32]22)  # Offset (6 + 16)
$bw.Write($pngBytes)
$bw.Dispose()
$fs.Dispose()

$fxDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'

$args = @(
    '/nologo'
    '/optimize+'
    '/platform:x64'
    '/target:winexe'
    "/win32icon:$icoPath"
    "/out:$exePath"
    '/r:System.dll'
    '/r:System.Drawing.dll'
    '/r:System.Windows.Forms.dll'
    "/r:$fxDir\System.Runtime.dll"
    "/r:$fxDir\System.Runtime.WindowsRuntime.dll"
    "/r:$fxDir\System.Runtime.InteropServices.WindowsRuntime.dll"
    '/r:C:\Windows\System32\WinMetadata\Windows.Devices.winmd'
    '/r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd'
    $csPath
)

& $csc @args
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}
Write-Output "Built $exePath successfully."
