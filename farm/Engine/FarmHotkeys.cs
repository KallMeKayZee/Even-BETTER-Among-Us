#nullable disable
using System;

namespace BetterAmongUs.Farm;

// Hotkeys are handled by EBAU's Auto Farm menu; it registers its handler here.
internal static class FarmHotkeys
{
	internal static Action<bool> Handler;

	internal static void Tick(bool gameReady)
	{
		try
		{
			Handler?.Invoke(gameReady);
		}
		catch
		{
		}
	}
}
