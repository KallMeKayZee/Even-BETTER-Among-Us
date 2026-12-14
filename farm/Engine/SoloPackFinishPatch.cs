#nullable disable
using HarmonyLib;
using Hazel;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "FinishRpcImmediately")]
internal static class SoloPackFinishPatch
{
	[HarmonyPrefix]
	public static bool Prefix(MessageWriter msg)
	{
		try
		{
			return !Solo.Pack.Close(msg);
		}
		catch
		{
			return true;
		}
	}
}
