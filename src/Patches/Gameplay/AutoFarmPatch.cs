using BetterAmongUs.Managers.AutoFarm;
using BetterAmongUs.Modules;
using BetterAmongUs.Utilities;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay;

/// <summary>
/// Hooks the Auto Farm needs. Every one of them does nothing unless the Auto Farm is running.
/// </summary>
[HarmonyPatch]
internal static class AutoFarmPatch
{
    private const string Tag = "AutoFarm";
    private const string TaskBarLabelName = "BAU_AutoFarmLabel";
    private const float TaskBarSegments = 20f;

    private static bool ShouldBlockEnd => AutoFarm.Running && AutoFarm.BlockGameEnd && !AutoFarm.AllowEnd;

    // A one player game would end the moment the game checks who is left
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

    // Anything that is not the farm ending its own game is ignored while the game is held open
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.RpcEndGame))]
    [HarmonyPrefix]
    private static bool GameManager_RpcEndGame_Prefix(GameOverReason endReason)
    {
        if (!ShouldBlockEnd)
            return true;

        BAUPlugin.Logger.Log($"Auto Farm blocked an automatic game end ({endReason}).", Tag, logConsole: false);
        return false;
    }

    // The end of game message carries the XP the server granted
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    [HarmonyPostfix]
    private static void AmongUsClient_OnGameEnd_Postfix(EndGameResult endGameResult)
    {
        AutoFarm.OnGameEnd(endGameResult);
    }

    // The farm lobbies go to the chosen server: the address the game is about to connect to is swapped,
    // the same as the SickoMenu "Custom Server Settings". Only while the Auto Farm runs.
    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.SetEndpoint))]
    [HarmonyPrefix]
    private static void InnerNetClient_SetEndpoint_Prefix(ref string addr, ref ushort port, ref bool dtls)
    {
        if (!AutoFarm.Running || !AutoFarmConfig.UseCustomServer || string.IsNullOrEmpty(AutoFarmConfig.ServerIp))
            return;

        BAUPlugin.Logger.Log($"Auto Farm server: {addr}:{port} -> {AutoFarmConfig.ServerIp}:{AutoFarmConfig.ServerPort}" +
            (AutoFarmConfig.ForceDtls ? " (DTLS)" : ""), Tag, logConsole: false);
        addr = AutoFarmConfig.ServerIp;
        port = (ushort)AutoFarmConfig.ServerPort;
        if (AutoFarmConfig.ForceDtls)
            dtls = true;
    }

    // While farming, the task bar at the top shows the farm instead of tasks
    // Resume a farm that was running when the game closed or crashed
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    [HarmonyPostfix]
    private static void MainMenuManager_Start_Postfix()
    {
        try
        {
            AutoFarm.OnMainMenu();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    // Platform spoof (as in SickoMenu): the platform data the game sends when it connects
    [HarmonyPatch(typeof(PlatformSpecificData), nameof(PlatformSpecificData.Serialize))]
    [HarmonyPrefix]
    private static void PlatformSpecificData_Serialize_Prefix(PlatformSpecificData __instance, out PlatformSpoof.Saved? __state)
    {
        __state = null;
        try
        {
            __state = PlatformSpoof.Apply(__instance);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    [HarmonyPatch(typeof(PlatformSpecificData), nameof(PlatformSpecificData.Serialize))]
    [HarmonyPostfix]
    private static void PlatformSpecificData_Serialize_Postfix(PlatformSpecificData __instance, PlatformSpoof.Saved? __state)
    {
        try
        {
            PlatformSpoof.Restore(__instance, __state);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    [HarmonyPatch(typeof(ProgressTracker), nameof(ProgressTracker.FixedUpdate))]
    [HarmonyPrefix]
    private static bool ProgressTracker_FixedUpdate_Prefix(ProgressTracker __instance)
    {
        if (!AutoFarm.Running || !GameState.IsInGame)
        {
            RestoreLabel(__instance);
            return true;
        }

        try
        {
            if (!__instance.gameObject.activeSelf)
                __instance.gameObject.SetActive(true);

            float target = AutoFarm.Progress;
            __instance.curValue = Mathf.Lerp(__instance.curValue, target * TaskBarSegments, Time.fixedDeltaTime * 4f);

            if (__instance.TileParent != null)
            {
                var material = __instance.TileParent.material;
                material.SetFloat("_Buckets", TaskBarSegments);
                material.SetFloat("_FullBuckets", __instance.curValue);
            }

            SetLabel(__instance, TaskBarText());
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
            return true;
        }

        return false;
    }

    private static string TaskBarText()
    {
        if (!AutoFarm.Farming && AutoFarm.KillsThisMatch == 0)
            return "AUTO FARM";

        if (AutoFarmConfig.XpPerKill > 0f)
            return $"AUTO FARM  {AutoFarm.EstimatedXp:0} / {AutoFarmConfig.XpNeeded} XP";

        return $"AUTO FARM  {AutoFarm.KillsThisMatch:N0} / {AutoFarm.TargetKills:N0} KILLS";
    }

    private static readonly Dictionary<int, string> _originalLabels = [];

    // The "TOTAL TASKS COMPLETED" text of the bar. Found by its translation key, never by a loose
    // text match: the HUD also holds the task panel's "Tasks" tab, which must be left alone.
    private static TextMeshPro? FindLabel(ProgressTracker tracker)
    {
        var roots = tracker.transform.parent != null
            ? new[] { tracker.transform, tracker.transform.parent }
            : new[] { tracker.transform };

        foreach (var root in roots)
        {
            foreach (var text in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (text != null && text.name == TaskBarLabelName)
                    return text;
            }
        }

        foreach (var root in roots)
        {
            foreach (var translator in root.GetComponentsInChildren<TextTranslatorTMP>(true))
            {
                if (translator == null || translator.TargetText != StringNames.TotalTasksCompleted)
                    continue;

                var text = translator.GetComponent<TextMeshPro>();
                if (text != null)
                    return text;
            }
        }

        foreach (var text in tracker.transform.GetComponentsInChildren<TextMeshPro>(true))
        {
            string t = text != null && text.text != null ? text.text.ToUpperInvariant() : "";
            if (t.Contains("TOTAL"))
                return text;
        }

        return null;
    }

    private static void SetLabel(ProgressTracker tracker, string value)
    {
        var label = FindLabel(tracker);
        if (label == null)
            return;

        int id = label.GetInstanceID();
        if (!_originalLabels.ContainsKey(id))
        {
            _originalLabels[id] = label.text;
            label.gameObject.DestroyTextTranslators();
            label.name = TaskBarLabelName;
        }

        if (label.text != value)
            label.text = value;
    }

    private static void RestoreLabel(ProgressTracker tracker)
    {
        if (_originalLabels.Count == 0)
            return;

        try
        {
            var label = FindLabel(tracker);
            if (label != null && _originalLabels.TryGetValue(label.GetInstanceID(), out var original))
            {
                label.text = original;
                _originalLabels.Remove(label.GetInstanceID());
            }
        }
        catch
        {
            // The bar is gone with its scene
        }
    }
}
