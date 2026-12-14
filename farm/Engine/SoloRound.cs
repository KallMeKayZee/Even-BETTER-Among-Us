#nullable disable
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

/// <summary>
/// A game you start alone in your own private lobby while the Auto Farm is OFF.
/// Alone, the game would end the moment it starts. It is kept going for
/// <see cref="Seconds"/> seconds and then left to end the normal way, so the
/// end screen and its XP always show. No other farm setting is involved.
/// </summary>
internal static class SoloRound
{
	internal const float Seconds = 30f;

	private static bool _said;

	internal static bool Hold()
	{
		try
		{
			if (Lock.Engaged || (Object)(object)ShipStatus.Instance == (Object)null)
			{
				return false;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost || ((InnerNetClient)instance).IsGamePublic)
			{
				return false;
			}
			if (!Round.Alone())
			{
				return false;
			}
			if (Round.Elapsed >= Seconds)
			{
				if (_said)
				{
					_said = false;
					FarmConfig.Logger.LogInfo((object)$"Solo game: {Seconds:0}s are up - letting the game end.");
				}
				return false;
			}
			if (!_said)
			{
				_said = true;
				FarmConfig.Logger.LogInfo((object)$"Solo game (Auto Farm off): kept going for {Seconds:0}s so the end screen and XP show.");
			}
			return true;
		}
		catch
		{
			return false;
		}
	}
}
