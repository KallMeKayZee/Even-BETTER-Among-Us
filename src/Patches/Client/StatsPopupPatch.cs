using AmongUs.Data;
using AmongUs.GameOptions;
using HarmonyLib;
using System.Text;
using TMPro;

namespace BetterAmongUs.Patches.Client;

/// <summary>
/// A clearer Stats screen (My Account, Stats). The game's own numbers and names are used, grouped into sections
/// with headings and two columns, sized so everything fits in the window without scrolling or overlapping.
/// The Roles page is a table: each role with its wins and its own stats.
/// </summary>
[HarmonyPatch]
internal static class StatsPopupPatch
{
    private const string Heading = "#ffd23f";
    private const string Label = "#d0d0d0";
    private const string Value = "#ffffff";
    private const string Gap = "<line-height=45%>\n</line-height>\n";

    private static float? _originalFontSize;

    // Sections of the Game page, in order. A label here is only used when the game has no name for the stat;
    // "strip" is removed from the game's name inside that section (Hide n Seek, for example).
    private static readonly (string Title, string Strip, (StatID Id, string Label)[] Stats)[] GameSections =
    [
        ("Games", "", [(StatID.GamesStarted, "Games Started"), (StatID.GamesFinished, "Games Finished"), (StatID.GamesAsCrewmate, "Times Crewmate"),
                       (StatID.GamesAsImpostor, "Times Impostor"), (StatID.CrewmateStreak, "Crewmate Streak")]),
        ("Crewmate", "", [(StatID.TasksCompleted, "Tasks Completed"), (StatID.AllTasksCompleted, "All Tasks Completed"), (StatID.SabotagesFixed, "Sabotages Fixed"),
                          (StatID.BodiesReported, "Bodies Reported"), (StatID.EmergenciesCalled, "Emergencies Called")]),
        ("Kills and Deaths", "", [(StatID.ImpostorKills, "Impostor Kills"), (StatID.TimesMurdered, "Times Murdered"), (StatID.TimesEjected, "Times Ejected")]),
        ("Wins", "", [(StatID.GameResult_CrewmatesByTask_Wins, "Crewmate Task Wins"), (StatID.GameResult_CrewmatesByVote_Wins, "Crewmate Vote Wins"),
                      (StatID.GameResult_ImpostorsByKill_Wins, "Impostor Kill Wins"), (StatID.GameResult_ImpostorsByVote_Wins, "Impostor Vote Wins"),
                      (StatID.GameResult_ImpostorsBySabotage_Wins, "Impostor Sabotage Wins")]),
        ("Wins by Map", "", [(StatID.Map_Skeld_Wins, "The Skeld"), (StatID.Map_MiraHQ_Wins, "Mira HQ"), (StatID.Map_Polus_Wins, "Polus"),
                             (StatID.Map_Airship_Wins, "The Airship"), (StatID.Map_Fungle_Wins, "The Fungle")]),
        ("Hide n Seek", "Hide n Seek", [(StatID.HideAndSeek_GamesCrewmateSurvived, "Games Survived"), (StatID.HideAndSeek_TimesVented, "Vents Used"),
                                        (StatID.HideAndSeek_ImpostorKills, "Impostor Kills"), (StatID.GameResult_HideAndSeek_CrewmatesByTimer_Wins, "Crewmate Wins"),
                                        (StatID.GameResult_HideAndSeek_ImpostorsByKills_Wins, "Impostor Wins"),
                                        (StatID.HideAndSeek_FastestCrewmateWin, "Fastest Crewmate Win"), (StatID.HideAndSeek_FastestImpostorWin, "Fastest Impostor Win")]),
        ("Fun", "", [(StatID.TimesPettedPet, "Pet Actions")]),
    ];

    private static readonly string[] CrewRoles = ["Crewmate", "Engineer", "Scientist", "Noisemaker", "Tracker", "Detective", "Judge", "GuardianAngel", "SpiritGuide"];
    private static readonly string[] ImpostorRoles = ["Impostor", "Shapeshifter", "Phantom", "Viper"];

    [HarmonyPatch(typeof(StatsPopup), nameof(StatsPopup.DisplayGameStats))]
    [HarmonyPostfix]
    private static void StatsPopup_DisplayGameStats_Postfix(StatsPopup __instance)
    {
        try
        {
            var names = new Dictionary<StatID, StringNames>();
            if (StatsPopup.BaseStatsToShow != null)
                foreach (var kv in StatsPopup.BaseStatsToShow)
                    names[kv.Key] = kv.Value;

            var used = new HashSet<StatID>();
            var sb = new StringBuilder();
            foreach (var (title, strip, stats) in GameSections)
            {
                var cells = new List<(string Label, string Value)>();
                foreach (var (id, fallback) in stats)
                {
                    used.Add(id);
                    string label = names.TryGetValue(id, out var sn) ? CleanLabel(sn) : fallback;
                    if (strip.Length > 0)
                        label = StripWords(label, strip);
                    cells.Add((label, ValueOf(id)));
                }
                AppendSection(sb, title, cells);
            }

            // Anything the game lists that isn't in a section above
            var other = names.Where(kv => !used.Contains(kv.Key)).Select(kv => (CleanLabel(kv.Value), ValueOf(kv.Key))).ToList();
            AppendSection(sb, "Other", other);

            Apply(__instance.StatsText, sb.ToString().TrimEnd('\n'));
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "StatsPopup");
        }
    }

    [HarmonyPatch(typeof(StatsPopup), nameof(StatsPopup.DisplayRoleStats))]
    [HarmonyPostfix]
    private static void StatsPopup_DisplayRoleStats_Postfix(StatsPopup __instance)
    {
        try
        {
            // The game's role stats, per role
            var perRole = new Dictionary<string, List<(string Label, string Value)>>();
            if (StatsPopup.RoleSpecificStatsToShow != null)
            {
                foreach (var kv in StatsPopup.RoleSpecificStatsToShow)
                {
                    string key = Enum.GetName(typeof(StatID), kv.Key) ?? "";
                    string role = key.StartsWith("Role_") ? key.Split('_')[1] : "Other";
                    if (!perRole.TryGetValue(role, out var list))
                        perRole[role] = list = [];
                    list.Add((StripWords(CleanLabel(kv.Value), RoleName(role)), ValueOf(kv.Key)));
                }
            }

            var sb = new StringBuilder();
            AppendRoleTable(sb, "Crewmate Roles", CrewRoles, perRole);
            sb.Append(Gap);
            AppendRoleTable(sb, "Impostor Roles", ImpostorRoles, perRole);

            var leftover = perRole.Where(kv => !CrewRoles.Contains(kv.Key) && !ImpostorRoles.Contains(kv.Key)).SelectMany(kv => kv.Value).ToList();
            AppendSection(sb, "Other", leftover);

            Apply(__instance.StatsText, sb.ToString().TrimEnd('\n'));
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "StatsPopup");
        }
    }

    // ROLE | WINS | the role's own stats (one per line)
    private static void AppendRoleTable(StringBuilder sb, string title, string[] roles, Dictionary<string, List<(string Label, string Value)>> perRole)
    {
        sb.Append($"<b><color={Heading}>{title.ToUpperInvariant()}</color></b><pos=34%><b><color={Heading}>WINS</color></b><pos=50%><b><color={Heading}>ROLE STATS</color></b>\n");
        foreach (var role in roles)
        {
            string wins = Enum.TryParse<StatID>($"Role_{role}_Wins", out var winId) ? ValueOf(winId) : "-";
            sb.Append($"<color={Value}>{RoleName(role)}</color><pos=34%><color={Value}><b>{wins}</b></color>");
            if (perRole.TryGetValue(role, out var stats) && stats.Count > 0)
            {
                for (int i = 0; i < stats.Count; i++)
                {
                    if (i > 0)
                        sb.Append('\n');
                    sb.Append($"<pos=50%><color={Label}>{stats[i].Label}</color> <color={Value}><b>{stats[i].Value}</b></color>");
                }
            }
            sb.Append('\n');
        }
    }

    // A heading, then the stats in two columns: name and number, name and number
    private static void AppendSection(StringBuilder sb, string title, List<(string Label, string Value)> cells)
    {
        if (cells.Count == 0)
            return;
        if (sb.Length > 0)
            sb.Append(Gap);
        sb.Append($"<b><color={Heading}>{title.ToUpperInvariant()}</color></b>\n");
        for (int i = 0; i < cells.Count; i += 2)
        {
            sb.Append(Cell(cells[i], 0f, 36f));
            if (i + 1 < cells.Count)
                sb.Append(Cell(cells[i + 1], 50f, 86f));
            sb.Append('\n');
        }
    }

    private static string Cell((string Label, string Value) e, float labelPos, float valuePos) =>
        $"<pos={labelPos:0}%><color={Label}>{e.Label}</color><pos={valuePos:0}%><color={Value}><b>{e.Value}</b></color>";

    private static void Apply(TextMeshPro text, string content)
    {
        if (text == null)
            return;
        if (_originalFontSize == null || _originalFontSize <= 0f)
            _originalFontSize = text.fontSize;

        text.richText = true;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        // Shrinks only as much as needed so every line fits inside the window (no clipping, no scrolling)
        text.enableAutoSizing = true;
        text.fontSizeMax = _originalFontSize.Value;
        text.fontSizeMin = _originalFontSize.Value * 0.4f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.text = content;
        text.ForceMeshUpdate();
    }

    private static string ValueOf(StatID id)
    {
        try
        {
            string name = Enum.GetName(typeof(StatID), id) ?? "";
            if (name.Contains("Fastest"))
                return DataManager.Player.Stats.GetStatAsMinTimeString(id);
            return DataManager.Player.Stats.GetStat(id).ToString("N0");
        }
        catch
        {
            return "-";
        }
    }

    // The game's name for a stat, without the tabs, colon or "{0}" some of them carry
    private static string CleanLabel(StringNames name)
    {
        string text;
        try
        {
            text = TranslationController.Instance.GetString(name);
        }
        catch
        {
            text = name.ToString();
        }
        text = text.Replace("{0}", "").Replace("\n", " ").Replace("\t", " ").Trim();
        while (text.EndsWith(":"))
            text = text[..^1].TrimEnd();
        return text.Length > 0 ? text : name.ToString();
    }

    // "Hide n Seek Impostor Kills" under the Hide n Seek heading reads as "Impostor Kills"
    private static string StripWords(string label, string words)
    {
        if (string.IsNullOrEmpty(words))
            return label;
        string result = label;
        int at = result.IndexOf(words, StringComparison.OrdinalIgnoreCase);
        if (at >= 0)
            result = (result[..at] + result[(at + words.Length)..]).Replace("  ", " ").Trim();
        if (result.EndsWith(" in", StringComparison.OrdinalIgnoreCase))
            result = result[..^3].TrimEnd();
        return result.Length > 0 ? result : label;
    }

    private static string RoleName(string key)
    {
        if (Enum.TryParse<RoleTypes>(key, out var role))
        {
            string name = BetterAmongUs.Modules.Logic.ChatText.StripTags(BetterAmongUs.Utilities.RoleUtils.GetRoleName(role));
            if (name.Length > 0 && name != "???")
                return name;
        }
        return key == "GuardianAngel" ? "Guardian Angel" : key == "SpiritGuide" ? "Influencer" : key;
    }
}
