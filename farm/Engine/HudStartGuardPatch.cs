#nullable disable
using System;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(HudManager), "Start")]
internal static class HudStartGuardPatch
{
	private static int _removed;

	[HarmonyPrefix]
	public static bool Prefix(HudManager __instance)
	{
		try
		{
			if ((Object)(object)__instance == (Object)null)
			{
				return true;
			}
			if ((Object)(object)__instance.Chat != (Object)null || (Object)(object)__instance.TaskPanel != (Object)null || (Object)(object)__instance.KillButton != (Object)null || (Object)(object)__instance.Notifier != (Object)null)
			{
				return true;
			}
			_removed++;
			if (_removed <= 5 || _removed % 500 == 0)
			{
				ManualLogSource logger = FarmConfig.Logger;
				DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(80, 2);
				defaultInterpolatedStringHandler.AppendLiteral("HUD guard: removed an empty HUD something asked for outside a game (scene ");
				Scene activeScene = SceneManager.GetActiveScene();
				defaultInterpolatedStringHandler.AppendFormatted(activeScene.name);
				defaultInterpolatedStringHandler.AppendLiteral(", #");
				defaultInterpolatedStringHandler.AppendFormatted(_removed);
				defaultInterpolatedStringHandler.AppendLiteral("). ");
				logger.LogWarning((object)(defaultInterpolatedStringHandler.ToStringAndClear() + "Something called HudManager.Instance where no HUD exists."));
			}
			Object.Destroy((Object)(object)((Component)__instance).gameObject);
			return false;
		}
		catch
		{
			return true;
		}
	}

	[HarmonyFinalizer]
	public static Exception Finalizer(HudManager __instance, Exception __exception)
	{
		return HudGuard.Start(__instance, __exception);
	}
}
