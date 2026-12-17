#nullable disable
using System;
using System.IO;
using AmongUs.Data;
using AmongUs.Data.Player;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class LevelRestore
{
	private static bool _loaded;

	private static bool _pending;

	private static uint _level;

	private static uint _xp;

	private static float _retryAt;

	private static bool _saidError;

	private static string RecordPath => Path.Combine(BepInEx.Paths.GameRootPath, "Better_Data", "AutoFarm", "real-level.txt");

	internal static void Tick()
	{
		bool flag = default(bool);
		try
		{
			if (!_loaded)
			{
				Load();
			}
			if (!_pending || Time.realtimeSinceStartup < _retryAt)
			{
				return;
			}
			PlayerData player = (DataManager.IsPlayerLoaded ? DataManager.Player : null);
			PlayerStatsData val = ((player != null) ? player.Stats : null);
			if (val == null)
			{
				return;
			}
			uint level = val.Level;
			if (level < _level)
			{
				val.Level = _level;
				((AbstractSaveData)player).Save();
				ManualLogSource logger = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(74, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Level restore: the stored level read ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<uint>(level + 1);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("; your real level ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<uint>(_level + 1);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" is back and saved.");
				}
				logger.LogInfo(val2);
			}
			else
			{
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(96, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Level restore: the stored level already reads ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<uint>(level + 1);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(", at or above the recorded ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<uint>(_level + 1);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" - nothing to put back.");
				}
				logger2.LogInfo(val2);
			}
			_pending = false;
			Write(spoofing: false);
		}
		catch (Exception ex)
		{
			_retryAt = Time.realtimeSinceStartup + 2f;
			if (!_saidError)
			{
				_saidError = true;
				ManualLogSource logger3 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(100, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Level restore: could not put your real level back yet (");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex.Message);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("). ");
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("The record at ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(RecordPath);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(" keeps it, and this retries.");
				}
				logger3.LogWarning(val3);
			}
		}
	}

	/// <summary>
	/// After the farm is stopped in a glitch lobby the game keeps showing the lobby's low level until it restarts or
	/// joins a public server. This puts the real level reached so far in its place (and saves it), so the account
	/// tab on the main menu reads right away. Never lowers a level.
	/// </summary>
	internal static bool ShowReal(int level)
	{
		if (level <= 1)
		{
			return true;
		}
		try
		{
			PlayerData player = (DataManager.IsPlayerLoaded ? DataManager.Player : null);
			PlayerStatsData val = ((player != null) ? player.Stats : null);
			if (val == null)
			{
				return false;
			}
			if (val.Level + 1 >= level)
			{
				return true;
			}
			uint old = val.Level + 1;
			val.Level = (uint)(level - 1);
			// The glitch lobby's pocket is not progress at the real level
			// The level table only goes so far; past it the formula overflows, so the game's own figure is kept
			int cost = (level < 299) ? BetterAmongUs.Farm.Client.XpTable.CostOf(level) : 0;
			if (cost > 0 && cost < int.MaxValue)
			{
				val.XpForNextLevel = (uint)cost;
			}
			if (val.Xp >= val.XpForNextLevel)
			{
				val.Xp = 0u;
			}
			val.SaveStats();
			foreach (AccountTab tab in Object.FindObjectsOfType<AccountTab>())
			{
				try
				{
					tab.UpdateVisuals();
				}
				catch
				{
				}
			}
			FarmConfig.Logger.LogInfo((object)$"Level shown: the game still read the glitch lobby's level {old}; your real level {level} is back on the account tab.");
			return true;
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Level shown: could not put the real level back yet: " + ex.Message));
			return false;
		}
	}

	private static void Load()
	{
		_loaded = true;
		if (!File.Exists(RecordPath))
		{
			return;
		}
		uint result = 0u;
		uint result2 = 0u;
		uint result3 = 0u;
		bool flag = false;
		string[] array = File.ReadAllLines(RecordPath);
		foreach (string text in array)
		{
			int num = text.IndexOf('=');
			if (num >= 0)
			{
				string text2 = text.Substring(0, num).Trim();
				string text3 = text.Substring(num + 1).Trim();
				switch (text2)
				{
				case "spoofing":
					flag = text3 == "1";
					break;
				case "realLevel":
					uint.TryParse(text3, out result);
					break;
				case "realXp":
					uint.TryParse(text3, out result2);
					break;
				case "gained":
					uint.TryParse(text3, out result3);
					break;
				}
			}
		}
		if (flag)
		{
			_pending = true;
			_level = result + result3;
			_xp = result2;
			FarmConfig.Logger.LogWarning((object)($"Level restore: an earlier session ended with the level spoof on. Your real level {_level + 1} is on record " + "and will be checked and put back if needed."));
		}
	}

	private static void Write(bool spoofing)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(RecordPath));
			string text = RecordPath + ".tmp";
			File.WriteAllText(text, $"spoofing={spoofing}\nrealLevel={_level}\nrealXp={_xp}\ngained=0\nwritten={DateTime.Now:s}\n");
			File.Move(text, RecordPath, overwrite: true);
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(106, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Level restore: could not mark the record done (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("); it will be checked again next launch, which is harmless.");
			}
			logger.LogWarning(val);
		}
	}
}
