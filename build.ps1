$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$iconsDir = Join-Path $root 'icons'
$src = Join-Path $root 'Program.cs'
$out = Join-Path $root '7zIconPatcher.exe'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path -LiteralPath $csc)) {
    throw "csc.exe not found at $csc"
}

$map = [ordered]@{
    0  = '7z.ico'
    1  = 'zip.ico'
    2  = 'bz2.ico'
    3  = 'rar.ico'
    4  = 'arj.ico'
    5  = 'z.ico'
    6  = 'lha.ico'
    7  = 'cab.ico'
    8  = 'iso.ico'
    9  = '001.ico'
    10 = 'rpm.ico'
    11 = 'deb.ico'
    12 = 'cpio.ico'
    13 = 'tar.ico'
    14 = 'gz.ico'
    15 = 'wim.ico'
    16 = 'lzh.ico'
    17 = 'dmg.ico'
    18 = 'hfs.ico'
    19 = 'xar.ico'
    20 = 'vhd.ico'
    21 = 'fat.ico'
    22 = 'ntfs.ico'
    23 = 'xz.ico'
    24 = 'sq.ico'
    25 = 'apfs.ico'
    26 = 'zst.ico'
}

$resArgs = @()
foreach ($entry in $map.GetEnumerator()) {
    $icoPath = Join-Path $iconsDir $entry.Value
    if (-not (Test-Path -LiteralPath $icoPath)) {
        throw "Missing icon file: $icoPath"
    }
    $resArgs += "/resource:$icoPath,icon_$($entry.Key)"
}

$cscArgs = @(
    '/nologo',
    '/target:exe',
    '/platform:anycpu',
    '/optimize+',
    "/out:$out",
    "/win32icon:$(Join-Path $iconsDir '7z.ico')"
) + $resArgs + @($src)

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$size = (Get-Item -LiteralPath $out).Length
Write-Host "Built $out ($size bytes)"
