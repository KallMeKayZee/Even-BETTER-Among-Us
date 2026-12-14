#nullable disable
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Lock
{
	private static bool _said;

	private static float _lastSay;

	internal static bool Locked
	{
		get
		{
			if (!FarmConfig.HostOnly.Value)
			{
				return false;
			}
			try
			{
				AmongUsClient instance = AmongUsClient.Instance;
				if ((Object)(object)instance == (Object)null)
				{
					return false;
				}
				if (((InnerNetClient)instance).GameId == 0)
				{
					return false;
				}
				if (Public)
				{
					return true;
				}
				return !((InnerNetClient)instance).AmHost;
			}
			catch
			{
				return true;
			}
		}
	}

	internal static bool Public
	{
		get
		{
			try
			{
				AmongUsClient instance = AmongUsClient.Instance;
				if ((Object)(object)instance == (Object)null || ((InnerNetClient)instance).GameId == 0)
				{
					return false;
				}
				if (((InnerNetClient)instance).IsGamePublic)
				{
					return true;
				}
				int num = FarmConfig.PrivateAtMost?.Value ?? 3;
				if (num > 0)
				{
					GameData instance2 = GameData.Instance;
					if ((Object)(object)instance2 != (Object)null && instance2.PlayerCount > num)
					{
						return true;
					}
				}
				return false;
			}
			catch
			{
				return true;
			}
		}
	}

	/// <summary>The Auto Farm is in use: a routine is running or the farm was armed by hand.
	/// When it is not, every farm feature stands aside and the game plays as normal.</summary>
	internal static bool Engaged => Routine.Active || Farm.Armed;

	internal static bool Inert
	{
		get
		{
			if (!Engaged)
			{
				return true;
			}
			if (Public)
			{
				return true;
			}
			if (FarmConfig.InertAsGuest == null || !FarmConfig.InertAsGuest.Value)
			{
				return false;
			}
			try
			{
				AmongUsClient instance = AmongUsClient.Instance;
				return (Object)(object)instance != (Object)null && !((InnerNetClient)instance).AmHost;
			}
			catch
			{
				return true;
			}
		}
	}

	internal static void Announce()
	{
		if (!Engaged)
		{
			return;
		}
		if (!_said || !(Time.time - _lastSay < 30f))
		{
			_said = true;
			_lastSay = Time.time;
			FarmConfig.Logger.LogInfo((object)(Public ? "LOCKED: this lobby is PUBLIC, so the Auto Farm is inert - nothing is armed, nothing is pressed, no role is forced and no round is held open, whether or not you host it. Make the lobby private to farm in it." : "LOCKED: you are not the host of this lobby, so the Auto Farm is inert - nothing is armed, nothing is pressed, and the kill guard is standing aside so normal play is not affected."));
		}
	}

	internal static void NewRound()
	{
		_said = false;
		_lastSay = 0f;
	}
}
