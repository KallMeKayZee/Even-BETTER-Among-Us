using AmongUs.GameOptions;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Utilities;
using HarmonyLib;

namespace BetterAmongUs.Patches.Gameplay.Managers;

[HarmonyPatch]
internal static class RoleManagerPatch
{
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    [HarmonyPrefix]
    private static void RoleManager_SetRole_Prefix(RoleManager __instance, PlayerControl targetPlayer, RoleTypes roleType)
    {
        if (targetPlayer == null || targetPlayer.Data == null)
            return;
        var info = targetPlayer.ExtendedData();
        if (info == null || info.RoleInfo == null)
            return;

        // Store the original role when the player dies, so ghosts and the game summary can still show it
        if (roleType.IsGhostRole())
        {
            if (!targetPlayer.Data.RoleType.IsGhostRole())
            {
                info.RoleInfo.DeadDisplayRole = targetPlayer.Data.RoleType;
            }
        }
        else
        {
            // A new living role (a new round): forget the role from last time
            info.RoleInfo.DeadDisplayRole = null;
        }
    }
}