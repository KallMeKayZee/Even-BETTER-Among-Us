#nullable disable
using HarmonyLib;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "GetConnectionData")]
internal static class PlaystationHelloPatch
{
	[HarmonyPrefix]
	public static void Prefix()
	{
		try
		{
			Playstation.Hello(on: true);
		}
		catch
		{
		}
	}

	[HarmonyFinalizer]
	public static void Finalizer()
	{
		Playstation.Hello(on: false);
	}
}
