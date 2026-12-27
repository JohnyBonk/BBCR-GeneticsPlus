param(
    [switch]$Deploy,
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Baldi's Basics Classic Remastered",
    [string]$Define = "",
    [string]$OutDll = ""
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$managed = Join-Path $GameDir "BALDI_Data\Managed"
$csc = Join-Path $root "_tools\roslyn\pkg\tasks\net472\csc.exe"
$core = Join-Path $root "_tools\bepinex\BepInEx\core"
if (-not $OutDll) { $OutDll = Join-Path $root "dist\BepInEx\plugins\BBCR.GeneticsPlus\BBCR.GeneticsPlus.dll" }
if (-not (Test-Path $csc)) { throw "Roslyn csc.exe not found: $csc" }
if (-not (Test-Path $managed)) { throw "Game managed assemblies not found: $managed" }
$refs = @(
    "$managed\UnityEngine.dll",
    "$managed\UnityEngine.CoreModule.dll",
    "$managed\UnityEngine.ImageConversionModule.dll",
    "$managed\UnityEngine.UI.dll",
    "$managed\UnityEngine.UIModule.dll",
    "$managed\UnityEngine.AudioModule.dll",
    "$managed\UnityEngine.UnityWebRequestModule.dll",
    "$managed\UnityEngine.UnityWebRequestAudioModule.dll",
    "$managed\Unity.TextMeshPro.dll",
    "$managed\Assembly-CSharp.dll",
    "$managed\Rewired_Core.dll",
    "$managed\netstandard.dll",
    "$core\BepInEx.dll",
    "$core\0Harmony.dll"
)
$argsList = @("/nologo", "/target:library", "/langversion:latest", "/out:$OutDll")
if ($Define) { $argsList += "/define:$Define" }
foreach ($r in $refs) { $argsList += "/r:$r" }
foreach ($src in (Get-ChildItem (Join-Path $root "src\*.cs") | Sort-Object Name)) { $argsList += $src.FullName }
& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "Compilation failed." }
Write-Host "Built: $OutDll"
if ($Deploy) {
    $dist = Join-Path $root "dist"
    Copy-Item (Join-Path $dist "winhttp.dll") $GameDir -Force
    Copy-Item (Join-Path $dist "doorstop_config.ini") $GameDir -Force
    Copy-Item (Join-Path $dist ".doorstop_version") $GameDir -Force
    Copy-Item (Join-Path $dist "BepInEx") $GameDir -Recurse -Force
    Write-Host "Deployed."
}
