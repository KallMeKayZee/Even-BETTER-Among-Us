#nullable disable
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(TabGroup), "Close")]
internal static class TabCloseGuardPatch
{
	public static bool Prefix(TabGroup __instance)
	{
		if (TabGuard.Whole(__instance))
		{
			return true;
		}
		TabGuard.Set(__instance, open: false);
		return false;
	}
}
