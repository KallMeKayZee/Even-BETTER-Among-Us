#nullable disable
using System;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(Constants), "GetBroadcastVersion")]
internal static class ModdedVersionPatch
{
	[HarmonyPostfix]
	public static void Postfix(ref int __result)
	{
		try
		{
			__result = Modded.Mark(__result);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Modded lobby (+25): " + ex.Message));
		}
	}
}
