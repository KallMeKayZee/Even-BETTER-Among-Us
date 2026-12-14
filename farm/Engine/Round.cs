#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Round
{
	internal static volatile bool KeepAlive;

	private static float _startedAt;

	internal static int Suppressed;

	private static bool _wasOver;

	private static bool _standDownUsed;

	private static bool _noAngelSaid;

	internal static bool Released { get; private set; }

	internal static bool Holding
	{
		get
		{
			if (KeepAlive && !Released)
			{
				return !Window.Missing;
			}
			return false;
		}
	}

	internal static float Left { get; private set; } = -1f;

	internal static float Elapsed
	{
		get
		{
			if (!(_startedAt <= 0f))
			{
				return Time.realtimeSinceStartup - _startedAt;
			}
			return 0f;
		}
	}

	internal static void ReleaseOnce()
	{
		if ((Object)(object)ShipStatus.Instance == (Object)null)
		{
			FarmConfig.Logger.LogInfo((object)"Nothing to release - not in a round.");
			return;
		}
		if (Released)
		{
			FarmConfig.Logger.LogInfo((object)"This round has already been let go.");
			return;
		}
		Released = true;
		Left = 0f;
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(121, 3, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Round released by hand - it ends now and the XP is granted. ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Counters.RoundCracks);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" cracks this round. ");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Keep-alive is still ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(KeepAlive ? "ON" : "off");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", so the next round ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(KeepAlive ? "will be held open as usual" : "will not be held");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
		}
		logger.LogInfo(val);
	}

	internal static bool SayNoAngelBlock()
	{
		if (_noAngelSaid)
		{
			return false;
		}
		_noAngelSaid = true;
		return true;
	}

	internal static bool StandDownAvailable()
	{
		if (_standDownUsed)
		{
			return false;
		}
		_standDownUsed = true;
		return true;
	}

	internal static void NewRound()
	{
		Suppressed = 0;
		_wasOver = false;
		Released = false;
		_standDownUsed = false;
		_noAngelSaid = false;
		Left = -1f;
		_startedAt = Time.realtimeSinceStartup;
	}

	internal static int Alive()
	{
		try
		{
			GameData instance = GameData.Instance;
			if ((Object)(object)instance == (Object)null || instance.AllPlayers == null)
			{
				return -1;
			}
			int num = 0;
			for (int i = 0; i < instance.AllPlayers.Count; i++)
			{
				NetworkedPlayerInfo val = instance.AllPlayers[i];
				if (!((Object)(object)val == (Object)null) && !val.Disconnected && !val.IsDead)
				{
					num++;
				}
			}
			return num;
		}
		catch
		{
			return -1;
		}
	}

	private static void CheckAliveLimit()
	{
		int value = FarmConfig.EndAtAlive.Value;
		if (value <= 0 || !KeepAlive || Released || (Object)(object)ShipStatus.Instance == (Object)null)
		{
			return;
		}
		int num = Alive();
		if (num >= 0 && num <= value)
		{
			Released = true;
			Left = 0f;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(120, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Round released: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" player(s) left alive, which is the limit of ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(value);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Counters.RoundCracks);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" cracks this round. Keep-alive stays on for the next one.");
			}
			logger.LogInfo(val);
		}
	}

	private static void CheckTurnEnd()
	{
		if (FarmConfig.EndOnTurnEnd.Value && KeepAlive && !Released && !((Object)(object)ShipStatus.Instance == (Object)null) && Farm.Armed && Farm.TurnsSpent)
		{
			Released = true;
			Left = 0f;
			FarmConfig.Logger.LogInfo((object)("Round released: the farming turn is over. " + $"{Counters.RoundCracks} cracks this round. Keep-alive stays on for the next one."));
		}
	}

	internal static void Tick()
	{
		CheckAliveLimit();
		CheckTurnEnd();
		if (!Drain.AutoStart || !KeepAlive || (Object)(object)ShipStatus.Instance == (Object)null)
		{
			Left = -1f;
			return;
		}
		int value = FarmConfig.RoundSeconds.Value;
		if (value <= 0)
		{
			Left = -1f;
			return;
		}
		if (Released)
		{
			Left = 0f;
			return;
		}
		Left = (float)value - (Time.realtimeSinceStartup - _startedAt);
		if (!(Left > 0f))
		{
			Left = 0f;
			Released = true;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(84, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Round held open for ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(value);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s - letting it end now so the XP is granted. ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Counters.RoundCracks);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" cracks this round.");
			}
			logger.LogInfo(val);
		}
	}

	internal static bool AnyAngel()
	{
		try
		{
			GameData instance = GameData.Instance;
			if ((Object)(object)instance == (Object)null || instance.AllPlayers == null)
			{
				return false;
			}
			for (int i = 0; i < instance.AllPlayers.Count; i++)
			{
				NetworkedPlayerInfo val = instance.AllPlayers[i];
				if (!((Object)(object)val == (Object)null) && !val.Disconnected && (int)val.RoleType == 4)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	internal static bool Alone()
	{
		try
		{
			GameData instance = GameData.Instance;
			if ((Object)(object)instance == (Object)null || instance.AllPlayers == null)
			{
				return false;
			}
			int num = 0;
			for (int i = 0; i < instance.AllPlayers.Count; i++)
			{
				NetworkedPlayerInfo val = instance.AllPlayers[i];
				if (!((Object)(object)val == (Object)null) && !val.Disconnected)
				{
					PlayerControl localPlayer = PlayerControl.LocalPlayer;
					if (!((Object)(object)localPlayer != (Object)null) || val.PlayerId != localPlayer.PlayerId)
					{
						num++;
					}
				}
			}
			return num == 0;
		}
		catch
		{
			return false;
		}
	}

	internal static void Note(bool over)
	{
		if (over && !_wasOver)
		{
			Suppressed++;
		}
		_wasOver = over;
	}
}
