<#
.SYNOPSIS
    Installs Even BETTER Among Us (BetterAmongUs.dll) and CustomRoleTimers (CustomRoleTimers.dll).

.DESCRIPTION
    Copies both plugins into <Among Us folder>\BepInEx\plugins.
    Your existing BetterAmongUs.dll is saved as BetterAmongUs.dll.backup first (only once, the first backup is kept).
    BepInEx must already be installed: install the original BetterAmongUs v1.3.4 release first and start the game once.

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

function Find-Dll([string]$name, [string[]]$candidates) {
    foreach ($c in $candidates) {
        $p = Join-Path $c $name
        if (Test-Path $p) { return $p }
    }
    return $null
}

# Where the DLLs are: next to this script (release zip), or the build output folders (repository)
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$bau = Find-Dll 'BetterAmongUs.dll' @($here, (Join-Path $here '..\src\bin\Release\net6.0'))
$crt = Find-Dll 'CustomRoleTimers.dll' @($here, (Join-Path $here '..\CustomRoleTimers\bin\Release\net6.0'))

if (-not $bau -or -not $crt) {
    Write-Host 'Could not find BetterAmongUs.dll and CustomRoleTimers.dll next to this script.' -ForegroundColor Red
    Write-Host 'Use the zip from the Releases page, or build the projects first (see README.md).'
    exit 1
}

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

$plugins = Join-Path $GameDir 'BepInEx\plugins'
if (-not (Test-Path $plugins)) {
    Write-Host 'BepInEx is not installed in that folder.' -ForegroundColor Red
    Write-Host 'Install the original BetterAmongUs v1.3.4 release first and start the game once, then run this again.'
    exit 1
}

if (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue) {
    Write-Host 'Among Us is running. Close it first, then run this again.' -ForegroundColor Yellow
    exit 1
}

$target = Join-Path $plugins 'BetterAmongUs.dll'
$backup = "$target.backup"
if ((Test-Path $target) -and -not (Test-Path $backup)) {
    Copy-Item $target $backup
    Write-Host "Saved your current BetterAmongUs.dll as $backup"
}

Copy-Item $bau $target -Force
Copy-Item $crt (Join-Path $plugins 'CustomRoleTimers.dll') -Force

Write-Host ''
Write-Host 'Installed:' -ForegroundColor Green
Write-Host "  $target"
Write-Host "  $(Join-Path $plugins 'CustomRoleTimers.dll')"
Write-Host 'Start Among Us and check BepInEx\LogOutput.log if something does not show up.'
