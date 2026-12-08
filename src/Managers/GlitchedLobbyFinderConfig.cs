using BetterAmongUs.Data.Config;

namespace BetterAmongUs.Managers;

/// <summary>
/// Settings for the "Find GL" button, stored in the BepInEx config file
/// (BepInEx\config\&lt;plugin guid&gt;.cfg, section GlitchedLobbyFinder).
/// </summary>
internal static class GlitchedLobbyFinderConfig
{
    private const string Section = "GlitchedLobbyFinder";

    private static readonly BAUConfigEntry<string> _endings = new(Section, "Endings", "",
        "Glitched 4 letter code endings, separated by spaces or commas (for example: AAFG QQQG). Leave empty to use the list that is built into Even BETTER Among Us.");

    private static readonly BAUConfigEntry<float> _delaySeconds = new(Section, "DelaySeconds", 8f,
        "Seconds to wait between two attempts. Never goes below 3 so the matchmaker is not hammered.");

    private static readonly BAUConfigEntry<float> _minGameSeconds = new(Section, "MinGameSeconds", 30f,
        "How long the solo game has to run before it counts (the game only grants XP after 30 seconds).");

    private static readonly BAUConfigEntry<float> _marginSeconds = new(Section, "MarginSeconds", 8f,
        "Extra seconds added on top of MinGameSeconds. Covers the intro cutscene.");

    private static readonly BAUConfigEntry<int> _maxAttempts = new(Section, "MaxAttempts", 20,
        "Stop after this many attempts.");

    private static readonly BAUConfigEntry<float> _signInRefreshSeconds = new(Section, "SignInRefreshSeconds", 240f,
        "The game's sign-in goes stale after a few minutes. When the last official-region lobby is older than this, a fresh one is created and left before the next AUGL attempt.");

    private static readonly BAUConfigEntry<string> _officialRegion = new(Section, "OfficialRegion", "North America",
        "Official region used to refresh the sign-in (North America, Europe or Asia).");

    private static readonly BAUConfigEntry<bool> _dryRun = new(Section, "DryRun", false,
        "Practice run: does the whole loop (lobby, solo game, XP check) on the official region instead of AUGL Codes and ignores the code ending. Use it to check that the automation works while AUGL has no glitched codes. It plays real solo games on your account.");

    private static readonly BAUConfigEntry<bool> _dryRunPretendGlitched = new(Section, "DryRunPretendGlitched", false,
        "Only used together with DryRun: treats the first lobby as glitched, so you can see the 'found' message and the return to the lobby without waiting for a real one.");

    private static string _cachedRaw = "\u0001";
    private static HashSet<string>? _cachedSet;

    internal static float DelaySeconds => Math.Max(3f, _delaySeconds.Value);
    internal static float MinGameSeconds => Math.Max(30f, _minGameSeconds.Value);
    internal static float MarginSeconds => Math.Max(0f, _marginSeconds.Value);
    internal static int MaxAttempts => Math.Clamp(_maxAttempts.Value, 1, 500);
    internal static float SignInRefreshSeconds => Math.Max(30f, _signInRefreshSeconds.Value);
    internal static string OfficialRegion => _officialRegion.Value;
    internal static bool DryRun => _dryRun.Value;
    internal static bool DryRunPretendGlitched => _dryRun.Value && _dryRunPretendGlitched.Value;

    /// <summary>
    /// The endings typed into the config file, or null when the built-in list should be used.
    /// </summary>
    internal static HashSet<string>? GetCustomEndings()
    {
        string raw = _endings.Value ?? "";
        if (raw == _cachedRaw)
            return _cachedSet;

        _cachedRaw = raw;
        _cachedSet = null;

        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var set = new HashSet<string>();
        foreach (var part in raw.Split(new[] { ' ', ',', ';', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string ending = part.Trim().ToUpperInvariant();
            if (ending.Length == 4 && ending.All(c => c >= 'A' && c <= 'Z'))
                set.Add(ending);
        }

        if (set.Count > 0)
            _cachedSet = set;

        return _cachedSet;
    }
}
