#nullable disable
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Cycle
{
	private const int Keep = 5;

	private static readonly float[] Laps = new float[5];

	private static int _at;

	private static int _count;

	private static float _lastStart = -1f;

	internal static float Seconds
	{
		get
		{
			if (_count == 0)
			{
				return 0f;
			}
			float num = 0f;
			for (int i = 0; i < _count; i++)
			{
				num += Laps[i];
			}
			return num / (float)_count;
		}
	}

	internal static int Laps_ => _count;

	internal static void RoundStarted()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (_lastStart >= 0f)
		{
			float num = realtimeSinceStartup - _lastStart;
			if (num > 0.5f && num < 600f)
			{
				Laps[_at] = num;
				_at = (_at + 1) % 5;
				if (_count < 5)
				{
					_count++;
				}
			}
		}
		_lastStart = realtimeSinceStartup;
	}

	internal static void NewSession()
	{
		_at = 0;
		_count = 0;
		_lastStart = -1f;
	}
}
