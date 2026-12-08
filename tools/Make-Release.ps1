<#
.SYNOPSIS
    Builds and packages a release of Even BETTER Among Us.

.DESCRIPTION
    Reads the version from the VERSION file, checks that CHANGELOG.md has an entry for it,
    builds BetterAmongUs.dll and CustomRoleTimers.dll (unless -NoBuild is used), and writes
    _release\Even-BETTER-Among-Us-v<version>.zip with both DLLs, the installer and a short readme.
    The SHA256 of every file is printed at the end.

.PARAMETER NoBuild
    Skip the build and package the DLLs that are already in the build output folders.

.EXAMPLE
    .\tools\Make-Release.ps1
    .\tools\Make-Release.ps1 -NoBuild
#>
param(
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
Set-Location $root

$version = (Get-Content (Join-Path $root 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "VERSION must look like 1.2.3, found: '$version'" }

$evenCs = Get-Content (Join-Path $root 'src\EvenBetter.cs') -Raw
if ($evenCs -notmatch ('VERSION_NUMBER\s*=\s*"' + [regex]::Escape($version) + '"')) {
    throw "src/EvenBetter.cs VERSION_NUMBER does not match VERSION ($version). Update it before releasing (see docs/RELEASING.md)."
}

$changelog = Get-Content (Join-Path $root 'CHANGELOG.md') -Raw
if ($changelog -notmatch [regex]::Escape("## [$version]")) {
    throw "CHANGELOG.md has no '## [$version]' section. Add the changelog entry before releasing (see docs/RELEASING.md)."
}

if (-not $NoBuild) {
    Write-Host "Building BetterAmongUs..." -ForegroundColor Cyan
    dotnet build (Join-Path $root 'src') -c Release -p:CopyToGame=false
    if ($LASTEXITCODE -ne 0) { throw 'BetterAmongUs build failed' }
    Write-Host "Building CustomRoleTimers..." -ForegroundColor Cyan
    dotnet build (Join-Path $root 'CustomRoleTimers') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'CustomRoleTimers build failed' }
}

$bau = Join-Path $root 'src\bin\Release\net6.0\BetterAmongUs.dll'
$crt = Join-Path $root 'CustomRoleTimers\bin\Release\net6.0\CustomRoleTimers.dll'
foreach ($f in @($bau, $crt)) { if (-not (Test-Path $f)) { throw "Missing build output: $f" } }

$out = Join-Path $root '_release'
$stage = Join-Path $out "stage-v$version"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null

Copy-Item $bau $stage
Copy-Item $crt $stage
Copy-Item (Join-Path $root 'tools\Install-EvenBetter.ps1') $stage

$readme = @"
Even BETTER Among Us v$version
===========================

Based on BetterAmongUs v1.3.4 by D1GQ (GPL-3.0). Unofficial fan-made mod, not affiliated with Innersloth.
Made for Among Us v19.0.0 / 2026.9.29, played on v19.1.0 / 2026.12.1 (Steam, Windows).

Contents
  BetterAmongUs.dll         the modified BetterAmongUs plugin
  CustomRoleTimers.dll      custom timers and crew vision for the host
  Install-EvenBetter.ps1    installer (backs up your current BetterAmongUs.dll)

Install
  1. Install the original BetterAmongUs v1.3.4 release first (it provides BepInEx) and start the game once.
  2. Close Among Us.
  3. Right-click Install-EvenBetter.ps1 and choose "Run with PowerShell".
     Or copy both DLLs into <Among Us folder>\BepInEx\plugins by hand.
  4. Start the game.

Full documentation, changelog and source code are in the GitHub repository:
https://github.com/KallMeKayZee/Even-BETTER-Among-Us
"@
[System.IO.File]::WriteAllText((Join-Path $stage 'README.txt'), $readme, (New-Object System.Text.UTF8Encoding($false)))

$zip = Join-Path $out "Even-BETTER-Among-Us-v$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip

# Keep the loose DLLs next to the zip, they are attached to the GitHub release too
Copy-Item $bau $out -Force
Copy-Item $crt $out -Force

Write-Host ''
Write-Host "Release $version packaged:" -ForegroundColor Green
Write-Host "  $zip"
Get-ChildItem $stage | ForEach-Object {
    '  {0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash, $_.Name
}
Write-Host ('  {0}  {1}' -f (Get-FileHash $zip -Algorithm SHA256).Hash, (Split-Path $zip -Leaf))
