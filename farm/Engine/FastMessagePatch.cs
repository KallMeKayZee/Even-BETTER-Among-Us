#nullable disable
using HarmonyLib;
using Hazel;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "HandleMessage")]
internal static class FastMessagePatch
{
	[HarmonyPrefix]
	public static bool Prefix(InnerNetClient __instance, MessageReader reader)
	{
		try
		{
			return Fast.Message(__instance, reader);
		}
		catch
		{
			return true;
		}
	}
}
