#nullable disable
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(RoleEffectAnimation), "Play")]
internal static class SoloHideEffectPatch
{
	internal static bool Playing;

	[HarmonyPrefix]
	public static bool Prefix()
	{
		try
		{
			if (FarmConfig.SoloHideEffect.Value && !Lock.Inert)
			{
				return false;
			}
			Playing = true;
			return true;
		}
		catch
		{
			return true;
		}
	}

	[HarmonyPostfix]
	public static void Postfix()
	{
		Playing = false;
	}
}
