using BetterAmongUs.Attributes;
using BetterAmongUs.Commands.Arguments;
using BetterAmongUs.Data;
using BetterAmongUs.Data.Json;
using BetterAmongUs.Generated;
using BetterAmongUs.Modules;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Structs;
using BetterAmongUs.Utilities;
using System.Text;

namespace BetterAmongUs.Commands;

/// <summary>
/// Scans the lobby for known cheaters and, for the host, removes them.
/// </summary>
/// <remarks>
/// It uses what the anti-cheat already knows: the saved cheater lists (cheat menu users and players flagged
/// by the anti-cheat in earlier games) and the players flagged in this game. A cheat that has not done
/// anything detectable yet can not be seen, so a clean scan is not a guarantee.
/// </remarks>
[RegisterCommand]
internal sealed class ScanCommand : BaseCommand
{
    internal override string Name => "scan";
    internal override string Description => "Scan the lobby for known cheaters";

    internal override bool CanRunCommand(out string reason)
    {
        if (!GameState.IsInGame)
        {
            reason = "Must be in a game";
            return false;
        }

        return base.CanRunCommand(out reason);
    }

    public ScanCommand()
    {
        _modeArgument = new StringArgument(this, "{kick|ban}")
        {
            ArgSuggestions = () => ["kick", "ban"]
        };
        Arguments = [_modeArgument];
    }

    private readonly StringArgument _modeArgument;

    /// <summary>A player that matched one of the cheater lists.</summary>
    private sealed class Finding(PlayerControl player, string title, string color, string reason, bool idConfirmed)
    {
        internal PlayerControl Player { get; } = player;
        internal string Title { get; } = title;
        internal string Color { get; } = color;
        internal string Reason { get; } = reason;

        /// <summary>
        /// True when the friend code or the hashed PUID matched. A match on the name alone could be someone
        /// who simply picked the same name, so those are shown but never removed.
        /// </summary>
        internal bool IdConfirmed { get; } = idConfirmed;
    }

    internal override void Run()
    {
        string mode = (_modeArgument.Arg ?? string.Empty).Trim().ToLowerInvariant();
        if (mode != "" && mode != "kick" && mode != "ban")
        {
            CommandErrorText("Unknown option. Use /scan, /scan kick or /scan ban");
            return;
        }

        var file = BetterDataManager.Files.BetterDataFile;
        if (file == null)
        {
            CommandErrorText("The cheater lists are not loaded yet");
            return;
        }

        var players = BAUPlugin.AllPlayerControls
            .Where(player => player != null && player.Data != null && !player.isDummy && !player.IsLocalPlayer())
            .ToList();

        var findings = new List<Finding>();
        foreach (var player in players)
        {
            var finding = Evaluate(player, file);
            if (finding != null)
                findings.Add(finding);
        }

        var sb = new StringBuilder();
        sb.Append($"<b>Lobby scan</b> - {players.Count} other player{(players.Count == 1 ? "" : "s")} checked\n");

        if (findings.Count == 0)
        {
            sb.Append("<color=#0dff00>No known cheaters found.</color>\n");
        }
        else
        {
            sb.Append($"<color=#fc0000><b>{findings.Count} flagged</b></color>\n");
            foreach (var finding in findings)
            {
                sb.Append($"<color={GetPlayerHex(finding.Player)}>{finding.Player.Data.PlayerName}</color> - <color={finding.Color}>{finding.Title}</color>");
                if (!string.IsNullOrEmpty(finding.Reason))
                    sb.Append($" ({finding.Reason})");
                if (!finding.IdConfirmed)
                    sb.Append(" <color=#c1c1c1>[same name only]</color>");
                sb.Append('\n');
            }
        }

        var betterUsers = players.Where(IsBetterUser).ToList();
        if (betterUsers.Count > 0)
        {
            sb.Append("<color=#0dff00>Better Among Us users:</color> " + string.Join(", ", betterUsers.Select(player => player.Data.PlayerName)) + "\n");
        }

        if (mode != "")
        {
            AppendRemoval(sb, findings, ban: mode == "ban");
        }
        else if (findings.Any(finding => finding.IdConfirmed))
        {
            sb.Append(GameState.IsHost
                ? "<color=#c1c1c1>Use /scan kick (or /scan ban) to remove the flagged players.</color>\n"
                : "<color=#c1c1c1>Only the host can remove players.</color>\n");
        }

        sb.Append("<color=#c1c1c1>This checks your saved cheater lists and what the anti-cheat caught in this game. A cheat that has not done anything detectable yet can not be seen.</color>");

        CommandResultText(sb.ToString());
    }

    private static void AppendRemoval(StringBuilder sb, List<Finding> findings, bool ban)
    {
        if (!GameState.IsHost)
        {
            sb.Append("<color=#f50000>Only the host can kick or ban players.</color>\n");
            return;
        }

        var targets = findings
            .Where(finding => finding.IdConfirmed && !finding.Player.IsHost())
            .ToList();

        int skipped = findings.Count - targets.Count;

        if (targets.Count == 0)
        {
            sb.Append("Nobody to remove.\n");
        }
        else
        {
            foreach (var target in targets)
            {
                target.Player.Kick(ban: ban);
            }

            sb.Append($"<color=#ffc400>{(ban ? "Banning" : "Kicking")} {targets.Count} player{(targets.Count == 1 ? "" : "s")}:</color> " +
                string.Join(", ", targets.Select(target => target.Player.Data.PlayerName)) + "\n");
        }

        if (skipped > 0)
        {
            sb.Append($"<color=#c1c1c1>{skipped} skipped (same name only, or the host).</color>\n");
        }
    }

    /// <summary>
    /// Looks the player up in the saved cheater lists. A match on friend code or hashed PUID is preferred
    /// over a match on the name.
    /// </summary>
    private static Finding? Evaluate(PlayerControl player, BetterDataFile file)
    {
        var data = player.Data;
        string hashPuid = data.GetHashPuid();
        string friendCode = data.FriendCode ?? string.Empty;
        string name = data.PlayerName ?? string.Empty;

        Finding? nameOnly = null;

        foreach (var (title, color, list) in GetCategories(file))
        {
            foreach (var info in list)
            {
                bool idMatch = (!string.IsNullOrEmpty(hashPuid) && info.HashPuid == hashPuid)
                    || (!string.IsNullOrEmpty(friendCode) && info.FriendCode == friendCode);

                if (idMatch)
                    return new Finding(player, title, color, info.Reason, true);

                if (nameOnly == null && !string.IsNullOrEmpty(name) && info.PlayerName == name)
                    nameOnly = new Finding(player, title, color, info.Reason, false);
            }
        }

        return nameOnly;
    }

    private static (string title, string color, HashSet<UserInfo> list)[] GetCategories(BetterDataFile file) =>
    [
        (TranslationStrings.Player_SickoUser.LocalizedString, Colors.SickoHexColor, file.SickoData),
        (TranslationStrings.Player_AUMUser.LocalizedString, Colors.AUMHexColor, file.AUMData),
        (TranslationStrings.Player_KNUser.LocalizedString, Colors.KNHexColor, file.KNData),
        (TranslationStrings.Player_MMCUser.LocalizedString, Colors.MMCHexColor, file.MMCData),
        (TranslationStrings.Player_FlaggedPlayer.LocalizedString, Colors.CheaterHexColor, file.CheatData),
    ];

    private static bool IsBetterUser(PlayerControl player)
    {
        var extended = player.ExtendedData();
        return extended != null && extended.IsBetterUser;
    }

    private static string GetPlayerHex(PlayerControl player) =>
        Utils.Color32ToHex(Palette.PlayerColors[player.CurrentOutfit.ColorId]);
}
