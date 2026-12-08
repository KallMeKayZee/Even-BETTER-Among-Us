using BetterAmongUs.Utilities;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Removes the "AUGL Codes" region from the region list. Creating lobbies on it does not work, and the
/// Find GL button uses North America. If it was the selected region, North America is selected instead.
/// The cleaned list is saved, so the region is gone from regionInfo.json too.
/// </summary>
[HarmonyPatch]
internal static class RemoveAuglRegionPatch
{
    private const string Tag = "Regions";

    [HarmonyPatch(typeof(ServerManager), nameof(ServerManager.LoadServers))]
    [HarmonyPostfix]
    private static void ServerManager_LoadServers_Postfix(ServerManager __instance)
    {
        try
        {
            var regions = __instance.AvailableRegions;
            if (regions == null)
                return;

            var kept = new List<IRegionInfo>();
            var removed = new List<string>();
            foreach (var region in regions)
            {
                if (region == null)
                    continue;

                if (IsAugl(region))
                    removed.Add(Utils.RemoveHtmlText(region.Name));
                else
                    kept.Add(region);
            }

            if (removed.Count == 0)
                return;

            __instance.AvailableRegions = new Il2CppReferenceArray<IRegionInfo>(kept.ToArray());

            var current = __instance.CurrentRegion;
            if (current == null || IsAugl(current))
            {
                var fallback = ServerManager.DefaultRegions.Length > 0 ? ServerManager.DefaultRegions[0] : kept.FirstOrDefault();
                if (fallback != null)
                    __instance.SetRegion(fallback);
            }

            __instance.SaveServers();
            BAUPlugin.Logger.Log($"Removed region(s) {string.Join(", ", removed)}; current region is now {Utils.RemoveHtmlText(__instance.CurrentRegion.Name)}.", Tag, logConsole: false);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    private static bool IsAugl(IRegionInfo region)
    {
        try
        {
            string name = Utils.RemoveHtmlText(region.Name ?? "");
            string ping = region.PingServer ?? "";
            return name.IndexOf("AUGL", StringComparison.OrdinalIgnoreCase) >= 0
                || ping.IndexOf("augl.net", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        catch
        {
            return false;
        }
    }
}
