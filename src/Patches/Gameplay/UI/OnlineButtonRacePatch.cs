using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Works around a race in the game's main menu: when the Epic sign-in finishes before the main menu has
/// finished starting up (common when the sign-in is cached), the game's "online allowed" answer is applied
/// too early and the menu's own startup leaves the Online button switched off, so clicking it does nothing.
///
/// This only repeats the game's own last answer once the menu is ready. If the game said online is not
/// allowed (for example for an account with parental limits), nothing is changed.
/// </summary>
[HarmonyPatch]
internal static class OnlineButtonRacePatch
{
    private const string Tag = "OnlineButton";

    private static bool? _lastAnswer;
    private static bool _reapplying;
    private static IntPtr _handledMenu = IntPtr.Zero;
    private static int _tries;
    private static float _nextTry;

    [HarmonyPatch(typeof(EOSManager), nameof(EOSManager.IsAllowedOnline))]
    [HarmonyPrefix]
    private static void EOSManager_IsAllowedOnline_Prefix(bool canOnline)
    {
        if (_reapplying)
            return;

        _lastAnswer = canOnline;
        bool menu = UnityEngine.Object.FindObjectOfType<MainMenuManager>() != null;
        BAUPlugin.Logger.Log($"The game answered 'online allowed: {canOnline}' (main menu loaded: {menu}).", Tag, logConsole: false);
    }

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    [HarmonyPostfix]
    private static void MainMenuManager_Start_Postfix(MainMenuManager __instance)
    {
        _handledMenu = IntPtr.Zero;
        _tries = 0;
        _nextTry = Time.realtimeSinceStartup + 2f;
    }

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.LateUpdate))]
    [HarmonyPostfix]
    private static void MainMenuManager_LateUpdate_Postfix(MainMenuManager __instance)
    {
        try
        {
            if (_lastAnswer != true || Time.realtimeSinceStartup < _nextTry)
                return;
            _nextTry = Time.realtimeSinceStartup + 0.5f;

            var eos = EOSManager.Instance;
            var button = __instance.PlayOnlineButton;
            if (eos == null || button == null || !eos.loginFlowFinished)
                return;

            // The Online button only matters while the Play screen is open
            if (!button.gameObject.activeInHierarchy)
                return;

            if (button.enabled)
            {
                if (_handledMenu != __instance.Pointer)
                {
                    _handledMenu = __instance.Pointer;
                    BAUPlugin.Logger.Log("The Online button is on.", Tag, logConsole: false);
                }
                return;
            }

            // Off although the game allowed online play. First repeat the game's own answer (up to 3 times),
            // then switch the startup-disabled buttons on directly. Keeps watching: the game can switch it
            // off again after the first check.
            _tries++;
            if (_tries <= 3)
            {
                BAUPlugin.Logger.Log($"The Online button is off although the game allowed online play, applying the game's answer again (try {_tries}).", Tag, logConsole: false);
                _reapplying = true;
                try
                {
                    eos.IsAllowedOnline(true);
                }
                finally
                {
                    _reapplying = false;
                }
            }
            else if (_tries <= 8)
            {
                BAUPlugin.Logger.Log("The Online button is still off, switching it on directly.", Tag, logConsole: false);
            }

            if (!button.enabled)
                button.enabled = true;

            var startupOff = __instance.disableOnStartup;
            if (startupOff != null)
            {
                foreach (var b in startupOff)
                {
                    if (b != null && !b.enabled)
                        b.enabled = true;
                }
            }
        }
        catch (Exception ex)
        {
            _lastAnswer = null;
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }
}
