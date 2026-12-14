#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerControl), "ProtectPlayer")]
internal static class ProtectPatch
{
	private static int _shieldReports;

	private static int _shieldAudits;

	internal static void Reset()
	{
		_shieldReports = 0;
		_shieldAudits = 0;
	}

	[HarmonyPostfix]
	public static void Postfix(PlayerControl __instance, PlayerControl target)
	{
		bool flag2 = default(bool);
		try
		{
			Counters.Protect();
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			bool ours = (Object)(object)__instance != (Object)null && (((Object)(object)localPlayer != (Object)null && __instance.PlayerId == localPlayer.PlayerId) || Bots.Owns(__instance));
			if ((Object)(object)target != (Object)null)
			{
				Shield.Up(target.PlayerId, ours);
			}
			if ((Object)(object)target != (Object)null && _shieldAudits < 20)
			{
				_shieldAudits++;
				bool flag = (Object)(object)AmongUsClient.Instance != (Object)null && ((InnerNetClient)AmongUsClient.Instance).AmHost;
				ManualLogSource logger = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(84, 5, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("PROTECT AUDIT on ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Snapshot.NameOf(target));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(": ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("protectedByGuardianThisRound=");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<bool>(target.protectedByGuardianThisRound);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("guardianId=");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(target.protectedByGuardianId);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", amHost=");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<bool>(flag);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("targetDead=");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<bool>((Object)(object)target.Data != (Object)null && target.Data.IsDead);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
				}
				logger.LogInfo(val);
			}
			if (_shieldReports < 5)
			{
				_shieldReports++;
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(50, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Shield up on ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Snapshot.NameOf(target));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - this client saw it. ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("(#");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_shieldReports);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" this round)");
				}
				logger2.LogInfo(val);
			}
			else if (FarmConfig.LogDiagnostics.Value)
			{
				ManualLogSource logger3 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(14, 1, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Shield up on ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Snapshot.NameOf(target));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
				}
				logger3.LogInfo(val);
			}
			Farm.OnShieldUp(target);
		}
		catch (Exception ex)
		{
			ManualLogSource logger4 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(28, 1, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not act on a protect: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger4.LogWarning(val2);
		}
	}
}
