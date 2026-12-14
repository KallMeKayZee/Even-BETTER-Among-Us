#nullable disable
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(LogicGameFlowNormal), "EndGameForSabotage")]
internal static class KeepRoundAliveSabotagePatch
{
	[HarmonyPrefix]
	public static bool Prefix()
	{
		if (SoloRound.Hold())
		{
			return false;
		}
		if (Lock.Inert)
		{
			return true;
		}
		try
		{
			if (!Round.Holding)
			{
				return true;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				return true;
			}
			FarmConfig.Logger.LogInfo((object)"Keep-alive: refused to end the round for a sabotage.");
			return false;
		}
		catch
		{
			return true;
		}
	}
}
