using BetterAmongUs.Modules.Support;
using BetterAmongUs.MonoScripts;
using HarmonyLib;

namespace BetterAmongUs.Patches.Gameplay.UI;

[HarmonyPatch]
internal static class PingTrackerPatch
{
    [HarmonyPatch(typeof(PingTracker), nameof(PingTracker.Update))]
    [HarmonyPrefix]
    private static bool PingTracker_Update_Prefix(PingTracker __instance)
    {
        // Use the normal Among Us ping display (fixed at the bottom of the screen)
        return true;

#pragma warning disable CS0162 // original BAU ping tracker kept below, disabled
        if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_BetterPingTracker)) return true;

        var betterPingTracker = __instance.gameObject.AddComponent<BetterPingTracker>();
        betterPingTracker.SetUp(__instance.text, __instance.aspectPosition);
        __instance.enabled = false;

        return false;
#pragma warning restore CS0162
    }
}
