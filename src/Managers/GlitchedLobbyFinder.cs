using BetterAmongUs.Modules;
using BetterAmongUs.MonoScripts;
using BetterAmongUs.Utilities;
using InnerNet;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers;

internal enum FinderVerdict
{
    Inconclusive,
    Normal,
    Glitched
}

/// <summary>
/// One thing the finder is waiting for: a number of seconds, or a condition with a timeout.
/// </summary>
internal sealed class FinderWait
{
    private readonly Func<bool>? _condition;
    private readonly float _deadline;

    internal bool TimedOut { get; private set; }

    private FinderWait(Func<bool>? condition, float seconds)
    {
        _condition = condition;
        _deadline = Time.realtimeSinceStartup + seconds;
    }

    internal static FinderWait Seconds(float seconds) => new(null, seconds);

    internal static FinderWait Until(Func<bool> condition, float timeoutSeconds) => new(condition, timeoutSeconds);

    internal bool Done()
    {
        float now = Time.realtimeSinceStartup;
        if (_condition == null)
            return now >= _deadline;

        bool ok;
        try
        {
            ok = _condition();
        }
        catch
        {
            ok = false;
        }

        if (ok)
            return true;

        if (now >= _deadline)
        {
            TimedOut = true;
            return true;
        }

        return false;
    }
}

/// <summary>
/// Automates the glitched lobby search: refresh the sign-in on an official region, create a lobby on the
/// AUGL Codes region, check the code, play a solo game for 30+ seconds, read the XP result and either stop
/// (glitched) or leave and try again (normal). Driven one step per frame by <see cref="GlitchedLobbyFinderRunner"/>.
/// </summary>
internal static partial class GlitchedLobbyFinder
{
    internal const string FindButtonName = "BAU_FindGL";
    private const string Tag = "GLFinder";
    private const int MaxFailuresInARow = 3;

    private static IEnumerator<FinderWait>? _routine;
    private static FinderWait? _wait;
    private static GameObject? _runnerObject;

    private static int _attempt;
    private static int _maxAttempts;
    private static int _failStreak;
    private static int _inconclusiveStreak;
    private static float _lastSignIn;
    private static bool _ok;
    private static string _head = "";
    private static string? _code;
    private static uint _levelBefore;
    private static bool _gotEnd;
    private static ProgressionManager.XpGrantResult? _xp;
    private static IRegionInfo? _startRegion;
    private static bool _dumped;
    private static float _hideAt;
    private static bool _runInBackground;

    /// <summary>True while the search loop is active.</summary>
    internal static bool Running { get; private set; }

    /// <summary>True while the game's own ending is switched off (solo game in progress).</summary>
    internal static bool BlockGameEnd { get; private set; }

    /// <summary>True for the moment the finder ends its own solo game.</summary>
    internal static bool AllowEnd { get; private set; }

    internal static string Status { get; private set; } = "";
    internal static string Detail { get; private set; } = "";
    internal static string? FoundCode { get; private set; }
    internal static bool ShowFoundBanner { get; set; }

    #region Start / stop

    /// <summary>
    /// Starts the search from the Create Game screen.
    /// </summary>
    internal static void Start()
    {
        if (Running)
            return;

        if (AmongUsClient.Instance == null || !GameState.IsNotJoined)
        {
            ShowMessage("Find GL: leave your current lobby first.");
            return;
        }

        if (!GlitchedLobbyFinderConfig.DryRun && FindAuglRegion() == null)
        {
            ShowMessage("Find GL: the \"AUGL Codes\" region is missing. Install the AUGL regionInfo.json first.");
            return;
        }

        EnsureRunner();

        _startRegion = ServerManager.Instance.CurrentRegion;
        _attempt = 0;
        _failStreak = 0;
        _inconclusiveStreak = 0;
        _code = null;
        _wait = null;
        FoundCode = null;
        ShowFoundBanner = false;
        BlockGameEnd = false;
        AllowEnd = false;
        Detail = "";
        Running = true;
        _runInBackground = Application.runInBackground;
        Application.runInBackground = true;
        _routine = Run();

        Log("Started from the Create Game screen.");
    }

    /// <summary>
    /// Stops the search. Whatever lobby or game you are in stays as it is.
    /// </summary>
    internal static void Stop(string reason)
    {
        if (!Running)
            return;

        Log($"Stopped: {reason}");
        Finish(reason, restoreRegion: true);
    }

    private static void Finish(string message, bool restoreRegion)
    {
        Running = false;
        Application.runInBackground = _runInBackground;
        BlockGameEnd = false;
        AllowEnd = false;
        _routine = null;
        _wait = null;
        Status = message;
        _hideAt = Time.realtimeSinceStartup + 10f;

        if (restoreRegion)
            RestoreRegion();
    }

    private static void Fail(string message)
    {
        Log($"Gave up: {message}");
        Finish($"Find GL stopped: {message}", restoreRegion: true);
    }

    internal static void EnsureRunner()
    {
        if (_runnerObject != null)
            return;

        _runnerObject = new GameObject("GlitchedLobbyFinder(BAU)") { hideFlags = HideFlags.HideAndDontSave };
        UnityEngine.Object.DontDestroyOnLoad(_runnerObject);
        _runnerObject.AddComponent<GlitchedLobbyFinderRunner>();
    }

    /// <summary>
    /// Called once per frame by the runner.
    /// </summary>
    internal static void Tick()
    {
        if (!Running || _routine == null)
            return;

        try
        {
            if (_wait != null && !_wait.Done())
                return;

            if (!_routine.MoveNext())
            {
                if (Running)
                    Finish("Find GL finished.", restoreRegion: true);
                return;
            }

            _wait = _routine.Current;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
            Fail($"unexpected error ({ex.Message})");
        }
    }

    #endregion

    #region The loop

    private static IEnumerator<FinderWait> Run()
    {
        _maxAttempts = GlitchedLobbyFinderConfig.MaxAttempts;
        var customEndings = GlitchedLobbyFinderConfig.GetCustomEndings();
        string endingsInfo = customEndings != null ? $"{customEndings.Count} from the config file" : $"{GlitchedLobbyCodes.Count} built in";
        bool dry = GlitchedLobbyFinderConfig.DryRun;
        Log($"Settings: maxAttempts={_maxAttempts}, delay={GlitchedLobbyFinderConfig.DelaySeconds}s, " +
            $"minGame={GlitchedLobbyFinderConfig.MinGameSeconds}s + margin {GlitchedLobbyFinderConfig.MarginSeconds}s, " +
            $"endings: {endingsInfo}, dryRun: {dry}");
        if (dry)
            Log("DRY RUN: using the official region instead of AUGL Codes and ignoring the code ending.");

        for (_attempt = 1; _attempt <= _maxAttempts; _attempt++)
        {
            _head = $"Attempt {_attempt}/{_maxAttempts}";
            _code = null;
            Detail = "";

            foreach (var w in EnsureMenu()) yield return w;
            if (!_ok)
            {
                Fail("could not get back to the main menu");
                yield break;
            }

            // 1. Fresh sign-in from an official region (the AUGL region does not work without it)
            if (!dry && NeedSignIn())
            {
                var official = FindOfficialRegion();
                SetStatus($"{_head}: refreshing the sign-in on {RegionName(official)}");
                foreach (var w in CreateLobby(official)) yield return w;

                if (_ok)
                {
                    _lastSignIn = Time.realtimeSinceStartup;
                    LogToken("after official lobby");
                    foreach (var w in Leave()) yield return w;
                }
                else
                {
                    if (!CountFailure("could not create a lobby on the official region"))
                        yield break;

                    foreach (var w in Leave()) yield return w;
                    foreach (var w in Pause()) yield return w;
                    continue;
                }
            }

            // 2. Lobby on the AUGL Codes region
            var augl = dry ? FindOfficialRegion() : FindAuglRegion();
            if (augl == null)
            {
                Fail(dry ? "no official region found" : "the AUGL Codes region disappeared");
                yield break;
            }

            string targetName = dry ? RegionName(augl) : "AUGL Codes";
            SetStatus($"{_head}: creating a lobby on {targetName}");
            foreach (var w in CreateLobby(augl)) yield return w;

            if (!_ok)
            {
                string reason = dry
                    ? $"could not create a lobby on {targetName}"
                    : "AUGL Codes refused the lobby, which usually means no glitched codes are live right now (see augl.net)";
                if (!CountFailure(reason))
                    yield break;

                foreach (var w in Leave()) yield return w;
                foreach (var w in Pause()) yield return w;
                continue;
            }

            _failStreak = 0;
            _code = GetCode() ?? "??????";
            LogToken(dry ? "after the lobby" : "after AUGL lobby");
            LogLobbyLevel();

            // 3. Does the code end like a glitched one?
            bool matches = dry || EndingMatches(_code);
            if (!matches)
            {
                SetStatus($"{_head}: code {_code} doesn't match a glitched ending");
                foreach (var w in Leave()) yield return w;
                foreach (var w in Pause()) yield return w;
                continue;
            }

            // 4 + 5. Solo game for 30+ seconds, end it, read the XP result
            SetStatus($"{_head}: code {_code} matches, starting a solo game");
            foreach (var w in PlaySolo()) yield return w;

            if (!_ok)
            {
                if (!CountFailure("the solo game did not finish normally"))
                    yield break;

                foreach (var w in Leave()) yield return w;
                foreach (var w in Pause()) yield return w;
                continue;
            }

            var verdict = Evaluate(out string detail);
            if (GlitchedLobbyFinderConfig.DryRunPretendGlitched)
            {
                Log("DRY RUN: pretending this lobby is glitched to practice the found flow.");
                verdict = FinderVerdict.Glitched;
                detail += " (practice: pretending glitched)";
            }

            Detail = detail;
            Log($"{_head}: code {_code}: {verdict}. {detail}");

            if (verdict == FinderVerdict.Glitched)
            {
                foreach (var w in HandleGlitched()) yield return w;
                yield break;
            }

            if (verdict == FinderVerdict.Inconclusive)
            {
                _inconclusiveStreak++;
                if (_inconclusiveStreak >= 2)
                {
                    Fail($"could not read the level twice in a row ({detail})");
                    yield break;
                }

                SetStatus($"{_head}: code {_code}: could not tell ({detail})");
            }
            else
            {
                _inconclusiveStreak = 0;
                SetStatus($"{_head}: code {_code}: NORMAL (level not reset)");
            }

            foreach (var w in Leave()) yield return w;
            foreach (var w in Pause()) yield return w;
        }

        Finish($"Find GL stopped: no glitched lobby in {_maxAttempts} attempts.", restoreRegion: true);
        Log($"No glitched lobby after {_maxAttempts} attempts.");
    }

    private static bool CountFailure(string why)
    {
        _failStreak++;
        Log($"{_head}: failed: {why} ({_failStreak}/{MaxFailuresInARow} in a row)");
        DismissPopup();

        if (_failStreak >= MaxFailuresInARow)
        {
            Fail($"{why} ({MaxFailuresInARow} times in a row)");
            return false;
        }

        return true;
    }

    private static IEnumerable<FinderWait> Pause()
    {
        float seconds = GlitchedLobbyFinderConfig.DelaySeconds;
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            int left = Mathf.CeilToInt(until - Time.realtimeSinceStartup);
            SetStatus($"{_head}: waiting {left}s before the next attempt", false);
            yield return FinderWait.Seconds(0.25f);
        }
    }

    private static IEnumerable<FinderWait> EnsureMenu()
    {
        _ok = false;
        if (MainMenuReady())
        {
            _ok = true;
            yield break;
        }

        foreach (var w in Leave()) yield return w;
    }

    /// <summary>
    /// Leaves whatever lobby or game we are in and waits for the main menu.
    /// </summary>
    private static IEnumerable<FinderWait> Leave()
    {
        _ok = false;
        DismissPopup();

        if (!MainMenuReady())
        {
            if (AmongUsClient.Instance != null && !GameState.IsNotJoined)
                Utils.DisconnectSelf("", false);

            var wait = FinderWait.Until(MainMenuReady, 30f);
            yield return wait;
            if (wait.TimedOut)
            {
                Log("Timed out waiting for the main menu after leaving.");
                yield break;
            }
        }

        // The menu needs a moment before it takes clicks
        yield return FinderWait.Seconds(1.5f);
        DismissPopup();
        _ok = true;
    }

    /// <summary>
    /// Switches to a region, opens the Create Game screen if needed, presses its Create Game button and waits
    /// until we are in the new lobby.
    /// </summary>
    private static IEnumerable<FinderWait> CreateLobby(IRegionInfo? region)
    {
        _ok = false;
        if (region == null)
        {
            Log("No region to create a lobby on.");
            yield break;
        }

        SetRegion(region);
        yield return FinderWait.Seconds(1f);

        var screen = FindCreateScreen();
        if (screen == null || !IsScreenOpen(screen))
        {
            var menu = UnityEngine.Object.FindObjectOfType<MainMenuManager>();
            if (menu == null)
            {
                Log("No main menu found.");
                yield break;
            }

            menu.OpenCreateGame();

            var open = FinderWait.Until(() =>
            {
                var s = FindCreateScreen();
                return s != null && IsScreenOpen(s) && FindCreateButton(s) != null;
            }, 15f);
            yield return open;

            if (open.TimedOut)
            {
                Log("The Create Game screen did not open.");
                yield break;
            }

            // Let the slide in animation finish
            yield return FinderWait.Seconds(1.5f);
            screen = FindCreateScreen();
        }
        else
        {
            try
            {
                screen.SetCurrentServer();
            }
            catch (Exception ex)
            {
                Log($"SetCurrentServer failed: {ex.Message}");
            }

            yield return FinderWait.Seconds(0.5f);
        }

        if (screen == null)
            yield break;

        var createButton = FindCreateButton(screen);
        if (createButton == null)
        {
            Log("Could not find the Create Game button.");
            yield break;
        }

        DumpCreateScreen(screen);
        DismissPopup();
        Log($"Pressing Create Game on {RegionName(ServerManager.Instance.CurrentRegion)}.");
        createButton.OnClick.Invoke();

        // Some versions ask "are you sure" first, confirm it the same way the real Confirm button does
        yield return FinderWait.Seconds(1.2f);
        try
        {
            if (screen.confirmPopUp != null && screen.confirmPopUp.activeInHierarchy)
            {
                Log("Confirm popup is open, confirming.");
                screen.Confirm();
            }
        }
        catch (Exception ex)
        {
            Log($"Confirm failed: {ex.Message}");
        }

        // Either we land in the lobby, or the game shows an error popup (it does not wait the full time for that)
        var wait = FinderWait.Until(() => LobbyReady() || PopupShowing(), 50f);
        yield return wait;

        if (!LobbyReady())
        {
            if (wait.TimedOut)
                Log("Timed out waiting for the new lobby.");
            else
                Log($"The game refused the lobby: {PopupText()}");
            yield break;
        }

        // Let the lobby settle (host setup, player object)
        yield return FinderWait.Seconds(1.5f);
        _ok = true;
    }

    /// <summary>
    /// Starts a solo game with the game ending switched off, waits long enough for it to count, ends it and
    /// waits for the end of game result (which carries the XP/level numbers shown on the XP screen).
    /// </summary>
    private static IEnumerable<FinderWait> PlaySolo()
    {
        _ok = false;
        _xp = null;
        _gotEnd = false;
        _levelBefore = ReadAccountLevel();

        var gsm = GameStartManager.Instance;
        if (gsm == null || !GameState.IsHost)
        {
            Log("Not the host of a lobby, can't start a game.");
            yield break;
        }

        BlockGameEnd = true;
        AllowEnd = false;

        gsm.startState = GameStartManager.StartingStates.Countdown;
        gsm.FinallyBegin();

        var shipWait = FinderWait.Until(() => ShipStatus.Instance != null && PlayerControl.LocalPlayer != null, 40f);
        yield return shipWait;
        if (shipWait.TimedOut)
        {
            Log("The game did not start.");
            BlockGameEnd = false;
            yield break;
        }

        float started = Time.realtimeSinceStartup;
        float needed = GlitchedLobbyFinderConfig.MinGameSeconds + GlitchedLobbyFinderConfig.MarginSeconds;
        Log($"Solo game running, waiting {needed}s.");

        while (Time.realtimeSinceStartup - started < needed)
        {
            int left = Mathf.CeilToInt(needed - (Time.realtimeSinceStartup - started));
            SetStatus($"{_head}: code {_code}: solo game running, {left}s left", false);
            yield return FinderWait.Seconds(0.25f);
        }

        SetStatus($"{_head}: code {_code}: ending the game");
        AllowEnd = true;
        try
        {
            bool impostor = false;
            var me = PlayerControl.LocalPlayer;
            if (me != null && me.Data != null && me.Data.Role != null)
                impostor = me.Data.Role.IsImpostor;

            var reason = impostor ? GameOverReason.ImpostorsByKill : GameOverReason.CrewmatesByTask;
            Log($"Ending the game with {reason}.");
            GameManager.Instance.RpcEndGame(reason, false);
        }
        catch (Exception ex)
        {
            Log($"RpcEndGame failed: {ex.Message}");
            AllowEnd = false;
            BlockGameEnd = false;
            yield break;
        }

        var endWait = FinderWait.Until(() => _gotEnd, 25f);
        yield return endWait;

        AllowEnd = false;
        BlockGameEnd = false;

        if (endWait.TimedOut)
        {
            Log("The game never sent an end of game result.");
            yield break;
        }

        // Give the game a moment to finish filling in the result
        yield return FinderWait.Seconds(1.5f);
        _ok = true;
    }

    /// <summary>
    /// A glitched lobby: go back to the lobby of the same code (Play Again) and keep it open.
    /// </summary>
    private static IEnumerable<FinderWait> HandleGlitched()
    {
        FoundCode = _code;
        SetStatus($"{_head}: code {_code}: GLITCHED! Going back to the lobby");
        Log($"GLITCHED lobby found: {_code}");
        BAUPlugin.Logger.Log($"GLITCHED LOBBY FOUND: {_code}", Tag, logConsole: true, color: ConsoleColor.Green);

        var navWait = FinderWait.Until(() => UnityEngine.Object.FindObjectOfType<EndGameNavigation>() != null, 20f);
        yield return navWait;
        yield return FinderWait.Seconds(3f);

        bool back = LobbyReady();
        if (!back)
        {
            try
            {
                var nav = UnityEngine.Object.FindObjectOfType<EndGameNavigation>();
                if (nav != null)
                {
                    Log("Pressing Play Again to return to the lobby.");
                    nav.NextGame();
                }
            }
            catch (Exception ex)
            {
                Log($"NextGame failed: {ex.Message}");
            }

            var lobbyWait = FinderWait.Until(LobbyReady, 30f);
            yield return lobbyWait;
            back = LobbyReady();
        }

        ShowFoundBanner = true;
        string where = back ? "The lobby is open, you are in it." : "Could not get back into the lobby (it may have closed).";
        Finish($"GLITCHED LOBBY FOUND: {FoundCode}", restoreRegion: false);
        Detail = where;
        Log($"Done. {where}");
        TryNotify($"Glitched lobby found: {FoundCode}");
    }

    #endregion
}
