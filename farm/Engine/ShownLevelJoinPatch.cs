#nullable disable
using HarmonyLib;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "JoinGame")]
internal static class ShownLevelJoinPatch
{
	[HarmonyPrefix]
	public static void Prefix()
	{
		try
		{
			ShownLevel.Lend("join");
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
