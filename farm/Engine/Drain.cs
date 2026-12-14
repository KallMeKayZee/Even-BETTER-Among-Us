#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Drain
{
	internal static volatile bool AutoStart;

	internal static string Status = "off";

	internal static int Started;

	internal static int Cut;

	private static float _idleSince = -1f;

	internal static float NextCountdown = -1f;

	internal static void NewSession()
	{
		Started = 0;
		Cut = 0;
	}

	internal static void ResetCuts()
	{
		Cut = 0;
	}

	internal static void SetNext(int seconds)
	{
		NextCountdown = ((seconds >= 5) ? (-1f) : ((seconds <= 0) ? 0.05f : ((float)seconds)));
		if (seconds >= 5)
		{
			FarmConfig.CountdownSeconds.Value = 0;
		}
		FarmConfig.Logger.LogInfo((object)((seconds >= 5) ? "Next start: the game's own five second countdown." : ((seconds <= 0) ? "Next start: no countdown." : $"Next start: a {seconds} second countdown.")));
	}

	internal static void Shorten(GameStartManager manager)
	{
		if ((Object)(object)manager == (Object)null)
		{
			return;
		}
		float num = (Fast.On(1) ? 1f : ((NextCountdown >= 0f) ? NextCountdown : ((float)FarmConfig.CountdownSeconds.Value)));
		if (num <= 0f)
		{
			return;
		}
		AmongUsClient instance = AmongUsClient.Instance;
		if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost || (int)manager.startState != 1 || manager.countDownTimer <= num)
		{
			return;
		}
		float countDownTimer = manager.countDownTimer;
		manager.countDownTimer = num;
		Cut++;
		if (num >= 1f || Cut % 50 == 1)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(42, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Countdown cut from ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Json.Num(countDownTimer));
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s to ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Json.Num(num));
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Cut);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" this session).");
			}
			logger.LogInfo(val);
		}
	}

	internal static void Tick(GameStartManager manager)
	{
		if ((Object)(object)manager == (Object)null)
		{
			return;
		}
		if (!AutoStart)
		{
			Status = "off";
			_idleSince = -1f;
			return;
		}
		AmongUsClient instance = AmongUsClient.Instance;
		if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
		{
			Status = "not the host";
			_idleSince = -1f;
			return;
		}
		if ((int)manager.startState != 0)
		{
			if ((int)manager.startState == 1)
			{
				Status = "counting down: " + Json.Num(manager.countDownTimer) + "s";
			}
			else
			{
				Status = "starting";
			}
			_idleSince = -1f;
			return;
		}
		if (Fast.Blitzing)
		{
			Status = "fast drain";
			_idleSince = -1f;
			return;
		}
		if (_idleSince < 0f)
		{
			_idleSince = Time.time;
		}
		float num = (Fast.On(1) ? Fast.Gap : ((float)FarmConfig.AutoStartDelayMs.Value / 1000f)) - (Time.time - _idleSince);
		if (num > 0f)
		{
			Status = "starting in " + Json.Num(num) + "s";
			return;
		}
		_idleSince = -1f;
		Started++;
		manager.BeginGame();
		Status = "start sent";
		if (!Fast.On(1) || Started % 50 == 1)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(41, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Auto-start: began a game (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Started);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" this session).");
			}
			logger.LogInfo(val);
		}
	}
}
