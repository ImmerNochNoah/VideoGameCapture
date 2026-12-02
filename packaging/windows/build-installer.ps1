<#
.SYNOPSIS
    Turns a Unity "Windows x86_64" build of VideoGameCapture into a setup .exe (Inno Setup).

.EXAMPLE
    .\packaging\windows\build-installer.ps1 -BuildDir C:\Builds\VGC

.EXAMPLE
    .\packaging\windows\build-installer.ps1 -BuildDir C:\Builds\VGC -Version 0.1.0 -OutputDir C:\Releases
#>
[CmdletBinding()]
param(
    # Folder that contains VideoGameCapture.exe, UnityPlayer.dll and VideoGameCapture_Data.
    [Parameter(Mandatory = $true)]
    [string]$BuildDir,

    # Defaults to bundleVersion from ProjectSettings/ProjectSettings.asset.
    [string]$Version,

    # Where the setup .exe is written. Defaults to packaging\windows\dist.
    [string]$OutputDir,

    # PNG used for the installer icon.
    [string]$IconPng,

    # Path to ISCC.exe if Inno Setup isn't installed in a standard location.
    [string]$Iscc
)

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$repo = (Resolve-Path (Join-Path $here '..\..')).Path

function Fail([string]$message) {
    Write-Host "error: $message" -ForegroundColor Red
    exit 1
}

# --- Build folder -----------------------------------------------------------------
if (-not (Test-Path $BuildDir)) { Fail "build folder '$BuildDir' doesn't exist" }
$BuildDir = (Resolve-Path $BuildDir).Path
$dataDir = Get-ChildItem -Path $BuildDir -Directory -Filter '*_Data' | Select-Object -First 1
if (-not $dataDir) { Fail "no *_Data folder in '$BuildDir'. Point -BuildDir at a Unity Windows build." }
$exeName = $dataDir.Name -replace '_Data$', ''
if (-not (Test-Path (Join-Path $BuildDir "$exeName.exe"))) { Fail "'$exeName.exe' not found in '$BuildDir'" }

# --- Version ----------------------------------------------------------------------
if (-not $Version) {
    $settings = Join-Path $repo 'ProjectSettings\ProjectSettings.asset'
    $line = Select-String -Path $settings -Pattern '^\s*bundleVersion:\s*(\S+)' | Select-Object -First 1
    if ($line) { $Version = $line.Matches[0].Groups[1].Value }
}
if ($Version -notmatch '^\d+(\.\d+){0,3}$') { Fail "could not determine a numeric version (got '$Version'). Pass -Version 1.2.3" }

# --- Inno Setup -------------------------------------------------------------------
if (-not $Iscc) {
    $candidates = @(
        (Get-Command 'iscc.exe' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    ) | Where-Object { $_ -and (Test-Path $_) }
    $Iscc = $candidates | Select-Object -First 1
}
if (-not $Iscc) {
    Fail "Inno Setup 6 not found. Install it with:  winget install JRSoftware.InnoSetup"
}

# --- Icon (PNG -> multi-size ICO) ----------------------------------------------------
if (-not $IconPng) { $IconPng = Join-Path $repo 'Assets\Capture\Images\newVGC.png' }
$objDir = Join-Path $here 'obj'
New-Item -ItemType Directory -Force -Path $objDir | Out-Null
$iconFile = ''
if (Test-Path $IconPng) {
    Add-Type -AssemblyName System.Drawing
    $iconFile = Join-Path $objDir 'VideoGameCapture.ico'
    $src = [System.Drawing.Image]::FromFile((Resolve-Path $IconPng).Path)
    try {
        $sizes = 16, 24, 32, 48, 64, 128, 256
        $pngs = foreach ($size in $sizes) {
            $bmp = New-Object System.Drawing.Bitmap $size, $size
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.Clear([System.Drawing.Color]::Transparent)
            # Keep the aspect ratio of non-square sources.
            $scale = [Math]::Min($size / $src.Width, $size / $src.Height)
            $w = [int][Math]::Round($src.Width * $scale)
            $h = [int][Math]::Round($src.Height * $scale)
            $g.DrawImage($src, [int](($size - $w) / 2), [int](($size - $h) / 2), $w, $h)
            $g.Dispose()
            $ms = New-Object System.IO.MemoryStream
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            $bmp.Dispose()
            , $ms.ToArray()
        }
    }
    finally { $src.Dispose() }

    # ICO container with PNG-compressed entries (supported since Windows Vista).
    $fs = [System.IO.File]::Create($iconFile)
    $bw = New-Object System.IO.BinaryWriter $fs
    try {
        $bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
        $offset = 6 + 16 * $sizes.Count
        for ($i = 0; $i -lt $sizes.Count; $i++) {
            $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
            $bw.Write([byte]$dim); $bw.Write([byte]$dim)
            $bw.Write([byte]0); $bw.Write([byte]0)
            $bw.Write([UInt16]1); $bw.Write([UInt16]32)
            $bw.Write([UInt32]$pngs[$i].Length); $bw.Write([UInt32]$offset)
            $offset += $pngs[$i].Length
        }
        foreach ($p in $pngs) { $bw.Write($p) }
    }
    finally { $bw.Dispose(); $fs.Dispose() }
}
else {
    Write-Warning "Icon '$IconPng' not found; the installer uses the default Inno Setup icon."
}

# --- Compile ----------------------------------------------------------------------
if (-not $OutputDir) { $OutputDir = Join-Path $here 'dist' }
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$OutputDir = (Resolve-Path $OutputDir).Path

Write-Host "Packaging $exeName $Version from $BuildDir"
$iscArgs = @(
    "/DBuildDir=$BuildDir",
    "/DAppVersion=$Version",
    "/DExeName=$exeName",
    "/DOutputDir=$OutputDir",
    "/DIconFile=$iconFile",
    '/Q',
    (Join-Path $here 'VideoGameCapture.iss')
)
& $Iscc @iscArgs
if ($LASTEXITCODE -ne 0) { Fail "Inno Setup failed (exit code $LASTEXITCODE)" }

$setup = Join-Path $OutputDir "VideoGameCapture-$Version-Setup.exe"
Write-Host "Done: $setup" -ForegroundColor Green
