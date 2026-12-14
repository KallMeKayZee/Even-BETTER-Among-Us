#nullable disable
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(Constants), "IsVersionModded")]
internal static class ModdedFlagPatch
{
	[HarmonyPostfix]
	public static void Postfix(ref bool __result)
	{
		if (Modded.On)
		{
			__result = true;
		}
	}
}
