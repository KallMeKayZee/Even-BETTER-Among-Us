using AmongUs.GameOptions;
using BetterAmongUs.Modules;
using BetterAmongUs.MonoScripts;
using BetterAmongUs.Utilities;
using Hazel;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// One thing the Auto Farm is waiting for: a number of seconds, or a condition with a timeout.
/// </summary>
internal sealed class FarmWait
{
    private readonly Func<bool>? _condition;
    private readonly float _deadline;

    internal bool TimedOut { get; private set; }

    private FarmWait(Func<bool>? condition, float seconds)
    {
        _condition = condition;
        _deadline = Time.realtimeSinceStartup + seconds;
    }

    internal static FarmWait Seconds(float seconds) => new(null, seconds);

    internal static FarmWait Until(Func<bool> condition, float timeoutSeconds) => new(condition, timeoutSeconds);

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
/// The Auto Farm: private solo lobbies on a chosen server, a kill farm in each game until the estimated XP
/// reaches the level-up point, then end the game, read the XP the game granted (it teaches the farm how many
/// kills a level-up needs) and go again in a new lobby. Driven one step per frame by <see cref="AutoFarmRunner"/>.
/// </summary>
internal static class AutoFarm
{
    private const string Tag = "AutoFarm";
    private const int MaxFailuresInARow = 6;
    private static readonly float[] FailureBackoff = { 5f, 15f, 30f, 60f, 120f, 300f };

    // Seconds without a single kill packet going out before the match counts as stuck
    private const float StallSeconds = 20f;
    // Seconds before a resumed farm starts, so STOP can cancel it
    private const float ResumeCountdown = 10f;
    // Kill packets per second (the same rate as the SickoMenu level farm)
    private const float PacketsPerSecond = 15f;

    private static IEnumerator<FarmWait>? _routine;
    private static FarmWait? _wait;
    private static GameObject? _runnerObject;
    private static IRegionInfo? _startRegion;
    private static bool _runInBackground;
    private static bool _ok;
    private static int _failStreak;
    private static bool _gotEnd;
    private static ProgressionManager.XpGrantResult? _xp;
    private static float _matchStart;
    private static float _matchSeconds;
    private static bool _forceNewLobby;
    private static bool _resuming;
    private static bool _resumeChecked;
    private static int _lastMissKills;
    private static uint _lastMissXp;
    private static int _flatRaises;
    private static int _normalLobbiesInARow;
    private static bool _restartLimitLogged;

    /// <summary>Lobby failures in a row after which the game is restarted (with Restart the game if stuck on).</summary>
    private const int RestartAfterFailures = 6;
    /// <summary>The farm restarts the game at most this many times an hour; after that it only retries.</summary>
    private const int MaxRestartsPerHour = 4;

    /// <summary>True after the Auto Farm button was pressed: the menu can be shown (Del works only while the farm runs).</summary>
    internal static bool Armed { get; private set; }

    /// <summary>True while the loop runs.</summary>
    internal static bool Running { get; private set; }

    /// <summary>True while the solo game must not end by itself.</summary>
    internal static bool BlockGameEnd { get; private set; }

    /// <summary>True for the moment the farm ends its own game.</summary>
    internal static bool AllowEnd { get; private set; }

    /// <summary>True while kills are being farmed (the task bar shows the XP progress).</summary>
    internal static bool Farming { get; private set; }

    internal static int KillsThisMatch { get; private set; }
    internal static int TargetKills { get; private set; }
    internal static int Matches { get; private set; }
    internal static int LevelUps { get; private set; }
    internal static string Status { get; private set; } = "Ready.";
    internal static string LastResult { get; private set; } = "";

    /// <summary>Estimated XP so far this match.</summary>
    internal static float EstimatedXp => KillsThisMatch * AutoFarmConfig.XpPerKill;

    /// <summary>0..1 progress of this match's farm.</summary>
    internal static float Progress => TargetKills > 0 ? Mathf.Clamp01(KillsThisMatch / (float)TargetKills) : 0f;

    #region Arming, start and stop

    /// <summary>The Auto Farm button on the Create Game screen.</summary>
    internal static void Arm()
    {
        EnsureRunner();
        Armed = true;
        AutoFarmMenu.Show();
        Log("Armed from the Create Game screen.");
    }

    internal static void Start() => Start(false);

    private static void Start(bool resumed)
    {
        if (Running)
            return;

        if (AmongUsClient.Instance == null)
            return;

        if (!GameState.IsNotJoined && !(GameState.IsLobby && GameState.IsHost))
        {
            SetStatus("Leave your current game first.");
            return;
        }

        EnsureRunner();
        _startRegion = ServerManager.Instance.CurrentRegion;
        _failStreak = 0;
        Matches = 0;
        LevelUps = 0;
        KillsThisMatch = 0;
        TargetKills = AutoFarmConfig.TargetKills();
        LastResult = "";
        _wait = null;
        _forceNewLobby = false;
        _resuming = resumed;
        _lastMissKills = 0;
        _lastMissXp = 0;
        _flatRaises = 0;
        _normalLobbiesInARow = 0;
        _restartLimitLogged = false;
        Running = true;
        AutoFarmConfig.ResumePending = true;
        _runInBackground = Application.runInBackground;
        Application.runInBackground = true;
        _routine = Run();
        AutoFarmMenu.Hide();

        Log($"{(resumed ? "Resumed after a game restart" : "Started")}. Kills per match {AutoFarmConfig.KillsPerMatch}, learning {AutoFarmConfig.Learn}, raise after a miss {AutoFarmConfig.RaiseAfterMiss}, " +
            $"platform spoof {(AutoFarmConfig.SpoofPlatform ? PlatformSpoof.NameOf(AutoFarmConfig.SpoofPlatformTo) : "off")}, hold matches {AutoFarmConfig.MinMatchSeconds}s.");
        Log($"Server {(AutoFarmConfig.UseCustomServer ? $"{AutoFarmConfig.ServerIp}:{AutoFarmConfig.ServerPort} dtls={AutoFarmConfig.ForceDtls}" : "region default")}, " +
            $"region {AutoFarmConfig.Region}, target {TargetKills} kills, play again {AutoFarmConfig.PlayAgain}.");
    }

    /// <summary>
    /// The Stop button: stops the farm, leaves whatever lobby or game is open and goes back to the main menu.
    /// The menu stays closed until the Auto Farm button is pressed again.
    /// </summary>
    internal static void StopByUser()
    {
        bool wasRunning = Running;
        AutoFarmConfig.ResumePending = false;
        Finish("Stopped by you.");
        Armed = false;
        AutoFarmMenu.Hide();

        try
        {
            if (AmongUsClient.Instance != null && !GameState.IsNotJoined)
                Utils.DisconnectSelf("", false);
        }
        catch (Exception ex)
        {
            Log($"Could not leave the game: {ex.Message}");
        }

        if (wasRunning)
            BetterNotificationManager.Notify("<b>Auto Farm stopped</b>", 4f);
    }

    private static void Finish(string message)
    {
        if (Running)
            Log($"Finished: {message}");

        Running = false;
        Farming = false;
        BlockGameEnd = false;
        AllowEnd = false;
        _routine = null;
        _wait = null;
        Status = message;

        if (_runInBackground != Application.runInBackground)
            Application.runInBackground = _runInBackground;

        FarmPower.KeepAwake(false);
        RestoreRegion();
    }

    /// <summary>Stops on its own (finished, or something keeps failing) and shows the menu with the reason.</summary>
    private static void Fail(string message)
    {
        AutoFarmConfig.ResumePending = false;
        Finish($"Stopped: {message}");
        BetterNotificationManager.Notify($"<b>Auto Farm stopped</b>: {message}", 8f);
        if (Armed)
            AutoFarmMenu.Show();
    }

    /// <summary>
    /// Called when the main menu has loaded. If the game closed or crashed while the farm ran (and you did not
    /// press STOP), the farm starts again after a short countdown that STOP cancels.
    /// </summary>
    internal static void OnMainMenu()
    {
        if (_resumeChecked)
            return;
        _resumeChecked = true;

        if (Running || !AutoFarmConfig.ResumePending)
            return;

        if (!AutoFarmConfig.ResumeAfterRestart)
        {
            AutoFarmConfig.ResumePending = false;
            return;
        }

        Log("The game closed while the farm ran, resuming it.");
        EnsureRunner();
        Armed = true;
        Start(true);
        BetterNotificationManager.Notify("<b>Auto Farm</b> resumes in 10 seconds (STOP cancels)", 8f);
    }

    /// <summary>The game is closing normally (not a crash): don't resume next time.</summary>
    internal static void OnQuit()
    {
        if (Running)
        {
            Log("The game is closing while the farm runs.");
            AutoFarmConfig.ResumePending = false;
        }
    }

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
        FarmPower.KeepAwake(Running && AutoFarmConfig.KeepAwake);

        if (!Running || _routine == null)
            return;

        try
        {
            if (_wait != null && !_wait.Done())
                return;

            if (!_routine.MoveNext())
            {
                if (Running)
                    Fail("finished");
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

    private static IEnumerator<FarmWait> Run()
    {
        if (_resuming)
        {
            // After a restart: give STOP a moment, and let the sign-in finish
            float until = Time.realtimeSinceStartup + ResumeCountdown;
            while (Time.realtimeSinceStartup < until)
            {
                SetStatus($"Resuming after a game restart in {Mathf.CeilToInt(until - Time.realtimeSinceStartup)}s · STOP cancels", false);
                yield return FarmWait.Seconds(0.2f);
            }

            var signIn = FarmWait.Until(SignedIn, 120f);
            yield return signIn;
            if (signIn.TimedOut)
                Log("The sign-in did not finish within 2 minutes, trying anyway.");
            _resuming = false;
        }

        while (Running)
        {
            // 1. A lobby we host (the current one when Play Again brought us back, otherwise a new one)
            if (_forceNewLobby || !LobbyReady())
            {
                _forceNewLobby = false;
                foreach (var w in Leave()) yield return w;
                if (!_ok)
                {
                    if (!CountFailure("could not get back to the main menu")) yield break;
                    foreach (var w in Backoff()) yield return w;
                    continue;
                }

                SetStatus("Creating a private lobby");
                foreach (var w in CreateLobby()) yield return w;
                if (!_ok)
                {
                    if (!CountFailure("could not create a lobby")) yield break;
                    foreach (var w in Backoff()) yield return w;
                    continue;
                }
            }

            if (!GameState.IsHost)
            {
                _forceNewLobby = true;
                if (!CountFailure("you are not the host of this lobby")) yield break;
                foreach (var w in Backoff()) yield return w;
                continue;
            }

            // 2. Start the game and farm
            foreach (var w in PlayMatch()) yield return w;
            if (!Running) yield break;
            if (!_ok)
            {
                _forceNewLobby = true;
                if (!CountFailure("the match did not finish normally")) yield break;
                foreach (var w in Backoff()) yield return w;
                continue;
            }

            _failStreak = 0;
            Matches++;

            if (AutoFarmConfig.StopAfter > 0 && Matches >= AutoFarmConfig.StopAfter)
            {
                Fail($"finished {Matches} matches");
                yield break;
            }

            // 3. Next lobby
            if (AutoFarmConfig.PlayAgain)
            {
                SetStatus("Play Again");
                PressPlayAgain();
                var back = FarmWait.Until(LobbyReady, 25f);
                yield return back;
                if (back.TimedOut)
                    Log("Play Again did not bring us back to the lobby, creating a new one.");
                else
                    yield return FarmWait.Seconds(1f);
            }
            else
            {
                foreach (var w in Leave()) yield return w;
            }
        }
    }

    private static IEnumerable<FarmWait> PlayMatch()
    {
        _ok = false;
        _xp = null;
        _gotEnd = false;
        KillsThisMatch = 0;
        TargetKills = AutoFarmConfig.TargetKills();

        // Lobby wait, then start
        float lobbyWait = AutoFarmConfig.LobbyWait;
        float until = Time.realtimeSinceStartup + lobbyWait;
        while (Time.realtimeSinceStartup < until)
        {
            SetStatus($"In lobby {GetCode()} · starting in {Mathf.CeilToInt(until - Time.realtimeSinceStartup)}s", false);
            yield return FarmWait.Seconds(0.2f);
        }

        var gsm = GameStartManager.Instance;
        if (gsm == null || !GameState.IsHost)
        {
            Log("No GameStartManager or not host, can't start.");
            yield break;
        }

        SetStatus("Starting the game");
        BlockGameEnd = true;
        AllowEnd = false;
        gsm.startState = GameStartManager.StartingStates.Countdown;
        gsm.FinallyBegin();

        var shipWait = FarmWait.Until(() => ShipStatus.Instance != null && PlayerControl.LocalPlayer != null && GameState.IsInGame, 40f);
        yield return shipWait;
        if (shipWait.TimedOut)
        {
            Log("The game did not start.");
            BlockGameEnd = false;
            yield break;
        }

        _matchStart = Time.realtimeSinceStartup;
        SetStatus("Game started · waiting for the intro");
        yield return FarmWait.Seconds(AutoFarmConfig.IntroWait);

        if (!GameState.IsInGame || PlayerControl.LocalPlayer == null)
        {
            Log("Left the game during the intro.");
            BlockGameEnd = false;
            yield break;
        }

        int players = PlayerControl.AllPlayerControls.Count;
        if (players != 1)
        {
            BlockGameEnd = false;
            Log($"The farm needs you alone in the game ({players} players are in it), making a new lobby.");
            yield break;
        }

        // Kill farm
        try
        {
            PlayerControl.LocalPlayer.RpcSetRole(RoleTypes.ImpostorGhost, true);
        }
        catch (Exception ex)
        {
            Log($"RpcSetRole failed: {ex.Message}");
        }

        yield return FarmWait.Seconds(0.2f);

        TargetKills = AutoFarmConfig.TargetKills();
        Farming = true;
        Log($"Farming {TargetKills} kills in lobby {GetCode()}.");
        float lastProgress = Time.realtimeSinceStartup;
        while (KillsThisMatch < TargetKills)
        {
            if (!Running)
            {
                Farming = false;
                yield break;
            }

            if (!GameState.IsInGame || PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null)
            {
                Log($"The game went away while farming ({KillsThisMatch} kills).");
                Farming = false;
                BlockGameEnd = false;
                yield break;
            }

            int sent = SendKillPacket();
            if (sent > 0)
            {
                KillsThisMatch += sent;
                lastProgress = Time.realtimeSinceStartup;
            }
            else if (Time.realtimeSinceStartup - lastProgress > StallSeconds)
            {
                Log($"No kill packet could be sent for {StallSeconds:0}s ({KillsThisMatch} kills so far), giving up on this match.");
                Farming = false;
                BlockGameEnd = false;
                yield break;
            }

            SetStatus($"Farming · {KillsThisMatch:N0} / {TargetKills:N0} kills", false);
            yield return FarmWait.Seconds(1f / PacketsPerSecond);
        }

        Farming = false;

        // A match shorter than 30 seconds earns nothing; the setting can hold it longer
        int hold = AutoFarmConfig.MinMatchSeconds;
        while (Time.realtimeSinceStartup - _matchStart < hold)
        {
            if (!GameState.IsInGame)
            {
                Log("The game went away while holding the match.");
                BlockGameEnd = false;
                yield break;
            }

            SetStatus($"Holding the match until {hold}s ({Time.realtimeSinceStartup - _matchStart:0}s)", false);
            yield return FarmWait.Seconds(0.25f);
        }

        // End it
        yield return FarmWait.Seconds(1f);
        for (int attempt = 1; attempt <= 3 && !_gotEnd; attempt++)
        {
            SetStatus("Ending the game");
            AllowEnd = true;
            try
            {
                Log($"Ending the game (attempt {attempt}) after {KillsThisMatch} kills and {Time.realtimeSinceStartup - _matchStart:0}s.");
                GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
            }
            catch (Exception ex)
            {
                Log($"RpcEndGame failed: {ex.Message}");
            }

            var endWait = FarmWait.Until(() => _gotEnd, 10f);
            yield return endWait;
        }

        AllowEnd = false;
        BlockGameEnd = false;
        _matchSeconds = Time.realtimeSinceStartup - _matchStart;

        if (!_gotEnd)
        {
            Log("The game never ended.");
            yield break;
        }

        // XP result
        SetStatus("Reading the XP result");
        var xpWait = FarmWait.Until(() => CurrentXp() != null, AutoFarmConfig.XpWait);
        yield return xpWait;

        var xp = CurrentXp();
        if (xp != null)
        {
            Learn(xp, KillsThisMatch);
        }
        else
        {
            Log("No XP result arrived.");
            FarmRecord.Write(NewRecord(KillsThisMatch, "no XP result"));
        }

        // Give the end screen a moment before leaving
        yield return FarmWait.Seconds(3f);
        _ok = true;
    }

    /// <summary>
    /// Sends one packet of self kills, the same as the SickoMenu level farm: one GameData message holding
    /// (10 + 2 × max players) MurderPlayer RPCs from you on yourself. It goes straight onto the game
    /// connection so Better Among Us does not have to read every one of them.
    /// </summary>
    private static int SendKillPacket()
    {
        var client = AmongUsClient.Instance;
        var me = PlayerControl.LocalPlayer;
        if (client == null || me == null || client.connection == null)
            return 0;

        int count = 10;
        try
        {
            count += GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.MaxPlayers) * 2;
        }
        catch
        {
            count += 30;
        }

        var writer = MessageWriter.Get(SendOption.Reliable);
        try
        {
            writer.StartMessage(5);
            writer.Write(client.GameId);
            for (int i = 0; i < count; i++)
            {
                writer.StartMessage(2);
                writer.WritePacked(me.NetId);
                writer.Write((byte)RpcCalls.MurderPlayer);
                MessageExtensions.WriteNetObject(writer, me);
                writer.Write((int)MurderResultFlags.Succeeded);
                writer.EndMessage();
            }
            writer.EndMessage();

            var errors = client.connection.Send(writer);
            if (errors != SendErrors.None)
            {
                Log($"Kill packet not sent: {errors}");
                return 0;
            }

            return count;
        }
        finally
        {
            writer.Recycle();
        }
    }

    private static ProgressionManager.XpGrantResult? CurrentXp()
    {
        if (_xp != null)
            return _xp;

        try
        {
            return _gotEnd ? EndGameResult.CachedXpGrantResult : null;
        }
        catch
        {
            return null;
        }
    }

    // Level-ups in a row before trying fewer kills, and how far above the highest failed count to stay
    private const int TryFewerAfterLevelUps = 3;
    private const double FloorMargin = 1.08;

    /// <summary>
    /// Learns from the match and picks the next kill count.
    /// <para>No level-up in a glitched lobby: the next match gets more kills, in proportion to the XP that was
    /// missing (at least 8% more, at most 60%), so the farm never repeats a count that falls short. This also
    /// works with learning off. If more kills stop giving more XP, it stops raising.</para>
    /// <para>Level-up (learning on): the count is kept. Only after 3 level-ups in a row does it try a few
    /// percent fewer, and never closer than 8% above the highest count that ever fell short.</para>
    /// <para>A lobby that is not glitched (a level-up there needs thousands of XP) teaches nothing.</para>
    /// </summary>
    private static void Learn(ProgressionManager.XpGrantResult xp, int kills)
    {
        uint granted = xp.GrantedXp;
        bool levelledUp = xp.LevelledUp;
        long needed = xp.XpRequiredToLevelUp > xp.OldXpAmount ? (long)xp.XpRequiredToLevelUp - xp.OldXpAmount : 0;
        bool normalLobby = !levelledUp && needed > AutoFarmConfig.MaxXpNeeded;

        Log($"XP result: +{granted} XP for {kills} kills in {_matchSeconds:0}s, levelledUp={levelledUp}, required={xp.XpRequiredToLevelUp}, oldXp={xp.OldXpAmount}, " +
            $"level {xp.OldLevel} -> {xp.NewLevel}{(normalLobby ? " (not a glitched lobby)" : "")}.");

        if (levelledUp)
            LevelUps++;

        LastResult = $"+{granted} XP for {kills:N0} kills · {(levelledUp ? "<color=#3EE07A>level up</color>" : "<color=#FF6B6B>no level up</color>")}";
        BetterNotificationManager.Notify($"<b>Auto Farm</b> match {Matches + 1}: +{granted} XP{(levelledUp ? " · level up!" : "")}", 5f);

        string note = "";
        if (kills <= 0)
        {
            note = "no kills";
        }
        else if (normalLobby)
        {
            _normalLobbiesInARow++;
            note = "not a glitched lobby, kill count unchanged";
            Log($"This lobby was not glitched (a level-up needs {needed} XP here), the kill count stays {AutoFarmConfig.TargetKills()}.");
            if (_normalLobbiesInARow == 3)
                BetterNotificationManager.Notify("<b>Auto Farm</b>: 3 lobbies in a row were not glitched. Is the platform spoof on?", 10f);
        }
        else
        {
            _normalLobbiesInARow = 0;
            if (granted > 0)
                AutoFarmConfig.XpPerKill = granted / (float)kills;

            if (levelledUp)
                note = LearnFromLevelUp(kills);
            else
                note = LearnFromMiss(kills, granted, needed);
        }

        int next = AutoFarmConfig.TargetKills();
        Log($"Next match: {next} kills ({note}; highest count that missed {AutoFarmConfig.FailFloor}, level-ups in a row {AutoFarmConfig.LevelUpStreak}).");

        var record = NewRecord(kills, note);
        record.GrantedXp = granted.ToString();
        record.OldXp = xp.OldXpAmount.ToString();
        record.Required = xp.XpRequiredToLevelUp.ToString();
        record.OldLevel = xp.OldLevel.ToString();
        record.NewLevel = xp.NewLevel.ToString();
        record.LevelledUp = levelledUp ? "yes" : "no";
        record.NextKills = next;
        FarmRecord.Write(record);
    }

    private static string LearnFromLevelUp(int kills)
    {
        if (AutoFarmConfig.FewestGoodKills == 0 || kills < AutoFarmConfig.FewestGoodKills)
            AutoFarmConfig.FewestGoodKills = kills;

        if (!AutoFarmConfig.Learn)
            return "level up, learning off: count kept";

        int streak = AutoFarmConfig.LevelUpStreak + 1;
        // Keep the target, not the kills actually sent: the last packet overshoots it by up to ~40 kills,
        // and saving that would make the count creep up a little after every level-up
        if (AutoFarmConfig.KillsPerMatch <= 0)
            AutoFarmConfig.KillsPerMatch = RoundUp(kills);

        if (!AutoFarmConfig.TryFewer || streak < TryFewerAfterLevelUps)
        {
            AutoFarmConfig.LevelUpStreak = streak;
            return $"level up {streak} in a row, count kept";
        }

        int candidate = RoundUp(kills * (100 - AutoFarmConfig.TryFewerPercent) / 100.0);
        int floor = AutoFarmConfig.FailFloor > 0 ? RoundUp(AutoFarmConfig.FailFloor * FloorMargin) : 1000;
        if (candidate < floor)
        {
            AutoFarmConfig.LevelUpStreak = streak;
            return $"level up, already near the lowest safe count ({floor})";
        }

        AutoFarmConfig.KillsPerMatch = candidate;
        AutoFarmConfig.LevelUpStreak = 0;
        return $"{streak} level-ups in a row, trying {AutoFarmConfig.TryFewerPercent}% fewer";
    }

    private static string LearnFromMiss(int kills, uint granted, long needed)
    {
        AutoFarmConfig.LevelUpStreak = 0;
        AutoFarmConfig.FailFloor = Math.Max(AutoFarmConfig.FailFloor, kills);

        if (!AutoFarmConfig.Learn && !AutoFarmConfig.RaiseAfterMiss)
            return "no level up, raising is off: count kept";

        // More kills that brought no more XP: XP has stopped growing with kills
        if (_lastMissKills > 0 && kills >= _lastMissKills * 1.05 && granted <= _lastMissXp)
            _flatRaises++;
        else if (granted > _lastMissXp)
            _flatRaises = 0;
        _lastMissKills = kills;
        _lastMissXp = granted;

        if (_flatRaises >= 2)
        {
            AutoFarmConfig.KillsPerMatch = kills;
            if (_flatRaises == 2)
                BetterNotificationManager.Notify($"<b>Auto Farm</b>: more kills no longer give more XP (about {granted} XP). Kept {kills:N0} kills.", 10f);
            return $"more kills gave no more XP ({granted}), count kept";
        }

        double target = needed > 0 ? needed : AutoFarmConfig.XpNeeded;
        double factor = granted > 0 ? target / granted * 1.06 : 1.5;
        factor = Math.Clamp(factor, 1.08, 1.6);
        int next = Math.Min(RoundUp(kills * factor), AutoFarmConfig.MaxKills);
        AutoFarmConfig.KillsPerMatch = Math.Max(next, kills);
        return next >= AutoFarmConfig.MaxKills
            ? $"no level up ({granted}/{target:0} XP), at the most kills allowed ({AutoFarmConfig.MaxKills})"
            : $"no level up ({granted}/{target:0} XP), {(factor - 1) * 100:0}% more kills";
    }

    private static int RoundUp(double kills) => (int)Math.Ceiling(kills / 1000.0) * 1000;

    private static FarmRecord.Match NewRecord(int kills, string note) => new()
    {
        Number = Matches + 1,
        Lobby = GetCode() is string code ? code : "-",
        Server = AutoFarmConfig.UseCustomServer ? $"{AutoFarmConfig.ServerIp}:{AutoFarmConfig.ServerPort}" : RegionName(ServerManager.Instance != null ? ServerManager.Instance.CurrentRegion : null),
        Platform = AutoFarmConfig.SpoofPlatform ? PlatformSpoof.NameOf(AutoFarmConfig.SpoofPlatformTo) : "real",
        Kills = kills,
        Seconds = _matchSeconds,
        NextKills = AutoFarmConfig.TargetKills(),
        Note = note,
    };

    private static bool SignedIn()
    {
        try
        {
            return EOSManager.Instance != null && EOSManager.Instance.loginFlowFinished && MainMenuReady();
        }
        catch
        {
            return false;
        }
    }

    private static bool CountFailure(string why)
    {
        _failStreak++;
        Farming = false;
        BlockGameEnd = false;
        AllowEnd = false;
        string popup = PopupText();
        Log($"Failed: {why} ({_failStreak} in a row)");
        DismissPopup();

        // A lost sign-in (for example after the PC slept) does not come back by retrying: only a fresh start of
        // the game signs in again. Many failures in a row get the same treatment.
        bool signedOut = SignInLost(popup);
        if (signedOut || _failStreak >= RestartAfterFailures)
        {
            if (TryRestartGame(signedOut ? $"the game lost its sign-in ({popup.Trim()})" : $"{_failStreak} failures in a row"))
                return false;
        }

        if (!AutoFarmConfig.RetryForever && _failStreak >= MaxFailuresInARow)
        {
            Fail($"{why} ({MaxFailuresInARow} times in a row)");
            return false;
        }

        return true;
    }

    private static bool SignInLost(string popup)
    {
        if (string.IsNullOrEmpty(popup))
            return false;
        string text = popup.ToLowerInvariant();
        return text.Contains("not logged in") || text.Contains("can not authenticate") || text.Contains("cannot authenticate")
            || text.Contains("sign in again") || text.Contains("log in again");
    }

    /// <summary>
    /// Closes Among Us and has it started again (by the EBAU Switch script, or Steam), keeping the farm's place so
    /// it resumes on the main menu. At most <see cref="MaxRestartsPerHour"/> times an hour.
    /// </summary>
    private static bool TryRestartGame(string reason)
    {
        if (!AutoFarmConfig.RestartGame || !AutoFarmConfig.ResumeAfterRestart)
            return false;

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var recent = new List<long>();
        foreach (string part in (AutoFarmConfig.RecentRestarts ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (long.TryParse(part.Trim(), out long t) && now - t < 3600)
                recent.Add(t);
        }

        if (recent.Count >= MaxRestartsPerHour)
        {
            if (!_restartLimitLogged)
                Log($"Not restarting the game: it was restarted {MaxRestartsPerHour} times in the last hour. Retrying instead.");
            _restartLimitLogged = true;
            return false;
        }

        if (!FarmRelauncher.Launch(out string how))
        {
            Log($"Not restarting the game: {how}");
            return false;
        }

        recent.Add(now);
        AutoFarmConfig.RecentRestarts = string.Join(",", recent);
        AutoFarmConfig.ResumePending = true;
        Log($"Restarting Among Us because {reason}; {how}. The farm resumes on the main menu.");
        BetterNotificationManager.Notify("<b>Auto Farm</b>: restarting Among Us, the farm resumes after it", 6f);
        Finish($"Restarting the game: {reason}");
        Armed = false;
        Application.Quit();
        return true;
    }

    private static IEnumerable<FarmWait> Backoff()
    {
        int index = Mathf.Clamp(_failStreak - 1, 0, FailureBackoff.Length - 1);
        float until = Time.realtimeSinceStartup + FailureBackoff[index];
        while (Time.realtimeSinceStartup < until)
        {
            SetStatus($"Something failed, retrying in {Mathf.CeilToInt(until - Time.realtimeSinceStartup)}s", false);
            yield return FarmWait.Seconds(0.2f);
        }
    }

    /// <summary>Leaves whatever lobby or game we are in and waits for the main menu.</summary>
    private static IEnumerable<FarmWait> Leave()
    {
        _ok = false;
        DismissPopup();

        if (!MainMenuReady())
        {
            SetStatus("Going back to the main menu");
            if (AmongUsClient.Instance != null && !GameState.IsNotJoined)
                Utils.DisconnectSelf("", false);

            var wait = FarmWait.Until(MainMenuReady, 30f);
            yield return wait;
            if (wait.TimedOut)
            {
                Log("Timed out waiting for the main menu.");
                yield break;
            }
        }

        // The menu needs a moment before it takes clicks
        yield return FarmWait.Seconds(1.5f);
        DismissPopup();
        _ok = true;
    }

    /// <summary>
    /// Opens the Create Game screen if needed and presses its Create Game button, the same way you would.
    /// The lobby lands on the farm server because <see cref="Patches.Gameplay.AutoFarmPatch"/> swaps the address.
    /// </summary>
    private static IEnumerable<FarmWait> CreateLobby()
    {
        _ok = false;
        SetRegion();
        yield return FarmWait.Seconds(0.5f);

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
            var open = FarmWait.Until(() =>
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

            yield return FarmWait.Seconds(1.5f);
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

            yield return FarmWait.Seconds(0.5f);
        }

        if (screen == null)
            yield break;

        var createButton = FindCreateButton(screen);
        if (createButton == null)
        {
            Log("Could not find the Create Game button.");
            yield break;
        }

        DismissPopup();
        PlatformSpoof.NewIdsForNextLobby();
        Log("Pressing Create Game.");
        createButton.OnClick.Invoke();

        // Some versions ask "are you sure" first
        yield return FarmWait.Seconds(1.2f);
        try
        {
            if (screen != null && screen.confirmPopUp != null && screen.confirmPopUp.activeInHierarchy)
            {
                Log("Confirm popup is open, confirming.");
                screen.Confirm();
            }
        }
        catch (Exception ex)
        {
            Log($"Confirm failed: {ex.Message}");
        }

        var wait = FarmWait.Until(() => LobbyReady() || PopupShowing(), 50f);
        yield return wait;

        if (!LobbyReady())
        {
            Log(wait.TimedOut ? "Timed out waiting for the new lobby." : $"The game refused the lobby: {PopupText()}");
            yield break;
        }

        Log($"In lobby {GetCode()}.");
        yield return FarmWait.Seconds(1f);
        _ok = true;
    }

    private static void PressPlayAgain()
    {
        try
        {
            var nav = UnityEngine.Object.FindObjectOfType<EndGameNavigation>();
            if (nav != null)
                nav.NextGame();
        }
        catch (Exception ex)
        {
            Log($"Play Again failed: {ex.Message}");
        }
    }

    #endregion

    #region Hooks (called by AutoFarmPatch)

    internal static void OnGameEnd(EndGameResult result)
    {
        if (!Running)
            return;

        try
        {
            _xp = result.XpGrantResult;
        }
        catch
        {
            _xp = null;
        }

        _gotEnd = true;
        Log($"Game ended: {result.GameOverReason}, xp result {(_xp != null ? "yes" : "not yet")}.");
    }

    #endregion

    #region Helpers

    internal static void Log(string message)
    {
        BAUPlugin.Logger.Log(message, Tag, logConsole: false);
        FarmRecord.Line(message);
    }

    private static void SetStatus(string text, bool log = true)
    {
        if (Status == text)
            return;

        Status = text;
        if (log)
            Log(text);
    }

    private static string RegionName(IRegionInfo? region)
    {
        if (region == null)
            return "?";

        try
        {
            return Utils.RemoveHtmlText(region.Name);
        }
        catch
        {
            return "?";
        }
    }

    private static void SetRegion()
    {
        try
        {
            string wanted = AutoFarmConfig.Region.Trim();
            foreach (var region in ServerManager.DefaultRegions)
            {
                if (region == null || !RegionName(region).Equals(wanted, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (RegionName(ServerManager.Instance.CurrentRegion) != RegionName(region))
                {
                    Log($"Switching region to {RegionName(region)}.");
                    ServerManager.Instance.SetRegion(region);
                }
                return;
            }

            Log($"Region \"{wanted}\" not found, keeping {RegionName(ServerManager.Instance.CurrentRegion)}.");
        }
        catch (Exception ex)
        {
            Log($"Could not set the region: {ex.Message}");
        }
    }

    private static void RestoreRegion()
    {
        try
        {
            if (_startRegion != null && RegionName(ServerManager.Instance.CurrentRegion) != RegionName(_startRegion))
            {
                Log($"Restoring region {RegionName(_startRegion)}.");
                ServerManager.Instance.SetRegion(_startRegion);
            }
        }
        catch (Exception ex)
        {
            Log($"Could not restore the region: {ex.Message}");
        }

        _startRegion = null;
    }

    private static bool MainMenuReady()
    {
        return AmongUsClient.Instance != null
            && GameState.IsNotJoined
            && UnityEngine.Object.FindObjectOfType<MainMenuManager>() != null;
    }

    private static bool LobbyReady()
    {
        try
        {
            return AmongUsClient.Instance != null
                && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined
                && GameState.IsOnlineGame
                && GameStartManager.InstanceExists
                && PlayerControl.LocalPlayer != null
                && GetCode() != null;
        }
        catch
        {
            return false;
        }
    }

    internal static string? GetCode()
    {
        try
        {
            string code = GameCode.IntToGameName(AmongUsClient.Instance.GameId);
            return !string.IsNullOrEmpty(code) && code.Length == 6 ? code : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool PopupShowing()
    {
        try
        {
            var popup = DisconnectPopup.Instance;
            return popup != null && popup.gameObject.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    private static string PopupText()
    {
        try
        {
            var popup = DisconnectPopup.Instance;
            return popup != null && popup._textArea != null ? Utils.RemoveHtmlText(popup._textArea.text) : "";
        }
        catch
        {
            return "";
        }
    }

    private static void DismissPopup()
    {
        try
        {
            var popup = DisconnectPopup.Instance;
            if (popup != null && popup.gameObject.activeInHierarchy)
            {
                Log($"Closing popup: {PopupText()}");
                popup.gameObject.SetActive(false);
            }
        }
        catch
        {
            // Nothing to close
        }
    }

    internal static CreateGameOptions? FindCreateScreen()
    {
        return UnityEngine.Object.FindObjectOfType<CreateGameOptions>(true);
    }

    private static bool IsScreenOpen(CreateGameOptions screen)
    {
        try
        {
            return screen.gameObject.activeInHierarchy && screen.content != null && screen.content.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Finds the game's own Create Game button on the Create Game screen (not ours).</summary>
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

    internal const string AutoFarmButtonName = "BAU_AutoFarm";

    #endregion
}
