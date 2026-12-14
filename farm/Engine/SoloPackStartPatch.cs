#nullable disable
using HarmonyLib;
using Hazel;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "StartRpcImmediately")]
internal static class SoloPackStartPatch
{
	[HarmonyPrefix]
	public static bool Prefix(InnerNetClient __instance, uint targetNetId, byte callId, int targetClientId, ref MessageWriter __result)
	{
		try
		{
			return !Solo.Pack.Take(__instance, targetNetId, callId, targetClientId, ref __result);
		}
		catch
		{
			return true;
		}
	}
}
