#nullable disable
using System;

namespace BetterAmongUs.Farm;

/// <summary>
/// Starts the lobby you host. The game's own BEGIN is tried first; when it leaves the lobby not starting (the
/// Microsoft Store version turns it down while the farm runs a lobby alone), the countdown is started directly,
/// and if even that does not take, the round is begun outright like a shift-click on START.
/// </summary>
internal static class LobbyStart
{
	private static bool _saidFallback;

	internal static void Begin(GameStartManager manager)
	{
		manager.BeginGame();
		if (manager.startState != GameStartManager.StartingStates.NotStarting)
		{
			return;
		}
		try
		{
			manager.ReallyBegin(true);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Lobby start: the countdown could not be started directly (" + ex.Message + ")."));
		}
		string how = "the countdown was started directly";
		if (manager.startState == GameStartManager.StartingStates.NotStarting)
		{
			manager.startState = GameStartManager.StartingStates.Countdown;
			manager.FinallyBegin();
			how = "the round was begun outright";
		}
		if (!_saidFallback)
		{
			_saidFallback = true;
			FarmConfig.Logger.LogInfo((object)("Lobby start: this copy of the game did not start the lobby with BEGIN, so " + how + " (from now on this is done without a note)."));
		}
	}
}
