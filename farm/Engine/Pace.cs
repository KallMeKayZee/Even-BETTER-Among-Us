#nullable disable
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Pace
{
	private const float Window = 4f;

	private const float Step = 0.05f;

	private const int Slots = 128;

	private static readonly float[] At = new float[128];

	private static readonly int[] CrackAt = new int[128];

	private static readonly int[] ProtectAt = new int[128];

	private static int _filled;

	private static int _next;

	private static float _sampledAt = -1f;

	private static float _reportedAt;

	private static int _reportedProtects;

	internal static float CrackRate { get; private set; }

	internal static float ProtectRate { get; private set; }

	internal static float BestCrackRate { get; private set; }

	internal static float BestProtectRate { get; private set; }

	internal static float RoundXp => (float)Counters.RoundCracks * Xp.RecentPerCrack;

	internal static float XpRate => CrackRate * Xp.RecentPerCrack * 60f;

	internal static void Tick()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (_sampledAt >= 0f && realtimeSinceStartup - _sampledAt < 0.05f)
		{
			return;
		}
		_sampledAt = realtimeSinceStartup;
		int next = _next;
		At[next] = realtimeSinceStartup;
		CrackAt[next] = Counters.SessionCracks;
		ProtectAt[next] = Counters.SessionProtects;
		_next = (_next + 1) % 128;
		if (_filled < 128)
		{
			_filled++;
		}
		int num = next;
		for (int i = 1; i < _filled; i++)
		{
			int num2 = (next - i + 128) % 128;
			if (realtimeSinceStartup - At[num2] > 4f)
			{
				break;
			}
			num = num2;
		}
		float num3 = realtimeSinceStartup - At[num];
		if (num3 < 0.001f)
		{
			return;
		}
		int num4 = CrackAt[next] - CrackAt[num];
		int num5 = ProtectAt[next] - ProtectAt[num];
		if (num4 < 0 || num5 < 0)
		{
			Forget();
			return;
		}
		CrackRate = (float)num4 / num3;
		ProtectRate = (float)num5 / num3;
		if (!(num3 < 1f))
		{
			if (CrackRate > BestCrackRate)
			{
				BestCrackRate = CrackRate;
			}
			if (ProtectRate > BestProtectRate)
			{
				BestProtectRate = ProtectRate;
			}
			Report(realtimeSinceStartup);
		}
	}

	private static void Report(float now)
	{
		if (!(now - _reportedAt < 15f))
		{
			int sessionProtects = Counters.SessionProtects;
			if (sessionProtects == _reportedProtects)
			{
				_reportedAt = now;
				return;
			}
			_reportedAt = now;
			_reportedProtects = sessionProtects;
			int num = Counters.RoundRemovals - Counters.RoundCracks;
			FarmConfig.Logger.LogInfo((object)("FARM PACE: " + CrackRate.ToString("0.0") + " cracks/sec, " + ProtectRate.ToString("0.0") + " shields/sec. This round: " + Counters.RoundCracks + " cracks, " + Counters.RoundProtects + " shields, " + num + " torn down with no murder behind them" + ((num > Counters.RoundCracks && Counters.RoundProtects > 50) ? " - MORE THAN THE CRACKS: the farm is fighting its own expiries" : "") + ". Best " + BestCrackRate.ToString("0.0") + "/sec."));
		}
	}

	private static void Forget()
	{
		_filled = 0;
		_next = 0;
		_sampledAt = -1f;
		CrackRate = 0f;
		ProtectRate = 0f;
	}

	internal static void ResetSession()
	{
		Forget();
		BestCrackRate = 0f;
		BestProtectRate = 0f;
	}
}
