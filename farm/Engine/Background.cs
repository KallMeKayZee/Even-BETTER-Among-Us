#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Background
{
	private static int _frames;

	private static float _windowStart;

	private static bool _windowFocused = true;

	private static float _lastAssert;

	private static bool _announced;

	internal const int MenuFpsLeast = 10;

	internal const int MenuFpsMost = 720;

	internal const int MenuFpsOpenMost = 9999;

	private static int _capBeforeMenu = -1;

	internal static bool Focused { get; private set; } = true;

	internal static int Rate { get; private set; }

	internal static int BackgroundRate { get; private set; }

	internal static int MenuFps => Mathf.Clamp(FarmConfig.MenuFps.Value, 10, Solo.Safe ? 720 : 9999);

	internal static bool MenuCapped { get; private set; }

	internal static void NewRound()
	{
		BackgroundRate = 0;
	}

	internal static void Tick()
	{
		try
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			MenuCap();
			Assert(realtimeSinceStartup);
			Measure(realtimeSinceStartup);
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(29, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Background mode tick failed: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}

	private static void Assert(float now)
	{
		if (FarmConfig.RunInBackground.Value && !(now - _lastAssert < 2f))
		{
			_lastAssert = now;
			bool runInBackground = Application.runInBackground;
			if (!runInBackground)
			{
				Application.runInBackground = true;
			}
			if (!_announced)
			{
				_announced = true;
				FarmConfig.Logger.LogInfo((object)(runInBackground ? "Background mode: the game already runs in the background - nothing to change." : "Background mode: runInBackground was off and is now on. The farm keeps going while Among Us is not focused."));
			}
			int value = FarmConfig.BackgroundFrameRate.Value;
			if (value > 0 && !MenuCapped && Application.targetFrameRate != value)
			{
				Application.targetFrameRate = value;
			}
		}
	}

	private static void MenuCap()
	{
		if (FarmConfig.MenuFpsCap != null && FarmConfig.MenuFpsCap.Value && Routine.Phase == "menu")
		{
			if (!MenuCapped)
			{
				MenuCapped = true;
				_capBeforeMenu = Application.targetFrameRate;
			}
			int menuFps = MenuFps;
			if (Application.targetFrameRate != menuFps)
			{
				Application.targetFrameRate = menuFps;
			}
		}
		else if (MenuCapped)
		{
			MenuCapped = false;
			int value = FarmConfig.BackgroundFrameRate.Value;
			Application.targetFrameRate = ((value > 0) ? value : _capBeforeMenu);
		}
	}

	private static void Measure(float now)
	{
		bool flag = (Focused = Application.isFocused);
		if (flag != _windowFocused)
		{
			Flush(now);
			_windowFocused = flag;
		}
		_frames++;
		if (now - _windowStart >= 1f)
		{
			Flush(now);
		}
	}

	private static void Flush(float now)
	{
		float num = now - _windowStart;
		if (num > 0.05f && _frames > 0)
		{
			int backgroundRate = (Rate = (int)Math.Round((float)_frames / num));
			if (!_windowFocused)
			{
				BackgroundRate = backgroundRate;
			}
		}
		_frames = 0;
		_windowStart = now;
	}
}
