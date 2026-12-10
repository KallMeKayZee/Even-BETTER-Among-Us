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
    The Among Us folder. If left out, the script looks for Among Us on Steam (including other Steam libraries), Epic Games and the Xbox app (Microsoft Store). It asks which one if it finds several, and asks for the folder if it finds none.

.EXAMPLE
    .\Install-EvenBetter.ps1
    .\Install-EvenBetter.ps1 -GameDir "D:\Games\Among Us"
    .\Install-EvenBetter.ps1 -GameDir "C:\XboxGames\Among Us\Content"
#>
param(
    [string]$GameDir = ""
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$payload = Join-Path $here 'game-files'
$fullInstall = Test-Path (Join-Path $payload 'BepInEx\plugins\BetterAmongUs.dll')

# Looks for Among Us in the places the Steam, Epic Games and Xbox app (Microsoft Store) installs use.
function Find-AmongUsFolders {
    $found = New-Object System.Collections.Generic.List[object]
    $add = {
        param([string]$store, [string]$dir)
        if ($dir -and (Test-Path -LiteralPath (Join-Path $dir 'Among Us.exe'))) {
            $full = (Resolve-Path -LiteralPath $dir).Path.TrimEnd('\')
            if (-not ($found | Where-Object { $_.Path -ieq $full })) {
                $found.Add([pscustomobject]@{ Store = $store; Path = $full })
            }
        }
    }

    # Steam: the default library, plus every library listed in libraryfolders.vdf
    $steamRoots = @('C:\Program Files (x86)\Steam')
    try {
        $reg = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamPath
        if ($reg) { $steamRoots += ($reg -replace '/', '\') }
    } catch { }
    foreach ($root in ($steamRoots | Select-Object -Unique)) {
        & $add 'Steam' (Join-Path $root 'steamapps\common\Among Us')
        $vdf = Join-Path $root 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $lib = $m.Groups[1].Value -replace '\\\\', '\'
                & $add 'Steam' (Join-Path $lib 'steamapps\common\Among Us')
            }
        }
    }

    # Epic Games: the launcher keeps a manifest for every installed game, plus the default folder
    $manifests = 'C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests'
    if (Test-Path -LiteralPath $manifests) {
        foreach ($item in (Get-ChildItem -LiteralPath $manifests -Filter *.item -ErrorAction SilentlyContinue)) {
            try {
                $j = Get-Content -LiteralPath $item.FullName -Raw | ConvertFrom-Json
                if ($j.DisplayName -eq 'Among Us') { & $add 'Epic Games' $j.InstallLocation }
            } catch { }
        }
    }
    & $add 'Epic Games' 'C:\Program Files\Epic Games\AmongUs'

    # Xbox app / Microsoft Store: games are installed in <drive>:\XboxGames\<name>\Content
    foreach ($drive in (Get-PSDrive -PSProvider FileSystem -ErrorAction SilentlyContinue)) {
        & $add 'Microsoft Store (Xbox app)' (Join-Path $drive.Root 'XboxGames\Among Us\Content')
    }

    return $found
}

# Find the game folder
if (-not $GameDir) {
    $candidates = @(Find-AmongUsFolders)
    if ($candidates.Count -eq 1) {
        $GameDir = $candidates[0].Path
        Write-Host "Found Among Us ($($candidates[0].Store)): $GameDir"
    } elseif ($candidates.Count -gt 1) {
        Write-Host 'Found more than one copy of Among Us:'
        for ($i = 0; $i -lt $candidates.Count; $i++) {
            Write-Host ("  {0}. {1}  -  {2}" -f ($i + 1), $candidates[$i].Store, $candidates[$i].Path)
        }
        $pick = Read-Host 'Which one do you want to install into? Type its number'
        $n = 0
        if ([int]::TryParse($pick, [ref]$n) -and $n -ge 1 -and $n -le $candidates.Count) {
            $GameDir = $candidates[$n - 1].Path
        } else {
            Write-Host 'That is not one of the numbers above.' -ForegroundColor Red
            exit 1
        }
    } else {
        Write-Host 'Could not find Among Us automatically.' -ForegroundColor Yellow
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

# EBAU turned off with the EBAU Switch: its files (and settings) wait in "EBAU Isolated"
$isolatedPlugin = Join-Path $GameDir 'EBAU Isolated\BepInEx\plugins\BetterAmongUs.dll'
if ((Test-Path -LiteralPath $isolatedPlugin) -and -not (Test-Path (Join-Path $GameDir 'BepInEx\plugins\BetterAmongUs.dll'))) {
    Write-Host 'EBAU is turned off: its files and your settings are in "EBAU Isolated".' -ForegroundColor Yellow
    Write-Host 'Turn it on first with "EBAU Switch\EBAU ON.bat" in your Among Us folder, then run this again.' -ForegroundColor Yellow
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
