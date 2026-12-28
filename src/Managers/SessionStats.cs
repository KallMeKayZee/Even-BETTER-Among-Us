using AmongUs.GameOptions;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Logic;
using BetterAmongUs.Utilities;
using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// Records what happens in this lobby for /leaderboard and /sendsummary: kills, meetings, votes, roles and results,
/// straight from the game's own events. The leaderboard starts over every time you join or create a lobby; the
/// last game's summary is kept until the next game finishes. Practice (Freeplay) games are not recorded.
/// </summary>
[HarmonyPatch]
internal static class SessionStats
{
    internal static readonly SessionLedger Ledger = new();

    /// <summary>The last game that was played to the end (null before the first one).</summary>
    internal static GameRecord? LastGame { get; private set; }

    private static GameRecord? _current;
    private static int _gameId;
    private static float _startedAt;
    private static readonly Dictionary<string, (string Role, bool Impostor)> _startRoles = [];

    internal static string KeyOf(NetworkedPlayerInfo? data)
    {
        if (data == null)
            return "";
        string code = data.FriendCode ?? "";
        if (code.Length > 0)
            return "fc:" + code.ToLowerInvariant();
        string hash = data.GetHashPuid();
        if (!string.IsNullOrEmpty(hash))
            return "id:" + hash;
        return $"p:{data.PlayerId}:{data.PlayerName}";
    }

    internal static string NameOf(NetworkedPlayerInfo? data) =>
        data == null ? "?" : Utils.RemoveHtmlText(data.PlayerName ?? "?").Trim();

    internal static int ColorOf(NetworkedPlayerInfo? data)
    {
        try
        {
            if (data == null || data.DefaultOutfit == null)
                return -1;
            return data.DefaultOutfit.ColorId;
        }
        catch
        {
            return -1;
        }
    }

    internal static string ColorName(int colorId)
    {
        try
        {
            if (colorId < 0 || colorId >= Palette.PlayerColors.Length)
                return "";
            // The game gives colour names in capitals (TAN); chat reads better as Tan
            string name = Utils.RemoveHtmlText(Palette.GetColorName(colorId) ?? "").Trim();
            return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.ToLowerInvariant());
        }
        catch
        {
            return "";
        }
    }

    private static bool Recording => _current != null;

    // A new lobby (joined or created) starts a new leaderboard. Play Again joins the same lobby again after
    // each round, so that keeps the leaderboard going.
    private static int _sessionGameId;

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void AmongUsClient_OnGameJoined_Postfix()
    {
        int gameId = AmongUsClient.Instance != null ? AmongUsClient.Instance.GameId : 0;
        _current = null;
        if (gameId != 0 && gameId == _sessionGameId)
            return;
        _sessionGameId = gameId;
        Ledger.Reset();
        _startRoles.Clear();
        HostChat.Clear();
    }

    /// <summary>/leaderboard clear: everyone's stats start again from zero. The last game's summary is kept.</summary>
    internal static void ClearLeaderboard()
    {
        Ledger.Reset();
        BAUPlugin.Logger.Log("Leaderboard cleared", "SessionStats");
    }

    // The map is created for a new round (every map, unlike ShipStatus.Start which the map types replace)
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Awake))]
    [HarmonyPostfix]
    private static void ShipStatus_Awake_Postfix()
    {
        BeginGame();
    }

    private static void BeginGame()
    {
        try
        {
            if (GameState.IsFreePlay || GameState.IsLocalGame)
            {
                _current = null;
                return;
            }
            _gameId++;
            _startedAt = Time.realtimeSinceStartup;
            _current = new GameRecord { MapName = MapName() };
            _startRoles.Clear();
            BAUPlugin.Logger.Log($"Recording game {_gameId} on {_current.MapName}", "SessionStats");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    // The role each player starts with (ghost roles given after dying don't replace it)
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    [HarmonyPostfix]
    private static void RoleManager_SetRole_Postfix(PlayerControl __0, RoleTypes __1)
    {
        try
        {
            if (!Recording || __0 == null || __0.Data == null)
                return;
            if (RoleManager.IsGhostRole(__1))
                return;
            string key = KeyOf(__0.Data);
            bool impostor = __0.Data.Role != null && __0.Data.Role.IsImpostor;
            _startRoles[key] = (__1.GetRoleName(), impostor);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
    [HarmonyPostfix]
    private static void IntroCutscene_OnDestroy_Postfix()
    {
        // Fill in anyone whose role we didn't see being set
        try
        {
            // In case the round started without the map being seen
            if (!Recording)
                BeginGame();
            if (!Recording || GameData.Instance == null)
                return;
            var all = GameData.Instance.AllPlayers;
            for (int i = 0; i < all.Count; i++)
            {
                var data = all[i];
                if (data == null || data.Role == null)
                    continue;
                string key = KeyOf(data);
                if (!RoleManager.IsGhostRole(data.RoleType))
                    _startRoles[key] = (data.RoleType.GetRoleName(), data.Role.IsImpostor);
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
    [HarmonyPostfix]
    private static void PlayerControl_MurderPlayer_Postfix(PlayerControl __instance, PlayerControl __0, MurderResultFlags __1)
    {
        try
        {
            if (!Recording || __instance == null || __0 == null || __instance.Data == null || __0.Data == null)
                return;
            if (!__1.HasFlag(MurderResultFlags.Succeeded))
                return;

            Ledger.AddKill(KeyOf(__instance.Data), NameOf(__instance.Data), ColorOf(__instance.Data),
                KeyOf(__0.Data), NameOf(__0.Data), ColorOf(__0.Data));
            var victim = Entry(__0.Data);
            if (victim.KilledBy.Length == 0)
                victim.KilledBy = NameOf(__instance.Data);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPostfix]
    private static void PlayerControl_StartMeeting_Postfix(PlayerControl __instance, NetworkedPlayerInfo __0)
    {
        try
        {
            if (!Recording || __instance == null || __instance.Data == null)
                return;
            bool report = __0 != null;
            Ledger.AddMeeting(KeyOf(__instance.Data), NameOf(__instance.Data), ColorOf(__instance.Data), report);
            _current!.Meetings.Add(new GameRecord.MeetingEntry
            {
                Number = _current.Meetings.Count + 1,
                Caller = NameOf(__instance.Data),
                Body = report ? NameOf(__0) : "",
            });
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.VotingComplete))]
    [HarmonyPostfix]
    private static void MeetingHud_VotingComplete_Postfix(MeetingHud __instance, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<MeetingHud.VoterState> __0, NetworkedPlayerInfo __1, bool __2)
    {
        try
        {
            if (!Recording || _current!.Meetings.Count == 0)
                return;
            var meeting = _current.Meetings[^1];
            if (meeting.Finished)
                return;
            meeting.Finished = true;
            meeting.Tie = __2;
            meeting.Overruled = __instance != null && __instance.wasOverruled;

            if (__0 != null)
            {
                for (int i = 0; i < __0.Length; i++)
                {
                    byte target = __0[i].VotedForId;
                    if (target == PlayerVoteArea.SkippedVote)
                    {
                        meeting.Skips++;
                        continue;
                    }
                    if (target == PlayerVoteArea.HasNotVoted || target == PlayerVoteArea.MissedVote || target == PlayerVoteArea.DeadVote)
                        continue;
                    var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(target) : null;
                    if (info == null)
                        continue;
                    string name = NameOf(info);
                    int at = meeting.Votes.FindIndex(v => v.Key == name);
                    if (at < 0)
                        meeting.Votes.Add(new KeyValuePair<string, int>(name, 1));
                    else
                        meeting.Votes[at] = new KeyValuePair<string, int>(name, meeting.Votes[at].Value + 1);
                }
                meeting.Votes.Sort((a, b) => b.Value.CompareTo(a.Value));
            }

            if (__1 != null)
            {
                meeting.Ejected = NameOf(__1);
                Ledger.AddEjection(KeyOf(__1), NameOf(__1), ColorOf(__1));
                var entry = Entry(__1);
                if (entry.EjectedInMeeting == 0)
                    entry.EjectedInMeeting = meeting.Number;
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    // The game is over: the players are still all there (the end screen comes after and the game data goes away)
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    [HarmonyPrefix]
    private static void AmongUsClient_OnGameEnd_Prefix(EndGameResult __0)
    {
        try
        {
            if (__0 != null)
                FinishGame(__0.GameOverReason);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    private static void FinishGame(GameOverReason gameOverReason)
    {
        try
        {
            if (!Recording || GameData.Instance == null)
                return;

            var record = _current!;
            _current = null;

            string reason = Enum.GetName(typeof(GameOverReason), gameOverReason) ?? "";
            (record.WinnerTeam, record.WinReason) = WinText(reason);
            bool impostorsWon = ImpostorsWon(reason);
            record.Duration = TimeSpan.FromSeconds(Math.Max(0, Time.realtimeSinceStartup - _startedAt));
            record.TasksDone = GameData.Instance.CompletedTasks;
            record.TasksTotal = GameData.Instance.TotalTasks;

            var results = new List<SessionLedger.Result>();
            var all = GameData.Instance.AllPlayers;
            for (int i = 0; i < all.Count; i++)
            {
                var data = all[i];
                if (data == null)
                    continue;
                string key = KeyOf(data);
                var entry = Entry(data, record);
                entry.ColorName = ColorName(ColorOf(data));
                entry.Left = data.Disconnected;
                entry.Dead = data.IsDead;

                bool impostor;
                if (_startRoles.TryGetValue(key, out var start))
                {
                    entry.RoleName = start.Role;
                    impostor = start.Impostor;
                }
                else
                {
                    impostor = data.Role != null && data.Role.IsImpostor;
                    entry.RoleName = impostor ? RoleTypes.Impostor.GetRoleName() : RoleTypes.Crewmate.GetRoleName();
                }
                entry.Impostor = impostor;

                int done = 0, total = 0;
                if (!impostor && data.Tasks != null)
                {
                    total = data.Tasks.Count;
                    for (int t = 0; t < data.Tasks.Count; t++)
                    {
                        if (data.Tasks[t] != null && data.Tasks[t].Complete)
                            done++;
                    }
                }
                entry.TasksCompleted = done;
                entry.TasksTotal = total;

                results.Add(new SessionLedger.Result
                {
                    Key = key,
                    Name = entry.Name,
                    ColorId = ColorOf(data),
                    Impostor = impostor,
                    Won = impostor == impostorsWon,
                    TasksCompleted = done,
                    Survived = !data.IsDead && !data.Disconnected,
                    Left = data.Disconnected,
                });
            }

            Ledger.RecordGame(_gameId, results);
            LastGame = record;
            _startRoles.Clear();
            BAUPlugin.Logger.Log($"Recorded game {_gameId}: {record.WinnerTeam} ({reason}), {results.Count} players, {record.Meetings.Count} meetings", "SessionStats");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "SessionStats");
        }
    }

    private static GameRecord.PlayerEntry Entry(NetworkedPlayerInfo data, GameRecord? record = null)
    {
        if (record == null)
            record = _current!;
        string key = KeyOf(data);
        var entry = record.Find(key);
        if (entry == null)
        {
            entry = new GameRecord.PlayerEntry { Key = key, Name = NameOf(data) };
            record.Players.Add(entry);
        }
        else
        {
            entry.Name = NameOf(data);
        }
        return entry;
    }

    internal static bool ImpostorsWon(string reason) =>
        reason is "ImpostorsByKill" or "ImpostorsBySabotage" or "ImpostorsByVote" or "CrewmateDisconnect" or "HideAndSeek_ImpostorsByKills";

    internal static (string Team, string Reason) WinText(string reason) => reason switch
    {
        "CrewmatesByTask" => ("Crewmates", "all tasks done"),
        "CrewmatesByVote" => ("Crewmates", "every Impostor voted out"),
        "ImpostorDisconnect" => ("Crewmates", "the Impostors left"),
        "ImpostorsByKill" => ("Impostors", "crew outnumbered"),
        "ImpostorsBySabotage" => ("Impostors", "sabotage not fixed in time"),
        "ImpostorsByVote" => ("Impostors", "crew outnumbered after a vote"),
        "CrewmateDisconnect" => ("Impostors", "the Crewmates left"),
        "HideAndSeek_CrewmatesByTimer" => ("Hiders", "time ran out"),
        "HideAndSeek_ImpostorsByKills" => ("Seekers", "no hiders left"),
        _ => (reason.Length > 0 ? reason : "Unknown", ""),
    };

    private static string MapName()
    {
        try
        {
            string name = Enum.GetName(typeof(MapNames), GameState.GetActiveMapId) ?? "";
            return name switch
            {
                "Skeld" => "The Skeld",
                "MiraHQ" => "Mira HQ",
                "Polus" => "Polus",
                "Dleks" => "Dleks",
                "Airship" => "The Airship",
                "Fungle" => "The Fungle",
                _ => name,
            };
        }
        catch
        {
            return "";
        }
    }
}
