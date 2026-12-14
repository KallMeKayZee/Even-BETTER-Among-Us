#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(GameStartManager), "Update")]
internal static class AutoStartPatch
{
	[HarmonyPostfix]
	public static void Postfix(GameStartManager __instance)
	{
		if (Lock.Inert)
		{
			return;
		}
		try
		{
			if (!Window.Missing)
			{
				Gatekeeper.Tick();
			}
			Drain.Shorten(__instance);
			if (Window.Missing)
			{
				Drain.Status = "stopped: the Auto Farm menu is closed";
			}
			else if (Watchdog.Tripped)
			{
				Drain.Status = "stopped: kill switch" + (string.IsNullOrEmpty(Watchdog.At) ? "" : (" at " + Watchdog.At)) + " - arm again to resume";
			}
			else
			{
				Drain.Tick(__instance);
			}
		}
		catch (Exception ex)
		{
			Drain.Status = "error: " + ex.Message;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(19, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Auto-start failed: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}
}
