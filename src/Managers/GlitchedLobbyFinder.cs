using BetterAmongUs.Modules;
using BetterAmongUs.MonoScripts;
using BetterAmongUs.Utilities;
using InnerNet;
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
/// Automates the glitched lobby search: create a lobby on North America, play a solo game for 35 seconds,
/// let the XP screen show, read the level it shows and either stop (glitched: level 1 while your real level
/// is higher) or leave and try again (normal). Driven one step per frame by <see cref="GlitchedLobbyFinderRunner"/>.
/// </summary>
internal static partial class GlitchedLobbyFinder
{
    internal const string FindButtonName = "BAU_FindGL";
    private const string Tag = "GLFinder";
    // Failed lobby creations or games in a row before the search gives up (the servers are probably down)
    private const int MaxFailuresInARow = 6;

    // Seconds to wait after the 1st, 2nd, 3rd... failure in a row before trying again
    private static readonly float[] FailureBackoff = { 5f, 15f, 30f, 60f, 60f };

    // How long the verdict stays on the XP screen before the next attempt
    private const float VerdictSeconds = 4f;

    private static IEnumerator<FinderWait>? _routine;
    private static FinderWait? _wait;
    private static GameObject? _runnerObject;

    private static int _attempt;
    private static int _failStreak;
    private static int _inconclusiveStreak;
    private static bool _ok;
    private static string? _code;
    private static uint _levelBefore;
    private static bool _gotEnd;
    private static bool _xpScreenShown;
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

    /// <summary>Short label of the current attempt ("Attempt 2 of 20 · ABCDEF").</summary>
    internal static string Head { get; private set; } = "";

    /// <summary>What the search is doing now, or its last message. May contain rich text.</summary>
    internal static string Status { get; private set; } = "";

    /// <summary>The kind of message in <see cref="Status"/>, for its colour.</summary>
    internal static FinderVerdict? StatusVerdict { get; private set; }

    internal static string? FoundCode { get; private set; }
    internal static string FoundDetail { get; private set; } = "";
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
            ShowMessage("Leave your current lobby first.");
            return;
        }

        if (FindTargetRegion() == null)
        {
            ShowMessage($"The region \"{GlitchedLobbyFinderConfig.Region}\" was not found.");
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
        FoundDetail = "";
        ShowFoundBanner = false;
        BlockGameEnd = false;
        AllowEnd = false;
        Head = "";
        StatusVerdict = null;
        Running = true;
        _runInBackground = Application.runInBackground;
        Application.runInBackground = true;
        _routine = GlitchedLobbyFinderConfig.SimulateForTesting ? RunSimulation() : Run();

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
        Head = "";
        Status = message;
        StatusVerdict = null;
        _hideAt = Time.realtimeSinceStartup + 6f;

        if (restoreRegion)
            RestoreRegion();
    }

    private static void Fail(string message)
    {
        Log($"Gave up: {message}");
        Finish($"Stopped: {message}", restoreRegion: true);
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
                    Finish("Finished.", restoreRegion: true);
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
        Log($"Settings: region={GlitchedLobbyFinderConfig.Region}, no attempt limit, " +
            $"game={GlitchedLobbyFinderConfig.GameSeconds}s, between attempts={GlitchedLobbyFinderConfig.SecondsBetweenAttempts}s, " +
            $"extendFoundLobby={GlitchedLobbyFinderConfig.ExtendFoundLobby}, pretendGlitched={GlitchedLobbyFinderConfig.PretendGlitched}");

        // No attempt limit: it runs until a glitched lobby is found, you stop it, or something keeps failing
        for (_attempt = 1; ; _attempt++)
        {
            _code = null;
            SetHead();
            StatusVerdict = null;

            foreach (var w in EnsureMenu()) yield return w;
            if (!_ok)
            {
                Fail("could not get back to the main menu");
                yield break;
            }

            // 1. A new lobby on the region (North America by default)
            var region = FindTargetRegion();
            if (region == null)
            {
                Fail($"the region \"{GlitchedLobbyFinderConfig.Region}\" is gone");
                yield break;
            }

            SetStatus($"Creating a lobby on {RegionName(region)}");
            foreach (var w in CreateLobby(region)) yield return w;

            if (!_ok)
            {
                if (!CountFailure($"could not create a lobby on {RegionName(region)}"))
                    yield break;

                foreach (var w in Leave()) yield return w;
                foreach (var w in Backoff()) yield return w;
                continue;
            }

            _failStreak = 0;
            _code = GetCode() ?? "??????";
            SetHead();
            LogLobbyLevel();

            // 2. Solo game, end it, wait for the XP screen
            SetStatus("Starting a solo game");
            foreach (var w in PlaySolo()) yield return w;

            if (!_ok)
            {
                if (!CountFailure("the solo game did not finish normally"))
                    yield break;

                foreach (var w in Leave()) yield return w;
                foreach (var w in Backoff()) yield return w;
                continue;
            }

            // 3. Judge the level the XP screen shows
            var verdict = Evaluate(out string detail, out string summary);
            if (GlitchedLobbyFinderConfig.PretendGlitched)
            {
                Log("PretendGlitched is on: treating this lobby as glitched.");
                verdict = FinderVerdict.Glitched;
                summary += " (test)";
            }

            Log($"Code {_code}: {verdict}. {detail}");
            ShowVerdict(verdict, summary);

            if (verdict == FinderVerdict.Glitched)
            {
                foreach (var w in HandleGlitched(summary)) yield return w;
                yield break;
            }

            if (verdict == FinderVerdict.Inconclusive)
            {
                _inconclusiveStreak++;
                if (_inconclusiveStreak >= 3)
                {
                    Fail($"could not read the level 3 times in a row ({detail})");
                    yield break;
                }
            }
            else
            {
                _inconclusiveStreak = 0;
            }

            // Leave the verdict on the XP screen for a moment
            yield return FinderWait.Seconds(VerdictSeconds);

            foreach (var w in Leave()) yield return w;
            foreach (var w in Pause()) yield return w;
        }
    }

    private static void SetHead()
    {
        Head = _code == null
            ? $"Attempt {_attempt}"
            : $"Attempt {_attempt} · {_code}";
    }

    private static void ShowVerdict(FinderVerdict verdict, string summary)
    {
        string label = verdict switch
        {
            FinderVerdict.Glitched => "Glitched lobby!",
            FinderVerdict.Normal => "Normal lobby",
            _ => "Could not tell",
        };

        StatusVerdict = verdict;
        Status = $"<b>{label}</b>  <color=#A8A8A8>{summary}</color>";
        Log($"Verdict shown: {label} ({summary})");
    }

    private static bool CountFailure(string why)
    {
        _failStreak++;
        Log($"Attempt {_attempt}: failed: {why} ({_failStreak}/{MaxFailuresInARow} in a row)");
        DismissPopup();

        if (_failStreak >= MaxFailuresInARow)
        {
            Fail($"{why} ({MaxFailuresInARow} times in a row)");
            return false;
        }

        return true;
    }

    /// <summary>
    /// The short wait between two finished attempts.
    /// </summary>
    private static IEnumerable<FinderWait> Pause()
    {
        foreach (var w in Countdown(GlitchedLobbyFinderConfig.SecondsBetweenAttempts, "Next lobby in")) yield return w;
    }

    /// <summary>
    /// A longer wait after a failure, growing with every failure in a row, so a server problem is not hammered.
    /// </summary>
    private static IEnumerable<FinderWait> Backoff()
    {
        int index = Mathf.Clamp(_failStreak - 1, 0, FailureBackoff.Length - 1);
        float seconds = Math.Max(FailureBackoff[index], GlitchedLobbyFinderConfig.SecondsBetweenAttempts);
        Log($"Waiting {seconds}s after {_failStreak} failure(s) in a row.");
        foreach (var w in Countdown(seconds, "Something failed, retrying in")) yield return w;
    }

    private static IEnumerable<FinderWait> Countdown(float seconds, string label)
    {
        float until = Time.realtimeSinceStartup + seconds;
        StatusVerdict = null;
        Log($"Attempt {_attempt}: {label} {seconds:0.#}s (t={Time.realtimeSinceStartup:0.00}s).");
        while (Time.realtimeSinceStartup < until)
        {
            int left = Mathf.CeilToInt(until - Time.realtimeSinceStartup);
            SetStatus($"{label} {left}s", false);
            yield return FinderWait.Seconds(0.1f);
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
    /// Starts a solo game with the game ending switched off, lets it run long enough to count, ends it, then
    /// waits for the end of game result and for the game's XP screen to come up.
    /// </summary>
    private static IEnumerable<FinderWait> PlaySolo()
    {
        _ok = false;
        _xp = null;
        _gotEnd = false;
        _xpScreenShown = false;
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
        float needed = GlitchedLobbyFinderConfig.GameSeconds;
        Log($"Solo game running, ending it after {needed}s.");

        while (Time.realtimeSinceStartup - started < needed)
        {
            int left = Mathf.CeilToInt(needed - (Time.realtimeSinceStartup - started));
            SetStatus($"Solo game running · {left}s", false);
            yield return FinderWait.Seconds(0.25f);
        }

        SetStatus("Ending the game");
        AllowEnd = true;
        try
        {
            bool impostor = false;
            var me = PlayerControl.LocalPlayer;
            if (me != null && me.Data != null && me.Data.Role != null)
                impostor = me.Data.Role.IsImpostor;

            var reason = impostor ? GameOverReason.ImpostorsByKill : GameOverReason.CrewmatesByTask;
            Log($"Ending the game with {reason} after {Time.realtimeSinceStartup - started:0.0}s.");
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

        // The win/lose screen waits for its Continue button before it shows the XP screen
        SetStatus("Opening the XP screen");
        var continueWait = FinderWait.Until(ContinueButtonShowing, 20f);
        yield return continueWait;

        if (!continueWait.TimedOut)
        {
            yield return FinderWait.Seconds(1f);
            PressContinue();
        }
        else
        {
            Log("The Continue button did not show within 20s.");
        }

        var xpWait = FinderWait.Until(XpScreenShowing, 15f);
        yield return xpWait;

        if (xpWait.TimedOut)
        {
            Log("The XP screen did not show within 15s, judging from the end of game result.");
        }
        else
        {
            // Let the XP bar and the level number animate before the verdict goes on top
            SetStatus("Reading the XP screen");
            yield return FinderWait.Seconds(3f);
        }

        _ok = true;
    }

    /// <summary>
    /// A glitched lobby: go back to the lobby of the same code (Play Again) and keep it open.
    /// </summary>
    private static IEnumerable<FinderWait> HandleGlitched(string summary)
    {
        FoundCode = _code;
        Log($"GLITCHED lobby found: {_code}");
        BAUPlugin.Logger.Log($"GLITCHED LOBBY FOUND: {_code}", Tag, logConsole: true, color: ConsoleColor.Green);

        // Keep the verdict on the XP screen for a moment, then go back to the lobby
        yield return FinderWait.Seconds(VerdictSeconds);

        var navWait = FinderWait.Until(() => UnityEngine.Object.FindObjectOfType<EndGameNavigation>() != null, 20f);
        yield return navWait;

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

        string where = back ? "You are in the lobby" : "Could not get back into the lobby";
        FoundDetail = where;
        ShowFoundBanner = true;

        if (back)
        {
            // Let the lobby HUD finish loading before sending the notification
            yield return FinderWait.Seconds(2f);
        }

        SendFoundMessage(back, summary);

        // Finish last: it ends this routine
        Finish($"Glitched lobby found: {FoundCode}", restoreRegion: false);
        Log($"Done. {where}.");
    }

    #endregion
}
