#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerControl), "RemoveProtection")]
internal static class RemoveProtectionPatch
{
	private static int _reports;

	internal static void Reset()
	{
		_reports = 0;
	}

	[HarmonyPostfix]
	public static void Postfix(PlayerControl __instance)
	{
		bool flag = default(bool);
		try
		{
			if ((Object)(object)__instance == (Object)null)
			{
				return;
			}
			if (_reports < 20)
			{
				_reports++;
				ManualLogSource logger = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(81, 5, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("PROTECT REMOVED from ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Snapshot.NameOf(__instance));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" (#");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_reports);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" this round): ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("guardianId=");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(__instance.protectedByGuardianId);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("flag=");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<bool>(__instance.protectedByGuardianThisRound);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("IsProtected now reads ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<bool>(Shield.IsProtected(__instance));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
				}
				logger.LogWarning(val);
			}
			Counters.Removal();
			Shield.Down(__instance.PlayerId);
			Farm.OnShieldDown(__instance);
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(26, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not clear a shield: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val);
		}
	}
}
