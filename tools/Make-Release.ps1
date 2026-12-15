<#
.SYNOPSIS
    Builds and packages a release of Even BETTER Among Us as one all-in-one zip.

.DESCRIPTION
    Reads the version from the VERSION file, checks that CHANGELOG.md has an entry for it,
    builds BetterAmongUs.dll and CustomRoleTimers.dll (unless -NoBuild is used) and then
    assembles _release\Even-BETTER-Among-Us-v<version>.zip.

    The zip contains everything needed to play, so players do not need a second download:
      - the original BetterAmongUs release zip kept in vendor\ (BepInEx loader, .NET runtime,
        Doorstop and the original plugin), with BetterAmongUs.dll replaced by our build
      - CustomRoleTimers.dll in BepInEx\plugins
      - the installer, a short readme, the license and the third party notices

    The loose DLLs are copied next to the zip as well, for players who already have BepInEx.
    The SHA256 of the zip and the DLLs is printed at the end.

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

# The original BetterAmongUs release that is bundled. Change these three lines when the original
# publishes a new version and this fork is updated to match (see docs/RELEASING.md).
$upstreamVersion = '1.3.4'
$upstreamZip     = Join-Path $root 'vendor\BAU-Steam-Epic-MsStore-v1.3.4.zip'
$upstreamSha256  = 'BF4E203F8C8F6CC65110BD4B66E38F7871BCDF0D3FF26A17EB8565ED1F0F4770'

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

if (-not (Test-Path $upstreamZip)) { throw "Missing bundled original release: $upstreamZip (see vendor/README.md)" }
$actualSha = (Get-FileHash $upstreamZip -Algorithm SHA256).Hash
if ($actualSha -ne $upstreamSha256) {
    throw "vendor zip hash mismatch.`n  expected $upstreamSha256`n  found    $actualSha`nIf the bundled release was replaced on purpose, update `$upstreamSha256 in this script and vendor/README.md."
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
New-Item -ItemType Directory -Path $out -Force | Out-Null
$pkgName = "Even-BETTER-Among-Us-v$version"
$pkg = Join-Path $out $pkgName
if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
New-Item -ItemType Directory -Path $pkg -Force | Out-Null

# 1. Unpack the original release into game-files\ (everything in there goes into the Among Us folder)
$tmp = Join-Path $out "upstream-extract"
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
Expand-Archive -Path $upstreamZip -DestinationPath $tmp -Force
$inner = Get-ChildItem $tmp -Directory | Select-Object -First 1
if (-not $inner -or -not (Test-Path (Join-Path $inner.FullName 'BepInEx\plugins\BetterAmongUs.dll'))) {
    throw 'The bundled zip does not look like a BetterAmongUs release (BepInEx\plugins\BetterAmongUs.dll is missing).'
}
$game = Join-Path $pkg 'game-files'
New-Item -ItemType Directory -Path $game -Force | Out-Null
Get-ChildItem $inner.FullName -Force | ForEach-Object { Move-Item $_.FullName $game -Force }
Remove-Item $tmp -Recurse -Force

# The original's changelog stays, under a name that says where it comes from
$upChangelog = Join-Path $game 'changelog.txt'
if (Test-Path $upChangelog) { Move-Item $upChangelog (Join-Path $pkg "BetterAmongUs-original-changelog.txt") -Force }

# 2. Our plugins replace / join the original one
$plugins = Join-Path $game 'BepInEx\plugins'
Copy-Item $bau (Join-Path $plugins 'BetterAmongUs.dll') -Force
Copy-Item $crt (Join-Path $plugins 'CustomRoleTimers.dll') -Force

# The EBAU ON / OFF switch goes into the game folder too, in its own folder that it never moves
Copy-Item (Join-Path $root 'tools\EBAU-Switch') (Join-Path $game 'EBAU Switch') -Recurse

# 3. Installer, license, notices, readme
Copy-Item (Join-Path $root 'tools\Install-EvenBetter.ps1') $pkg
Copy-Item -LiteralPath (Join-Path $root 'tools\Install EBAU.bat') -Destination $pkg
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $pkg 'LICENSE')
Copy-Item (Join-Path $root 'vendor\THIRD-PARTY-NOTICES.txt') $pkg
Copy-Item (Join-Path $root 'docs\install') (Join-Path $pkg 'install-guides') -Recurse

$readme = @"
Even BETTER Among Us v$version
===========================

Everything is in this zip: the BepInEx mod loader, the original BetterAmongUs v$upstreamVersion files, and
Even BETTER Among Us with CustomRoleTimers. You do not need to download anything else.

Based on BetterAmongUs v$upstreamVersion by D1GQ (GPL-3.0). Unofficial fan-made mod, not affiliated with Innersloth.
Made for Among Us v19.0.0 / 2026.9.29, played on v19.1.0 / 2026.12.1 (Steam, Windows).

Install (Steam, Epic Games, Microsoft Store or itch.io, Windows)
  1. Extract this zip anywhere (right-click > Extract All) and close Among Us.
  2. Double-click "Install EBAU.bat".
     It asks which version of Among Us you have (Steam, Epic Games, Microsoft Store or itch.io) and looks
     for it. If it can not find it, a window opens to pick your Among Us folder (the one with Among Us.exe).
     It keeps a backup of your current BetterAmongUs.dll and copies everything in "game-files" into the
     game folder. If the folder needs administrator rights (Epic Games), Windows asks for them.
     Windows may show "Windows protected your PC" for a downloaded .bat: click More info > Run anyway.
     (Install-EvenBetter.ps1 is the installer itself. Windows blocks .ps1 scripts by default, which is why
     "Run with PowerShell" on it can open a window that closes at once; the .bat starts it properly.)
     Or do it by hand: copy everything inside the "game-files" folder into your Among Us folder
     (the one with Among Us.exe) and let it overwrite.
  3. Start the game. The first start takes longer than usual while BepInEx prepares itself.
     A console window with EVEN BETTER AMONG US appears, and the main menu shows EvenBAU v$version.

Step-by-step guides for Steam, Epic Games and the Microsoft Store (Xbox app) are in the install-guides
folder of this zip: steam.md, epic-games.md and microsoft-store.md.

Turning EBAU off and on
  The installer also puts an "EBAU Switch" folder in your Among Us folder. Double-click "EBAU OFF.bat" to
  move every EBAU file into "EBAU Isolated" (Among Us then starts vanilla, or you can test another mod),
  and "EBAU ON.bat" to move them back. Nothing is deleted. Close Among Us first.

Already have BepInEx / BetterAmongUs? The same release page has BetterAmongUs.dll and CustomRoleTimers.dll
as separate files. Copy both into <Among Us folder>\BepInEx\plugins.

Contents
  game-files\                                       BepInEx, .NET runtime, Doorstop and the plugins
  game-files\BepInEx\plugins\BetterAmongUs.dll      Even BETTER Among Us (the modified plugin)
  game-files\BepInEx\plugins\CustomRoleTimers.dll   custom timers and crew vision for the host
  game-files\EBAU Switch\                          EBAU ON.bat and EBAU OFF.bat (turn the mod off without uninstalling),
                                                    EBAU FARM WATCHDOG.bat (keeps the Auto Farm going overnight)
                                                    and MOUSE LAG TEST.bat
  Install EBAU.bat                                  double-click this to install
  Install-EvenBetter.ps1                            the installer the .bat starts
  install-guides\                                   step by step guides for each store
  BetterAmongUs-original-changelog.txt              changelog of the original BetterAmongUs v$upstreamVersion
  LICENSE                                           GPL-3.0
  THIRD-PARTY-NOTICES.txt                           what else is in the zip and under which license

Full documentation, changelog and source code are in the GitHub repository:
https://github.com/KallMeKayZee/Even-BETTER-Among-Us
"@
[System.IO.File]::WriteAllText((Join-Path $pkg 'README.txt'), $readme, (New-Object System.Text.UTF8Encoding($false)))

# 4. Zip it with forward slashes in the entry names (the zip standard; Windows PowerShell's own zip
#    helpers write backslashes, which some tools do not understand). Everything goes in one folder.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $out "$pkgName.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
$base = (Resolve-Path $pkg).Path.TrimEnd('\')
$fs = [System.IO.File]::Open($zip, [System.IO.FileMode]::Create)
$za = New-Object System.IO.Compression.ZipArchive($fs, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    Get-ChildItem $pkg -Recurse -Force | ForEach-Object {
        $entry = "$pkgName/" + $_.FullName.Substring($base.Length + 1).Replace('\', '/')
        if ($_.PSIsContainer) {
            if (-not (Get-ChildItem $_.FullName -Force)) { [void]$za.CreateEntry($entry + '/') }
        } else {
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($za, $_.FullName, $entry, [System.IO.Compression.CompressionLevel]::Optimal)
        }
    }
} finally {
    $za.Dispose()
    $fs.Dispose()
}

# Keep the loose DLLs next to the zip, they are attached to the GitHub release too
Copy-Item $bau $out -Force
Copy-Item $crt $out -Force

Write-Host ''
Write-Host "Release $version packaged:" -ForegroundColor Green
Write-Host "  $zip"
$size = '{0:N1} MB' -f ((Get-Item $zip).Length / 1MB)
Write-Host "  size $size, $((Get-ChildItem $pkg -Recurse -File -Force).Count) files"
Write-Host ('  {0}  {1}' -f (Get-FileHash $zip -Algorithm SHA256).Hash, (Split-Path $zip -Leaf))
foreach ($f in @($bau, $crt)) {
    Write-Host ('  {0}  {1}' -f (Get-FileHash $f -Algorithm SHA256).Hash, (Split-Path $f -Leaf))
}
