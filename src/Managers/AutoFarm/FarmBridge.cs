using System.Linq;
using BetterAmongUs.Farm;
using BetterAmongUs.Farm.Client;
using BetterAmongUs.MonoScripts;
using BetterAmongUs.Utilities;
using System.Diagnostics;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// Starts the Auto Farm engine and its controller, keeps the per-frame runner alive, and looks after the
/// unattended side: keeping the PC awake, restarting the game when it freezes, crashes or loses its sign-in,
/// and picking the routine up again after a restart.
/// </summary>
internal static class FarmBridge
{
    internal const string Tag = "AutoFarm";
    internal const string AutoFarmButtonName = "BAU_AutoFarm";

    private static GameObject? _runnerObject;
    private static bool _started;
    private static float _nextBeat;
    private static float _resumeAt = -1f;
    private static float _idleSince = -1f;
    private static bool _restarting;
    private static bool _guardRunning;

    private static string BeatPath => Path.Combine(BepInEx.Paths.ConfigPath, "ebau.farm.beat");
    private static string FlagPath => Path.Combine(BepInEx.Paths.ConfigPath, "ebau.farm.running");
    private static string GuardPath => Path.Combine(BepInEx.Paths.ConfigPath, "ebau.farm.guard.ps1");

    internal static void Init()
    {
        if (_started)
            return;
        _started = true;
        try
        {
            FarmConfig.Init(new HarmonyLib.Harmony("ebau.farm"));
            FarmClient.Init();
            FarmClient.OpenMenu = MenuKey;
            FarmClient.LeaveToMenu = LeaveToMainMenu;
            FarmClient.Toast = text => FarmMenu.Toast(text);
            Log("Auto Farm loaded.");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    /// <summary>The farm counts as on while a routine runs or actions are active.</summary>
    internal static bool FarmOn => FarmClient.RoutineRunning || FarmClient.B("armed");

    // The menu key only shows or hides the window while the farm is on, and never while typing
    private static void MenuKey()
    {
        if (!FarmOn || KEdit.Focused != null)
            return;
        FarmMenu.Toggle();
    }

    private static float _menuResetAt = -1f;
    private static bool _toMainMenu;

    /// <summary>The player pressed Stop: stop the routine, pause actions and go back to the main menu.</summary>
    internal static void StopFarm()
    {
        FarmClient.StopRoutine();
        LeaveToMainMenu();
    }

    private static int _realToShow;
    private static float _realUntil;
    private static float _realNext;

    private static void LeaveToMainMenu()
    {
        // In a glitch lobby the game reads a low level; remember the real one to show on the main menu
        if (FarmClient.LobbyReading())
        {
            _realToShow = FarmClient.LevelNow();
            _realUntil = Time.realtimeSinceStartup + 25f;
        }
        FarmClient.Send("arm 0");
        FarmMenu.Hide();
        if (FarmBlocks.Open)
            FarmBlocks.Close();
        _toMainMenu = true;
        try
        {
            var client = AmongUsClient.Instance;
            if (client != null && client.GameState != InnerNet.InnerNetClient.GameStates.NotJoined)
            {
                try
                {
                    BetterAmongUs.Farm.Fast.Stand();
                }
                catch
                {
                    // Nothing to stand down
                }
                client.ExitGame(DisconnectReasons.ExitGame);
                Log("Stop: left the game, going back to the main menu.");
                return;
            }
        }
        catch (Exception ex)
        {
            Log("Stop: could not leave the game: " + ex.Message);
        }
        _menuResetAt = Time.realtimeSinceStartup;
    }

    // Once back on the main menu (and for a little while, in case the game reads its stats again), show the real level
    private static void ShowRealLevel()
    {
        if (_realToShow <= 0 || Time.realtimeSinceStartup < _realNext)
            return;
        _realNext = Time.realtimeSinceStartup + 0.5f;
        if (Time.realtimeSinceStartup > _realUntil)
        {
            _realToShow = 0;
            return;
        }
        var client = AmongUsClient.Instance;
        if (client != null && client.GameState != InnerNet.InnerNetClient.GameStates.NotJoined)
            return;
        if (UnityEngine.Object.FindObjectOfType<MainMenuManager>() == null)
            return;
        BetterAmongUs.Farm.LevelRestore.ShowReal(_realToShow);
    }

    // Close Online / Create Game and the rest so the main menu itself shows
    private static void ResetMainMenu()
    {
        _menuResetAt = -1f;
        _toMainMenu = false;
        var mm = UnityEngine.Object.FindObjectOfType<MainMenuManager>();
        if (mm != null)
        {
            try
            {
                mm.ResetScreen();
                Log("Stop: back at the main menu.");
            }
            catch (Exception ex)
            {
                Log("Stop: could not reset the menu: " + ex.Message);
            }
        }
        else
        {
            SceneChanger.ChangeScene("MainMenu");
        }
    }

    internal static void Log(string message) => BAUPlugin.Logger.Log(message, Tag, logConsole: false);

    internal static void EnsureRunner()
    {
        if (_runnerObject != null)
            return;

        _runnerObject = new GameObject("AutoFarm(BAU)") { hideFlags = HideFlags.HideAndDontSave };
        UnityEngine.Object.DontDestroyOnLoad(_runnerObject);
        _runnerObject.AddComponent<AutoFarmRunner>();
    }

    /// <summary>Called once per frame by the runner.</summary>
    internal static void Tick()
    {
        if (_menuResetAt >= 0f && Time.realtimeSinceStartup >= _menuResetAt)
            ResetMainMenu();
        ShowRealLevel();
        if (!FarmClient.Ready)
            return;

        var s = FarmClient.S;
        bool routine = FarmClient.RoutineRunning;
        bool busy = routine || FarmClient.B("armed");

        FarmPower.KeepAwake(busy && s.KeepAwake);

        // Heartbeat for the watchdog: a frozen game stops writing it
        if (Time.realtimeSinceStartup >= _nextBeat)
        {
            _nextBeat = Time.realtimeSinceStartup + 5f;
            if (routine && s.RestartOnHang)
            {
                Touch(BeatPath);
                if (!File.Exists(FlagPath))
                    Touch(FlagPath);
                if (!_guardRunning)
                    StartGuard();
            }
            else if (File.Exists(FlagPath) && !routine && _resumeAt < 0f)
            {
                TryDelete(FlagPath);
                _guardRunning = false;
            }
        }

        // A routine that ended by itself is not resumed after a restart
        if (!routine && s.ResumeRoutine.Length > 0 && _resumeAt < 0f)
        {
            if (_idleSince < 0f)
                _idleSince = Time.realtimeSinceStartup;
            else if (Time.realtimeSinceStartup - _idleSince > 20f)
            {
                s.ResumeRoutine = "";
                FarmClient.Save();
            }
        }
        else
        {
            _idleSince = -1f;
        }

        // The sign-in or lobby making is stuck: restart the game
        if (routine && !_restarting && s.RestartOnHang && FarmClient.T("wedged").Length > 0)
            RestartGame("the game is stuck: " + FarmClient.T("wedged"));

        if (_resumeAt >= 0f && Time.realtimeSinceStartup >= _resumeAt)
        {
            _resumeAt = -1f;
            var r = FarmClient.FindRoutine(s.ResumeRoutine);
            if (r != null && !FarmClient.RoutineRunning)
            {
                Log($"Resuming '{r.Name}' after a restart.");
                FarmClient.StartRoutine(r);
            }
        }
    }

    /// <summary>The main menu has loaded: resume the routine that was running when the game went down.</summary>
    internal static void OnMainMenu()
    {
        if (_toMainMenu)
            _menuResetAt = Time.realtimeSinceStartup + 0.5f;
        if (!FarmClient.Ready || _resumeAt >= 0f)
            return;

        var s = FarmClient.S;
        if (s.ResumeAfterRestart && s.ResumeRoutine.Length > 0 && Time.realtimeSinceStartup < 600f && !FarmClient.RoutineRunning)
        {
            _resumeAt = Time.realtimeSinceStartup + 10f;
            BetterNotificationManager.Notify($"<b>Auto Farm</b> resumes {s.ResumeRoutine} in 10 seconds", 8f);
        }
        else if (Time.realtimeSinceStartup < 600f)
        {
            TryDelete(FlagPath);
        }
    }

    internal static void CancelResume() => _resumeAt = -1f;

    /// <summary>A normal quit (not a crash or our own restart): nothing to resume.</summary>
    internal static void OnQuit()
    {
        FarmPower.KeepAwake(false);
        if (_restarting)
            return;

        TryDelete(FlagPath);
        if (FarmClient.Ready && FarmClient.S.ResumeRoutine.Length > 0)
        {
            FarmClient.S.ResumeRoutine = "";
            FarmClient.Save();
        }
    }

    internal static void RestartGame(string why)
    {
        if (_restarting)
            return;

        _restarting = true;
        Log($"Restarting the game: {why}.");
        if (FarmRelauncher.Launch(out string how))
        {
            Log($"Restart: {how}.");
            Application.Quit();
        }
        else
        {
            Log($"Could not restart the game: {how}.");
            _restarting = false;
        }
    }

    private static void StartGuard()
    {
        try
        {
            string game = Path.GetDirectoryName(Application.dataPath) ?? "";
            File.WriteAllText(GuardPath, GuardScript);
            var info = new ProcessStartInfo("powershell.exe",
                $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{GuardPath}\" -GamePid {Environment.ProcessId} -GameDir \"{game}\" " +
                $"-Beat \"{BeatPath}\" -Flag \"{FlagPath}\" -HangSeconds {Math.Max(20, FarmClient.S.HangSeconds)}")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = game,
            };
            using var process = Process.Start(info);
            _guardRunning = process != null;
            Log(_guardRunning ? "Freeze and crash watch started." : "The freeze and crash watch could not be started.");
        }
        catch (Exception ex)
        {
            _guardRunning = true; // don't retry every few seconds
            Log($"The freeze and crash watch could not be started: {ex.Message}");
        }
    }

    private const string GuardScript = """
param([int]$GamePid, [string]$GameDir, [string]$Beat, [string]$Flag, [int]$HangSeconds = 45)
# EBAU Auto Farm watch: restarts Among Us when it freezes or closes unexpectedly while a routine runs.
while ($true) {
    Start-Sleep -Seconds 5
    if (-not (Test-Path -LiteralPath $Flag)) { exit }
    $p = Get-Process -Id $GamePid -ErrorAction SilentlyContinue
    $stale = $false
    if (Test-Path -LiteralPath $Beat) {
        $stale = ((Get-Date) - (Get-Item -LiteralPath $Beat).LastWriteTime).TotalSeconds -gt $HangSeconds
    }
    if ($p -and -not $stale) { continue }
    if ($p) { Stop-Process -Id $GamePid -Force -ErrorAction SilentlyContinue; Start-Sleep -Seconds 5 }
    Start-Sleep -Seconds 5
    # EBAU turned off meanwhile: leave the game alone
    if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'BepInEx\plugins\BetterAmongUs.dll'))) { exit }
    if ($GameDir -match '\\steamapps\\common\\') { Start-Process 'steam://rungameid/945360' }
    else { Start-Process -FilePath (Join-Path $GameDir 'Among Us.exe') -WorkingDirectory $GameDir }
    exit
}
""";

    private static void Touch(string path)
    {
        try
        {
            File.WriteAllText(path, DateTime.Now.ToString("O"));
        }
        catch
        {
            // Not fatal
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Not fatal
        }
    }

    internal static PassiveButton? FindCreateButton(CreateGameOptions screen)
    {
        PassiveButton? byName = null;
        foreach (var button in screen.GetComponentsInChildren<PassiveButton>(true))
        {
            if (button == null || button.name == AutoFarmButtonName)
                continue;

            var text = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            string label = text != null && text.text != null ? Utils.RemoveHtmlText(text.text).Trim() : "";
            if (label.Equals("Create Game", StringComparison.OrdinalIgnoreCase) || label.Equals("Create", StringComparison.OrdinalIgnoreCase))
                return button;

            if (byName == null && button.name.IndexOf("Create", StringComparison.OrdinalIgnoreCase) >= 0
                && button.name.IndexOf("Map", StringComparison.OrdinalIgnoreCase) < 0)
                byName = button;
        }

        return byName;
    }
}
