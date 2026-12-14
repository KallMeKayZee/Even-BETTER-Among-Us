#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Adaptive
{
	private static float _owed;

	private static float _lastPass = -1f;

	private static bool _held;

	private static int _oldVSync;

	private static int _oldCap;

	internal const int SafeMost = 1450;

	private static float _measured;

	private static float _integral;

	private static float _lastError;

	private static float _since = -1f;

	private static float _lastLanded = -1f;

	private static float _saidAt;

	private static float _carry = float.MaxValue;

	internal static bool On
	{
		get
		{
			if (FarmConfig.SoloAdaptive != null)
			{
				return FarmConfig.SoloAdaptive.Value;
			}
			return false;
		}
	}

	internal static int Target => Mathf.Clamp(FarmConfig.SoloTargetRate.Value, 1, Solo.Safe ? 1450 : 1000000);

	internal static float Sending { get; private set; }

	internal static float Landing => _measured;

	internal static float Gap => Mathf.Max(Solo.Safe ? 25f : 0f, (float)Mathf.Clamp(FarmConfig.SoloGapMs.Value, 5, 200)) / 1000f;

	private static float Ceiling => Mathf.Min(new float[3]
	{
		(float)Target * 2f,
		Solo.Safe ? 1450f : float.MaxValue,
		_carry
	});

	internal static void Reset()
	{
		_owed = 0f;
		_lastPass = -1f;
		_measured = 0f;
		_integral = 0f;
		_lastError = 0f;
		_since = -1f;
		_lastLanded = -1f;
		Sending = 0f;
	}

	internal static void Landed(int landed, float now)
	{
		if (_since < 0f)
		{
			_since = now;
			_lastLanded = now;
			return;
		}
		float num = now - _lastLanded;
		_lastLanded = now;
		if (num <= 0f || num > 1f)
		{
			return;
		}
		float num2 = 1f - Mathf.Exp((0f - num) / 0.75f);
		_measured += ((float)landed / num - _measured) * num2;
		if (now - _since < 1.5f)
		{
			Sending = Mathf.Min((float)Target, Ceiling);
			return;
		}
		float num3 = Target;
		float num4 = num3 - _measured;
		float num5 = Mathf.Clamp(FarmConfig.AdaptiveKp.Value, 0f, 5f);
		float num6 = Mathf.Clamp(FarmConfig.AdaptiveKi.Value, 0f, 10f);
		float num7 = Mathf.Clamp(FarmConfig.AdaptiveKd.Value, 0f, 2f);
		float num8 = (num4 - _lastError) / num;
		_lastError = num4;
		float num9 = num3 + num5 * num4 + num6 * _integral + num7 * num8;
		float num10 = Mathf.Clamp(num9, num3 * 0.5f, Ceiling);
		bool flag = num9 > num10 && num4 > 0f;
		bool flag2 = num9 < num10 && num4 < 0f;
		if (!flag && !flag2)
		{
			_integral += num4 * num;
		}
		if (num6 > 0f)
		{
			_integral = Mathf.Clamp(_integral, (0f - num3) * 0.5f / num6, (Ceiling - num3) / num6 + num3 * 0.1f);
		}
		Sending = num10;
		if (now - _saidAt > 15f)
		{
			_saidAt = now;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag3 = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(73, 5, out flag3);
			if (flag3)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Adaptive rate: target ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Target);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", landing ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(_measured, "0");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", sending ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(num10, "0");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" a second (correction ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(num10 - num3, "+0;-0");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", most ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(Ceiling, "0");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
			}
			logger.LogInfo(val);
		}
	}

	internal static int Take(float now, int most)
	{
		if (_lastPass < 0f)
		{
			_lastPass = now - Gap;
		}
		_carry = (float)Math.Max(1, most) / Mathf.Max(Gap, 0.001f);
		float num = ((Sending > 0f) ? Sending : Mathf.Min((float)Target, Ceiling));
		_owed += (now - _lastPass) * num;
		_lastPass = now;
		float num2 = Mathf.Min((float)most * 2f, Mathf.Max(2f, num * 0.1f));
		if (_owed > num2)
		{
			_owed = num2;
		}
		int num3 = Mathf.Clamp(Mathf.FloorToInt(_owed), 1, Math.Max(1, most));
		_owed = Math.Max(0f, _owed - (float)num3);
		return num3;
	}

	internal static void Tick()
	{
		try
		{
			if (On && Solo.Farming && Farm.Armed && !Lock.Inert)
			{
				if (!_held)
				{
					_held = true;
					_oldVSync = QualitySettings.vSyncCount;
					_oldCap = Application.targetFrameRate;
					ManualLogSource logger = FarmConfig.Logger;
					bool flag = default(bool);
					BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(113, 4, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Adaptive rate: aiming for ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Target);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" cracks a second. VSync off and frame rate capped at ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(FarmConfig.AdaptiveFps.Value);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" while it runs (was VSync ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_oldVSync);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", cap ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_oldCap);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
					}
					logger.LogInfo(val);
				}
				if (QualitySettings.vSyncCount != 0)
				{
					QualitySettings.vSyncCount = 0;
				}
				int num = Mathf.Clamp(FarmConfig.AdaptiveFps.Value, 30, 1000);
				if (Application.targetFrameRate != num)
				{
					Application.targetFrameRate = num;
				}
			}
			else if (_held)
			{
				_held = false;
				QualitySettings.vSyncCount = _oldVSync;
				Application.targetFrameRate = _oldCap;
				Reset();
				FarmConfig.Logger.LogInfo((object)"Adaptive rate: frame pacing put back.");
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Adaptive rate could not set the frame pacing: " + ex.Message));
		}
	}
}
