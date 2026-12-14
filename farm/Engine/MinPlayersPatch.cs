#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(GameStartManager), "Update")]
internal static class MinPlayersPatch
{
	private const int Fewest = 1;

	private static bool _said;

	[HarmonyPrefix]
	public static void Prefix(GameStartManager __instance)
	{
		try
		{
			if ((Object)(object)__instance == (Object)null || !FarmConfig.LiftMinPlayers.Value || Lock.Inert)
			{
				return;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost || __instance.MinPlayers <= 1)
			{
				return;
			}
			int minPlayers = __instance.MinPlayers;
			__instance.MinPlayers = 1;
			if (!_said)
			{
				_said = true;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(76, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Minimum players lowered from ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(minPlayers);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" to ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(1);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - the lobby can start with just you in it.");
				}
				logger.LogInfo(val);
			}
		}
		catch
		{
		}
	}
}
