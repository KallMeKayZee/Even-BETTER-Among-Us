#nullable disable
using HarmonyLib;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "GetConnectionData")]
internal static class ShownLevelHelloPatch
{
	[HarmonyPrefix]
	public static void Prefix()
	{
		try
		{
			ShownLevel.Lend("hello");
		}
		catch
		{
		}
	}

	[HarmonyFinalizer]
	public static void Finalizer()
	{
		ShownLevel.TakeBack();
	}
}
