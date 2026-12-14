#nullable disable
using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(StringOption), "Increase")]
internal static class UltraIncreasePatch
{
	[HarmonyPrefix]
	public static bool Prefix(StringOption __instance)
	{
		try
		{
			if ((Object)(object)__instance == (Object)null || (int)((OptionBehaviour)__instance).Title != 141)
			{
				return true;
			}
			if (Lock.Locked)
			{
				return true;
			}
			if (Ultra.StepUp(__instance.Value))
			{
				UltraLabel.Refresh(__instance);
				return false;
			}
		}
		catch
		{
		}
		return true;
	}
}
