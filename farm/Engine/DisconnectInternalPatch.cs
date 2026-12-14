#nullable disable
using HarmonyLib;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "DisconnectInternal")]
internal static class DisconnectInternalPatch
{
	[HarmonyPostfix]
	public static void Postfix(DisconnectReasons reason, string stringReason)
	{
		DisconnectPatch.Note(reason, stringReason);
	}
}
