#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(/*Could not decode attribute arguments.*/)]
internal static class ImpostorPropertyPatch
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
			if (!_reported && num2 != __result)
			{
				_reported = true;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(46, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("NumImpostors property: game says ");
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
