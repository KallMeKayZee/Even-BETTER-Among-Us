using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Managers;
using BetterAmongUs.Managers.AutoFarm;
using BetterAmongUs.Modules;
using BetterAmongUs.Utilities;
using HarmonyLib;
using System.Collections;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Client;

/// <summary>
/// Adds a RESTART button between CREDITS and QUIT on the main menu. It closes Among Us and starts it again
/// through the store it came from (Steam, Epic Games, Microsoft Store or itch.io).
/// </summary>
[HarmonyPatch]
internal static class RestartButtonPatch
{
    private const string ButtonName = "EBAU_RestartButton";

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    [HarmonyPostfix]
    private static void MainMenuManager_Start_Postfix(MainMenuManager __instance)
    {
        __instance.StartCoroutine(CoAdd(__instance));
    }

    // The game places these buttons for the screen shape first, so the layout is done a moment later
    private static IEnumerator CoAdd(MainMenuManager menu)
    {
        yield return null;
        yield return null;

        try
        {
            var credits = menu.creditsButton;
            var quit = menu.quitButton;
            if (credits == null || quit == null || quit.transform.parent.Find(ButtonName) != null)
                yield break;

            var parent = quit.transform.parent;
            float creditsWidth = Width(credits, parent);
            float quitWidth = Width(quit, parent);
            Vector3 left = credits.transform.localPosition;
            Vector3 right = quit.transform.localPosition;
            float start = left.x - creditsWidth / 2f;
            float end = right.x + quitWidth / 2f;
            float gap = Mathf.Max(0.05f, (right.x - quitWidth / 2f) - (left.x + creditsWidth / 2f));
            float width = (end - start - 2f * gap) / 3f;

            var restart = UnityEngine.Object.Instantiate(quit, parent);
            restart.name = ButtonName;
            restart.gameObject.DestroyTextTranslators();
            foreach (var text in restart.GetComponentsInChildren<TextMeshPro>(true))
                text.text = "RESTART";

            // Keep the game from moving them back
            foreach (var button in new[] { credits, quit, restart })
            {
                var position = button.GetComponent<AspectPosition>();
                if (position != null) position.enabled = false;
                var scaled = button.GetComponent<AspectScaledAsset>();
                if (scaled != null) scaled.enabled = false;
            }

            Place(credits, creditsWidth, width, start + width / 2f, left);
            Place(restart, quitWidth, width, start + width + gap + width / 2f, right);
            Place(quit, quitWidth, width, start + 2f * (width + gap) + width / 2f, right);

            restart.ResetOnClick();
            restart.OnClick.AddListener((Action)Restart);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "RestartButton");
        }
    }

    // How wide the button looks, in the parent's units
    private static float Width(PassiveButton button, Transform parent)
    {
        float worldWidth = 0f;
        foreach (var renderer in button.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.enabled && renderer.sprite != null)
                worldWidth = Mathf.Max(worldWidth, renderer.bounds.size.x);
        }
        if (worldWidth <= 0f)
        {
            var box = button.GetComponent<BoxCollider2D>();
            return box != null ? box.size.x * button.transform.localScale.x : 1f;
        }
        return worldWidth / Mathf.Max(0.0001f, parent.lossyScale.x);
    }

    // Narrows a button to the new width; the text keeps its size
    private static void Place(PassiveButton button, float oldWidth, float newWidth, float x, Vector3 basePos)
    {
        float factor = newWidth / Mathf.Max(0.0001f, oldWidth);
        var scale = button.transform.localScale;
        button.transform.localScale = new Vector3(scale.x * factor, scale.y, scale.z);
        button.transform.localPosition = new Vector3(x, basePos.y, basePos.z);

        foreach (var text in button.GetComponentsInChildren<TextMeshPro>(true))
        {
            var t = text.transform;
            t.localScale = new Vector3(t.localScale.x / factor, t.localScale.y, t.localScale.z);
            text.horizontalAlignment = HorizontalAlignmentOptions.Center;
            t.localPosition = new Vector3(0f, t.localPosition.y, t.localPosition.z);
        }
    }

    // A small hidden helper waits for this game to close and starts it again. Steam counts the helper as part
    // of the game (it was started by it) and ignores a steam:// launch while it runs, so the Steam copy (and
    // itch.io) is started from its exe; Epic Games and the Microsoft Store go through their launcher.
    private static void Restart()
    {
        try
        {
            string game = Path.GetDirectoryName(Application.dataPath) ?? "";
            string exe = Path.Combine(game, "Among Us.exe");
            var kind = GameStore.Detect(game);
            string start = kind is GameStore.Kind.Steam or GameStore.Kind.Other
                ? $"start \"\" /d \"{game}\" \"{exe}\""
                : GameStore.CmdStart(game);

            var info = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c timeout /t 4 /nobreak >nul & {start}")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = game,
            };
            // The mod loader marks this process as already loaded through environment variables; the new game
            // would inherit them and start without EBAU, so they are left out
            foreach (var key in info.Environment.Keys.ToList())
            {
                if (key.StartsWith("DOORSTOP", StringComparison.OrdinalIgnoreCase))
                    info.Environment.Remove(key);
            }
            using (System.Diagnostics.Process.Start(info)) { }
            BAUPlugin.Logger.Log($"Restart button: {GameStore.Name(game)} starts it again in a few seconds", "RestartButton");
            Application.Quit();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "RestartButton");
            BetterNotificationManager.Notify($"Could not restart: {ex.Message}", 4f);
        }
    }
}