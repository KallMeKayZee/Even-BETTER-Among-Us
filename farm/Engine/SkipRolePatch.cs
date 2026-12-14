#nullable disable
using System;
using System.Reflection;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch]
internal static class SkipRolePatch
{
	public static MethodBase TargetMethod()
	{
		return Anim.StepOf(typeof(IntroCutscene), "ShowRole");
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
			Anim.Cancelled("role screen");
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(32, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not skip the role screen: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
			return true;
		}
	}
}
