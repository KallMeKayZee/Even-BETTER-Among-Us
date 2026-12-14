#nullable disable
using System;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class GameLog
{
	private static bool _quiet;

	internal static void Tick()
	{
		try
		{
			bool flag = FarmConfig.QuietGameLog.Value && !Lock.Inert && (Farm.Armed || Drain.AutoStart);
			if (flag != _quiet)
			{
				_quiet = flag;
				((Il2CppObjectBase)Debug.unityLogger).Cast<UnityEngine.Logger>().filterLogType = (LogType)(flag ? 2 : 3);
				FarmConfig.Logger.LogInfo((object)(flag ? "Game log quiet while farming - warnings and errors only." : "Game log back to normal."));
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not change the game's log level: " + ex.Message));
			FarmConfig.QuietGameLog.Value = false;
		}
	}
}
