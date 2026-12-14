#nullable disable
using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(GuardianAngelRole), "FindClosestTarget")]
internal static class AngelReachPatch
{
	private static bool _reported;

	internal static void Reset()
	{
		_reported = false;
	}

	[HarmonyPostfix]
	public static void Postfix(GuardianAngelRole __instance, ref PlayerControl __result)
	{
		if (Lock.Inert)
		{
			return;
		}
		try
		{
			if ((Object)(object)__result != (Object)null || (Object)(object)__instance == (Object)null)
			{
				return;
			}
			float reach = Ultra.Reach;
			if (reach <= 0f)
			{
				return;
			}
			PlayerControl player = ((RoleBehaviour)__instance).Player;
			if ((Object)(object)player == (Object)null)
			{
				return;
			}
			PlayerControl val = Ultra.Nearest(player, reach);
			if (!((Object)(object)val == (Object)null))
			{
				__result = val;
				if (!_reported)
				{
					_reported = true;
					FarmConfig.Logger.LogInfo((object)($"Angel reach: the game found nobody, {Snapshot.NameOf(val)} is within {reach:0.##} units - shielding them. The angel's own reach is " + "GetAbilityDistance, which the kill range never touched."));
				}
			}
		}
		catch
		{
		}
	}
}
