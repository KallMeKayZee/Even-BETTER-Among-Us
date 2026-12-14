#nullable disable
using AmongUs.Data.Player;
using BepInEx.Bootstrap;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerBanData), "IsBanned", MethodType.Getter)]
internal static class LeavePenaltyPatch
{
	internal static bool OtherHasIt => false;

	private static bool Prefix(PlayerBanData __instance, ref bool __result)
	{
		if (!FarmConfig.NoLeavePenalty.Value || OtherHasIt || Lock.Inert)
		{
			return true;
		}
		try
		{
			__instance.BanPoints = 0f;
		}
		catch
		{
		}
		__result = false;
		return false;
	}
}
