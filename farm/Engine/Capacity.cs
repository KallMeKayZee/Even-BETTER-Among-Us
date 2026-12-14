#nullable disable
using System;
using AmongUs.GameOptions;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Capacity
{
	internal const int Most = 15;

	private static int _said = -1;

	internal static int Now
	{
		get
		{
			try
			{
				GameManager instance = GameManager.Instance;
				return (!((Object)(object)instance == (Object)null) && instance.LogicOptions != null) ? instance.LogicOptions.MaxPlayers : 0;
			}
			catch
			{
				return 0;
			}
		}
	}

	internal static void Note()
	{
		int now = Now;
		if (now > 0 && now != _said)
		{
			_said = now;
			FarmConfig.Logger.LogInfo((object)((now >= 15) ? $"Lobby capacity: {now} players." : $"Lobby capacity: {now} players. A small lobby is what the Hacking kick tracks; {15} is the one that farms."));
		}
	}

	internal static void NewGame()
	{
		_said = -1;
	}

	internal static bool AtLeast(int players)
	{
		int now = Now;
		if (now >= players)
		{
			Note();
			return true;
		}
		if (now > 0)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(101, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Lobby capacity is ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(now);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" players, which is the size the Hacking kick tracks. Raising it to ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(players);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" before farming.");
			}
			logger.LogWarning(val);
		}
		return Want(players);
	}

	internal static bool Want(int players)
	{
		if (players <= 0)
		{
			return false;
		}
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			BepInExInfoLogInterpolatedStringHandler val;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				val = new BepInExInfoLogInterpolatedStringHandler(54, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Lobby capacity: not the host, so ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(players);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" players was not set.");
				}
				logger.LogInfo(val);
				return false;
			}
			IGameOptions val2 = ((GameOptionsManager.Instance == null) ? null : GameOptionsManager.Instance.currentGameOptions);
			if (val2 == null)
			{
				return false;
			}
			int now = Now;
			if (now == players)
			{
				Note();
				return true;
			}
			val2.SetInt((Int32OptionNames)9, players);
			GameManager instance2 = GameManager.Instance;
			if ((Object)(object)instance2 != (Object)null && instance2.LogicOptions != null)
			{
				instance2.LogicOptions.SyncOptions();
			}
			_said = players;
			ManualLogSource logger2 = FarmConfig.Logger;
			bool flag2 = default(bool);
			val = new BepInExInfoLogInterpolatedStringHandler(51, 2, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Lobby capacity ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(now);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" -> ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(players);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" players, synced to all clients.");
			}
			logger2.LogInfo(val);
			return true;
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Lobby capacity could not be set: " + ex.Message));
			return false;
		}
	}
}
