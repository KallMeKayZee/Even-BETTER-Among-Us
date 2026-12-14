#nullable disable
namespace BetterAmongUs.Farm;

// The Auto Farm runs inside EBAU, so its menu is always present.
internal static class Window
{
	internal static float GoneFor => 0f;
	internal static bool Missing => false;
	internal static void Tick() { }
	internal static void Announce() { }
}

internal static class Launcher
{
	internal static void Hotkey(bool gameReady = true) { FarmHotkeys.Tick(gameReady); }
}
