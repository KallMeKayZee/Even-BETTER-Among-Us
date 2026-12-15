using BetterAmongUs.Attributes;
using BetterAmongUs.Commands.Arguments;
using BetterAmongUs.Data;
using BetterAmongUs.Data.Json;
using BetterAmongUs.Generated;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.AntiCheat;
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
/// by the anti-cheat in earlier games) and the players flagged in this game, plus the community cheater list
/// at ncau.net, matched by friend code. A cheat that has not done anything detectable yet can not be seen,
/// so a clean scan is not a guarantee.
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
    private sealed class Finding(PlayerControl player, string title, string color, string reason, bool idConfirmed, string detail = "", bool? removable = null)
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

        /// <summary>A second, smaller line under the finding.</summary>
        internal string Detail { get; } = detail;

        /// <summary>Whether /scan kick and /scan ban remove this player.</summary>
        internal bool Removable { get; } = removable ?? idConfirmed;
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

        // The community list at ncau.net is checked in the background; the result is posted when it is in
        var codes = players.Select(player => player.Data.FriendCode ?? string.Empty).Where(code => code.Length > 0).ToList();
        if (NcauList.NeedsDownload())
            CommandResultText("<color=#c1c1c1>Scanning... downloading the NCAU cheater list from ncau.net first (about 15 seconds, then it is saved for 6 hours).</color>");
        NcauList.Check(codes, (hits, note) => Report(players, findings, hits, note, mode));
    }

    private static void Report(List<PlayerControl> scanned, List<Finding> local, Dictionary<string, NcauList.Entry> ncau, string note, string mode)
    {
        if (!GameState.IsInGame)
            return;

        // Players who left while the list was checked are dropped
        var players = scanned.Where(player => player != null && player.Data != null).ToList();
        var findings = local.Where(finding => finding.Player != null && finding.Player.Data != null).ToList();
        foreach (var player in players)
        {
            if (ncau.TryGetValue(player.Data.FriendCode ?? string.Empty, out var entry))
                findings.Add(NcauFinding(player, entry));
        }

        var sb = new StringBuilder();
        sb.Append($"<b>Lobby scan</b> - {players.Count} other player{(players.Count == 1 ? "" : "s")} checked\n");

        var flagged = findings.Select(finding => finding.Player).Distinct().Count();
        if (findings.Count == 0)
        {
            sb.Append("<color=#0dff00>No known cheaters found.</color>\n");
        }
        else
        {
            sb.Append($"<color=#fc0000><b>{flagged} flagged</b></color>\n");
            foreach (var finding in findings.OrderBy(finding => finding.Player.PlayerId))
            {
                sb.Append($"<color={GetPlayerHex(finding.Player)}>{finding.Player.Data.PlayerName}</color> - <color={finding.Color}>{finding.Title}</color>");
                if (!string.IsNullOrEmpty(finding.Reason))
                    sb.Append($" ({finding.Reason})");
                if (!finding.IdConfirmed)
                    sb.Append(" <color=#c1c1c1>[same name only]</color>");
                sb.Append('\n');
                if (!string.IsNullOrEmpty(finding.Detail))
                    sb.Append($"<size=80%>{finding.Detail}</size>\n");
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
        else if (findings.Any(finding => finding.Removable))
        {
            sb.Append(GameState.IsHost
                ? "<color=#c1c1c1>Use /scan kick (or /scan ban) to remove the flagged players.</color>\n"
                : "<color=#c1c1c1>Only the host can remove players.</color>\n");
        }

        sb.Append($"<color=#c1c1c1>{note}</color>\n");
        sb.Append("<color=#c1c1c1>This checks your saved cheater lists, what the anti-cheat caught in this game and the NCAU community list. A cheat that has not done anything detectable yet can not be seen.</color>");

        CommandResultText(sb.ToString());
    }

    /// <summary>A player whose friend code is on the NCAU list, with what the site says about them now.</summary>
    private static Finding NcauFinding(PlayerControl player, NcauList.Entry entry)
    {
        string cheats = string.IsNullOrEmpty(entry.Cheats) ? "" : entry.Cheats;
        var detail = new StringBuilder();
        detail.Append($"<color=#ffb3b3>Last seen cheating: {entry.LastSeen()}</color>");
        if (!string.IsNullOrEmpty(entry.Names))
            detail.Append($"\n<color=#c1c1c1>Also known as: {entry.Names}</color>");
        if (entry.Alt)
            detail.Append("\n<color=#c1c1c1>Listed as an alt account</color>");
        detail.Append($"\n<color=#7fb8ff>{entry.Link.Replace("https://", "")}</color>");

        return entry.Reformed
            ? new Finding(player, "On the NCAU list, marked as stopped cheating", "#ffc400", cheats, true, detail.ToString(), removable: false)
            : new Finding(player, "NCAU listed cheater", "#ff3b3b", cheats, true, detail.ToString(), removable: true);
    }

    private static void AppendRemoval(StringBuilder sb, List<Finding> findings, bool ban)
    {
        if (!GameState.IsHost)
        {
            sb.Append("<color=#f50000>Only the host can kick or ban players.</color>\n");
            return;
        }

        var targets = findings
            .Where(finding => finding.Removable && !finding.Player.IsHost())
            .GroupBy(finding => finding.Player.PlayerId)
            .Select(group => group.First())
            .ToList();

        int skipped = findings.Select(finding => finding.Player.PlayerId).Distinct().Count() - targets.Count;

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
            sb.Append($"<color=#c1c1c1>{skipped} skipped (same name only, marked as stopped cheating, or the host).</color>\n");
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
