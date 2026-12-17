#nullable disable
using System;
using System.IO;
using BepInEx;

namespace BetterAmongUs.Farm;

/// <summary>
/// The Auto Farm does not run on the Microsoft Store version of Among Us: farming there can leave the
/// account stuck, so that every glitch lobby starts at level 100 and drains add no levels.
/// </summary>
public static class StoreBlock
{
	public const string Why = "Auto Farm is off on the Microsoft Store version of Among Us, because farming there can leave your account stuck at level 100. Farm on the Steam, Epic Games or itch.io version instead.";

	private static int _state = -1;

	private static bool _said;

	public static bool Blocked
	{
		get
		{
			if (_state < 0)
			{
				_state = (Detect() ? 1 : 0);
			}
			return _state == 1;
		}
	}

	private static bool Detect()
	{
		try
		{
			string dir = (Paths.GameRootPath ?? "").Replace('/', '\\');
			return dir.Contains("\\XboxGames\\", StringComparison.OrdinalIgnoreCase) || dir.Contains("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(dir, "MicrosoftGame.config"));
		}
		catch
		{
			return false;
		}
	}

	internal static void Announce()
	{
		if (!_said)
		{
			_said = true;
			FarmConfig.Logger.LogWarning((object)Why);
		}
	}
}
