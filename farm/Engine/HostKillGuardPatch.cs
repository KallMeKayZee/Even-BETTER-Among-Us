#nullable disable
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerControl), "CheckMurder")]
internal static class HostKillGuardPatch
{
	[HarmonyPrefix]
	public static bool Prefix(PlayerControl __instance, PlayerControl target)
	{
		if (Lock.Inert)
		{
			return true;
		}
		return KillGuardPatch.Allow(__instance, target);
	}
}
