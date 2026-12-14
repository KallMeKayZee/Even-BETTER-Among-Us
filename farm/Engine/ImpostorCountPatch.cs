#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(LogicOptions), "GetAdjustedNumImpostors")]
internal static class ImpostorCountPatch
{
	private static bool _reported;

	internal static void Reset()
	{
		_reported = false;
	}

	[HarmonyPostfix]
	public static void Postfix(ref int __result)
	{
		if (Lock.Inert)
		{
			return;
		}
		try
		{
			if (!Roles.Force)
			{
				if (!_reported)
				{
					_reported = true;
					FarmConfig.Logger.LogInfo((object)($"Impostor count: game says {__result}, and force roles is OFF so it is left alone. " + "Below four players the game returns zero, which is why a three-player lobby gets none."));
				}
				return;
			}
			int num = Roles.Chosen.Length;
			if (num <= 0)
			{
				num = 1;
			}
			int num2 = __result;
			if (__result < num)
			{
				__result = num;
			}
			if (!_reported)
			{
				_reported = true;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(39, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Impostor count: game says ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num2);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", raised to ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(__result);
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
