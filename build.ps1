param(
    [string]$AvatarPath = "",
    [string]$OutExe = "dist\AntigravityCamo.exe"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcFile = Join-Path $root "src\Program.cs"
$defaultAvatar = Join-Path $root "assets\default_avatar.png"
$avatarFile = if ($AvatarPath -and (Test-Path $AvatarPath)) { (Resolve-Path $AvatarPath).Path } else { $defaultAvatar }

$outFull = if ([System.IO.Path]::IsPathRooted($OutExe)) { $OutExe } else { Join-Path $root $OutExe }
$outDir = Split-Path -Parent $outFull
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

# Locate built-in Windows .NET Framework 4.x C# compiler (no Visual Studio or .NET SDK required)
$csc = Get-ChildItem "C:\Windows\Microsoft.NET\Framework64\v4.*\csc.exe" | Select-Object -First 1 -ExpandProperty FullName
if (-not $csc) {
    throw "Could not find .NET Framework 4.x csc.exe under C:\Windows\Microsoft.NET\Framework64\."
}
$wpfDir = Join-Path (Split-Path -Parent $csc) "WPF"

# Generate temporary 256x256 PNG-in-ICO for the executable icon
Add-Type -AssemblyName System.Drawing
$tmpIconPng = Join-Path $outDir "_build_icon.png"
$tmpIco = Join-Path $outDir "_build_icon.ico"

$srcBmp = [System.Drawing.Bitmap]::FromFile($avatarFile)
$dstBmp = New-Object System.Drawing.Bitmap(256, 256, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($dstBmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)
$gp = New-Object System.Drawing.Drawing2D.GraphicsPath
$gp.AddEllipse(1, 1, 254, 254)
$g.SetClip($gp)
$side = [Math]::Min($srcBmp.Width, $srcBmp.Height)
$crop = New-Object System.Drawing.Rectangle(([int](($srcBmp.Width - $side) / 2)), ([int](($srcBmp.Height - $side) / 2)), $side, $side)
$g.DrawImage($srcBmp, (New-Object System.Drawing.Rectangle(0, 0, 256, 256)), $crop, [System.Drawing.GraphicsUnit]::Pixel)
$gp.Dispose(); $g.Dispose(); $srcBmp.Dispose()
$dstBmp.Save($tmpIconPng, [System.Drawing.Imaging.ImageFormat]::Png)
$dstBmp.Dispose()

$pngBytes = [System.IO.File]::ReadAllBytes($tmpIconPng)
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]1)
$bw.Write([Byte]0); $bw.Write([Byte]0); $bw.Write([Byte]0); $bw.Write([Byte]0)
$bw.Write([UInt16]1); $bw.Write([UInt16]32)
$bw.Write([UInt32]$pngBytes.Length); $bw.Write([UInt32]22)
$bw.Write($pngBytes)
$bw.Flush()
[System.IO.File]::WriteAllBytes($tmpIco, $ms.ToArray())
$bw.Dispose(); $ms.Dispose()

Write-Host "Building $outFull with $csc ..." -ForegroundColor Cyan
& $csc /nologo /target:winexe /optimize+ /platform:x64 `
    "/out:$outFull" `
    "/win32icon:$tmpIco" `
    "/resource:$tmpIconPng,default_avatar.png" `
    "/r:System.dll" `
    "/r:System.Drawing.dll" `
    "/r:System.Windows.Forms.dll" `
    "/r:System.Runtime.Serialization.dll" `
    "/r:$wpfDir\WindowsBase.dll" `
    "/r:$wpfDir\UIAutomationClient.dll" `
    "/r:$wpfDir\UIAutomationTypes.dll" `
    $srcFile

Remove-Item -Force -ErrorAction SilentlyContinue $tmpIconPng, $tmpIco

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Copy-Item -Path (Join-Path $root "config.example.json") -Destination (Join-Path $outDir "config.json") -Force
Write-Host "Build succeeded: $outFull" -ForegroundColor Green
