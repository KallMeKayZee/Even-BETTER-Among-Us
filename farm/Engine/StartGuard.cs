#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class StartGuard
{
	private static float _lookedAt;

	private static int _removed;

	internal static void Tick()
	{
		try
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup - _lookedAt < 1f)
			{
				return;
			}
			_lookedAt = realtimeSinceStartup;
			if (!DestroyableSingleton<GameStartManager>.InstanceExists)
			{
				return;
			}
			GameStartManager instance = DestroyableSingleton<GameStartManager>.Instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)instance.GameRoomNameCode != (Object)null || (Object)(object)instance.StartButton != (Object)null)
			{
				return;
			}
			Object.Destroy((Object)(object)((Component)instance).gameObject);
			_removed++;
			if (_removed <= 3 || _removed % 50 == 0)
			{
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(125, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Start guard: removed an empty lobby start manager (#");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_removed);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("). Something asked for GameStartManager.Instance where there is no lobby.");
				}
				logger.LogWarning(val);
			}
		}
		catch (Exception ex)
		{
			if (_removed == 0)
			{
				FarmConfig.Logger.LogWarning((object)("Start guard: " + ex.Message));
			}
		}
	}
}
