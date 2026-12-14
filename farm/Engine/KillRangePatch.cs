#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(LogicOptions), "GetKillDistance")]
internal static class KillRangePatch
{
	private static bool _reported;

	internal static void Reset()
	{
		_reported = false;
	}

	[HarmonyPostfix]
	public static void Postfix(ref float __result)
	{
		if (Lock.Inert)
		{
			return;
		}
		try
		{
			if (!Ultra.On && FarmConfig.KillRange.Value <= 0f)
			{
				return;
			}
			float value = FarmConfig.KillRange.Value;
			if (value <= 0f || Lock.Locked)
			{
				return;
			}
			float num = __result;
			__result = value;
			if (!_reported)
			{
				_reported = true;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(47, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Kill range overridden: the lobby says ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(num, "0.##");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", using ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(value, "0.##");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
				}
				logger.LogInfo(val);
			}
		}
		catch
		{
		}
	}
}
