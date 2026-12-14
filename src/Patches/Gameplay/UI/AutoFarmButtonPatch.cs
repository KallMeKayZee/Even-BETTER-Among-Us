using BetterAmongUs.Managers.AutoFarm;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Adds the "Auto Farm" button to the Create Game screen, just above the game's own Create Game button.
/// Pressing it opens the Auto Farm menu.
/// </summary>
[HarmonyPatch]
internal static class AutoFarmButtonPatch
{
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

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    [HarmonyPostfix]
    private static void MainMenuManager_Start_Postfix()
    {
        try
        {
            FarmBridge.EnsureRunner();
            FarmBridge.OnMainMenu();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, FarmBridge.Tag);
        }
    }

    private static void AddButton(CreateGameOptions screen)
    {
        try
        {
            if (screen == null)
                return;

            var create = FarmBridge.FindCreateButton(screen);
            if (create == null)
            {
                FarmBridge.Log("No Create Game button found on the screen, so no Auto Farm button.");
                return;
            }

            FarmUi.CaptureTheme(create);
            var parent = create.transform.parent;
            if (parent.Find(FarmBridge.AutoFarmButtonName) != null)
                return;

            var clone = UnityEngine.Object.Instantiate(create, parent);
            clone.name = FarmBridge.AutoFarmButtonName;
            clone.gameObject.DestroyTextTranslators();
            clone.gameObject.SetActive(true);

            float height = ButtonHeight(create);
            clone.transform.position = create.transform.position + new Vector3(0f, height * GapFactor, 0f);

            clone.OnClick = new();
            clone.OnClick.AddListener(() => OnClicked(create));

            foreach (var text in clone.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text != null)
                    text.text = "Auto Farm";
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, FarmBridge.Tag);
        }
    }

    private static void OnClicked(PassiveButton createButton)
    {
        FarmUi.CaptureTheme(createButton);
        FarmBridge.EnsureRunner();
        FarmMenu.Show();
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
