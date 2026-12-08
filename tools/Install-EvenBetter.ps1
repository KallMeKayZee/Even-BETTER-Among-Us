<#
.SYNOPSIS
    Installs Even BETTER Among Us (with BepInEx and CustomRoleTimers) into your Among Us folder.

.DESCRIPTION
    From the release zip: copies everything in the "game-files" folder into your Among Us folder
    (BepInEx loader, .NET runtime, Doorstop, BetterAmongUs.dll and CustomRoleTimers.dll).
    Nothing else has to be installed first.

    - Your current BepInEx\plugins\BetterAmongUs.dll is saved as BetterAmongUs.dll.backup first
      (only once, the first backup is kept).
    - An existing BepInEx\config\BepInEx.cfg is kept as it is, so your settings survive.
    - Other BepInEx plugins and configs that are already in the game folder are left alone.

    From a repository checkout (no "game-files" folder next to the script): copies only the two
    freshly built plugin DLLs into an existing BepInEx\plugins folder.

.PARAMETER GameDir
    The Among Us folder. If left out, the default Steam location is used, then the script asks.

.EXAMPLE
    .\Install-EvenBetter.ps1
    .\Install-EvenBetter.ps1 -GameDir "D:\Games\Among Us"
#>
param(
    [string]$GameDir = ""
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$payload = Join-Path $here 'game-files'
$fullInstall = Test-Path (Join-Path $payload 'BepInEx\plugins\BetterAmongUs.dll')

# Find the game folder
if (-not $GameDir) {
    $default = 'C:\Program Files (x86)\Steam\steamapps\common\Among Us'
    if (Test-Path (Join-Path $default 'Among Us.exe')) {
        $GameDir = $default
    } else {
        $GameDir = Read-Host 'Path to your Among Us folder (the one with Among Us.exe)'
    }
}
$GameDir = $GameDir.Trim('"')

if (-not (Test-Path (Join-Path $GameDir 'Among Us.exe'))) {
    Write-Host "Among Us.exe was not found in: $GameDir" -ForegroundColor Red
    exit 1
}

if (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue) {
    Write-Host 'Among Us is running. Close it first, then run this again.' -ForegroundColor Yellow
    exit 1
}

$plugins = Join-Path $GameDir 'BepInEx\plugins'
$target = Join-Path $plugins 'BetterAmongUs.dll'
$backup = "$target.backup"

if ($fullInstall) {
    # Back up the plugin that is there now (keeps the very first backup)
    if ((Test-Path $target) -and -not (Test-Path $backup)) {
        Copy-Item $target $backup
        Write-Host "Saved your current BetterAmongUs.dll as $backup"
    }

    $copied = 0
    $kept = 0
    $payloadFull = (Resolve-Path $payload).Path.TrimEnd('\')
    Get-ChildItem $payloadFull -Recurse -File -Force | ForEach-Object {
        $rel = $_.FullName.Substring($payloadFull.Length + 1)
        $dest = Join-Path $GameDir $rel
        # Keep the player's own BepInEx settings
        if ($rel -ieq 'BepInEx\config\BepInEx.cfg' -and (Test-Path $dest)) { $kept++; return }
        New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
        Copy-Item $_.FullName $dest -Force
        $copied++
    }

    Write-Host ''
    Write-Host "Installed Even BETTER Among Us ($copied files copied, $kept setting file kept)." -ForegroundColor Green
    Write-Host "  $GameDir"
    Write-Host 'Start Among Us. The first start takes longer while BepInEx prepares itself.'
    Write-Host 'If something does not show up, check BepInEx\LogOutput.log.'
    exit 0
}

# Repository checkout: plugin DLLs only
function Find-Dll([string]$name, [string[]]$candidates) {
    foreach ($c in $candidates) {
        $p = Join-Path $c $name
        if (Test-Path $p) { return $p }
    }
    return $null
}
$bau = Find-Dll 'BetterAmongUs.dll' @($here, (Join-Path $here '..\src\bin\Release\net6.0'))
$crt = Find-Dll 'CustomRoleTimers.dll' @($here, (Join-Path $here '..\CustomRoleTimers\bin\Release\net6.0'))
if (-not $bau -or -not $crt) {
    Write-Host 'Could not find the "game-files" folder or the plugin DLLs next to this script.' -ForegroundColor Red
    Write-Host 'Use the zip from the Releases page, or build the projects first (see README.md).'
    exit 1
}
if (-not (Test-Path $plugins)) {
    Write-Host 'BepInEx is not installed in that folder, so only the plugins cannot be installed.' -ForegroundColor Red
    Write-Host 'Use the full zip from the Releases page, it includes BepInEx.'
    exit 1
}
if ((Test-Path $target) -and -not (Test-Path $backup)) {
    Copy-Item $target $backup
    Write-Host "Saved your current BetterAmongUs.dll as $backup"
}
Copy-Item $bau $target -Force
Copy-Item $crt (Join-Path $plugins 'CustomRoleTimers.dll') -Force
Write-Host ''
Write-Host 'Installed (plugins only):' -ForegroundColor Green
Write-Host "  $target"
Write-Host "  $(Join-Path $plugins 'CustomRoleTimers.dll')"
