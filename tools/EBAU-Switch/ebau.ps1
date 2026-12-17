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
    ebau watch   Auto Farm watchdog, for leaving the farm running overnight. Every 30 seconds it checks
                 the game: if Among Us closed or crashed while the farm was running (you did not press
                 STOP), it starts the game again, and the farm resumes by itself. If the game stops
                 responding for 3 minutes, it closes it and starts it again. It does nothing while the
                 farm is stopped. Close its window to end it. Its log is Better_Data\AutoFarm\watchdog.log.
    ebau relaunch  Used by the Auto Farm when it restarts the game by itself (for example after the sign-in was
                 lost): waits for Among Us to close, then starts it again. Not needed by hand.
    ebau mousetest  Checks whether moving the mouse fast makes Windows stall (the "crewmates freeze when
                 I move the mouse over the buttons" stutter). Opens a window, asks you to move the mouse
                 in fast circles, and reports your mouse's reports per second, the stalls, and which
                 running programs commonly hook the mouse. Among Us does not need to be open.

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
    [ValidateSet('on', 'off', 'status', 'watch', 'mousetest', 'relaunch')]
    [string]$Mode = 'status',

    [string]$GameDir,

    # For relaunch: the Among Us process to wait for
    [int]$GamePid = 0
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

# Programs that commonly hook the mouse (overlays, macro and clip tools). Any of them can make each mouse report slow.
$MouseHookers = [ordered]@{
    'Medal'              = 'Medal (clip recorder)'
    'Discord'            = 'Discord (overlay, push-to-talk)'
    'RazerAppEngine'     = 'Razer Synapse'
    'Razer Synapse'      = 'Razer Synapse'
    'RzSynapse'          = 'Razer Synapse'
    'lghub_agent'        = 'Logitech G HUB'
    'lghub'              = 'Logitech G HUB'
    'voicemeeter8x64'    = 'Voicemeeter (macro buttons)'
    'voicemeeterpro'     = 'Voicemeeter'
    'VoicemeeterMacroButtons' = 'Voicemeeter macro buttons'
    'RBTray'             = 'RBTray (hooks every window)'
    'AutoHotkey'         = 'AutoHotkey'
    'AutoHotkey64'       = 'AutoHotkey'
    'AutoHotkeyU64'      = 'AutoHotkey'
    'Overwolf'           = 'Overwolf'
    'obs64'              = 'OBS Studio'
    'wallpaper64'        = 'Wallpaper Engine'
    'wallpaper32'        = 'Wallpaper Engine'
    'MSIAfterburner'     = 'MSI Afterburner'
    'RTSS'               = 'RivaTuner Statistics Server'
    'GameBar'            = 'Xbox Game Bar'
    'PowerToys'          = 'PowerToys'
}

function Test-Mouse {
    Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

public class EbauMouseTest : Form
{
    [StructLayout(LayoutKind.Sequential)] struct RAWINPUTDEVICE { public ushort Page; public ushort Usage; public uint Flags; public IntPtr Target; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] d, uint n, uint size);
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w; public IntPtr l; public uint t; public int x; public int y; }
    [DllImport("user32.dll")] static extern bool PeekMessage(out MSG msg, IntPtr h, uint a, uint b, uint r);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG msg);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG msg);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p);

    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly List<double> reports = new List<double>();
    readonly Label label;

    public EbauMouseTest()
    {
        Text = "EBAU mouse lag test";
        Width = 900; Height = 520; StartPosition = FormStartPosition.CenterScreen; TopMost = true;
        BackColor = Color.FromArgb(20, 24, 32);
        label = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 16f), TextAlign = ContentAlignment.MiddleCenter,
            Text = "Move your mouse in big, fast circles inside this window\nand keep going until it says done (about 8 seconds)." };
        Controls.Add(label);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x00FF) reports.Add(clock.Elapsed.TotalSeconds);
        base.WndProc(ref m);
    }

    void Pump()
    {
        MSG m;
        while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) { TranslateMessage(ref m); DispatchMessage(ref m); }
    }

    // Returns: reports per second, loops, stalls over 50 ms, worst stall ms, or -1 when the mouse never moved
    public static double[] Run()
    {
        timeBeginPeriod(1);
        var f = new EbauMouseTest();
        f.Show(); f.Activate(); Application.DoEvents();
        var dev = new RAWINPUTDEVICE[1];
        dev[0].Page = 1; dev[0].Usage = 2; dev[0].Flags = 0x100; dev[0].Target = f.Handle;
        RegisterRawInputDevices(dev, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)));

        double wait = f.clock.Elapsed.TotalSeconds + 30;
        while (f.reports.Count < 50 && f.clock.Elapsed.TotalSeconds < wait && f.Visible) { f.Pump(); Thread.Sleep(5); }
        if (f.reports.Count < 50 || !f.Visible) { f.Close(); return new double[] { -1, 0, 0, 0 }; }

        double start = f.clock.Elapsed.TotalSeconds, end = start + 8, last = start, worst = 0;
        int loops = 0, stalls = 0;
        while (f.clock.Elapsed.TotalSeconds < end && f.Visible)
        {
            f.Pump();
            Thread.Sleep(15);
            double now = f.clock.Elapsed.TotalSeconds, gap = (now - last) * 1000;
            last = now; loops++;
            if (gap > 50) stalls++;
            if (gap > worst) worst = gap;
            f.label.Text = string.Format("Keep moving the mouse in fast circles...  {0:0}", Math.Max(0, end - now));
        }

        // Average report rate while the mouse moved (arrival times bunch up after a stall, so no peak)
        int first = f.reports.FindIndex(t => t >= start);
        double peak = 0;
        if (first >= 0 && f.reports.Count - first > 1)
            peak = (f.reports.Count - first - 1) / Math.Max(0.5, f.reports[f.reports.Count - 1] - f.reports[first]);
        f.label.Text = "Done.";
        Application.DoEvents();
        f.Close();
        return new double[] { peak, loops, stalls, worst };
    }
}
"@
    Say 'Mouse lag test' 'Cyan'
    Say 'A window opens. Move the mouse in big, fast circles inside it until it says done.'
    $r = [EbauMouseTest]::Run()
    if ($r[0] -lt 0) { Say 'The mouse did not move (or the window was closed). Nothing measured.' 'Yellow'; return }

    $rate = [int]$r[0]; $stalls = [int]$r[2]; $worst = [int]$r[3]
    Say ''
    Say ("Mouse reports per second: about {0}" -f $rate)
    Say ("Stalls while moving: {0} of {1} frames took over 50 ms, the worst {2} ms" -f $stalls, [int]$r[1], $worst)
    Say ''
    $found = @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $MouseHookers.Contains($_.ProcessName) } | ForEach-Object { $MouseHookers[$_.ProcessName] } | Sort-Object -Unique)

    if ($stalls -le 2 -and $worst -lt 100) {
        Say 'No stutter: Windows keeps up with your mouse. If Among Us still stutters, run this again while it is open.' 'Green'
    }
    else {
        Say 'Windows stalls when your mouse moves fast. This happens outside Among Us and EBAU: every window on your PC' 'Yellow'
        Say 'waits while a program that hooks the mouse handles each mouse report, and fast mice send hundreds a second.' 'Yellow'
        Say ''
        Say 'Try, then run this test again:'
        Say '  1. Lower the polling rate (report rate) in your mouse software to 250 or 500 Hz. This alone usually fixes it.'
        if ($found.Count -gt 0) {
            Say '  2. Close these programs one at a time (they are running and commonly hook the mouse):'
            foreach ($p in $found) { Say "       - $p" }
        }
        else {
            Say '  2. Close overlay, macro and clip recording programs one at a time.'
        }
    }
}

# Asks Windows to keep the PC and screen awake (or lets it sleep again). Laptops with Modern Standby go to
# sleep soon after the screen turns off, which drops the farm's connection and sign-in.
function Set-KeepAwake([bool]$on) {
    if (-not ('EbauPower' -as [type])) {
        Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
public static class EbauPower {
    [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);
}
"@
    }
    $flags = [uint32]2147483648
    if ($on) { $flags = [uint32]2147483651 }
    [void][EbauPower]::SetThreadExecutionState($flags)
}

function Write-FarmNote([string]$game, [string]$text, [string]$color = 'Gray') {
    $line = "$((Get-Date).ToString('yyyy-MM-dd HH:mm:ss')) $text"
    Say $line $color
    try {
        $dir = Join-Path $game 'Better_Data\AutoFarm'
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        Add-Content -LiteralPath (Join-Path $dir 'watchdog.log') -Value $line
    }
    catch { }
}

# Start Among Us the way its store does: Epic Games signs the game in when its launcher starts it, and the
# Microsoft Store version only gets its Xbox sign-in and save when it starts as the Store app
function Start-AmongUs([string]$game) {
    if ($game -match '\\steamapps\\common\\') { Start-Process 'steam://rungameid/945360' }
    elseif ((Test-Path -LiteralPath (Join-Path $game '.egstore')) -or $game -match '\\Epic Games\\') { Start-Process 'com.epicgames.launcher://apps/33956bcb55d4452d8c47e16b94e294bd%3A729a86a5146640a2ace9e8c595414c56%3A963137e4c29d4c79a81323b8fab03a40?action=launch&silent=true' }
    elseif ($game -match '\\(XboxGames|WindowsApps)\\' -or (Test-Path -LiteralPath (Join-Path $game 'MicrosoftGame.config'))) {
        $pfn = (Get-AppxPackage -Name 'Innersloth.AmongUs' -ErrorAction SilentlyContinue | Select-Object -First 1).PackageFamilyName
        if (-not $pfn) { $pfn = 'Innersloth.AmongUs_fw5x688tam7rm' }
        Start-Process 'explorer.exe' "shell:AppsFolder\$pfn!Game"
    }
    else { Start-Process -FilePath (Join-Path $game 'Among Us.exe') -WorkingDirectory $game }
}

# The Auto Farm restarting the game by itself: wait for it to close, then start it again
function Restart-AmongUs([string]$game, [int]$gamePid) {
    Set-KeepAwake $true
    Write-FarmNote $game 'The Auto Farm asked for a restart of Among Us. Waiting for it to close.' 'Yellow'
    $deadline = (Get-Date).AddMinutes(2)
    while ((Get-Date) -lt $deadline) {
        $p = $null
        if ($gamePid -gt 0) { $p = Get-Process -Id $gamePid -ErrorAction SilentlyContinue }
        else { $p = Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue | Select-Object -First 1 }
        if (-not $p) { break }
        Start-Sleep -Seconds 2
    }
    $left = $null
    if ($gamePid -gt 0) { $left = Get-Process -Id $gamePid -ErrorAction SilentlyContinue }
    if ($left) {
        Write-FarmNote $game 'Among Us did not close within 2 minutes, closing it.' 'Yellow'
        try { Stop-Process -Id $gamePid -Force } catch { }
    }
    # Steam keeps the game marked as running for a few seconds after it closes (cloud sync) and ignores a
    # launch meanwhile, so wait a little and retry until the game is really back
    Start-Sleep -Seconds 20
    $started = $false
    for ($try = 1; $try -le 5; $try++) {
        if (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue) {
            Write-FarmNote $game 'Among Us is running again; the farm resumes on the main menu.'
            $started = $true
            break
        }
        Write-FarmNote $game "Starting Among Us again (try $try of 5)." 'Yellow'
        Start-AmongUs $game
        $until = (Get-Date).AddSeconds(45)
        while ((Get-Date) -lt $until -and -not (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue)) { Start-Sleep -Seconds 3 }
    }
    if (-not $started -and -not (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue)) {
        Write-FarmNote $game 'Among Us did not start after 5 tries. The watchdog (if running) keeps trying.' 'Red'
    }
    elseif (-not $started) {
        Write-FarmNote $game 'Among Us is running again; the farm resumes on the main menu.'
    }
    # Stay awake while the game loads and signs in
    Start-Sleep -Seconds 120
    Set-KeepAwake $false
}

function Test-GameRunning {
    if (Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue) {
        Say 'Among Us is running. Close it first, then run this again.' 'Yellow'
        return $true
    }
    return $false
}

function Watch-Farm([string]$game) {
    $cfg = Join-Path $game 'BepInEx\config\com.d1gq.betteramongus.cfg'
    $logDir = Join-Path $game 'Better_Data\AutoFarm'
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
    $log = Join-Path $logDir 'watchdog.log'
    $steam = $game -like '*\steamapps\common\*'

    function Note([string]$text, [string]$color = 'Gray') {
        $line = "$((Get-Date).ToString('yyyy-MM-dd HH:mm:ss')) $text"
        Say $line $color
        try { Add-Content -LiteralPath $log -Value $line } catch { }
    }

    function Farm-Wanted {
        # The Auto Farm keeps this file while a routine runs
        if (Test-Path -LiteralPath (Join-Path $game 'BepInEx\config\ebau.farm.running')) { return $true }
        if (-not (Test-Path -LiteralPath $cfg)) { return $false }
        return [bool](Select-String -LiteralPath $cfg -Pattern '^\s*ResumePending\s*=\s*true\s*$' -Quiet)
    }

    function Start-Game { Start-AmongUs $game }

    $host.UI.RawUI.WindowTitle = 'EBAU Auto Farm watchdog'
    Note 'Watchdog started. It restarts Among Us if it closes, crashes or hangs while the Auto Farm runs, and keeps the PC awake meanwhile. Close this window to end it.' 'Cyan'
    $hung = 0
    $launches = @()
    while ($true) {
        $p = Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue | Select-Object -First 1
        $wanted = Farm-Wanted
        # Keep the PC awake while the farm should run, also while the game is closed or restarting
        Set-KeepAwake $wanted
        if (-not $p) {
            $hung = 0
            if ($wanted) {
                # At most 5 launches per hour, so a game that can't start doesn't loop forever
                $launches = @($launches | Where-Object { $_ -gt (Get-Date).AddHours(-1) })
                if ($launches.Count -ge 5) {
                    Note 'The game was started 5 times in the last hour without staying up. Waiting 10 minutes.' 'Yellow'
                    Start-Sleep -Seconds 600
                    continue
                }
                Note 'Among Us is not running but the farm should be. Starting the game; the farm resumes on the main menu.' 'Yellow'
                Start-Game
                $launches += Get-Date
                Start-Sleep -Seconds 90
                continue
            }
        }
        elseif ($wanted) {
            $p.Refresh()
            if (-not $p.Responding) { $hung++ } else { $hung = 0 }
            if ($hung -ge 6) {
                Note 'Among Us has not responded for 3 minutes. Closing it so it can be started again.' 'Yellow'
                try { Stop-Process -Id $p.Id -Force } catch { Note "Could not close it: $($_.Exception.Message)" 'Red' }
                $hung = 0
                Start-Sleep -Seconds 10
                continue
            }
        }
        else {
            $hung = 0
        }
        Start-Sleep -Seconds 30
    }
}

try {
    if ($Mode -eq 'mousetest') { Test-Mouse; exit 0 }
    if ($Mode -eq 'relaunch') { Restart-AmongUs (Find-GameDir) $GamePid; exit 0 }

    $game = Find-GameDir
    $iso = Join-Path $game $IsolatedName
    $inGame = Get-Present $game
    $inIso = Get-Present $iso
    $ebauInGame = Test-Path -LiteralPath (Join-Path $game 'BepInEx\plugins\BetterAmongUs.dll')
    $ebauInIso = Test-Path -LiteralPath (Join-Path $iso 'BepInEx\plugins\BetterAmongUs.dll')

    Say "Among Us folder: $game" 'DarkGray'

    switch ($Mode) {
        'watch' {
            Watch-Farm $game
            exit 0
        }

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
