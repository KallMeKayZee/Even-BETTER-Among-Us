#nullable disable
using System;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(OptionsMenuBehaviour), "OpenTabGroup")]
internal static class OpenTabGroupGuardPatch
{
	[HarmonyFinalizer]
	public static Exception Finalizer(OptionsMenuBehaviour __instance, int index, Exception __exception)
	{
		return TabGuard.OpenTabGroup(__instance, index, __exception);
	}
}
