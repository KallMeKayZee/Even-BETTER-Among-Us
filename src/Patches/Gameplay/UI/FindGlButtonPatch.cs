using BetterAmongUs.Managers;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Adds the "Find GL" button to the Create Game screen, just above the game's own Create Game button.
/// </summary>
[HarmonyPatch]
internal static class FindGlButtonPatch
{
    private const string Tag = "GLFinder";

    // The button goes this much above the Create Game button, as a multiple of that button's own height
    private const float GapFactor = 1.15f;

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.Show))]
    [HarmonyPostfix]
    private static void CreateGameOptions_Show_Postfix(CreateGameOptions __instance)
    {
        AddButton(__instance);
    }

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.Start))]
    [HarmonyPostfix]
    private static void CreateGameOptions_Start_Postfix(CreateGameOptions __instance)
    {
        AddButton(__instance);
    }

    private static void AddButton(CreateGameOptions screen)
    {
        try
        {
            if (screen == null)
                return;

            var create = GlitchedLobbyFinder.FindCreateButton(screen);
            if (create == null)
            {
                BAUPlugin.Logger.Log("Find GL: no Create Game button found on the screen, so no Find GL button.", Tag, logConsole: false);
                return;
            }

            var parent = create.transform.parent;
            var existing = parent.Find(GlitchedLobbyFinder.FindButtonName);
            if (existing != null)
            {
                UpdateLabel(existing.gameObject);
                return;
            }

            var clone = UnityEngine.Object.Instantiate(create, parent);
            clone.name = GlitchedLobbyFinder.FindButtonName;
            clone.gameObject.DestroyTextTranslators();
            clone.gameObject.SetActive(true);

            // Same spot as Create Game, moved straight up by one button height plus a small gap
            float height = ButtonHeight(create);
            clone.transform.position = create.transform.position + new Vector3(0f, height * GapFactor, 0f);

            clone.OnClick = new();
            clone.OnClick.AddListener(() => OnFindClicked());

            UpdateLabel(clone.gameObject);
            BAUPlugin.Logger.Log($"Find GL button added (cloned '{create.name}', height {height:0.00}).", Tag, logConsole: false);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    private static void OnFindClicked()
    {
        if (GlitchedLobbyFinder.Running)
        {
            GlitchedLobbyFinder.Stop("Stopped by you.");
            return;
        }

        GlitchedLobbyFinder.Start();
    }

    private static void UpdateLabel(GameObject button)
    {
        foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text != null)
                text.text = GlitchedLobbyFinder.Running ? "Stop searching" : "Find GL";
        }
    }

    private static float ButtonHeight(PassiveButton button)
    {
        try
        {
            var bounds = new Bounds(button.transform.position, Vector3.zero);
            bool any = false;
            foreach (var renderer in button.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (renderer == null)
                    continue;

                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (any && bounds.size.y > 0.05f)
                return bounds.size.y;
        }
        catch
        {
            // Fall through to the default
        }

        return 0.7f;
    }
}
