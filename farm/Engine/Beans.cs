#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Beans
{
	private static int _roundsSinceGrant;

	private static float _lastGrantAt;

	private static float _firstGrantAt;

	private static float _roundSeconds;

	internal static int Balance { get; private set; } = -1;

	internal static int LastGrant { get; private set; }

	internal static int LastGrantRounds { get; private set; }

	internal static float LastGrantSeconds { get; private set; }

	internal static int SessionBeans { get; private set; }

	internal static int SessionGrants { get; private set; }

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
			return (float)SessionBeans / num;
		}
	}

	internal static float PerRound
	{
		get
		{
			if (LastGrantRounds <= 0)
			{
				return 0f;
			}
			return (float)LastGrant / (float)LastGrantRounds;
		}
	}

	internal static float LastGrantRoundSeconds { get; private set; }

	/// <summary>Stop: the session count starts again from the balance the account has now.</summary>
	internal static void ResetSession()
	{
		SessionBeans = 0;
		SessionGrants = 0;
		_firstGrantAt = 0f;
	}

	internal static void RoundEnded()
	{
		_roundsSinceGrant++;
		float elapsed = Round.Elapsed;
		if (elapsed > 0f)
		{
			_roundSeconds += elapsed;
		}
	}

	internal static void Read()
	{
		try
		{
			InventoryManager instance = DestroyableSingleton<InventoryManager>.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return;
			}
			int unusedBeans = instance.UnusedBeans;
			if (Balance < 0)
			{
				Balance = unusedBeans;
			}
			else
			{
				if (unusedBeans == Balance)
				{
					return;
				}
				int num = unusedBeans - Balance;
				Balance = unusedBeans;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val;
				if (num < 0)
				{
					ManualLogSource logger = FarmConfig.Logger;
					val = new BepInExInfoLogInterpolatedStringHandler(28, 2, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Beans spent: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(-num);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Balance now ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Balance);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
					}
					logger.LogInfo(val);
					_roundsSinceGrant = 0;
					_roundSeconds = 0f;
					return;
				}
				float realtimeSinceStartup = Time.realtimeSinceStartup;
				LastGrant = num;
				LastGrantRounds = _roundsSinceGrant;
				LastGrantRoundSeconds = _roundSeconds;
				LastGrantSeconds = ((_lastGrantAt > 0f) ? (realtimeSinceStartup - _lastGrantAt) : 0f);
				SessionBeans += num;
				SessionGrants++;
				_roundsSinceGrant = 0;
				_roundSeconds = 0f;
				if (_firstGrantAt <= 0f)
				{
					_firstGrantAt = realtimeSinceStartup;
				}
				_lastGrantAt = realtimeSinceStartup;
				string text = ((LastGrantRounds > 0) ? $"{(float)num / (float)LastGrantRounds:0.##} per round" : "no round finished since the last grant - this did not come from a round ending");
				ManualLogSource logger2 = FarmConfig.Logger;
				val = new BepInExInfoLogInterpolatedStringHandler(146, 10, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("BEANS GRANTED: ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" for ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(LastGrantRounds);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" round(s), ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(LastGrantRoundSeconds, "0.0");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s of actual round time ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("(");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(LastGrantSeconds, "0.0");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s wall clock) - ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>((LastGrantRoundSeconds > 0.1f) ? ((float)num / LastGrantRoundSeconds).ToString("0.00") : "?");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" per second in round. ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Balance ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Balance);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Session: ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(SessionBeans);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" beans over ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(SessionGrants);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" grants, ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(PerMinute, "0");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" beans/min.");
				}
				logger2.LogInfo(val);
			}
		}
		catch
		{
		}
	}
}
