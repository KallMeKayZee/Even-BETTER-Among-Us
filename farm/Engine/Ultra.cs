#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Ultra
{
	private const int Long = 2;

	internal static bool On
	{
		get
		{
			return FarmConfig.UltraKillRange.Value;
		}
		set
		{
			FarmConfig.UltraKillRange.Value = value;
		}
	}

	internal static float Reach
	{
		get
		{
			if (!(FarmConfig.KillRange.Value > 0f))
			{
				return 0f;
			}
			return FarmConfig.KillRange.Value;
		}
	}

	internal static PlayerControl Nearest(PlayerControl from, float within)
	{
		if ((Object)(object)from == (Object)null || within <= 0f)
		{
			return null;
		}
		try
		{
			List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null)
			{
				return null;
			}
			PlayerControl result = null;
			float num = within;
			Vector2 truePosition = from.GetTruePosition();
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl val = allPlayerControls[i];
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null) && val.PlayerId != from.PlayerId && !val.Data.Disconnected && !val.Data.IsDead)
				{
					float num2 = Vector2.Distance(truePosition, val.GetTruePosition());
					if (!(num2 > num))
					{
						num = num2;
						result = val;
					}
				}
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	internal static string Label(int value)
	{
		if (On && value >= 2)
		{
			return "Ultra";
		}
		return value switch
		{
			0 => "Short", 
			1 => "Medium", 
			_ => "Long", 
		};
	}

	internal static bool StepUp(int valueBefore)
	{
		if (On || valueBefore < 2)
		{
			return false;
		}
		On = true;
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(61, 1, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Kill distance: Ultra selected (");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(FarmConfig.KillRange.Value, "0.##");
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" units, local to this client).");
		}
		logger.LogInfo(val);
		return true;
	}

	internal static bool StepDown()
	{
		if (!On)
		{
			return false;
		}
		On = false;
		FarmConfig.Logger.LogInfo((object)"Kill distance: back to the lobby's own Long.");
		return true;
	}
}
