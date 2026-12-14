#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;

namespace BetterAmongUs.Farm;

internal static class Bank
{
	private static int _lastBalance = -1;

	private static bool _said;

	private static bool _saidSpent;

	internal static int Outside { get; private set; }

	internal static int Inside { get; private set; }

	internal static int FreeLevels { get; private set; }

	internal static int PaidLevels { get; private set; }

	internal static int CracksInside { get; private set; }

	internal static int EverSpent { get; private set; }

	internal static int Peak { get; private set; }

	internal static void Reset()
	{
		Outside = 0;
		Inside = 0;
		FreeLevels = 0;
		PaidLevels = 0;
		CracksInside = 0;
		EverSpent = 0;
		Peak = 0;
		_lastBalance = -1;
		_said = false;
		_saidSpent = false;
		FarmConfig.Logger.LogInfo((object)"Bank: counting again from zero.");
	}

	internal static void Balance(int now, int level, int forNext)
	{
		try
		{
			if (now > Peak)
			{
				Peak = now;
			}
			if (_lastBalance >= 0 && now < _lastBalance)
			{
				int num = _lastBalance - now;
				EverSpent += num;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(135, 5, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("BANK: the balance FELL by ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num, "N0");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" (");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_lastBalance, "N0");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" -> ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(now, "N0");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(") at level ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(level);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("next level costing ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(forNext, "N0");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". The server does spend the standing, so there is a price to work with.");
				}
				logger.LogWarning(val);
			}
			else if (!_saidSpent && _lastBalance >= 0 && Peak > 50000 && forNext > 0 && Peak > forNext * 20)
			{
				_saidSpent = true;
				FarmConfig.Logger.LogInfo((object)($"Bank: the balance has reached {Peak:N0} against a next level costing {forNext:N0} " + "and has never fallen. On everything seen so far the standing is not spendable."));
			}
			_lastBalance = now;
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Bank: " + ex.Message));
		}
	}

	internal static void Grant(int xp, int oldLevel, int newLevel, int cracks, bool glitched)
	{
		try
		{
			int num = Math.Max(0, newLevel - oldLevel);
			if (!glitched)
			{
				Outside += xp;
				return;
			}
			Inside += xp;
			CracksInside += Math.Max(0, cracks);
			if (cracks > 0)
			{
				PaidLevels += num;
			}
			else
			{
				FreeLevels += num;
			}
			if (!_said && FreeLevels >= 5 && Outside > 0)
			{
				_said = true;
				FarmConfig.Logger.LogWarning((object)($"BANK: {FreeLevels} level(s) gained in this glitch lobby with no cracks behind them, while {Outside:N0} XP was earned outside one. If this keeps climbing without cracking, " + "XP earned elsewhere IS being spent here and the farm can be rebuilt around it."));
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Bank: " + ex.Message));
		}
	}

	internal static string Verdict()
	{
		if (Outside == 0 && Inside == 0)
		{
			return "nothing counted yet";
		}
		int freeLevels = FreeLevels;
		int paidLevels = PaidLevels;
		string text = ((EverSpent > 0) ? $" Balance spent {EverSpent:N0} so far (peak {Peak:N0})." : $" Balance never fell (peak {Peak:N0}), so the standing looks unspendable.");
		if (freeLevels == 0)
		{
			return $"no free levels. {Outside:N0} XP earned outside, {paidLevels} level(s) inside, all paid for by {CracksInside:N0} cracks." + text;
		}
		return $"{freeLevels} free level(s) inside against {paidLevels} paid, {Outside:N0} XP banked outside, {CracksInside:N0} cracks inside." + text;
	}

	internal static void Left()
	{
		if (Outside != 0 || Inside != 0)
		{
			FarmConfig.Logger.LogInfo((object)("Bank: " + Verdict()));
		}
	}
}
