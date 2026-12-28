using BetterAmongUs.Attributes;
using BetterAmongUs.Managers;
using BetterAmongUs.Utilities;

namespace BetterAmongUs.Commands;

/// <summary>
/// Switches AFK mode on and off: a random living player is voted for in meetings, Continue and Play Again are
/// pressed after each round, and the host's lobby starts by itself once it is full.
/// </summary>
[RegisterCommand]
internal sealed class AfkCommand : BaseCommand
{
    internal override string Name => "afk";
    internal override string Description => "Auto vote in meetings, Continue and Play Again after rounds, and start full lobbies as host";

    internal override void Run()
    {
        AfkManager.Toggle();

        if (AfkManager.Enabled)
        {
            Utils.AddChatPrivate("<color=#0dff00>AFK mode on.</color> In meetings a random living player is voted for you, and after each round Continue and Play Again are pressed for you. "
                + "As the host, the game starts by itself when the lobby is full (or 10/11). The red dot in the top-left shows it's on; type /afk again to turn it off.");
        }
        else
        {
            Utils.AddChatPrivate("<color=#ff5555>AFK mode off.</color>");
        }
    }
}
