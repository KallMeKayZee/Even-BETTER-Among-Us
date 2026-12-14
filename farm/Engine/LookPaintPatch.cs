#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(ModManager), "LateUpdate")]
internal static class LookPaintPatch
{
	internal static bool Alive;

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	public static void Postfix()
	{
		try
		{
			Alive = true;
			Look.Tick();
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(31, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not paint the gradients: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}
}
