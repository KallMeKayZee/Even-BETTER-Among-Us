namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// Platform spoofing, as in SickoMenu: the platform data the game sends when it connects to a server
/// (platform, PSN or Xbox ID, platform name) is replaced for that one message. The game's own copy is put
/// back right after, so nothing else in the game sees a different platform.
/// </summary>
internal static class PlatformSpoof
{
    /// <summary>The platforms you can pick, in SickoMenu's order.</summary>
    internal static readonly (Platforms Platform, string Name)[] Choices =
    {
        (Platforms.StandaloneEpicPC, "Epic Games"),
        (Platforms.StandaloneSteamPC, "Steam"),
        (Platforms.StandaloneMac, "Mac"),
        (Platforms.StandaloneWin10, "MS Store"),
        (Platforms.StandaloneItch, "itch.io"),
        (Platforms.IPhone, "iOS"),
        (Platforms.Android, "Android"),
        (Platforms.Switch, "Switch"),
        (Platforms.Xbox, "Xbox"),
        (Platforms.Playstation, "PlayStation"),
    };

    private static readonly Random _random = new();

    /// <summary>Whether the next connection sends the spoofed platform.</summary>
    internal static bool Active => AutoFarmConfig.SpoofPlatform && (AutoFarm.Running || AutoFarmConfig.SpoofOutsideFarm);

    internal static string NameOf(Platforms platform)
    {
        foreach (var (p, name) in Choices)
        {
            if (p == platform)
                return name;
        }

        return platform.ToString();
    }

    internal static void Cycle(int step)
    {
        int index = Array.FindIndex(Choices, c => c.Platform == AutoFarmConfig.SpoofPlatformTo);
        if (index < 0)
            index = Choices.Length - 1;
        index = ((index + step) % Choices.Length + Choices.Length) % Choices.Length;
        AutoFarmConfig.SpoofPlatformTo = Choices[index].Platform;
    }

    internal static bool UsesPsnId(Platforms p) => p == Platforms.Playstation;
    internal static bool UsesXboxId(Platforms p) => p is Platforms.Xbox or Platforms.StandaloneWin10;

    /// <summary>PSN ID sent for PlayStation: 0 (as SickoMenu sends it) or the saved random one.</summary>
    internal static ulong PsnIdToSend => AutoFarmConfig.RandomConsoleId ? EnsurePsnId() : 0UL;

    /// <summary>Xbox ID sent for Xbox and MS Store: 0 or the saved random one.</summary>
    internal static ulong XboxIdToSend => AutoFarmConfig.RandomConsoleId ? EnsureXboxId() : 0UL;

    private static ulong EnsurePsnId()
    {
        if (AutoFarmConfig.PsnId.ToString().Length is < 14 or > 20)
            AutoFarmConfig.PsnId = NextRandom(1_000_000_000_000_000UL, 9_999_999_999_999_999UL);
        return AutoFarmConfig.PsnId;
    }

    private static ulong EnsureXboxId()
    {
        if (AutoFarmConfig.XboxId.ToString().Length is < 10 or > 16)
            AutoFarmConfig.XboxId = NextRandom(0x100_0000_0000UL, 0xFFFF_FFFF_FFFFUL);
        return AutoFarmConfig.XboxId;
    }

    /// <summary>Makes new random PSN and Xbox IDs (same ranges as SickoMenu).</summary>
    /// <summary>
    /// Called by the Auto Farm before each lobby it creates: a fresh console ID for every new connection, because
    /// reusing one ID can leave lobby creation stuck on a black screen.
    /// </summary>
    internal static void NewIdsForNextLobby()
    {
        if (!AutoFarmConfig.SpoofPlatform || !AutoFarmConfig.NewIdEachLobby)
            return;

        var platform = AutoFarmConfig.SpoofPlatformTo;
        if (!UsesPsnId(platform) && !UsesXboxId(platform))
            return;

        if (!AutoFarmConfig.RandomConsoleId)
            AutoFarmConfig.RandomConsoleId = true;
        NewRandomIds();
        AutoFarm.Log($"New console ID for this lobby: {ConsoleIdText()}.");
    }

    internal static void NewRandomIds()
    {
        AutoFarmConfig.PsnId = 0;
        AutoFarmConfig.XboxId = 0;
        EnsurePsnId();
        EnsureXboxId();
    }

    private static ulong NextRandom(ulong min, ulong max)
    {
        Span<byte> bytes = stackalloc byte[8];
        _random.NextBytes(bytes);
        ulong value = BitConverter.ToUInt64(bytes);
        return min + value % (max - min + 1);
    }

    /// <summary>The console ID line for the menu, for the platform picked now.</summary>
    internal static string ConsoleIdText()
    {
        var p = AutoFarmConfig.SpoofPlatformTo;
        if (UsesPsnId(p))
            return $"PSN ID {PsnIdToSend}";
        if (UsesXboxId(p))
            return $"Xbox ID {XboxIdToSend}";
        return "No console ID for this platform";
    }

    /// <summary>One line for the menu: what the next connection sends.</summary>
    internal static string StatusText()
    {
        if (!AutoFarmConfig.SpoofPlatform)
            return "Off: your real platform is sent.";

        string what = NameOf(AutoFarmConfig.SpoofPlatformTo);
        string id = UsesPsnId(AutoFarmConfig.SpoofPlatformTo) || UsesXboxId(AutoFarmConfig.SpoofPlatformTo) ? $", {ConsoleIdText()}" : "";
        string where = AutoFarmConfig.SpoofOutsideFarm ? "every lobby you create or join" : "the Auto Farm's lobbies";
        return $"Sends <b>{what}</b>{id} for {where}.";
    }

    #region Applying it

    internal sealed class Saved
    {
        internal Platforms Platform;
        internal string? Name;
        internal ulong XboxId;
        internal ulong PsnId;
    }

    /// <summary>Called right before the game writes its platform data. Returns what to put back after.</summary>
    internal static Saved? Apply(PlatformSpecificData data)
    {
        if (data == null || !Active)
            return null;

        var saved = new Saved { Platform = data.Platform, Name = data.PlatformName, XboxId = data.XboxPlatformId, PsnId = data.PsnPlatformId };
        var platform = AutoFarmConfig.SpoofPlatformTo;

        data.Platform = platform;
        data.XboxPlatformId = UsesXboxId(platform) ? XboxIdToSend : 0UL;
        data.PsnPlatformId = UsesPsnId(platform) ? PsnIdToSend : 0UL;
        if (AutoFarmConfig.SpoofPlatformName)
            data.PlatformName = AutoFarmConfig.PlatformName;

        BAUPlugin.Logger.Log($"Platform spoof: sending {platform} (was {saved.Platform}), Xbox ID {data.XboxPlatformId}, PSN ID {data.PsnPlatformId}"
            + (AutoFarmConfig.SpoofPlatformName ? $", name '{data.PlatformName}'" : "") + ".", "AutoFarm");
        return saved;
    }

    /// <summary>Puts the game's own platform data back after it was written.</summary>
    internal static void Restore(PlatformSpecificData data, Saved? saved)
    {
        if (data == null || saved == null)
            return;

        data.Platform = saved.Platform;
        data.PlatformName = saved.Name;
        data.XboxPlatformId = saved.XboxId;
        data.PsnPlatformId = saved.PsnId;
    }

    #endregion
}
