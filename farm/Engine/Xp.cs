#nullable disable
using System;
using AmongUs.Data;
using AmongUs.Data.Player;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Xp
{
	private static int _sessionFromLevel;

	private static float _firstGrantAt;

	private static float _lastGrantAt;

	private static int _beforeLevel;

	private static int _beforeXp;

	private static int _beforeForNext;

	private static int _lastGlLevel;

	private const int Recent = 5;

	private static readonly int[] _recentXp = new int[5];

	private static readonly int[] _recentCracks = new int[5];

	private static int _recentFilled;

	private static int _recentNext;

	private static int _seenXp = -1;

	private static int _seenLevel = -1;

	private static int _seenForNext;

	private static int _cracksAtLastGrant;

	internal static int LastGrant { get; private set; }

	internal static int LastGrantCracks { get; private set; }

	internal static int LastOldLevel { get; private set; }

	internal static int LastNewLevel { get; private set; }

	internal static int SessionXp { get; private set; }

	internal static int SessionGrants { get; private set; }

	internal static int SessionLevels
	{
		get
		{
			if (_sessionFromLevel > 0)
			{
				return Math.Max(0, RealLevel - _sessionFromLevel);
			}
			return 0;
		}
	}

	internal static int Level { get; private set; }

	internal static int CurrentXp { get; private set; }

	internal static int XpForNextLevel { get; private set; }

	private static int Floor => FarmConfig.GlitchLevelFloor?.Value ?? 101;

	internal static bool Glitched { get; private set; }

	internal static int RealLevel { get; private set; }

	internal static int Pocket { get; private set; }

	internal static float PerCrack
	{
		get
		{
			if (LastGrantCracks <= 0)
			{
				return 0f;
			}
			return (float)LastGrant / (float)LastGrantCracks;
		}
	}

	internal static float RecentPerCrack
	{
		get
		{
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < _recentFilled; i++)
			{
				num += _recentXp[i];
				num2 += _recentCracks[i];
			}
			if (num2 <= 0)
			{
				return PerCrack;
			}
			return (float)num / (float)num2;
		}
	}

	internal static float PerMinute
	{
		get
		{
			if (SessionGrants <= 0 || _firstGrantAt <= 0f)
			{
				return 0f;
			}
			float num = (_lastGrantAt - _firstGrantAt) / 60f;
			if (num < 0.001f)
			{
				return 0f;
			}
			return (float)SessionXp / num;
		}
	}

	internal static int Carried { get; private set; }

	internal static int DrainedLevels => Carried + (Glitched ? Math.Max(0, Level - GlitchBase) : 0);

	/// <summary>
	/// The level the glitch lobby started at. It used to always be 1, but the server can also hand a glitch lobby
	/// a higher level to start from (it kept doing so at 100), and those levels were never earned here.
	/// </summary>
	internal static int GlitchBase { get; private set; } = 1;

	internal static void Read()
	{
		try
		{
			PlayerData player = (DataManager.IsPlayerLoaded ? DataManager.Player : null);
			PlayerStatsData val = ((player != null) ? player.Stats : null);
			if (val == null)
			{
				return;
			}
			Level = (int)(val.Level + 1);
			CurrentXp = (int)val.Xp;
			XpForNextLevel = (int)val.XpForNextLevel;
			Bank.Balance(CurrentXp, Level, XpForNextLevel);
			bool flag = Level > 0 && Level < Floor;
			if (flag)
			{
				int game = CurrentGame();
				if (game != 0)
				{
					_glitchGame = game;
				}
			}
			else if (Glitched && _glitchGame != 0 && CurrentGame() == _glitchGame)
			{
				// A long drain takes the glitch lobby's level past the floor (above 100); it is still the same
				// glitch lobby, so it stays glitched until it is left
				flag = true;
			}
			Pocket = (flag ? CurrentXp : 0);
			if (_seenXp < 0)
			{
				_seenXp = CurrentXp;
				_seenLevel = Level;
				_seenForNext = XpForNextLevel;
				_cracksAtLastGrant = Counters.SessionCracks;
				Glitched = flag;
				RealLevel = ((!flag) ? Level : 0);
				if (flag)
				{
					GlitchBase = Math.Max(1, Level);
					_lastGlLevel = Level;
					FarmConfig.Logger.LogWarning((object)($"Started in a glitch lobby - the account reads as level {Level}. The real " + "level is unknown until a normal lobby is seen, and nothing earned here can be measured against it."));
				}
				return;
			}
			if (flag != Glitched)
			{
				if (flag)
				{
					Entered();
				}
				else
				{
					Left();
				}
				_seenXp = CurrentXp;
				_seenLevel = Level;
				_seenForNext = XpForNextLevel;
				_cracksAtLastGrant = Counters.SessionCracks;
				Glitched = flag;
				return;
			}
			if (!flag)
			{
				if (RealLevel > Level)
				{
					FarmConfig.Logger.LogWarning((object)($"The account reads as level {Level}; the count kept through the glitch lobbies had reached {RealLevel}. {RealLevel - Level} of those level(s) never reached " + "the account - taking the account's figure."));
				}
				if (Carried > 0)
				{
					ManualLogSource logger = FarmConfig.Logger;
					bool flag2 = default(bool);
					BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(80, 4, out flag2);
					if (flag2)
					{
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Level confirmed at ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Level);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(". The estimate had ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Carried);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" drained level(s) on top of ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(RealLevel);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(", so it read ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(RealLevel + Carried);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
					}
					logger.LogInfo(val2);
				}
				RealLevel = Level;
				Carried = 0;
				if (_sessionFromLevel <= 0 && RealLevel > 0)
				{
					_sessionFromLevel = RealLevel;
				}
			}
			else
			{
				CarryGlitchLevels();
			}
			if (Level == _seenLevel && CurrentXp == _seenXp)
			{
				return;
			}
			int num = ((Level == _seenLevel) ? (CurrentXp - _seenXp) : (_seenForNext - _seenXp + CurrentXp));
			int num2 = Level - _seenLevel;
			_seenXp = CurrentXp;
			_seenLevel = Level;
			_seenForNext = XpForNextLevel;
			if (num > 0)
			{
				if (num2 < 0 || num2 > 2)
				{
					FarmConfig.Logger.LogWarning((object)($"Account level re-stated as {Level} (was {Level - num2}) - that is not a " + "round's payout, so it is not counted. Measuring from the new reading. Any XP earned while the level reads something other than the account's own is invisible to this client until the real figure comes back."));
				}
				else
				{
					Granted(num, Level - num2, Level, num2 > 1);
				}
			}
		}
		catch
		{
		}
	}

	private static void CarryGlitchLevels()
	{
		if (Level < _lastGlLevel)
		{
			Carried += Math.Max(0, _lastGlLevel - GlitchBase);
			GlitchBase = Math.Max(1, Level);
		}
		_lastGlLevel = Level;
	}

	private static void Entered()
	{
		_lastGlLevel = Level;
		GlitchBase = Math.Max(1, Level);
		_beforeLevel = _seenLevel;
		_beforeXp = _seenXp;
		_beforeForNext = _seenForNext;
		FarmConfig.Logger.LogInfo((object)($"Glitch lobby: the account now reads as level {Level}, holding level {_beforeLevel} ({_beforeXp}/{_beforeForNext}) as the real standing. Grants earned here are still " + "counted; the level shown in the client stays the account's own."));
	}

	private static int _glitchGame;

	// The lobby the client is connected to right now, or 0
	private static int CurrentGame()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNet.InnerNetClient)instance).AmConnected)
			{
				return 0;
			}
			return ((InnerNet.InnerNetClient)instance).GameId;
		}
		catch
		{
			return 0;
		}
	}

	private static void Left()
	{
		_glitchGame = 0;
		Bank.Left();
		_lastGlLevel = 0;
		Pocket = 0;
		if (_beforeLevel <= 0)
		{
			FarmConfig.Logger.LogInfo((object)($"Out of the glitch lobby - the account reads as level {Level} again. Nothing was " + "held from before it."));
			return;
		}
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(71, 4, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Out of the glitch lobby: level ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_beforeLevel);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" -> ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Level);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". ");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("The session counted ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(SessionXp);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" over ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(SessionGrants);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" grants.");
		}
		logger.LogInfo(val);
		_beforeLevel = 0;
	}

	internal static void WriteXp(int delta)
	{
		try
		{
			PlayerData player = (DataManager.IsPlayerLoaded ? DataManager.Player : null);
			PlayerStatsData val = ((player != null) ? player.Stats : null);
			if (val == null)
			{
				FarmConfig.Logger.LogWarning((object)"XP TEST: no stats yet.");
				return;
			}
			int xp = (int)val.Xp;
			int value = (int)(val.Level + 1);
			int xpForNextLevel = (int)val.XpForNextLevel;
			int num = xp + delta;
			if (num < 0)
			{
				num = 0;
			}
			val.Xp = (uint)num;
			val.SaveStats();
			int xp2 = (int)val.Xp;
			FarmConfig.Logger.LogWarning((object)($"XP TEST: level {value}, xp {xp}/{xpForNextLevel}. Wrote {num} ({((delta >= 0) ? "+" : "")}{delta}), reads back {xp2}, SaveStats called. Finish a round and read the next grant's OldLevel - " + "if it comes back one higher than {level}, the write held."));
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExErrorLogInterpolatedStringHandler val2 = new BepInExErrorLogInterpolatedStringHandler(16, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("XP TEST failed: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger.LogError(val2);
		}
	}

	internal static void LeftServer()
	{
		if (Pocket != 0)
		{
			Pocket = 0;
			FarmConfig.Logger.LogInfo((object)"Left the server - the pocket is cleared; it belonged to that lobby.");
		}
	}

	internal static void Granted(int grantedXp, int oldLevel, int newLevel, bool approximate = false)
	{
		LastGrant = grantedXp;
		LastOldLevel = oldLevel;
		LastNewLevel = newLevel;
		LastGrantCracks = Counters.SessionCracks - _cracksAtLastGrant;
		_cracksAtLastGrant = Counters.SessionCracks;
		Bank.Grant(grantedXp, oldLevel, newLevel, LastGrantCracks, Glitched);
		SessionXp += grantedXp;
		SessionGrants++;
		if (LastGrantCracks > 0)
		{
			_recentXp[_recentNext] = grantedXp;
			_recentCracks[_recentNext] = LastGrantCracks;
			_recentNext = (_recentNext + 1) % 5;
			if (_recentFilled < 5)
			{
				_recentFilled++;
			}
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (_firstGrantAt <= 0f)
		{
			_firstGrantAt = realtimeSinceStartup;
		}
		_lastGrantAt = realtimeSinceStartup;
		string text = ((LastGrantCracks > 0) ? $"{(float)grantedXp / (float)LastGrantCracks:0.###} XP per crack" : "no cracks this round");
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(97, 9, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("XP GRANTED: ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(grantedXp);
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(approximate ? " (approx - more than one level at once)" : "");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" ");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("for ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(LastGrantCracks);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" cracks since the last grant - ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". ");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Level ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(oldLevel);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" -> ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(newLevel);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". ");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Session: ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(SessionXp);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" XP over ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(SessionGrants);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" grants, ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(PerMinute, "0");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" XP/min.");
		}
		logger.LogInfo(val);
	}
}
