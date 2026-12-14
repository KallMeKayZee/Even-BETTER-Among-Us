using BetterAmongUs.Managers.AutoFarm;
using HarmonyLib;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>Adds the "Spoof IP" region before the region dropdown is filled.</summary>
[HarmonyPatch]
internal static class SpoofIpPatch
{
    [HarmonyPatch(typeof(ServerDropdown), nameof(ServerDropdown.FillServerOptions))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void ServerDropdown_FillServerOptions_Prefix()
    {
        SpoofIp.EnsureRegion();
    }

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.Show))]
    [HarmonyPostfix]
    private static void CreateGameOptions_Show_Postfix()
    {
        SpoofIp.EnsureRegion();
    }
}
