<#
.SYNOPSIS
    Turns Even BETTER Among Us off or back on without uninstalling it.

.DESCRIPTION
    ebau off     Moves every EBAU file out of the Among Us folder into "EBAU Isolated" (inside the
                 Among Us folder). Among Us then starts vanilla, and another mod can be installed
                 and tested without EBAU getting in the way.
    ebau on      Moves the files back. If another mod left files with the same names in the game
                 folder (its own BepInEx, for example), those are moved to
                 "Other Mods Isolated\<date and time>" first, so nothing is overwritten or deleted.
    ebau status  Says whether EBAU is on or off and lists anything else that is in the game folder.

    Nothing is ever deleted: files are only moved (renamed) inside the Among Us folder, which is
    instant. If a move fails halfway, everything moved so far is put back. Close Among Us first.

.PARAMETER GameDir
    The Among Us folder. Found automatically when this script is in "<Among Us>\EBAU Switch".

.EXAMPLE
    ebau off
    ebau on
    ebau status
#>
param(
    [Parameter(Position = 0)]
    [ValidateSet('on', 'off', 'status')]
    [string]$Mode = 'status',

    [string]$GameDir
)

$ErrorActionPreference = 'Stop'

# Everything an EBAU install adds to the game folder. Among Us itself ships none of these.
$Items = @('BepInEx', 'dotnet', 'Better_Data', 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'changelog.txt', 'steam_appid.txt')

# What a clean Steam copy of Among Us has, and the folders this switch uses itself
$Vanilla = @('Among Us_Data', 'Among Us.exe', 'baselib.dll', 'GameAssembly.dll', 'msvcp140.dll', 'vcruntime140.dll', 'UnityCrashHandler64.exe', 'UnityPlayer.dll')
$IsolatedName = 'EBAU Isolated'
$OtherName = 'Other Mods Isolated'
$SwitchName = 'EBAU Switch'

# DLL names mod loaders use to get loaded by the game (Sicko uses version.dll, BepInEx winhttp.dll)
$LoaderDlls = @('version.dll', 'winmm.dll', 'winhttp.dll', 'dinput8.dll', 'd3d9.dll', 'd3d11.dll', 'dxgi.dll', 'dsound.dll', 'xinput1_3.dll', 'xinput1_4.dll')

function Say([string]$text, [string]$color = 'Gray') { Write-Host $text -ForegroundColor $color }

function Find-GameDir {
    if ($GameDir) {
        if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'Among Us.exe'))) { throw "No Among Us.exe in '$GameDir'." }
        return (Resolve-Path -LiteralPath $GameDir).Path
    }

    $here = Split-Path -Parent $PSCommandPath
    $candidates = @(
        (Split-Path -Parent $here),
        $here,
        'C:\Program Files (x86)\Steam\steamapps\common\Among Us',
        'C:\Program Files\Steam\steamapps\common\Among Us'
    )
    foreach ($c in $candidates) {
        if ($c -and (Test-Path -LiteralPath (Join-Path $c 'Among Us.exe'))) { return $c }
    }

    throw "Could not find the Among Us folder. Run it like this: ebau $Mode -GameDir 'D:\path\to\Among Us'"
}

function Get-Present([string]$dir) {
    if (-not (Test-Path -LiteralPath $dir)) { return @() }
    return @($Items | Where-Object { Test-Path -LiteralPath (Join-Path $dir $_) })
}

function Move-Entry([string]$from, [string]$to) {
    if (Test-Path -LiteralPath $from -PathType Container) { [System.IO.Directory]::Move($from, $to) }
    else { [System.IO.File]::Move($from, $to) }
}

# Moves every pair, or none: if one move fails, the ones already done are moved back.
function Move-All($pairs) {
    $done = New-Object System.Collections.Generic.List[object]
    try {
        foreach ($p in $pairs) {
            Move-Entry $p.From $p.To
            $done.Add($p)
        }
    }
    catch {
        $why = $_.Exception.Message
        for ($i = $done.Count - 1; $i -ge 0; $i--) {
            try { Move-Entry $done[$i].To $done[$i].From }
            catch { Say "  Could not put back '$($done[$i].To)': $($_.Exception.Message)" 'Red' }
        }
        throw "A file could not be moved, so nothing was changed.`n  $why`nIf a file is in use, close Among Us (and any window showing the game folder) and try again."
    }
}

function Get-Stamp { return (Get-Date).ToString('yyyy-MM-dd HHmmss') }

# Files in the game folder that are neither Among Us, nor EBAU, nor this switch
function Get-Extras([string]$game) {
    $known = $Vanilla + $Items + @($IsolatedName, $OtherName, $SwitchName)
    return @(Get-ChildItem -LiteralPath $game -Force | Where-Object { $known -notcontains $_.Name -and $_.Extension -ne '.zip' })
}

function Show-Extras([string]$game, [string]$when) {
    $extras = Get-Extras $game
    if ($extras.Count -eq 0) { return }

    $loaders = @($extras | Where-Object { $LoaderDlls -contains $_.Name.ToLowerInvariant() })
    $rest = @($extras | Where-Object { $LoaderDlls -notcontains $_.Name.ToLowerInvariant() })
    if ($loaders.Count -gt 0) {
        Say "  Another mod loader is in the game folder: $(($loaders | ForEach-Object Name) -join ', ')" 'Yellow'
        Say "  It $when. Move it out of the game folder if you don't want it." 'Yellow'
    }
    if ($rest.Count -gt 0) {
        Say "  Also in the game folder (not loaded by the game on their own): $(($rest | ForEach-Object Name) -join ', ')" 'DarkGray'
    }
}

function Test-GameRunning {
    if (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue) {
        Say 'Among Us is running. Close it first, then run this again.' 'Yellow'
        return $true
    }
    return $false
}

try {
    $game = Find-GameDir
    $iso = Join-Path $game $IsolatedName
    $inGame = Get-Present $game
    $inIso = Get-Present $iso
    $ebauInGame = Test-Path -LiteralPath (Join-Path $game 'BepInEx\plugins\BetterAmongUs.dll')
    $ebauInIso = Test-Path -LiteralPath (Join-Path $iso 'BepInEx\plugins\BetterAmongUs.dll')

    Say "Among Us folder: $game" 'DarkGray'

    switch ($Mode) {
        'status' {
            if ($ebauInGame) {
                Say 'EBAU is ON.' 'Green'
                if ($inIso.Count -gt 0) { Say "  '$IsolatedName' also holds an older set of EBAU files. They are not used." 'DarkGray' }
                Show-Extras $game 'loads alongside EBAU'
            }
            elseif ($inIso.Count -gt 0) {
                Say "EBAU is OFF. Its files are in '$IsolatedName'." 'Cyan'
                if ($inGame.Count -gt 0) { Say "  The game folder has files of another mod: $($inGame -join ', ')" 'Yellow' }
                Show-Extras $game 'loads when you start the game'
            }
            else {
                Say 'No EBAU files found, neither in the game folder nor in EBAU Isolated.' 'Yellow'
                if ($inGame.Count -gt 0) { Say "  The game folder has: $($inGame -join ', ')" 'Yellow' }
            }
            exit 0
        }

        'off' {
            if (-not $ebauInGame) {
                if ($inIso.Count -gt 0) { Say "EBAU is already OFF. Its files are in '$IsolatedName'." 'Cyan'; exit 0 }
                if ($inGame.Count -gt 0) {
                    Say "The mod files in the game folder ($($inGame -join ', ')) are not EBAU (there is no BepInEx\plugins\BetterAmongUs.dll), so nothing was moved." 'Yellow'
                    exit 1
                }
                Say 'EBAU is not installed in this game folder, so there is nothing to turn off.' 'Yellow'
                exit 1
            }
            if (Test-GameRunning) { exit 1 }

            New-Item -ItemType Directory -Path $iso -Force | Out-Null
            if ($inIso.Count -gt 0) {
                # An older EBAU set from before a reinstall: keep it, out of the way
                $old = Join-Path $iso "older copy $(Get-Stamp)"
                New-Item -ItemType Directory -Path $old -Force | Out-Null
                Move-All @($inIso | ForEach-Object { @{ From = (Join-Path $iso $_); To = (Join-Path $old $_) } })
                Say "  An older set of EBAU files in '$IsolatedName' was moved to '$(Split-Path -Leaf $old)'." 'DarkGray'
            }

            Move-All @($inGame | ForEach-Object { @{ From = (Join-Path $game $_); To = (Join-Path $iso $_) } })
            Say "EBAU is OFF. Moved to '$IsolatedName': $($inGame -join ', ')" 'Cyan'
            Say '  Among Us now starts vanilla. Run "ebau on" (or EBAU ON.bat) to bring EBAU back.' 'Gray'
            Show-Extras $game 'still loads when you start the game'
            exit 0
        }

        'on' {
            if ($ebauInGame) {
                Say 'EBAU is already ON.' 'Green'
                if ($inIso.Count -gt 0) { Say "  '$IsolatedName' also holds an older set of EBAU files. They were left there." 'DarkGray' }
                exit 0
            }
            if ($inIso.Count -eq 0) { Say "There is nothing in '$IsolatedName' to move back." 'Yellow'; exit 1 }
            if (-not $ebauInIso) { Say "  Note: '$IsolatedName' has no BepInEx\plugins\BetterAmongUs.dll. Moving back what is there." 'Yellow' }
            if (Test-GameRunning) { exit 1 }

            $pairs = New-Object System.Collections.Generic.List[object]
            $taken = @($inIso | Where-Object { Test-Path -LiteralPath (Join-Path $game $_) })
            $other = $null
            if ($taken.Count -gt 0) {
                # Another mod's files have the same names: park them instead of overwriting them
                $other = Join-Path (Join-Path $game $OtherName) (Get-Stamp)
                New-Item -ItemType Directory -Path $other -Force | Out-Null
                foreach ($t in $taken) { $pairs.Add(@{ From = (Join-Path $game $t); To = (Join-Path $other $t) }) }
            }
            foreach ($i in $inIso) { $pairs.Add(@{ From = (Join-Path $iso $i); To = (Join-Path $game $i) }) }

            Move-All $pairs
            if ($other) {
                Say "  Another mod's files were in the way and were moved to '$OtherName\$(Split-Path -Leaf $other)': $($taken -join ', ')" 'Yellow'
            }
            Say "EBAU is ON. Moved back: $($inIso -join ', ')" 'Green'
            Show-Extras $game 'loads alongside EBAU'
            exit 0
        }
    }
}
catch {
    Say $_.Exception.Message 'Red'
    exit 1
}
