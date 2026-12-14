#nullable disable
using System;
using System.Reflection;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch]
internal static class SkipShhhPatch
{
	public static MethodBase TargetMethod()
	{
		return Anim.StepOf(typeof(HudManager), "ShowEmblem");
	}

	[HarmonyPrefix]
	public static bool Prefix(ref bool __result)
	{
		try
		{
			if (!Anim.Cancelling)
			{
				return true;
			}
			__result = false;
			Anim.Cancelled("Shhh card");
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(30, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not skip the Shhh card: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
			return true;
		}
	}
}
