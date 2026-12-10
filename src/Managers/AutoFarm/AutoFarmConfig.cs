using BetterAmongUs.Data.Config;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// Settings of the Auto Farm, stored in the BepInEx config file
/// (BepInEx\config\&lt;plugin guid&gt;.cfg, section AutoFarm). Everything here can also be changed in the
/// Auto Farm menu, and the learned values are written back after every match.
/// </summary>
internal static class AutoFarmConfig
{
    private const string Section = "AutoFarm";

    // ---- Server ----
    private static readonly BAUConfigEntry<bool> _useCustomServer = new(Section, "UseCustomServer", true,
        "Create the farm lobbies on the server below instead of the region's own server. Only used while the Auto Farm runs.");
    private static readonly BAUConfigEntry<string> _serverIp = new(Section, "ServerIp", "156.59.199.226",
        "IP address of the server the farm lobbies are created on.");
    private static readonly BAUConfigEntry<int> _serverPort = new(Section, "ServerPort", 22223,
        "Port of that server.");
    private static readonly BAUConfigEntry<bool> _forceDtls = new(Section, "ForceDtls", false,
        "Connect to that server with DTLS (encryption). Leave it off unless the server needs it.");
    private static readonly BAUConfigEntry<string> _region = new(Section, "Region", "North America",
        "Region selected while the Auto Farm creates lobbies (North America, Europe or Asia). Your own region comes back when it stops.");

    // ---- Platform spoof ----
    private static readonly BAUConfigEntry<bool> _spoofPlatform = new(Section, "SpoofPlatform", false,
        "Tell the server you play on another platform. The game sends its platform when it connects, so a change applies to the next lobby.");
    private static readonly BAUConfigEntry<string> _spoofPlatformTo = new(Section, "SpoofPlatformTo", "Playstation",
        "Platform to send: StandaloneEpicPC, StandaloneSteamPC, StandaloneMac, StandaloneWin10, StandaloneItch, IPhone, Android, Switch, Xbox or Playstation.");
    private static readonly BAUConfigEntry<bool> _spoofOutsideFarm = new(Section, "SpoofOutsideFarm", false,
        "Also send the spoofed platform when you create or join lobbies yourself. Off: only the Auto Farm's lobbies use it.");
    private static readonly BAUConfigEntry<bool> _randomConsoleId = new(Section, "RandomConsoleId", false,
        "Off: send console ID 0 (what SickoMenu sends). On: send the saved random PSN or Xbox ID below.");
    private static readonly BAUConfigEntry<ulong> _psnId = new(Section, "PsnId", 0UL, "Random PSN ID sent for PlayStation when RandomConsoleId is on.");
    private static readonly BAUConfigEntry<ulong> _xboxId = new(Section, "XboxId", 0UL, "Random Xbox ID sent for Xbox and MS Store when RandomConsoleId is on.");
    private static readonly BAUConfigEntry<bool> _spoofPlatformName = new(Section, "SpoofPlatformName", false,
        "Also replace the platform name (the console account name) with the one below.");
    private static readonly BAUConfigEntry<string> _platformName = new(Section, "PlatformName", "", "Platform name sent when SpoofPlatformName is on.");

    // ---- Estimate ----
    private static readonly BAUConfigEntry<float> _xpPerKill = new(Section, "XpPerKill", 0.00115f,
        "XP the game gives per kill, measured from the last match (only used for the estimate shown).");
    private static readonly BAUConfigEntry<int> _xpNeeded = new(Section, "XpNeeded", 100,
        "XP needed for one level-up in the farm lobby.");
    private static readonly BAUConfigEntry<int> _marginPercent = new(Section, "MarginPercent", 25,
        "Extra kills on top of the estimate while no kill count has been proven yet, in percent.");
    private static readonly BAUConfigEntry<bool> _learn = new(Section, "LearnFromMatches", true,
        "Learn the kill count per match from the XP the game reports (a level-up proves the count is enough).");
    private static readonly BAUConfigEntry<int> _firstKills = new(Section, "KillsWhileUnknown", 90000,
        "Kills per match while nothing has been learned yet.");
    private static readonly BAUConfigEntry<int> _killsPerMatch = new(Section, "KillsPerMatch", 89320,
        "Kills per match learned from real level-ups (0 = not learned yet).");
    private static readonly BAUConfigEntry<int> _fewestGoodKills = new(Section, "FewestKillsThatLevelledUp", 89320,
        "The fewest kills that produced a level-up so far (0 = none yet).");
    private static readonly BAUConfigEntry<bool> _tryFewer = new(Section, "TryFewerKills", true,
        "After a level-up, try a few percent fewer kills next match, to find the fastest count that still levels up.");
    private static readonly BAUConfigEntry<int> _tryFewerPercent = new(Section, "TryFewerPercent", 3,
        "How many percent fewer kills to try after a level-up (1 to 50).");

    // ---- Loop ----
    private static readonly BAUConfigEntry<bool> _playAgain = new(Section, "PlayAgainInSameLobby", false,
        "After each match press Play Again and stay in the same lobby, instead of leaving and creating a new lobby.");
    private static readonly BAUConfigEntry<float> _lobbyWait = new(Section, "LobbyWaitSeconds", 2f,
        "Seconds in the lobby before the game is started.");
    private static readonly BAUConfigEntry<float> _introWait = new(Section, "IntroWaitSeconds", 6f,
        "Seconds after the game starts before the farm begins (lets the intro finish).");
    private static readonly BAUConfigEntry<float> _xpWait = new(Section, "XpWaitSeconds", 12f,
        "The most seconds to wait on the end screen for the XP result.");
    private static readonly BAUConfigEntry<int> _stopAfter = new(Section, "StopAfterMatches", 0,
        "Stop after this many matches (0 = keep going until you press Stop).");

    // ---- Menu ----
    private static readonly BAUConfigEntry<float> _menuX = new(Section, "MenuX", 0f, "Where the Auto Farm menu was last left (screen units).");
    private static readonly BAUConfigEntry<float> _menuY = new(Section, "MenuY", 0f, "Where the Auto Farm menu was last left (screen units).");

    internal static bool UseCustomServer { get => _useCustomServer.Value; set => _useCustomServer.Value = value; }
    internal static string ServerIp { get => _serverIp.Value.Trim(); set => _serverIp.Value = value.Trim(); }
    internal static int ServerPort { get => Math.Clamp(_serverPort.Value, 1, 65535); set => _serverPort.Value = Math.Clamp(value, 1, 65535); }
    internal static bool ForceDtls { get => _forceDtls.Value; set => _forceDtls.Value = value; }
    internal static string Region { get => _region.Value; set => _region.Value = value; }

    internal static bool SpoofPlatform { get => _spoofPlatform.Value; set => _spoofPlatform.Value = value; }
    internal static Platforms SpoofPlatformTo
    {
        get => Enum.TryParse(_spoofPlatformTo.Value, true, out Platforms p) && p != Platforms.Unknown && Enum.IsDefined(p) ? p : Platforms.Playstation;
        set => _spoofPlatformTo.Value = value.ToString();
    }
    internal static bool SpoofOutsideFarm { get => _spoofOutsideFarm.Value; set => _spoofOutsideFarm.Value = value; }
    internal static bool RandomConsoleId { get => _randomConsoleId.Value; set => _randomConsoleId.Value = value; }
    internal static ulong PsnId { get => _psnId.Value; set => _psnId.Value = value; }
    internal static ulong XboxId { get => _xboxId.Value; set => _xboxId.Value = value; }
    internal static bool SpoofPlatformName { get => _spoofPlatformName.Value; set => _spoofPlatformName.Value = value; }
    internal static string PlatformName { get => _platformName.Value; set => _platformName.Value = value; }

    internal static float XpPerKill { get => Math.Max(0f, _xpPerKill.Value); set => _xpPerKill.Value = Math.Max(0f, value); }
    // A level takes about 100 XP here; anything far above that came from a bad game report (1.14.0 test builds learned 8173)
    internal const int MaxXpNeeded = 1000;
    internal static int XpNeeded
    {
        get => _xpNeeded.Value >= 1 && _xpNeeded.Value <= MaxXpNeeded ? _xpNeeded.Value : 100;
        set => _xpNeeded.Value = Math.Clamp(value, 1, MaxXpNeeded);
    }
    internal static int MarginPercent { get => Math.Clamp(_marginPercent.Value, 0, 200); set => _marginPercent.Value = Math.Clamp(value, 0, 200); }
    internal static bool Learn { get => _learn.Value; set => _learn.Value = value; }
    internal static int KillsWhileUnknown { get => Math.Clamp(_firstKills.Value, 1000, 1000000); set => _firstKills.Value = Math.Clamp(value, 1000, 1000000); }
    internal static int KillsPerMatch { get => Math.Max(0, _killsPerMatch.Value); set => _killsPerMatch.Value = Math.Max(0, value); }
    internal static int FewestGoodKills { get => Math.Max(0, _fewestGoodKills.Value); set => _fewestGoodKills.Value = Math.Max(0, value); }
    internal static bool TryFewer { get => _tryFewer.Value; set => _tryFewer.Value = value; }
    internal static int TryFewerPercent { get => Math.Clamp(_tryFewerPercent.Value, 1, 50); set => _tryFewerPercent.Value = Math.Clamp(value, 1, 50); }

    internal static bool PlayAgain { get => _playAgain.Value; set => _playAgain.Value = value; }
    internal static float LobbyWait { get => Math.Clamp(_lobbyWait.Value, 0f, 60f); set => _lobbyWait.Value = Math.Clamp(value, 0f, 60f); }
    internal static float IntroWait { get => Math.Clamp(_introWait.Value, 2f, 30f); set => _introWait.Value = Math.Clamp(value, 2f, 30f); }
    internal static float XpWait { get => Math.Clamp(_xpWait.Value, 3f, 60f); set => _xpWait.Value = Math.Clamp(value, 3f, 60f); }
    internal static int StopAfter { get => Math.Max(0, _stopAfter.Value); set => _stopAfter.Value = Math.Clamp(value, 0, 9999); }

    internal static float MenuX { get => _menuX.Value; set => _menuX.Value = value; }
    internal static float MenuY { get => _menuY.Value; set => _menuY.Value = value; }

    /// <summary>
    /// Kills to farm in the next match: the kills per match count when there is one (learned or typed in,
    /// used whether learning is on or off), otherwise the estimate
    /// (XP needed / XP per kill, plus the margin), otherwise the "while unknown" count.
    /// </summary>
    internal static int TargetKills()
    {
        if (KillsPerMatch > 0)
            return KillsPerMatch;

        if (XpPerKill > 0f && XpNeeded > 0)
            return (int)Math.Clamp(Math.Ceiling(XpNeeded / (double)XpPerKill * (1.0 + MarginPercent / 100.0)), 1000, 1000000);

        return KillsWhileUnknown;
    }

    /// <summary>Forgets everything learned; the next match uses the "while unknown" count.</summary>
    internal static void ResetLearned()
    {
        KillsPerMatch = 0;
        FewestGoodKills = 0;
        TryFewer = true;
    }
}
