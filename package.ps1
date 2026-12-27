param(
    [string]$Version = "1.0.0",
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Baldi's Basics Classic Remastered",
    [switch]$Rebuild
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root "dist"
$releaseDir = Join-Path $root "release"
$pluginRel = "BepInEx\plugins\BBCR.GeneticsPlus"

if ($Rebuild) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "build.ps1") -Deploy -GameDir $GameDir
    if ($LASTEXITCODE -ne 0) { throw "build.ps1 failed." }
}

$dll = Join-Path $dist "$pluginRel\BBCR.GeneticsPlus.dll"
if (-not (Test-Path $dll)) { throw "Missing $dll - run build.ps1 -Deploy (or pass -Rebuild) first." }

$stage = Join-Path $releaseDir "_stage"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$full = Join-Path $stage "full"
$mod = Join-Path $stage "mod"
New-Item -ItemType Directory -Path $full -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $mod "BepInEx\plugins") -Force | Out-Null

# full package: the whole drop-in dist folder (BepInEx doorstop + core + plugin + Reskin)
Get-ChildItem $dist -Force | Copy-Item -Destination $full -Recurse -Force
# mod-only package: just the plugin folder (BepInEx must already be installed)
Copy-Item (Join-Path $dist $pluginRel) (Join-Path $mod "BepInEx\plugins") -Recurse -Force

foreach ($dir in @($full, $mod)) {
    foreach ($f in @("README.md", "INSTALL.txt", "LICENSE", "THIRD_PARTY_NOTICES.md")) {
        Copy-Item (Join-Path $root $f) $dir -Force
    }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipFull = Join-Path $releaseDir "BBCR.GeneticsPlus-v$Version-full.zip"
$zipMod = Join-Path $releaseDir "BBCR.GeneticsPlus-v$Version.zip"
foreach ($z in @($zipFull, $zipMod)) { if (Test-Path $z) { Remove-Item $z -Force } }

[System.IO.Compression.ZipFile]::CreateFromDirectory($full, $zipFull, [System.IO.Compression.CompressionLevel]::Optimal, $false)
[System.IO.Compression.ZipFile]::CreateFromDirectory($mod, $zipMod, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Remove-Item $stage -Recurse -Force

$lines = @()
foreach ($z in @($zipFull, $zipMod)) {
    $hash = (Get-FileHash $z -Algorithm SHA256).Hash.ToLower()
    $name = Split-Path -Leaf $z
    $lines += "$hash  $name"
    Write-Host ("{0}  {1:N0} bytes" -f $name, (Get-Item $z).Length)
}
Set-Content -Path (Join-Path $releaseDir "SHA256SUMS.txt") -Value $lines -Encoding ASCII
Write-Host ("Written to " + $releaseDir)
