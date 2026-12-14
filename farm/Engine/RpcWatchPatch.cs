#nullable disable
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerControl), "HandleRpc")]
internal static class RpcWatchPatch
{
	[HarmonyPrefix]
	public static void Prefix(PlayerControl __instance, byte callId)
	{
		try
		{
			Rpc.Note(callId, __instance);
		}
		catch
		{
		}
	}
}
