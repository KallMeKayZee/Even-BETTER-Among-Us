#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;

namespace BetterAmongUs.Farm;

internal static class Drops
{
	internal static string Last = "";

	internal static int CracksAtDrop;

	internal static void Record(string reason, string detail)
	{
		string text = (Last = (string.IsNullOrWhiteSpace(detail) ? reason : (reason + " - " + detail)));
		CracksAtDrop = Counters.RoundCracks;
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(36, 2, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Disconnected: ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Cracks this round: ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(CracksAtDrop);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
		}
		logger.LogWarning(val);
		Solo.Kicked(text, CracksAtDrop);
	}
}
