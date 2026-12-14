#nullable disable
using System;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerControl), "RpcSetLevel")]
internal static class ShownLevelPatch
{
	[HarmonyPrefix]
	public static void Prefix(PlayerControl __instance, ref uint level)
	{
		try
		{
			ShownLevel.Apply(__instance, ref level);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Shown level: " + ex.Message));
		}
	}
}
