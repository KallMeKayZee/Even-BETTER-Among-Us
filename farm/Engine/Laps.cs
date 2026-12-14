#nullable disable
using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Laps
{
	internal sealed class Lap
	{
		internal int Number;

		internal int Xp;

		internal int Levels;

		internal int Seconds;
	}

	private const int Keep = 50;

	internal static readonly List<Lap> All = new List<Lap>();

	private static int _xpAt;

	private static int _levelAt;

	private static float _startedAt = -1f;

	internal static void NewRun()
	{
		All.Clear();
		Mark();
	}

	private static void Mark()
	{
		_xpAt = Xp.SessionXp;
		_levelAt = Xp.DrainedLevels;
		_startedAt = Time.realtimeSinceStartup;
	}

	internal static void Finished(int number)
	{
		try
		{
			if (_startedAt < 0f)
			{
				Mark();
				return;
			}
			Lap lap = new Lap
			{
				Number = number,
				Xp = Math.Max(0, Xp.SessionXp - _xpAt),
				Levels = Math.Max(0, Xp.DrainedLevels - _levelAt),
				Seconds = Mathf.RoundToInt(Time.realtimeSinceStartup - _startedAt)
			};
			All.Add(lap);
			while (All.Count > 50)
			{
				All.RemoveAt(0);
			}
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(26, 4, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Cycle ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(lap.Number);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(": ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(lap.Xp, "N0");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" XP, ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(lap.Levels);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" level(s), ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(lap.Seconds);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s.");
			}
			logger.LogInfo(val);
			Mark();
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not record the cycle: " + ex.Message));
		}
	}

	internal static void Write(StringBuilder sb)
	{
		sb.Append('[');
		for (int i = 0; i < All.Count; i++)
		{
			Lap lap = All[i];
			if (i > 0)
			{
				sb.Append(',');
			}
			sb.Append('[').Append(lap.Number).Append(',')
				.Append(lap.Xp)
				.Append(',')
				.Append(lap.Levels)
				.Append(',')
				.Append(lap.Seconds)
				.Append(']');
		}
		sb.Append(']');
	}
}
