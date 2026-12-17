<#
.SYNOPSIS
    Installs Even BETTER Among Us (with BepInEx and CustomRoleTimers) into your Among Us folder.

.DESCRIPTION
    The easy way: double-click "Install EBAU.bat" next to this script. Windows blocks .ps1 scripts by default,
    and the .bat starts this script in a way Windows allows.

    First it asks which version of Among Us you have: Steam, Epic Games, Microsoft Store (Xbox app) or itch.io.
    It looks for that version's Among Us folder in its usual places, and if it can not find it, it asks you to
    pick the folder yourself. Then it copies everything in the "game-files" folder into the Among Us folder
    (BepInEx loader, .NET runtime, Doorstop, BetterAmongUs.dll, CustomRoleTimers.dll and the EBAU Switch).

    - Your current BepInEx\plugins\BetterAmongUs.dll is saved as BetterAmongUs.dll.backup first
      (only once, the first backup is kept).
    - An existing BepInEx\config\BepInEx.cfg is kept as it is, so your settings survive.
    - Other BepInEx plugins and configs that are already in the game folder are left alone.
    - If the game folder needs administrator rights (Epic Games installs to Program Files), it asks Windows
      for them and carries on in an administrator window.

    Without a "game-files" folder next to it (GitHub's "Download ZIP" of the source code), it offers to
    download the latest release from GitHub and install that. In a repository checkout with the plugins
    built, it copies only the two plugin DLLs into an existing BepInEx\plugins folder.

.PARAMETER Store
    Steam, Epic, Store or Itch. If left out, the script asks.

.PARAMETER GameDir
    The Among Us folder. If left out, the script looks for it, and asks you to pick it if it can not find it.

.PARAMETER NoPause
    Do not wait for Enter before closing.

.EXAMPLE
    .\Install-EvenBetter.ps1
    .\Install-EvenBetter.ps1 -Store Epic
    .\Install-EvenBetter.ps1 -GameDir "D:\Games\Among Us"
#>
param(
    [ValidateSet('', 'Steam', 'Epic', 'Store', 'Itch')]
    [string]$Store = '',
    [string]$GameDir = '',
    [switch]$NoPause
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$scriptPath = $MyInvocation.MyCommand.Path
$repo = 'KallMeKayZee/Even-BETTER-Among-Us'
try { $Host.UI.RawUI.WindowTitle = 'Even BETTER Among Us installer' } catch { }

$storeNames = @{ Steam = 'Steam'; Epic = 'Epic Games'; Store = 'Microsoft Store (Xbox app)'; Itch = 'itch.io' }

# Every way out waits for Enter, so the window never closes before the message can be read
function Finish([int]$code) {
    if (-not $NoPause) {
        Write-Host ''
        Read-Host 'Press Enter to close' | Out-Null
    }
    exit $code
}

function Say([string]$text, [string]$color = 'Gray') { Write-Host $text -ForegroundColor $color }

function Is-GameDir([string]$dir) {
    return ($dir -and (Test-Path -LiteralPath (Join-Path $dir 'Among Us.exe')))
}

# A folder with Among Us.exe in it or a few folders below it (someone may pick "XboxGames\Among Us" instead of its "Content")
function Resolve-GameDir([string]$dir) {
    if (-not $dir) { return $null }
    $dir = $dir.Trim().Trim('"')
    if (-not (Test-Path -LiteralPath $dir -PathType Container)) { return $null }
    if (Is-GameDir $dir) { return (Resolve-Path -LiteralPath $dir).Path.TrimEnd('\') }
    $exe = Get-ChildItem -LiteralPath $dir -Filter 'Among Us.exe' -Recurse -Depth 3 -File -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($exe) { return $exe.DirectoryName.TrimEnd('\') }
    return $null
}

# ---------- where each store puts the game ----------

function Find-Steam {
    $dirs = New-Object System.Collections.Generic.List[string]
    $roots = @('C:\Program Files (x86)\Steam', 'C:\Program Files\Steam')
    try {
        $reg = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamPath
        if ($reg) { $roots += ($reg -replace '/', '\') }
    } catch { }
    foreach ($root in ($roots | Select-Object -Unique)) {
        $dirs.Add((Join-Path $root 'steamapps\common\Among Us'))
        $vdf = Join-Path $root 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $dirs.Add((Join-Path ($m.Groups[1].Value -replace '\\\\', '\') 'steamapps\common\Among Us'))
            }
        }
    }
    return $dirs
}

function Find-Epic {
    $dirs = New-Object System.Collections.Generic.List[string]
    $manifests = Join-Path $env:ProgramData 'Epic\EpicGamesLauncher\Data\Manifests'
    if (Test-Path -LiteralPath $manifests) {
        foreach ($item in (Get-ChildItem -LiteralPath $manifests -Filter *.item -ErrorAction SilentlyContinue)) {
            try {
                $j = Get-Content -LiteralPath $item.FullName -Raw | ConvertFrom-Json
                if ($j.DisplayName -eq 'Among Us' -or $j.InstallLocation -match 'AmongUs|Among Us') { $dirs.Add($j.InstallLocation) }
            } catch { }
        }
    }
    # The newer Epic Games Launcher keeps its list of installed games here instead (one JSON object a line)
    $eglv2 = Join-Path $env:LOCALAPPDATA 'com.epicgames.eglv2\installations.jsonl'
    if (Test-Path -LiteralPath $eglv2) {
        foreach ($line in (Get-Content -LiteralPath $eglv2 -ErrorAction SilentlyContinue)) {
            try {
                $j = $line | ConvertFrom-Json
                if ($j.dir -and ($j.artifactId -eq '963137e4c29d4c79a81323b8fab03a40' -or $j.namespace -eq '33956bcb55d4452d8c47e16b94e294bd' -or $j.dir -match 'AmongUs|Among Us')) { $dirs.Add($j.dir) }
            } catch { }
        }
    }
    $dirs.Add('C:\Program Files\Epic Games\AmongUs')
    $dirs.Add('C:\Program Files\Epic Games\Among Us')
    return $dirs
}

function Find-MsStore {
    $dirs = New-Object System.Collections.Generic.List[string]
    foreach ($drive in (Get-PSDrive -PSProvider FileSystem -ErrorAction SilentlyContinue)) {
        $dirs.Add((Join-Path $drive.Root 'XboxGames\Among Us\Content'))
    }
    $dirs.Add('C:\Program Files\ModifiableWindowsApps\Among Us')
    return $dirs
}

function Find-Itch {
    $dirs = New-Object System.Collections.Generic.List[string]
    # The itch app installs games in %APPDATA%\itch\apps; a download from the website is wherever it was extracted
    foreach ($base in @((Join-Path $env:APPDATA 'itch\apps'), (Join-Path $env:USERPROFILE 'Downloads'), (Join-Path $env:USERPROFILE 'Desktop'))) {
        if (-not (Test-Path -LiteralPath $base)) { continue }
        foreach ($exe in (Get-ChildItem -LiteralPath $base -Filter 'Among Us.exe' -Recurse -Depth 3 -File -ErrorAction SilentlyContinue)) {
            $dirs.Add($exe.DirectoryName)
        }
    }
    return $dirs
}

# The folder picker; typing the path if the picker can not open
function Pick-GameDir([string]$storeName) {
    Say ''
    Say "Could not find Among Us ($storeName) in its usual place." 'Yellow'
    Say 'A window will open: pick your Among Us folder (the one with "Among Us.exe" in it).' 'Yellow'
    switch ($storeName) {
        'Steam' { Say '  In Steam: right-click Among Us > Manage > Browse local files shows it.' }
        'Epic Games' { Say '  In the Epic Games Launcher: Library > Among Us > ... > Manage > the folder icon shows it.' }
        'Microsoft Store (Xbox app)' { Say '  In the Xbox app: Library > right-click Among Us > Manage > Files > Browse. Pick the "Content" folder.' }
        'itch.io' { Say '  In the itch app: Library > the gear next to Among Us > Manage > Open folder in Explorer shows it.' }
    }
    $dialogWorks = $true
    while ($true) {
        $picked = $null
        if ($dialogWorks) {
            try {
                Add-Type -AssemblyName System.Windows.Forms
                $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
                $dialog.Description = "Pick your Among Us folder ($storeName) - the folder with Among Us.exe in it"
                $dialog.ShowNewFolderButton = $false
                $owner = New-Object System.Windows.Forms.Form -Property @{ TopMost = $true; ShowInTaskbar = $false }
                $result = $dialog.ShowDialog($owner)
                $owner.Dispose()
                if ($result -eq [System.Windows.Forms.DialogResult]::OK) {
                    $picked = $dialog.SelectedPath
                } else {
                    $typed = Read-Host 'No folder picked. Press Enter to pick again, type the folder path, or type Q to quit'
                    if ($typed -match '^\s*q\s*$') { return $null }
                    $picked = $typed
                    if (-not $picked) { continue }
                }
            } catch {
                $dialogWorks = $false
            }
        }
        if (-not $dialogWorks) {
            $picked = Read-Host 'Type or paste the path to your Among Us folder (or Q to quit)'
            if ($picked -match '^\s*q\s*$') { return $null }
        }
        $dir = Resolve-GameDir $picked
        if ($dir) { return $dir }
        Say "Among Us.exe is not in that folder: $picked" 'Red'
    }
}

try {
    Say '=================================================' 'Green'
    Say '        Even BETTER Among Us - installer' 'Green'
    Say '=================================================' 'Green'
    Say ''

    # ---------- 1. Which Among Us ----------
    if (-not $Store -and -not $GameDir) {
        Say 'Which version of Among Us do you want to install Even BETTER Among Us into?' 'Cyan'
        Say '  1. Steam'
        Say '  2. Epic Games'
        Say '  3. Microsoft Store (Xbox app)'
        Say '  4. itch.io'
        while (-not $Store) {
            $answer = (Read-Host 'Type 1, 2, 3 or 4 and press Enter').Trim()
            switch ($answer) {
                '1' { $Store = 'Steam' }
                '2' { $Store = 'Epic' }
                '3' { $Store = 'Store' }
                '4' { $Store = 'Itch' }
                default { Say 'Please type 1, 2, 3 or 4.' 'Yellow' }
            }
        }
    }

    # ---------- 2. Its folder ----------
    if ($GameDir) {
        $dir = Resolve-GameDir $GameDir
        if (-not $dir) {
            Say "Among Us.exe was not found in: $GameDir" 'Red'
            Finish 1
        }
        $GameDir = $dir
    } else {
        $storeName = $storeNames[$Store]
        Say ''
        Say "Looking for Among Us ($storeName)..."
        $candidates = switch ($Store) {
            'Steam' { Find-Steam }
            'Epic' { Find-Epic }
            'Store' { Find-MsStore }
            'Itch' { Find-Itch }
        }
        # The same folder can be listed twice in different letter case (Steam's registry path is lower case)
        $seen = @{}
        $found = @()
        foreach ($c in $candidates) {
            if (-not (Is-GameDir $c)) { continue }
            $full = (Resolve-Path -LiteralPath $c).Path.TrimEnd('\')
            if ($seen.ContainsKey($full)) { continue }
            $seen[$full] = $true
            $found += $full
        }
        if ($found.Count -eq 1) {
            $GameDir = $found[0]
            Say "Found it: $GameDir" 'Green'
        } elseif ($found.Count -gt 1) {
            Say "Found more than one copy of Among Us ($storeName):"
            for ($i = 0; $i -lt $found.Count; $i++) { Say ("  {0}. {1}" -f ($i + 1), $found[$i]) }
            while (-not $GameDir) {
                $pick = (Read-Host 'Which one? Type its number').Trim()
                $n = 0
                if ([int]::TryParse($pick, [ref]$n) -and $n -ge 1 -and $n -le $found.Count) { $GameDir = $found[$n - 1] }
                else { Say 'That is not one of the numbers above.' 'Yellow' }
            }
        } else {
            $GameDir = Pick-GameDir $storeName
            if (-not $GameDir) {
                Say 'Nothing was installed.' 'Yellow'
                Finish 1
            }
            Say "Using: $GameDir" 'Green'
        }
    }

    if ($GameDir -match '\\WindowsApps\\') {
        Say ''
        Say 'This copy of Among Us is in the locked WindowsApps folder, which Windows does not let anyone change.' 'Red'
        Say 'Reinstall Among Us from the Xbox app into a normal folder (Xbox app > Settings > Install options),' 'Red'
        Say 'which puts it in XboxGames\Among Us\Content, then run this installer again.' 'Red'
        Finish 1
    }

    # ---------- 3. Game closed, folder writable ----------
    while (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue) {
        Say ''
        $answer = Read-Host 'Among Us is running. Close it, then press Enter to carry on (or type Q to quit)'
        if ($answer -match '^\s*q\s*$') { Say 'Nothing was installed.' 'Yellow'; Finish 1 }
    }

    $probe = Join-Path $GameDir '.ebau-install-test'
    try {
        [System.IO.File]::WriteAllText($probe, 'test')
        Remove-Item -LiteralPath $probe -Force -ErrorAction SilentlyContinue
    } catch {
        $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
        if ($isAdmin) {
            Say "Windows does not allow writing to $GameDir, even as administrator." 'Red'
            Finish 1
        }
        Say ''
        Say 'This folder needs administrator rights to change. Windows will ask; the install carries on in a new window.' 'Yellow'
        $elevate = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$scriptPath`"", '-GameDir', "`"$GameDir`"")
        try {
            Start-Process -FilePath 'powershell.exe' -ArgumentList $elevate -Verb RunAs | Out-Null
            exit 0
        } catch {
            Say 'Administrator rights were not given, so nothing was installed.' 'Red'
            Finish 1
        }
    }

    # EBAU turned off with the EBAU Switch: its files (and settings) wait in "EBAU Isolated"
    $isolatedPlugin = Join-Path $GameDir 'EBAU Isolated\BepInEx\plugins\BetterAmongUs.dll'
    if ((Test-Path -LiteralPath $isolatedPlugin) -and -not (Test-Path -LiteralPath (Join-Path $GameDir 'BepInEx\plugins\BetterAmongUs.dll'))) {
        Say 'EBAU is turned off: its files and your settings are in "EBAU Isolated".' 'Yellow'
        Say 'Turn it on first with "EBAU Switch\EBAU ON.bat" in your Among Us folder, then run this again.' 'Yellow'
        Finish 1
    }

    # ---------- 4. What to install ----------
    $payload = Join-Path $here 'game-files'
    $fullInstall = Test-Path -LiteralPath (Join-Path $payload 'BepInEx\plugins\BetterAmongUs.dll')
    $bau = $null
    $crt = $null
    if (-not $fullInstall) {
        foreach ($c in @($here, (Join-Path $here '..\src\bin\Release\net6.0'))) {
            if (-not $bau -and (Test-Path -LiteralPath (Join-Path $c 'BetterAmongUs.dll'))) { $bau = Join-Path $c 'BetterAmongUs.dll' }
        }
        foreach ($c in @($here, (Join-Path $here '..\CustomRoleTimers\bin\Release\net6.0'))) {
            if (-not $crt -and (Test-Path -LiteralPath (Join-Path $c 'CustomRoleTimers.dll'))) { $crt = Join-Path $c 'CustomRoleTimers.dll' }
        }
    }

    if (-not $fullInstall -and -not ($bau -and $crt -and (Test-Path -LiteralPath (Join-Path $GameDir 'BepInEx\plugins')))) {
        # The source code download has the installer but not the game files: fetch the release
        Say ''
        Say 'This folder has the installer but not the EBAU game files (this happens with the' 'Yellow'
        Say 'source code download from GitHub). The release zip from the Releases page has them.' 'Yellow'
        $answer = Read-Host 'Download the latest Even BETTER Among Us release from GitHub now and install it? (Y/N)'
        if ($answer -notmatch '^\s*y') { Say 'Nothing was installed.' 'Yellow'; Finish 1 }

        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        $release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers @{ 'User-Agent' = 'EBAU-Installer' } -UseBasicParsing
        $asset = $release.assets | Where-Object { $_.name -like 'Even-BETTER-Among-Us-v*.zip' } | Select-Object -First 1
        if (-not $asset) { throw "The latest release ($($release.tag_name)) has no zip to download." }
        $work = Join-Path $env:TEMP ("ebau-install-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
        New-Item -ItemType Directory -Path $work -Force | Out-Null
        $zip = Join-Path $work $asset.name
        Say "Downloading $($asset.name) ($([math]::Round($asset.size / 1MB, 1)) MB)..."
        $ProgressPreference = 'SilentlyContinue'
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -UseBasicParsing -Headers @{ 'User-Agent' = 'EBAU-Installer' }
        Expand-Archive -LiteralPath $zip -DestinationPath $work -Force
        $plugin = Get-ChildItem -LiteralPath $work -Recurse -Filter 'BetterAmongUs.dll' -File | Where-Object { $_.FullName -match '\\game-files\\BepInEx\\plugins\\' } | Select-Object -First 1
        if (-not $plugin) { throw 'The downloaded zip has no game-files folder.' }
        $payload = $plugin.Directory.Parent.Parent.FullName
        $fullInstall = $true
        Say "Downloaded $($release.tag_name)." 'Green'
    }

    $plugins = Join-Path $GameDir 'BepInEx\plugins'
    $target = Join-Path $plugins 'BetterAmongUs.dll'
    $backup = "$target.backup"

    if ($fullInstall) {
        if ((Test-Path -LiteralPath $target) -and -not (Test-Path -LiteralPath $backup)) {
            Copy-Item -LiteralPath $target -Destination $backup
            Say "Saved your current BetterAmongUs.dll as $backup"
        }

        Say ''
        Say "Installing into $GameDir ..."
        $copied = 0
        $kept = 0
        $payloadFull = (Resolve-Path -LiteralPath $payload).Path.TrimEnd('\')
        foreach ($file in (Get-ChildItem -LiteralPath $payloadFull -Recurse -File -Force)) {
            $rel = $file.FullName.Substring($payloadFull.Length + 1)
            $dest = Join-Path $GameDir $rel
            # Keep the player's own BepInEx settings
            if ($rel -ieq 'BepInEx\config\BepInEx.cfg' -and (Test-Path -LiteralPath $dest)) { $kept++; continue }
            New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $dest -Force
            try { Unblock-File -LiteralPath $dest -ErrorAction SilentlyContinue } catch { }
            $copied++
        }

        if (-not (Test-Path -LiteralPath $target) -or -not (Test-Path -LiteralPath (Join-Path $GameDir 'winhttp.dll'))) {
            throw 'The files were copied but BetterAmongUs.dll or winhttp.dll is not in the game folder afterwards.'
        }

        Say ''
        Say "Installed Even BETTER Among Us ($copied files copied, $kept setting file kept)." 'Green'
        Say "  $GameDir"
        Say 'Start Among Us the normal way. The first start takes longer while BepInEx prepares itself;'
        Say 'a console window with EVEN BETTER AMONG US opens next to the game.'
        Say 'If something does not show up, check BepInEx\LogOutput.log in the game folder.'
        Finish 0
    }

    # Repository checkout: plugin DLLs only
    if ((Test-Path -LiteralPath $target) -and -not (Test-Path -LiteralPath $backup)) {
        Copy-Item -LiteralPath $target -Destination $backup
        Say "Saved your current BetterAmongUs.dll as $backup"
    }
    Copy-Item -LiteralPath $bau -Destination $target -Force
    Copy-Item -LiteralPath $crt -Destination (Join-Path $plugins 'CustomRoleTimers.dll') -Force
    Say ''
    Say 'Installed (plugins only):' 'Green'
    Say "  $target"
    Say "  $(Join-Path $plugins 'CustomRoleTimers.dll')"
    Finish 0
}
catch {
    Say ''
    Say 'The install did not finish:' 'Red'
    Say "  $($_.Exception.Message)" 'Red'
    Say 'If it says access is denied, close Among Us and its launcher and run the installer again.' 'Yellow'
    Say "Still stuck? Open an issue at https://github.com/$repo/issues with this message." 'Yellow'
    Finish 1
}
