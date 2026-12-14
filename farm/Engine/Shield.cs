#nullable disable
using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Shield
{
	private static readonly Dictionary<int, float> RunStarted = new Dictionary<int, float>();

	private static readonly Dictionary<int, float> Latest = new Dictionary<int, float>();

	private static readonly Dictionary<int, int> Removals = new Dictionary<int, int>();

	private const float FallbackDuration = 10f;

	private static float _duration = 10f;

	private static bool _read;

	private const float Bridge = 0.3f;

	private static readonly Dictionary<int, float> LostAt = new Dictionary<int, float>();

	private static int _gapCount;

	private static float _gapTotal;

	private static float _gapWorst;

	private static float _gapBest = 999f;

	internal static int RemovalsOf(int playerId)
	{
		if (!Removals.TryGetValue(playerId, out var value))
		{
			return 0;
		}
		return value;
	}

	internal static void Up(int playerId, bool ours)
	{
		float time = Time.time;
		if ((!ours || !RunStarted.ContainsKey(playerId) || !LostAt.TryGetValue(playerId, out var value) || !(time - value <= 0.3f)) && !Latest.ContainsKey(playerId))
		{
			RunStarted[playerId] = time;
		}
		Latest[playerId] = time;
		NoteGap(playerId);
	}

	internal static void Down(int playerId)
	{
		Latest.Remove(playerId);
		Removals[playerId] = RemovalsOf(playerId) + 1;
		LostAt[playerId] = Time.time;
	}

	internal static void Forget(int playerId)
	{
		Latest.Remove(playerId);
		RunStarted.Remove(playerId);
	}

	internal static void NoteGap(int playerId)
	{
		if (!LostAt.TryGetValue(playerId, out var value))
		{
			return;
		}
		LostAt.Remove(playerId);
		float num = Time.time - value;
		if (!(num <= 0f) && !(num > 5f))
		{
			_gapCount++;
			_gapTotal += num;
			if (num > _gapWorst)
			{
				_gapWorst = num;
			}
			if (num < _gapBest)
			{
				_gapBest = num;
			}
			if (_gapCount % 25 == 0)
			{
				float num2 = _gapTotal / (float)_gapCount;
				FarmConfig.Logger.LogInfo((object)("ANGEL ROUND TRIP over " + _gapCount + " cracks: best " + (int)(_gapBest * 1000f) + "ms, average " + (int)(num2 * 1000f) + "ms, worst " + (int)(_gapWorst * 1000f) + "ms. Shield delay is " + FarmConfig.MinShieldAgeMs.Value + "ms - set it at or above the worst figure to stop a crack overtaking its own shield on the victim's machine."));
			}
		}
	}

	internal static void ForgetGaps()
	{
		LostAt.Clear();
		_gapCount = 0;
		_gapTotal = 0f;
		_gapWorst = 0f;
		_gapBest = 999f;
	}

	internal static void NewRound()
	{
		RunStarted.Clear();
		Latest.Clear();
		Removals.Clear();
		ForgetGaps();
		_read = false;
	}

	internal static float Duration()
	{
		if (_read)
		{
			return _duration;
		}
		_read = true;
		_duration = 10f;
		bool flag = default(bool);
		try
		{
			GameOptionsManager instance = GameOptionsManager.Instance;
			IGameOptions val = ((instance == null) ? null : instance.currentGameOptions);
			if (val != null)
			{
				float num = val.GetFloat((FloatOptionNames)1100);
				if (num > 0.01f)
				{
					_duration = num;
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(40, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not read the protection duration: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val2);
		}
		ManualLogSource logger2 = FarmConfig.Logger;
		BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(217, 9, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Shield duration for this round: ");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<float>(_duration, "0.0");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("s. ");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Impostors see protect: ");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<bool>(ImpostorsSeeShields());
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(". ");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Kill cooldown: ");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<float>(KillCooldown(), "0.0");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("s");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>((KillCooldown() > 0.01f) ? " - THIS IS THE RATE LIMIT, set it to 0 to farm at full speed" : " - no limit, one protect is one crack");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(". ");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Angel cooldown: ");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<float>(AngelCooldown(), "0.0");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("s");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>((AngelCooldown() > 0.01f) ? " - the angel cannot re-shield faster than this, so it is the farm's real ceiling" : " - no limit, the angel can re-shield on the crack");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(". ");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Shield delay: ");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>((int)(MinAge() * 1000f));
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("ms before a shield may be cracked ");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("(");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(FarmConfig.MinShieldAgeMs.Value);
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("ms floor + ");
			((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>((int)(MinAge() * 1000f - (float)FarmConfig.MinShieldAgeMs.Value));
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("ms ping) ");
			((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("- the ping half is not yours to tune, the floor is.");
		}
		logger2.LogInfo(val3);
		return _duration;
	}

	internal static float KillCooldown()
	{
		try
		{
			GameOptionsManager instance = GameOptionsManager.Instance;
			IGameOptions val = ((instance == null) ? null : instance.currentGameOptions);
			if (val == null)
			{
				return -1f;
			}
			return val.GetFloat((FloatOptionNames)1);
		}
		catch
		{
			return -1f;
		}
	}

	internal static float AngelCooldown()
	{
		try
		{
			GameOptionsManager instance = GameOptionsManager.Instance;
			IGameOptions val = ((instance == null) ? null : instance.currentGameOptions);
			if (val == null)
			{
				return -1f;
			}
			return val.GetFloat((FloatOptionNames)1101);
		}
		catch
		{
			return -1f;
		}
	}

	internal static bool ImpostorsSeeShields()
	{
		try
		{
			GameOptionsManager instance = GameOptionsManager.Instance;
			IGameOptions val = ((instance == null) ? null : instance.currentGameOptions);
			if (val == null)
			{
				return true;
			}
			return val.GetBool((BoolOptionNames)1100);
		}
		catch
		{
			return true;
		}
	}

	internal static float Margin()
	{
		float num = (float)FarmConfig.ExpiryMarginMs.Value / 1000f;
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance != (Object)null && ((InnerNetClient)instance).Ping > 0)
			{
				num += (float)((InnerNetClient)instance).Ping / 1000f;
			}
		}
		catch
		{
		}
		return num;
	}

	internal static float Remaining(int playerId, out bool known)
	{
		if (!Latest.TryGetValue(playerId, out var value))
		{
			known = false;
			return 0f;
		}
		known = true;
		return Duration() - (Time.time - value);
	}

	internal static bool IsProtected(PlayerControl player)
	{
		if ((Object)(object)player == (Object)null)
		{
			return false;
		}
		try
		{
			int protectedByGuardianId = player.protectedByGuardianId;
			return protectedByGuardianId >= 0 && protectedByGuardianId < 128;
		}
		catch
		{
			return false;
		}
	}

	internal static string LastSeen(int playerId)
	{
		if (!Latest.TryGetValue(playerId, out var value))
		{
			return "no protect ever seen on them this round";
		}
		return $"last protect seen {Time.time - value:0.00}s ago";
	}

	internal static float StartedAt(int playerId)
	{
		if (!Latest.TryGetValue(playerId, out var value))
		{
			return -1f;
		}
		return value;
	}

	internal static float AgeOf(int playerId)
	{
		if (!Latest.ContainsKey(playerId))
		{
			return -1f;
		}
		if (!RunStarted.TryGetValue(playerId, out var value))
		{
			return -1f;
		}
		return Time.time - value;
	}

	internal static float MinAge()
	{
		float num = (float)FarmConfig.MinShieldAgeMs.Value / 1000f;
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance != (Object)null && ((InnerNetClient)instance).Ping > 0)
			{
				num += (float)((InnerNetClient)instance).Ping / 2000f;
			}
		}
		catch
		{
		}
		return num;
	}

	internal static bool SafeToCrack(int playerId, out float remaining, out bool known)
	{
		remaining = Remaining(playerId, out known);
		if (!known || remaining <= Margin())
		{
			return false;
		}
		return AgeOf(playerId) >= MinAge();
	}
}
