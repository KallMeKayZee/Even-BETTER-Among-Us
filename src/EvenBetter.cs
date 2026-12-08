using BetterAmongUs.Generated;
using BetterAmongUs.MonoScripts.Extended;

namespace BetterAmongUs;

/// <summary>
/// Identity of the Even BETTER Among Us fork.
/// These values are only used for what the player sees (menus, logs, Discord, labels).
/// The network protocol version stays the one in <see cref="BAUPlugin.ModInfo"/>, so
/// players on the original BetterAmongUs can still play with Even BETTER Among Us users.
/// </summary>
internal static class EvenBetter
{
    /// <summary>
    /// The version of Even BETTER Among Us in MAJOR.MINOR.PATCH format.
    /// Keep this the same as the VERSION file in the repository (tools/Make-Release.ps1 checks it).
    /// </summary>
    internal const string VERSION_NUMBER = "1.12.0";

    /// <summary>The version with a v prefix, for example v1.10.0.</summary>
    internal const string VERSION_STRING = "v" + VERSION_NUMBER;

    /// <summary>Full name with spaces, used in welcome texts.</summary>
    internal const string DISPLAY_NAME = "Even Better Among Us";

    /// <summary>Name without spaces, used in logs and the plugin list.</summary>
    internal const string PLUGIN_NAME = "EvenBetterAmongUs";

    /// <summary>Short name that replaces BAU in the UI and Discord.</summary>
    internal const string SHORT_NAME = "EvenBAU";

    /// <summary>The tag shown above players that use Even BETTER Among Us.</summary>
    internal const string USER_LABEL = "Even Better User";

    /// <summary>
    /// Text added at the end of the handshake packet by Even BETTER Among Us.
    /// The original BetterAmongUs stops reading before it, so it never notices it.
    /// </summary>
    internal const string HANDSHAKE_MARKER = "EvenBAU/";

    /// <summary>
    /// Gets the tag to show above a player: "Even Better User" for the local player and
    /// for other Even BETTER Among Us users, "Better User" for players on the original BetterAmongUs.
    /// </summary>
    internal static string GetUserLabel(ExtendedPlayerInfo? data, bool isLocalPlayer)
    {
        if (isLocalPlayer || (data != null && data.IsEvenBetterUser))
            return USER_LABEL;

        return TranslationStrings.Player_BetterUser.LocalizedString;
    }

    /// <summary>The console banner printed when the game starts.</summary>
    internal const string CONSOLE_BANNER = """
.--------------------------------------------------------------------------------.
|        _______     _______ _   _   ____  _____ _____ _____ _____ ____          |
|       | ____\ \   / / ____| \ | | | __ )| ____|_   _|_   _| ____|  _ \         |
|       |  _|  \ \ / /|  _| |  \| | |  _ \|  _|   | |   | | |  _| | |_) |        |
|       | |___  \ V / | |___| |\  | | |_) | |___  | |   | | | |___|  _ <         |
|       |_____|  \_/  |_____|_| \_| |____/|_____| |_|   |_| |_____|_| \_\        |
|                                                                                |
|                    _    __  __  ___  _   _  ____   _   _ ____                  |
|                   / \  |  \/  |/ _ \| \ | |/ ___| | | | / ___|                 |
|                  / _ \ | |\/| | | | |  \| | |  _  | | | \___ \                 |
|                 / ___ \| |  | | |_| | |\  | |_| | | |_| |___) |                |
|                /_/   \_\_|  |_|\___/|_| \_|\____|  \___/|____/                 |
|                                                                                |
|                                By Seanneverleft                                |
|                                                                                |
'--------------------------------------------------------------------------------'
""";
}
