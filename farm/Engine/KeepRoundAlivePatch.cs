#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(LogicGameFlowNormal), "CheckEndCriteria")]
internal static class KeepRoundAlivePatch
{
	[HarmonyPrefix]
	public static bool Prefix(LogicGameFlowNormal __instance)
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
			Round.Note(__instance != null && ((LogicGameFlow)__instance).IsGameOverDueToDeath());
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(47, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Keep-alive check failed, letting the game end: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
			return true;
		}
	}
}
