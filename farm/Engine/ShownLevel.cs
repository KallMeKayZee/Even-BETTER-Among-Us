#nullable disable
using System;
using AmongUs.Data;
using AmongUs.Data.Player;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class ShownLevel
{
	private static int _lobby;

	private static int _announced = -1;

	private static float _seenAt = -1f;

	private static float _polledAt;

	private static bool _ours;

	private static bool _again;

	private static bool _swapped;

	private static uint _realStored;

	internal static int Value
	{
		get
		{
			if (Routine.Active)
			{
				if (LobbyRounds.PlayedHere((InnerNetClient)(object)AmongUsClient.Instance))
				{
					return 0;
				}
				int num = ((FarmConfig.AutoSpoofLevel != null) ? FarmConfig.AutoSpoofLevel.Value : 0);
				if (num <= 0 && FarmConfig.ShownLevel != null)
				{
					num = FarmConfig.ShownLevel.Value;
				}
				return Math.Max(0, Math.Min(100, num));
			}
			if (FarmConfig.ShownLevel != null)
			{
				return Math.Max(0, Math.Min(100, FarmConfig.ShownLevel.Value));
			}
			return 0;
		}
	}

	internal static void Tick()
	{
		try
		{
			TakeBack();
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup - _polledAt < 0.25f)
			{
				return;
			}
			_polledAt = realtimeSinceStartup;
			AmongUsClient instance = AmongUsClient.Instance;
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)instance == (Object)null || (Object)(object)localPlayer == (Object)null || (Object)(object)LobbyBehaviour.Instance == (Object)null || (Object)(object)ShipStatus.Instance != (Object)null || (int)((InnerNetClient)instance).GameState != 1)
			{
				_seenAt = -1f;
				_announced = -1;
				return;
			}
			if (((InnerNetClient)instance).GameId != _lobby)
			{
				_lobby = ((InnerNetClient)instance).GameId;
				_announced = -1;
				_seenAt = -1f;
			}
			if (_seenAt < 0f)
			{
				_seenAt = realtimeSinceStartup;
				_again = false;
			}
			else
			{
				if (realtimeSinceStartup - _seenAt < 0.5f)
				{
					return;
				}
				if (!_again && realtimeSinceStartup - _seenAt > 2.5f && _announced > 0)
				{
					_again = true;
					_announced = -1;
				}
				int value = Value;
				if (value == _announced)
				{
					return;
				}
				if (value == 0 && _announced <= 0)
				{
					_announced = 0;
					return;
				}
				if (value == 0 && Routine.Active)
				{
					_announced = 0;
					return;
				}
				uint num = (uint)Math.Max(0, Xp.Level - 1);
				uint num2 = ((value > 0) ? ((uint)(value - 1)) : num);
				_ours = true;
				try
				{
					localPlayer.RpcSetLevel(num2);
				}
				finally
				{
					_ours = false;
				}
				_announced = value;
				FarmConfig.Logger.LogInfo((object)((value > 0) ? $"Shown level: announced as {value} in this lobby (the account is level {num + 1})." : $"Shown level: switched off, the real level {num + 1} announced again."));
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Shown level: " + ex.Message));
		}
	}

	private static bool HeldByRoutine()
	{
		if (!Routine.Active)
		{
			return false;
		}
		return LobbyRounds.PlayedHere((InnerNetClient)(object)AmongUsClient.Instance);
	}

	internal static void Lend(string where)
	{
		if (_swapped)
		{
			return;
		}
		int value = Value;
		if (value <= 0)
		{
			return;
		}
		PlayerData player = (DataManager.IsPlayerLoaded ? DataManager.Player : null);
		PlayerStatsData val = ((player != null) ? player.Stats : null);
		if (val != null)
		{
			_realStored = val.Level;
			val.Level = (uint)(value - 1);
			_swapped = true;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(60, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Shown level: connecting as level ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(value);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" (");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(where);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("); the account is level ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<uint>(_realStored + 1);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
			}
			logger.LogInfo(val2);
		}
	}

	internal static void TakeBack()
	{
		if (!_swapped)
		{
			return;
		}
		_swapped = false;
		try
		{
			PlayerData player = (DataManager.IsPlayerLoaded ? DataManager.Player : null);
			PlayerStatsData val = ((player != null) ? player.Stats : null);
			if (val != null)
			{
				val.Level = _realStored;
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Shown level: could not put the stored level back: " + ex.Message));
		}
	}

	internal static void Apply(PlayerControl who, ref uint level)
	{
		if (_ours)
		{
			return;
		}
		int value = Value;
		if (value > 0 && !((Object)(object)who == (Object)null))
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if (!((Object)(object)localPlayer == (Object)null) && who.PlayerId == localPlayer.PlayerId)
			{
				level = (uint)(value - 1);
			}
		}
	}
}
