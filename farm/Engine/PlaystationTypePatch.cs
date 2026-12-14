#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(Constants), "GetPlatformType")]
internal static class PlaystationTypePatch
{
	private static bool _said;

	[HarmonyPostfix]
	public static void Postfix(ref Platforms __result)
	{
		try
		{
			if (!Playstation.On)
			{
				return;
			}
			if (!_said)
			{
				_said = true;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(86, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Playstation mode: answered the platform as PlayStation (it is ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<Platforms>(__result);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("). This patch DOES fire.");
				}
				logger.LogInfo(val);
			}
			__result = (Platforms)10;
		}
		catch
		{
		}
	}
}
