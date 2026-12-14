#nullable disable
using System;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(HudManager), "Update")]
internal static class HudUpdateGuardPatch
{
	[HarmonyFinalizer]
	public static Exception Finalizer(Exception __exception)
	{
		return HudGuard.Update(__exception);
	}
}
