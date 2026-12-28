using AmongUs.GameOptions;
using HarmonyLib;
using TMPro;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Adds the number of tasks the crew has finished after "TOTAL TASKS COMPLETED" on the task bar. A task counts
/// once it is fully done, so the first part of Fix Wiring doesn't count but a one-step task like Monitor Tree
/// does. With "Task bar updates" set to meetings the number only changes at meetings, like the bar, and with
/// the bar turned off no number is shown.
/// </summary>
[HarmonyPatch]
internal static class TaskCountPatch
{
    private static TextMeshPro? _text;
    private static string _baseText = "";
    private static int _meetingSnapshot;

    // With "Task bar updates: Meetings" the number is taken when a meeting starts
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    private static void MeetingHud_Start_Postfix()
    {
        if (GameData.Instance != null)
            _meetingSnapshot = GameData.Instance.CompletedTasks;
    }

    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Awake))]
    [HarmonyPostfix]
    private static void ShipStatus_Awake_Postfix()
    {
        _meetingSnapshot = 0;
    }

    [HarmonyPatch(typeof(ProgressTracker), nameof(ProgressTracker.FixedUpdate))]
    [HarmonyPostfix]
    private static void ProgressTracker_FixedUpdate_Postfix(ProgressTracker __instance)
    {
        try
        {
            if (_text == null || !_text.transform.IsChildOf(__instance.transform))
            {
                _text = __instance.GetComponentInChildren<TextMeshPro>(true);
                _baseText = "";
            }
            if (_text == null || GameData.Instance == null)
                return;

            // The label without our number (the game can translate it again at any time)
            string current = _text.text;
            int dash = current.LastIndexOf(" - ", StringComparison.Ordinal);
            string label = dash >= 0 ? current.Substring(0, dash) : current;
            if (label.Length > 0)
                _baseText = label;
            if (_baseText.Length == 0)
                return;

            var mode = (TaskBarMode)GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.TaskBarMode);
            string text;
            if (mode == TaskBarMode.Invisible)
                text = _baseText;
            else
            {
                int done = mode == TaskBarMode.MeetingOnly ? _meetingSnapshot : GameData.Instance.CompletedTasks;
                text = $"{_baseText} - {done}";
            }

            if (_text.text != text)
                _text.text = text;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "TaskCount");
        }
    }
}
