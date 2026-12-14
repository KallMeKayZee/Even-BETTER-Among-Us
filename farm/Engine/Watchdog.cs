#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;

namespace BetterAmongUs.Farm;

internal static class Watchdog
{
	internal static bool Tripped { get; private set; }

	internal static string Reason { get; private set; } = "";

	internal static string At { get; private set; } = "";

	internal static int BeansAt { get; private set; }

	internal static int XpAt { get; private set; }

	internal static int SessionBeansAt { get; private set; }

	internal static void Trip(string reason)
	{
		if (!Tripped && !Routine.Expected(reason))
		{
			Tripped = true;
			Reason = reason ?? "";
			At = DateTime.Now.ToString("HH:mm:ss");
			BeansAt = Beans.Balance;
			XpAt = Xp.CurrentXp;
			SessionBeansAt = Beans.SessionBeans;
			bool armed = Farm.Armed;
			bool autoStart = Drain.AutoStart;
			Farm.Armed = false;
			Farm.ClearTimers();
			Drain.AutoStart = false;
			FarmConfig.AutoStart.Value = false;
			FarmConfig.Logger.LogError((object)($"KILL SWITCH at {At}: disconnected - {Reason}. Everything is stopped{(armed ? " (the farm was armed)" : "")}{(autoStart ? " (auto-start was on)" : "")}. Balance {BeansAt} beans, {SessionBeansAt} earned this session. " + "Nothing more will be pressed until you arm again."));
		}
	}

	internal static void Clear()
	{
		if (Tripped)
		{
			Tripped = false;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(44, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Kill switch cleared - it had stopped at ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(At);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Reason);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
			}
			logger.LogInfo(val);
		}
	}
}
