#nullable disable
using System;

namespace BetterAmongUs.Farm;

internal static class Wedged
{
	private const int CreatesBeforeStuck = 6;

	private const int RefusalsBeforeStuck = 2;

	internal static string Reason = "";

	private static int _refusals;

	internal static bool AboutAuth(string reason)
	{
		return (reason ?? "").IndexOf("authenticat", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static bool AboutTheAccount(string reason)
	{
		if (!AboutAuth(reason) && !Says(reason, "NotAuthorized") && !Says(reason, "InternalNonceFailure") && !Says(reason, "InternalConnectionToken"))
		{
			return Says(reason, "ErrorAuthNonceFailure");
		}
		return true;
	}

	private static bool Says(string reason, string what)
	{
		return (reason ?? "").IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	internal static void Working()
	{
		_refusals = 0;
		if (Reason.Length != 0)
		{
			Reason = "";
			FarmConfig.Logger.LogInfo((object)"The game is making lobbies again.");
		}
	}

	internal static void CreateRefused(int inARow)
	{
		if (inARow >= 6)
		{
			Trip(inARow + " lobbies in a row were refused");
		}
	}

	internal static void Dropped(string reason)
	{
		if (!AboutTheAccount(reason))
		{
			_refusals = 0;
			return;
		}
		_refusals++;
		if (_refusals >= 2)
		{
			Trip("the server turned the account away " + _refusals + " times (" + reason + ")");
		}
	}

	private static void Trip(string why)
	{
		if (Reason.Length <= 0)
		{
			Reason = why;
			FarmConfig.Logger.LogWarning((object)("STUCK: " + why + ". The game cannot make lobbies any more and will not recover by itself; asking for a game restart. Turn \"Restart on Freeze/Crash\" off to stop this."));
		}
	}
}
