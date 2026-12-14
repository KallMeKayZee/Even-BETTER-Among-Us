#nullable disable
using System;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlatformSpecificData), "Serialize")]
internal static class PlaystationSerializePatch
{
	[HarmonyPrefix]
	public static void Prefix(PlatformSpecificData __instance)
	{
		try
		{
			Playstation.Lend(__instance);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Playstation mode: " + ex.Message));
		}
	}

	[HarmonyFinalizer]
	public static void Finalizer(PlatformSpecificData __instance)
	{
		Playstation.TakeBack(__instance);
	}
}
