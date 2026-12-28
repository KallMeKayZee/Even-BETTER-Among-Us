using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Utilities.Extension;
using BetterAmongUs.Utilities;
using HarmonyLib;
using InnerNet;
using System.Collections;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Client;

/// <summary>
/// A JOIN LAST GAME button under JOIN GAME on the enter-code screen. It rejoins the last lobby you joined
/// (not one you hosted), on the server region it was on.
/// </summary>
[HarmonyPatch]
internal static class JoinLastGamePatch
{
    private const string ButtonName = "EBAU_JoinLastGame";
    private static TextBoxTMP? _codeField;
    private static bool _placeholderHidden;

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void AmongUsClient_OnGameJoined_Postfix()
    {
        try
        {
            if (GameState.IsHost || GameState.IsLocalGame || AmongUsClient.Instance == null)
                return;

            BAUConfigs.LastGameCode.Value = GameCode.IntToGameName(AmongUsClient.Instance.GameId);
            var current = ServerManager.Instance != null ? ServerManager.Instance.CurrentRegion : null;
            BAUConfigs.LastGameRegion.Value = current != null ? current.Name : "";
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "JoinLastGame");
        }
    }

    [HarmonyPatch(typeof(EnterCodeManager), nameof(EnterCodeManager.OnEnable))]
    [HarmonyPostfix]
    private static void EnterCodeManager_OnEnable_Postfix(EnterCodeManager __instance)
    {
        try
        {
            _codeField = __instance.enterCodeField;
            var join = __instance.joinGamePassiveButton;
            if (join == null)
                return;

            var existing = join.transform.parent.Find(ButtonName);
            PassiveButton button;
            if (existing == null)
            {
                button = UnityEngine.Object.Instantiate(join, join.transform.parent);
                button.name = ButtonName;
                button.gameObject.DestroyTextTranslators();

                // Always clickable, in the normal (not greyed out) look
                var rollover = button.GetComponent<ButtonRolloverHandler>();
                if (rollover != null)
                    UnityEngine.Object.Destroy(rollover);
                foreach (var renderer in button.GetComponentsInChildren<SpriteRenderer>(true))
                    renderer.color = Color.white;
                // The greyed-out look is its own child; show the normal one instead
                for (int i = 0; i < button.transform.childCount; i++)
                {
                    var child = button.transform.GetChild(i);
                    string n = child.name;
                    if (n == "Disabled" || n == "Highlight" || n == "Selected")
                        child.gameObject.SetActive(false);
                    else if (n == "Inactive")
                        child.gameObject.SetActive(true);
                }
                BAUPlugin.Logger.Log($"Join Last Game parts: {string.Join(", ", Enumerable.Range(0, button.transform.childCount).Select(i => button.transform.GetChild(i).name))}", "JoinLastGame");
                foreach (var text in button.GetComponentsInChildren<TextMeshPro>(true))
                    text.color = new Color(0.12f, 0.2f, 0.2f, 1f);

                button.ResetOnClick();
                button.OnClick.AddListener((Action)(() => __instance.StartCoroutine(CoJoinLast(__instance))));
            }
            else
            {
                button = existing.GetComponent<PassiveButton>();
            }

            Layout(__instance, join, button);

            bool hasLast = !string.IsNullOrEmpty(BAUConfigs.LastGameCode.Value);
            foreach (var text in button.GetComponentsInChildren<TextMeshPro>(true))
                text.text = hasLast ? $"JOIN LAST GAME ({BAUConfigs.LastGameCode.Value})" : "JOIN LAST GAME";
            button.gameObject.SetActive(true);
            button.enabled = true;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "JoinLastGame");
        }
    }

    // The "Enter code..." hint is hidden whenever the code box has text in it (also when JOIN LAST GAME filled it in),
    // and comes back once the box is empty again and not being typed in
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.Update))]
    [HarmonyPostfix]
    private static void TextBoxTMP_Update_Postfix(TextBoxTMP __instance)
    {
        try
        {
            if (_codeField == null || __instance != _codeField)
                return;
            var placeholder = __instance.placeholderText;
            if (placeholder == null)
                return;

            if (!string.IsNullOrEmpty(__instance.text))
            {
                if (placeholder.enabled)
                    placeholder.enabled = false;
                _placeholderHidden = true;
            }
            else if (_placeholderHidden && !__instance.hasFocus)
            {
                placeholder.enabled = true;
                _placeholderHidden = false;
            }
        }
        catch
        {
            // Leave the box as it is
        }
    }

    // Where everything goes on the Enter Code panel, so the code box, the four fields, JOIN GAME and JOIN LAST GAME
    // all fit inside the panel's outline with even gaps (the game's own layout only had room for one button). The
    // numbers are in the panel's own units, so they scale with the window like the rest of the panel.
    private const float ContentUp = 0.26f;   // the code box and the four fields move up into the empty space under the title
    private const float JoinUp = 0.333f;     // JOIN GAME sits a small gap under CHAT TYPE
    private const float LastDown = 0.232f;   // JOIN LAST GAME sits the same gap under JOIN GAME (from JOIN GAME's own spot)
    private static readonly Dictionary<int, Vector3> _originals = [];

    private static Vector3 Original(Transform t)
    {
        int id = t.GetInstanceID();
        if (!_originals.TryGetValue(id, out var original))
        {
            original = t.localPosition;
            _originals[id] = original;
        }
        return original;
    }

    // Always from the game's own spot, so opening the screen again doesn't move things further
    private static void Place(Transform? t, float dy)
    {
        if (t == null)
            return;
        var original = Original(t);
        t.localPosition = new Vector3(original.x, original.y + dy, original.z);
    }

    private static void Layout(EnterCodeManager manager, PassiveButton join, PassiveButton last)
    {
        if (manager.enterCodeField != null)
            Place(manager.enterCodeField.transform, ContentUp);
        if (manager.fieldsContainer != null)
            Place(manager.fieldsContainer.transform, ContentUp);
        if (manager.loadingIcon != null)
            Place(manager.loadingIcon.transform, JoinUp);
        Place(join.transform, JoinUp);

        var joinSpot = Original(join.transform);
        last.transform.localPosition = new Vector3(joinSpot.x, joinSpot.y - LastDown, joinSpot.z);
    }

    private static IEnumerator CoJoinLast(EnterCodeManager manager)
    {
        string code = BAUConfigs.LastGameCode.Value;
        if (string.IsNullOrEmpty(code))
        {
            BetterNotificationManager.Notify("No last game yet. Join a lobby first.", 3f);
            yield break;
        }

        // Back to the region that lobby was on
        try
        {
            string region = BAUConfigs.LastGameRegion.Value;
            var servers = ServerManager.Instance;
            if (!string.IsNullOrEmpty(region) && servers != null && (servers.CurrentRegion == null || servers.CurrentRegion.Name != region))
            {
                foreach (var info in servers.AvailableRegions)
                {
                    if (info != null && info.Name == region)
                    {
                        servers.SetRegion(info);
                        break;
                    }
                }
            }

            manager.enterCodeField.SetText(code, "");
            // The "Enter code..." hint only belongs in an empty box
            if (manager.enterCodeField.placeholderText != null)
            {
                manager.enterCodeField.placeholderText.enabled = false;
                _placeholderHidden = true;
            }
            manager.gameFound = null;
            manager.LookForGame();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "JoinLastGame");
            yield break;
        }

        // Join as soon as the game says the lobby was found
        for (float waited = 0f; waited < 10f; waited += 0.2f)
        {
            yield return new WaitForSeconds(0.2f);
            if (manager == null)
                yield break;

            if (manager.gameFound != null)
            {
                manager.ClickJoin();
                yield break;
            }
        }

        BetterNotificationManager.Notify($"Lobby {code} could not be found. It may have closed.", 3f);
    }
}
