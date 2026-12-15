#nullable disable
using InnerNet;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

/// <summary>How many rounds have started in the lobby you are in (the level shown waits for the first one).</summary>
internal static class LobbyRounds
{
	private static int _lobby;

	private static int _rounds;

	internal static void RoundStarted()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return;
			}
			if (((InnerNetClient)instance).GameId != _lobby)
			{
				_lobby = ((InnerNetClient)instance).GameId;
				_rounds = 0;
			}
			_rounds++;
			Drain.NextCountdown = -1f;
		}
		catch
		{
		}
	}

	/// <summary>True once a round has started in this lobby.</summary>
	internal static bool PlayedHere(InnerNetClient client)
	{
		return (Object)(object)client != (Object)null && _rounds > 0 && client.GameId == _lobby;
	}
}
