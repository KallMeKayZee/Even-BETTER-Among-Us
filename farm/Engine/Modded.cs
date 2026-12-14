#nullable disable
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;

namespace BetterAmongUs.Farm;

internal static class Modded
{
	private const int Marker = 25;

	private const int RevisionSpan = 50;

	private static bool _said;

	internal static bool On
	{
		get
		{
			if (FarmConfig.ModdedHandshake != null)
			{
				return FarmConfig.ModdedHandshake.Value;
			}
			return false;
		}
	}

	internal static int Mark(int version)
	{
		if (!On)
		{
			return version;
		}
		if (version % 50 >= 25)
		{
			return version;
		}
		if (!_said)
		{
			_said = true;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(57, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Modded lobby (+25): the client version is sent as ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(version + 25);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", was ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(version);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogInfo(val);
		}
		return version + 25;
	}
}
