#nullable disable
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(TabGroup), "Open")]
internal static class TabOpenGuardPatch
{
	public static bool Prefix(TabGroup __instance)
	{
		if (TabGuard.Whole(__instance))
		{
			return true;
		}
		TabGuard.Set(__instance, open: true);
		return false;
	}
}
