using BetterAmongUs.Data.Config;

namespace BetterAmongUs.Managers;

/// <summary>
/// Settings for the "Find GL" button, stored in the BepInEx config file
/// (BepInEx\config\&lt;plugin guid&gt;.cfg, section GlitchedLobbyFinder).
/// </summary>
internal static class GlitchedLobbyFinderConfig
{
    private const string Section = "GlitchedLobbyFinder";

    private static readonly BAUConfigEntry<string> _region = new(Section, "Region", "North America",
        "Region the lobbies are made on (North America, Europe or Asia).");

    private static readonly BAUConfigEntry<float> _gameSeconds = new(Section, "GameSeconds", 35f,
        "How long each solo game runs before it is ended, counted from when the game starts. The game only grants XP to games longer than 30 seconds, so this never goes below 31.");

    private static readonly BAUConfigEntry<float> _delaySeconds = new(Section, "DelaySeconds", 8f,
        "Seconds to wait between two attempts. Never goes below 3 so the matchmaker is not hammered.");

    private static readonly BAUConfigEntry<int> _maxAttempts = new(Section, "MaxAttempts", 20,
        "Stop after this many attempts.");

    private static readonly BAUConfigEntry<bool> _pretendGlitched = new(Section, "PretendGlitched", false,
        "Testing only: treats the first lobby as glitched, to see the 'found' message and the return to the lobby. Leave it off for a real search.");

    internal static string Region => _region.Value;
    internal static float GameSeconds => Math.Max(31f, _gameSeconds.Value);
    internal static float DelaySeconds => Math.Max(3f, _delaySeconds.Value);
    internal static int MaxAttempts => Math.Clamp(_maxAttempts.Value, 1, 500);
    internal static bool PretendGlitched => _pretendGlitched.Value;
}
