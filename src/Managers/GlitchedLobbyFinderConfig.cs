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

    private static readonly BAUConfigEntry<float> _secondsBetweenAttempts = new(Section, "SecondsBetweenAttempts", 2f,
        "Seconds to wait after one attempt is fully finished (back on the main menu) before the next lobby is made. Never below 2.");

    private static readonly BAUConfigEntry<bool> _extendFoundLobby = new(Section, "ExtendFoundLobby", true,
        "When the server offers the host more time for a lobby that Find GL found, accept it automatically (the same as pressing the game's own extend button).");

    private static readonly BAUConfigEntry<bool> _pretendGlitched = new(Section, "PretendGlitched", false,
        "Testing only: treats the first lobby as glitched, to see the 'found' message and the return to the lobby. Leave it off for a real search.");

    private static readonly BAUConfigEntry<bool> _simulateForTesting = new(Section, "SimulateForTesting", false,
        "Testing only: runs the search loop without making lobbies or playing games (no XP), to check the attempt counter, the waits and the found message. Attempts 4 and 5 pretend to fail.");

    private static readonly BAUConfigEntry<int> _simulateFoundAtAttempt = new(Section, "SimulateFoundAtAttempt", 25,
        "Testing only, with SimulateForTesting: the attempt that pretends to find a glitched lobby.");

    internal static bool SimulateForTesting => _simulateForTesting.Value;
    internal static int SimulateFoundAtAttempt => Math.Max(1, _simulateFoundAtAttempt.Value);
    internal static string Region => _region.Value;
    internal static float GameSeconds => Math.Max(31f, _gameSeconds.Value);
    internal static float SecondsBetweenAttempts => Math.Max(2f, _secondsBetweenAttempts.Value);
    internal static bool ExtendFoundLobby => _extendFoundLobby.Value;
    internal static bool PretendGlitched => _pretendGlitched.Value;
}
