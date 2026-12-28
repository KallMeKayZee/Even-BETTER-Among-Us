using AmongUs.GameOptions;
using BetterAmongUs.Attributes;
using BetterAmongUs.Commands.Arguments;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Logic;
using BetterAmongUs.Patches.Gameplay.UI.Chat;
using BetterAmongUs.Utilities;
using System.Globalization;
using System.Text;

namespace BetterAmongUs.Commands;

internal static class ChatCommandHelp
{
    /// <summary>Commands that write to the lobby chat work for everyone (host or not), in the lobby or during a meeting.</summary>
    internal static bool CanSend(out string reason)
    {
        if (GameState.IsFreePlay || GameState.IsLocalGame)
        {
            reason = "Only in online lobbies";
            return false;
        }
        if (!GameState.IsLobby && !GameState.IsMeeting)
        {
            reason = "Only in the lobby or during a meeting";
            return false;
        }
        reason = string.Empty;
        return true;
    }

    internal static string Plural(int n, string word) => n == 1 ? $"1 {word}" : $"{n} {word}s";
}

/// <summary>/explain &lt;role&gt;: sends a full explanation of a role to the lobby chat from your account (anyone can use it).</summary>
[RegisterCommand]
internal sealed class ExplainCommand : BaseCommand
{
    internal override string Name => "explain";
    internal override string Description => "Send an explanation of a role to the chat for everyone";

    public ExplainCommand()
    {
        Arguments = [new StringArgument(this, "{role}") { ArgSuggestions = () => RoleGuide.Roles.Select(r => SuggestName(r.Key)).ToArray() }];
    }

    internal override bool CanRunCommand(out string reason) => ChatCommandHelp.CanSend(out reason);

    private static string SuggestName(string key) => RoleGuide.Normalize(DisplayName(key));

    internal static string DisplayName(string key)
    {
        if (Enum.TryParse<RoleTypes>(key, out var role))
        {
            string name = ChatText.StripTags(role.GetRoleName());
            if (name.Length > 0 && name != "???")
                return name;
        }
        return key == "GuardianAngel" ? "Guardian Angel" : key == "SpiritGuide" ? "Influencer" : key;
    }

    internal override void Run()
    {
        string typed = ChatCommandsPatch.ArgumentText();
        string roleList = string.Join(", ", RoleGuide.Roles.Select(r => DisplayName(r.Key)));
        if (typed.Length == 0)
        {
            CommandErrorText($"Type the role to explain, for example {ChatCommandsPatch.CommandPrefix}explain engineer.\nRoles: {roleList}");
            return;
        }

        var entry = RoleGuide.Find(typed, DisplayName);
        if (entry == null)
        {
            CommandErrorText($"There is no role called \"{Utils.RemoveHtmlText(typed)}\".\nRoles: {roleList}");
            return;
        }

        var lines = new List<string>
        {
            $"{DisplayName(entry.Key)} ({entry.Team}): {entry.Text}",
        };
        string settings = Settings(entry.Key);
        if (settings.Length > 0)
            lines.Add("In this lobby: " + settings);

        int count = HostChat.Send(lines);
        CommandResultText($"<color=#0dff00>Sending the {DisplayName(entry.Key)} explanation to the chat</color> " +
            $"<color=#a6a6a6>({ChatCommandHelp.Plural(count, "message")}, about {HostChat.SecondsLeft}s).</color>");
    }

    private static string Num(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // The real values set in this lobby, read from the game's options
    private static string Settings(string key)
    {
        try
        {
            var o = GameOptionsManager.Instance?.CurrentGameOptions;
            if (o == null || !GameState.IsNormalGame)
                return "";

            var parts = new List<string>();
            string Sec(FloatOptionNames n) => Num(o.GetFloat(n)) + "s";
            string YesNo(BoolOptionNames n) => o.GetBool(n) ? "yes" : "no";

            switch (key)
            {
                case "Crewmate":
                    parts.Add($"tasks: {o.GetInt(Int32OptionNames.NumCommonTasks)} common, {o.GetInt(Int32OptionNames.NumLongTasks)} long, {o.GetInt(Int32OptionNames.NumShortTasks)} short");
                    break;
                case "Impostor":
                    int distance = o.GetInt(Int32OptionNames.KillDistance);
                    string distanceName = distance switch { 0 => "short", 1 => "medium", 2 => "long", _ => distance.ToString() };
                    parts.Add($"{o.GetInt(Int32OptionNames.NumImpostors)} Impostor(s), kill cooldown {Sec(FloatOptionNames.KillCooldown)}, kill distance {distanceName}");
                    break;
                case "Scientist":
                    parts.Add($"vitals cooldown {Sec(FloatOptionNames.ScientistCooldown)}, battery {Sec(FloatOptionNames.ScientistBatteryCharge)}");
                    break;
                case "Engineer":
                    parts.Add($"vent cooldown {Sec(FloatOptionNames.EngineerCooldown)}, max time in vents {Sec(FloatOptionNames.EngineerInVentMaxTime)}");
                    break;
                case "GuardianAngel":
                    parts.Add($"protect cooldown {Sec(FloatOptionNames.GuardianAngelCooldown)}, shield lasts {Sec(FloatOptionNames.ProtectionDurationSeconds)}, Impostors see it: {YesNo(BoolOptionNames.ImpostorsCanSeeProtect)}");
                    break;
                case "Shapeshifter":
                    parts.Add($"shift lasts {Sec(FloatOptionNames.ShapeshifterDuration)}, cooldown {Sec(FloatOptionNames.ShapeshifterCooldown)}, leaves evidence: {YesNo(BoolOptionNames.ShapeshifterLeaveSkin)}");
                    break;
                case "Noisemaker":
                    parts.Add($"alert lasts {Sec(FloatOptionNames.NoisemakerAlertDuration)}, Impostors get the alert: {YesNo(BoolOptionNames.NoisemakerImpostorAlert)}");
                    break;
                case "Phantom":
                    parts.Add($"vanish cooldown {Sec(FloatOptionNames.PhantomCooldown)}, invisible for {Sec(FloatOptionNames.PhantomDuration)}");
                    break;
                case "Tracker":
                    parts.Add($"track cooldown {Sec(FloatOptionNames.TrackerCooldown)}, tracks for {Sec(FloatOptionNames.TrackerDuration)}, map delay {Sec(FloatOptionNames.TrackerDelay)}");
                    break;
                case "Detective":
                    parts.Add($"interrogations per case: {Num(o.GetFloat(FloatOptionNames.DetectiveSuspectLimit))}");
                    break;
                case "Viper":
                    parts.Add($"bodies dissolve after {Sec(FloatOptionNames.ViperDissolveTime)}");
                    break;
                case "Judge":
                    float share = o.GetFloat(FloatOptionNames.JudgeTaskRequirementPercentage);
                    parts.Add($"Overrule unlocks after {Num(share <= 1f ? share * 100f : share)}% of tasks");
                    break;
                case "SpiritGuide":
                    parts.Add($"message cooldown {Sec(FloatOptionNames.SpiritGuideCooldownSeconds)}");
                    break;
            }

            if (key is not ("Crewmate" or "Impostor") && Enum.TryParse<RoleTypes>(key, out var role) && o.RoleOptions != null)
            {
                int num = o.RoleOptions.GetNumPerGame(role);
                int chance = o.RoleOptions.GetChancePerGame(role);
                parts.Add(num <= 0 || chance <= 0 ? "this role is turned off" : $"up to {num} per game, {chance}% chance");
            }
            return string.Join(", ", parts);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "Explain");
            return "";
        }
    }
}

/// <summary>/maxplayers &lt;4-15&gt;: changes how many players the lobby can hold.</summary>
[RegisterCommand]
internal sealed class MaxPlayersCommand : BaseCommand
{
    internal override string Name => "maxplayers";
    internal override string[] ShortNames => ["mp"];
    internal override string Description => "Change how many players can join this lobby (4 to 15)";

    public MaxPlayersCommand()
    {
        Arguments = [new StringArgument(this, "{4-15}") { ArgSuggestions = () => Enumerable.Range(SmallRules.MinLobbySize, SmallRules.MaxLobbySize - SmallRules.MinLobbySize + 1).Select(n => n.ToString()).Reverse().ToArray() }];
    }

    internal override bool CanRunCommand(out string reason)
    {
        if (!GameState.IsHost)
        {
            reason = "Can only run as host";
            return false;
        }
        if (!GameState.IsLobby || GameState.IsFreePlay)
        {
            reason = "Only in your lobby, before the game starts";
            return false;
        }
        return base.CanRunCommand(out reason);
    }

    internal override void Run()
    {
        try
        {
            int players = BAUPlugin.AllPlayerControls.Count(pc => pc != null && pc.Data != null);
            if (!SmallRules.ValidateMaxPlayers(ChatCommandsPatch.ArgumentText(), players, out int value, out string error))
            {
                CommandErrorText(error);
                return;
            }

            var manager = GameOptionsManager.Instance;
            var options = manager?.CurrentGameOptions;
            if (options == null || GameManager.Instance == null || GameManager.Instance.LogicOptions == null)
            {
                CommandErrorText("The lobby settings aren't ready yet, try again in a moment.");
                return;
            }

            int before = options.GetInt(Int32OptionNames.MaxPlayers);
            if (before == value)
            {
                CommandResultText($"The lobby already holds {value} players.");
                return;
            }

            options.SetInt(Int32OptionNames.MaxPlayers, value);
            string extra = "";
            int maxImpostors = SmallRules.MaxImpostorsFor(value);
            if (options.GetInt(Int32OptionNames.NumImpostors) > maxImpostors)
            {
                options.SetInt(Int32OptionNames.NumImpostors, maxImpostors);
                extra = $" Impostors lowered to {maxImpostors}, the most a {value} player lobby allows.";
            }

            // Send the new settings to everyone (the server reads them from the same message)
            GameManager.Instance.LogicOptions.SetGameOptions(options);
            GameManager.Instance.LogicOptions.SyncOptions();

            int now = GameManager.Instance.LogicOptions.MaxPlayers;
            if (now != value)
            {
                CommandErrorText($"The game did not accept {value} players (it stays at {now}).");
                return;
            }

            // Remembered for the next lobby you create too, like the game's own Capacity on the Create Game screen
            // (otherwise the saved Capacity could silently keep an older size)
            try
            {
                var host = manager!.GameHostOptions;
                if (host != null)
                {
                    host.SetInt(Int32OptionNames.MaxPlayers, value);
                    if (host.GetInt(Int32OptionNames.NumImpostors) > maxImpostors)
                        host.SetInt(Int32OptionNames.NumImpostors, maxImpostors);
                    if (GameState.IsNormalGame)
                        manager.SaveNormalHostOptions();
                    else
                        manager.SaveHideNSeekHostOptions();
                }
            }
            catch (Exception ex)
            {
                BAUPlugin.Logger.Error(ex, "MaxPlayers");
            }

            // The player counter only redraws when someone joins or leaves; make it show the new size now
            var startManager = UnityEngine.Object.FindObjectOfType<GameStartManager>();
            if (startManager != null)
                startManager.LastPlayerCount = -1;
            BAUPlugin.Logger.Log($"Lobby size changed from {before} to {value}", "MaxPlayers");
            CommandResultText($"<color=#0dff00>Lobby size changed from {before} to {value} players</color> ({players}/{value}).{extra}");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "MaxPlayers");
            CommandErrorText("Could not change the lobby size: " + ex.Message);
        }
    }
}

/// <summary>/leaderboard [send|clear]: stats of the players in this lobby since you joined it (or since the last clear).</summary>
[RegisterCommand]
internal sealed class LeaderboardCommand : BaseCommand
{
    internal override string Name => "leaderboard";
    internal override string[] ShortNames => ["lb"];
    internal override string Description => "Show this lobby's stats (send posts them in the chat, clear starts them over)";

    public LeaderboardCommand()
    {
        Arguments = [new StringArgument(this, "{send|clear}") { ArgSuggestions = () => ["send", "clear"] }];
    }

    internal override bool CanRunCommand(out string reason)
    {
        if (GameState.IsFreePlay || GameState.IsLocalGame || !GameState.IsInGame)
        {
            reason = "Only in online lobbies";
            return false;
        }
        return base.CanRunCommand(out reason);
    }

    internal override void Run()
    {
        string option = ChatCommandsPatch.ArgumentText().Trim();
        bool send = option.Equals("send", StringComparison.OrdinalIgnoreCase);
        bool clear = option.Equals("clear", StringComparison.OrdinalIgnoreCase);
        if (option.Length > 0 && !send && !clear)
        {
            CommandErrorText($"Unknown option \"{Utils.RemoveHtmlText(option)}\". Use {ChatCommandsPatch.CommandPrefix}leaderboard, {ChatCommandsPatch.CommandPrefix}leaderboard send or {ChatCommandsPatch.CommandPrefix}leaderboard clear.");
            return;
        }

        // Start over: every player's stats go back to zero and the game count to 0 (only on your screen)
        if (clear)
        {
            SessionStats.ClearLeaderboard();
            CommandResultText("<color=#0dff00>Leaderboard cleared.</color> <color=#a6a6a6>Everyone starts again from zero; games from now on count.</color>");
            return;
        }

        // Everyone in the lobby right now, with their current name and colour
        var keys = new List<string>();
        foreach (var pc in BAUPlugin.AllPlayerControls)
        {
            if (pc == null || pc.Data == null || pc.isDummy)
                continue;
            string key = SessionStats.KeyOf(pc.Data);
            SessionStats.Ledger.Touch(key, SessionStats.NameOf(pc.Data), SessionStats.ColorOf(pc.Data));
            keys.Add(key);
        }
        var ranked = SessionStats.Ledger.Ranked(keys);
        int games = SessionStats.Ledger.GamesRecorded;

        if (send)
        {
            if (!ChatCommandHelp.CanSend(out string reason))
            {
                CommandErrorText(reason + ".");
                return;
            }
            var lines = new List<string> { $"Lobby leaderboard - {ChatCommandHelp.Plural(games, "game")} played this session" };
            for (int i = 0; i < ranked.Count; i++)
                lines.Add(SessionLedger.PlainLine(i + 1, ranked[i], SessionStats.ColorName(ranked[i].ColorId)));
            int count = HostChat.Send(lines);
            CommandResultText($"<color=#0dff00>Sending the leaderboard to the chat</color> <color=#a6a6a6>({ChatCommandHelp.Plural(count, "message")}, about {HostChat.SecondsLeft}s).</color>");
            return;
        }

        var sb = new StringBuilder();
        sb.Append($"<b><size=125%><color=#4f92ff>Lobby Leaderboard</color></size></b>  <color=#a6a6a6>{ChatCommandHelp.Plural(games, "game")} this session</color>");
        if (games == 0)
            sb.Append("\n<size=80%><color=#a6a6a6>No game has finished in this lobby yet.</color></size>");
        for (int i = 0; i < ranked.Count; i++)
        {
            var p = ranked[i];
            string hex = p.ColorId >= 0 && p.ColorId < Palette.PlayerColors.Length ? Utils.Color32ToHex(Palette.PlayerColors[p.ColorId]) : "#ffffff";
            sb.Append($"\n<b>#{i + 1}</b> <color={hex}>{p.Name}</color>  <color=#0dff00>{p.Wins}W</color> <color=#ff5555>{p.Losses}L</color>" +
                      (p.Games > 0 ? $" <color=#a6a6a6>({p.WinRate}%)</color>" : "") +
                      $"\n<size=70%>   Kills {p.Kills} | Tasks {p.TasksCompleted} | Impostor {p.TimesImpostor}x | Crewmate {p.TimesCrewmate}x | " +
                      $"Meetings {p.MeetingsCalled} | Reports {p.BodiesReported} | Killed {p.TimesKilled}x | Ejected {p.TimesEjected}x | Survived {p.Survived}</size>");
        }
        sb.Append($"\n<size=70%><color=#a6a6a6>{ChatCommandsPatch.CommandPrefix}leaderboard send posts it in the chat for everyone.</color></size>");
        CommandResultText(sb.ToString());
    }
}

/// <summary>/sendsummary: sends a summary of the last finished game to the lobby chat from your account (anyone can use it).</summary>
[RegisterCommand]
internal sealed class SendSummaryCommand : BaseCommand
{
    internal override string Name => "sendsummary";
    internal override string Description => "Send a summary of the last finished game to the chat";

    internal override bool CanRunCommand(out string reason) => ChatCommandHelp.CanSend(out reason);

    internal override void Run()
    {
        var game = SessionStats.LastGame;
        if (game == null)
        {
            CommandErrorText("No game has finished yet, so there is nothing to summarize. Play a game to the end first.");
            return;
        }
        int count = HostChat.Send(game.ToChatLines());
        CommandResultText($"<color=#0dff00>Sending the summary of the last finished game to the chat</color> " +
            $"<color=#a6a6a6>({ChatCommandHelp.Plural(count, "message")}, about {HostChat.SecondsLeft}s).</color>");
    }
}
