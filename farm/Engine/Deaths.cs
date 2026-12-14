#nullable disable
using System;
using System.Collections.Generic;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Deaths
{
	private static readonly Dictionary<int, bool> Known = new Dictionary<int, bool>();

	private static readonly HashSet<int> Disagreed = new HashSet<int>();

	private static float _nextBodyScan;

	internal static void NewRound()
	{
		Known.Clear();
		Disagreed.Clear();
		_nextBodyScan = 0f;
	}

	internal static void Tick()
	{
		try
		{
			WatchFlags();
			if (!(Time.time < _nextBodyScan))
			{
				_nextBodyScan = Time.time + 1f;
				WatchBodies();
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(29, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not check who is dead: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}

	private static void WatchFlags()
	{
		GameData instance = GameData.Instance;
		if ((Object)(object)instance == (Object)null || instance.AllPlayers == null)
		{
			return;
		}
		bool flag = default(bool);
		for (int i = 0; i < instance.AllPlayers.Count; i++)
		{
			NetworkedPlayerInfo val = instance.AllPlayers[i];
			if ((Object)(object)val == (Object)null || val.Disconnected)
			{
				continue;
			}
			byte playerId = val.PlayerId;
			bool isDead = val.IsDead;
			if (!Known.TryGetValue(playerId, out var value))
			{
				Known[playerId] = isDead;
			}
			else
			{
				if (value == isDead)
				{
					continue;
				}
				Known[playerId] = isDead;
				if (isDead)
				{
					ManualLogSource logger = FarmConfig.Logger;
					BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(59, 3, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("DEATH: ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Snapshot.NameOf(val.Object));
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" is now dead on THIS client. ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Since(playerId));
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" Round cracks so far: ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Counters.RoundCracks);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
					}
					logger.LogWarning(val2);
				}
				else
				{
					ManualLogSource logger2 = FarmConfig.Logger;
					BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(59, 1, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("DEATH UNDONE: ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Snapshot.NameOf(val.Object));
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" was dead on this client and is not any more.");
					}
					logger2.LogWarning(val2);
				}
			}
		}
	}

	private static void WatchBodies()
	{
		Il2CppArrayBase<DeadBody> val = Object.FindObjectsOfType<DeadBody>();
		if (val == null)
		{
			return;
		}
		GameData instance = GameData.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return;
		}
		bool flag = default(bool);
		for (int i = 0; i < val.Length; i++)
		{
			DeadBody val2 = val[i];
			if ((Object)(object)val2 == (Object)null)
			{
				continue;
			}
			byte parentId = val2.ParentId;
			if (Disagreed.Contains(parentId))
			{
				continue;
			}
			NetworkedPlayerInfo playerById = instance.GetPlayerById(parentId);
			if (!((Object)(object)playerById == (Object)null) && !playerById.IsDead)
			{
				Disagreed.Add(parentId);
				ManualLogSource logger = FarmConfig.Logger;
				BepInExErrorLogInterpolatedStringHandler val3 = new BepInExErrorLogInterpolatedStringHandler(232, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("DESYNC: there is a body on the floor for ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Snapshot.NameOf(playerById.Object));
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(", but this client still ");
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("has them ALIVE (IsDead=false). The rest of the lobby has almost certainly buried them. ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Since(parentId));
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(" Everything this plugin decides about them from here is running on a stale flag.");
				}
				logger.LogError(val3);
			}
		}
	}

	private static string Since(int playerId)
	{
		float num = Farm.SinceMurderAt(playerId);
		if (!(num < 0f))
		{
			return $"Last murder sent at them from this client {num:0.00}s ago.";
		}
		return "No murder was sent at them from this client this round.";
	}
}
