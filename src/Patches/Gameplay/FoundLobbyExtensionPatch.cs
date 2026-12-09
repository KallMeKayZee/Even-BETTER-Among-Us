using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using HarmonyLib;
using InnerNet;

namespace BetterAmongUs.Patches.Gameplay;

/// <summary>
/// Keeps a lobby that Find GL found open for longer, the only way the game allows it: when the lobby is about
/// to close, the server asks the host whether to extend it (the game's own "extend" popup). For the found
/// lobby this answers yes automatically, exactly as pressing the game's extend button does. The server decides
/// whether an extension is offered and how long it is; when it offers none, the lobby closes as usual.
/// </summary>
[HarmonyPatch]
internal static class FoundLobbyExtensionPatch
{
    private const string Tag = "GLFinder";
    private static int _lastExtensionId = int.MinValue;

    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.HandleLobbyTimerExtensionRequest))]
    [HarmonyPostfix]
    private static void LobbyBehaviour_HandleLobbyTimerExtensionRequest_Postfix(LobbyBehaviour __instance,
        int timeRemainingSeconds, bool isExtensionAvailable, int hostId, int extensionId, int extendedTimeSeconds)
    {
        try
        {
            string? found = GlitchedLobbyFinder.FoundCode;
            if (string.IsNullOrEmpty(found) || !GlitchedLobbyFinderConfig.ExtendFoundLobby)
                return;

            if (AmongUsClient.Instance == null || !GameState.IsHost)
                return;

            string code = GameCode.IntToGameName(AmongUsClient.Instance.GameId);
            if (code != found)
                return;

            if (!isExtensionAvailable)
            {
                BAUPlugin.Logger.Log($"The server offers no more time for the found lobby {code} ({timeRemainingSeconds}s left). It will close when the time runs out.", Tag, logConsole: false);
                BetterNotificationManager.Notify($"<b>Lobby {code}</b> can't be extended again, {timeRemainingSeconds / 60}:{timeRemainingSeconds % 60:00} left", 8f);
                return;
            }

            if (extensionId == _lastExtensionId)
                return;

            _lastExtensionId = extensionId;
            BAUPlugin.Logger.Log($"Extending the found lobby {code}: {timeRemainingSeconds}s left, the server offers +{extendedTimeSeconds}s (extension {extensionId}).", Tag, logConsole: false);
            __instance.RpcExtendLobbyTimer();
            BetterNotificationManager.Notify($"<b>Lobby {code}</b> extended by {extendedTimeSeconds / 60} min", 6f);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }
}
