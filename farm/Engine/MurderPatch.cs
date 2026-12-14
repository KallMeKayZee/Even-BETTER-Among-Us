#nullable disable
using System;
using System.Collections.Generic;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerControl), "MurderPlayer")]
internal static class MurderPatch
{
	private static readonly Dictionary<int, int> CountedRemoval = new Dictionary<int, int>();

	internal static void Reset()
	{
		CountedRemoval.Clear();
	}

	private static bool Crackable(int playerId)
	{
		int num = Shield.RemovalsOf(playerId);
		if (CountedRemoval.TryGetValue(playerId, out var value) && value == num)
		{
			return false;
		}
		CountedRemoval[playerId] = num;
		return true;
	}

	[HarmonyPostfix]
	public static void Postfix(PlayerControl target, MurderResultFlags resultFlags)
	{
		bool flag2 = default(bool);
		try
		{
			bool flag = (Object)(object)target != (Object)null && (Object)(object)target.Data != (Object)null && target.Data.IsDead;
			if (((int)resultFlags & 4) != 0 || !flag)
			{
				if ((Object)(object)target != (Object)null && !Crackable(target.PlayerId))
				{
					return;
				}
				Counters.Crack();
				if ((Object)(object)target != (Object)null && !Shield.IsProtected(target))
				{
					Shield.Forget(target.PlayerId);
					Farm.OnShieldDown(target);
				}
				if (FarmConfig.LogDiagnostics.Value && Counters.RoundCracks % 250 == 0)
				{
					ManualLogSource logger = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(62, 3, out flag2);
					if (flag2)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Shield cracked on ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Snapshot.NameOf(target));
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". ");
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("(resultFlags=");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>((int)resultFlags);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", still alive) - ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Counters.RoundCracks);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" this round.");
					}
					logger.LogInfo(val);
				}
			}
			else
			{
				Counters.Kill();
				if ((Object)(object)target != (Object)null)
				{
					Shield.Forget(target.PlayerId);
				}
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(78, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("A kill LANDED on ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Snapshot.NameOf(target));
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" - they are dead, not cracked. ");
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("(resultFlags=");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>((int)resultFlags);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(", confirmed dead)");
				}
				logger2.LogWarning(val2);
				if (!Farm.IntentionalKill && Farm.Armed)
				{
					Farm.Armed = false;
					Farm.ClearTimers();
					Farm.Hold = "STOPPED - a kill landed for real on " + Snapshot.NameOf(target);
					FarmConfig.Logger.LogWarning((object)"Farm DISARMED: that kill was not one the guard meant to allow. Nothing more will be pressed until you arm it again - check the round before you do.");
				}
				Farm.IntentionalKill = false;
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger3 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(26, 1, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not count a murder: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger3.LogWarning(val2);
		}
	}
}
