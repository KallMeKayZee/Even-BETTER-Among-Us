using BetterAmongUs.Managers;
using HarmonyLib;

namespace BetterAmongUs.Patches.Gameplay;

/// <summary>
/// Hooks the Find GL search needs: keep its solo game from ending by itself, and read the end of game XP result.
/// All of them do nothing unless a search is running.
/// </summary>
[HarmonyPatch]
internal static class GlitchedLobbyFinderPatch
{
    private static bool ShouldBlockEnd => GlitchedLobbyFinder.Running && GlitchedLobbyFinder.BlockGameEnd && !GlitchedLobbyFinder.AllowEnd;

    // A one player game would normally end the moment the game checks who is left
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    [HarmonyPrefix]
    private static bool LogicGameFlowNormal_CheckEndCriteria_Prefix()
    {
        return !ShouldBlockEnd;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.CheckEndGameViaTasks))]
    [HarmonyPrefix]
    private static bool GameManager_CheckEndGameViaTasks_Prefix(ref bool __result)
    {
        if (!ShouldBlockEnd)
            return true;

        __result = false;
        return false;
    }

    // Anything that is not the finder ending its own game is ignored while the game is being held open
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.RpcEndGame))]
    [HarmonyPrefix]
    private static bool GameManager_RpcEndGame_Prefix(GameOverReason endReason)
    {
        if (!ShouldBlockEnd)
            return true;

        BAUPlugin.Logger.Log($"Find GL blocked an automatic game end ({endReason}).", "GLFinder", logConsole: false);
        return false;
    }

    // The end of game message carries the XP numbers the XP screen shows
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    [HarmonyPostfix]
    private static void AmongUsClient_OnGameEnd_Postfix(EndGameResult endGameResult)
    {
        GlitchedLobbyFinder.OnGameEnd(endGameResult);
    }

    // The finder waits for the real XP screen before it judges the lobby
    [HarmonyPatch(typeof(ProgressionScreen), nameof(ProgressionScreen.DoAnimations))]
    [HarmonyPrefix]
    private static void ProgressionScreen_DoAnimations_Prefix(ProgressionManager.XpGrantResult xpGainedResult)
    {
        GlitchedLobbyFinder.OnXpScreen(xpGainedResult);
    }
}
