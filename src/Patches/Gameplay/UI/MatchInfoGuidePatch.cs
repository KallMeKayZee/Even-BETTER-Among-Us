using BetterAmongUs.Modules;
using BetterAmongUs.Patches.Gameplay.Managers;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using HarmonyLib;
using System.Text;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Adds a "Game Summary" tab to the Match Info Guide that shows the
/// summary of the previous round for every player.
/// </summary>
[HarmonyPatch]
internal static class MatchInfoGuidePatch
{
    private const string TabLabel = "GAME SUMMARY";
    private const string ButtonName = "BAU_GameSummaryTabButton";
    private const string NoGameText = "<size=90%>No round has been played yet.</size>\n\n<size=70%>Finish a round and the results for every player will show up here.</size>";

    private static MatchInfoGuide? guide;
    private static PassiveButton? summaryButton;
    private static GameObject? summaryPanel;
    private static TextMeshPro? summaryText;
    private static bool summaryActive;
    private static readonly List<GameObject> hiddenByUs = [];
    private static readonly List<(Transform Tab, Vector3 Position, Vector3 Scale)> tabLayout = [];
    // In the lobby the summary tab is the only tab: it sits in the middle of the row at its normal size
    private static Vector3 summaryLobbyPosition;
    private static Vector3 summaryLobbyScale = Vector3.one;
    private static readonly List<GameObject> hiddenTabButtons = [];
    // Parts of the guide that only make sense with several tabs: the grey strip behind the tab buttons
    // and the controller glyphs next to them. The title text says "Game Summary" in the lobby.
    private const string LobbyTitle = "GAME SUMMARY";
    private static readonly List<GameObject> lobbyHideObjects = [];
    private static readonly List<GameObject> lobbyHidden = [];
    private static TextMeshPro? guideTitle;
    private static string? originalTitle;
    private static bool loggedHierarchy;
    private static bool loggedOpen;
    private static bool openedInLobby;

    [HarmonyPatch(typeof(MatchInfoGuide), nameof(MatchInfoGuide.Awake))]
    [HarmonyPostfix]
    private static void MatchInfoGuide_Awake_Postfix(MatchInfoGuide __instance)
    {
        try
        {
            LogHierarchyOnce(__instance);
            CreateSummaryTab(__instance);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "MatchInfoGuidePatch");
        }
    }

    [HarmonyPatch(typeof(MatchInfoGuide), nameof(MatchInfoGuide.SetActiveTab))]
    [HarmonyPrefix]
    private static bool MatchInfoGuide_SetActiveTab_Prefix(MatchInfoGuide __instance)
    {
        if (__instance != guide)
            return true;

        // In the lobby only the Game Summary tab exists: the game's own tabs (players, settings, roles)
        // have nothing to show there, so the game is not asked to switch to one of them
        if (GameState.IsLobby)
            return false;

        // Another tab was chosen: hide ours and let the game handle the rest
        HideSummary();
        return true;
    }

    [HarmonyPatch(typeof(MatchInfoGuide), nameof(MatchInfoGuide.Open))]
    [HarmonyPostfix]
    private static void MatchInfoGuide_Open_Postfix(MatchInfoGuide __instance)
    {
        if (__instance != guide)
            return;

        ApplyTabLayout();

        // In the lobby the game refuses to open the guide, so open it ourselves
        // and go straight to the previous round's summary
        if (GameState.IsLobby)
        {
            OpenInLobby(__instance);
            ShowSummary();
        }
        else if (summaryActive)
            RefreshText(); // keep the text fresh in case the guide was left on our tab

        if (!loggedOpen && summaryButton != null)
        {
            loggedOpen = true;
            var sb = new StringBuilder("After open:\n");
            foreach (var (tab, _, _) in tabLayout)
            {
                if (tab != null)
                    sb.AppendLine($"  {tab.name} activeInHierarchy={tab.gameObject.activeInHierarchy} pos={tab.position} scale={tab.localScale}");
            }
            if (summaryText != null)
                sb.AppendLine($"  SummaryText pos={summaryText.transform.position} size={summaryText.rectTransform.sizeDelta} lossy={summaryText.transform.lossyScale}");
            BAUPlugin.Logger.Log(sb.ToString(), "MatchInfoGuideTree", logConsole: false);
        }
    }

    [HarmonyPatch(typeof(MatchInfoGuide), nameof(MatchInfoGuide.ToggleActive))]
    [HarmonyPrefix]
    private static bool MatchInfoGuide_ToggleActive_Prefix(MatchInfoGuide __instance)
    {
        if (!GameState.IsLobby || __instance != guide)
            return true;

        // Lobby: handle opening/closing ourselves
        var parent = __instance.MatchInfoParent;
        if (parent != null && parent.activeSelf)
        {
            CloseInLobby(__instance);
        }
        else
        {
            ApplyTabLayout();
            OpenInLobby(__instance);
            ShowSummary();
        }
        return false;
    }

    [HarmonyPatch(typeof(MatchInfoGuide), nameof(MatchInfoGuide.Close))]
    [HarmonyPrefix]
    private static bool MatchInfoGuide_Close_Prefix(MatchInfoGuide __instance)
    {
        if (__instance != guide || !openedInLobby)
            return true;

        CloseInLobby(__instance);
        return false;
    }

    private static void OpenInLobby(MatchInfoGuide instance)
    {
        var parent = instance.MatchInfoParent;
        if (parent == null || parent.activeSelf)
            return;

        openedInLobby = true;
        parent.SetActive(true); // TransitionOpen plays the open animation on enable

        // Enabling the guide may bring back the game's own title text, so set the lobby look again right away
        ApplyLobbyLook(true);
    }

    private static void CloseInLobby(MatchInfoGuide instance)
    {
        openedInLobby = false;
        var parent = instance.MatchInfoParent;
        if (parent == null || !parent.activeSelf)
            return;

        parent.SetActive(false);
    }

    [HarmonyPatch(typeof(MatchInfoGuide), nameof(MatchInfoGuide.Update))]
    [HarmonyPostfix]
    private static void MatchInfoGuide_Update_Postfix(MatchInfoGuide __instance)
    {
        // The game may move its tab buttons back; keep our 4-tab layout applied
        if (__instance == guide)
            ApplyTabLayout();
    }

    private static void ApplyTabLayout()
    {
        bool lobby = GameState.IsLobby;

        foreach (var (tab, pos, scale) in tabLayout)
        {
            if (tab == null)
                continue;

            bool isSummary = summaryButton != null && tab == summaryButton.transform;

            if (lobby && !isSummary)
            {
                // The game's own tabs have nothing to show in the lobby, so only the summary tab is left
                if (tab.gameObject.activeSelf)
                {
                    tab.gameObject.SetActive(false);
                    hiddenTabButtons.Add(tab.gameObject);
                }
                continue;
            }

            if (!lobby && !isSummary && hiddenTabButtons.Contains(tab.gameObject))
            {
                // Back in a round: all four tabs again
                tab.gameObject.SetActive(true);
                hiddenTabButtons.Remove(tab.gameObject);
            }

            var targetPos = lobby ? summaryLobbyPosition : pos;
            var targetScale = lobby ? summaryLobbyScale : scale;
            if (tab.localPosition != targetPos)
                tab.localPosition = targetPos;
            if (tab.localScale != targetScale)
                tab.localScale = targetScale;
        }

        // The lobby only has the summary, so its tab button is not needed there either
        if (summaryButton != null && summaryButton.gameObject.activeSelf == lobby)
            summaryButton.gameObject.SetActive(!lobby);

        ApplyLobbyLook(lobby);
    }

    /// <summary>
    /// In the lobby the guide is just the game summary: no grey tab strip, no controller glyphs
    /// and the title says "Game Summary". During a round everything is back as the game made it.
    /// </summary>
    private static void ApplyLobbyLook(bool lobby)
    {
        foreach (var go in lobbyHideObjects)
        {
            if (go == null)
                continue;

            if (lobby)
            {
                if (go.activeSelf)
                {
                    go.SetActive(false);
                    lobbyHidden.Add(go);
                }
            }
            else if (lobbyHidden.Contains(go))
            {
                // Only what was hidden here is shown again, the game decides about everything else
                go.SetActive(true);
                lobbyHidden.Remove(go);
            }
        }

        if (guideTitle == null)
            return;

        string current = guideTitle.text;
        if (lobby)
        {
            if (current != LobbyTitle)
            {
                // Keep the game's own title to put it back during a round
                if (!string.IsNullOrEmpty(current))
                    originalTitle = current;
                guideTitle.text = LobbyTitle;
            }
        }
        else if (current == LobbyTitle && !string.IsNullOrEmpty(originalTitle))
        {
            guideTitle.text = originalTitle;
        }
    }

    private static void FindLobbyLookObjects(MatchInfoGuide instance)
    {
        lobbyHideObjects.Clear();
        lobbyHidden.Clear();
        guideTitle = null;
        originalTitle = null;

        var root = instance.MatchInfoParent != null ? instance.MatchInfoParent.transform : instance.transform;
        foreach (var name in new[] { "Header", "LeftInputDisplayGlyph", "RightInputDisplayGlyph" })
        {
            var child = root.Find(name);
            if (child != null)
                lobbyHideObjects.Add(child.gameObject);
            else
                BAUPlugin.Logger.Warning($"Match Info guide object '{name}' not found", "MatchInfoGuidePatch");
        }

        var title = root.Find("Text_Title");
        if (title != null)
            guideTitle = title.GetComponent<TextMeshPro>();
        if (guideTitle == null)
            BAUPlugin.Logger.Warning("Match Info guide title not found", "MatchInfoGuidePatch");
    }

    private static void CreateSummaryTab(MatchInfoGuide instance)
    {
        var tabs = instance.TabButtons;
        if (tabs == null || tabs.Count == 0)
        {
            BAUPlugin.Logger.Warning("MatchInfoGuide has no tab buttons", "MatchInfoGuidePatch");
            return;
        }

        var last = tabs[tabs.Count - 1];
        if (last.transform.parent != null && last.transform.parent.Find(ButtonName) != null)
            return; // already added

        guide = instance;
        summaryActive = false;
        loggedOpen = false;
        hiddenByUs.Clear();
        tabLayout.Clear();
        hiddenTabButtons.Clear();
        FindLobbyLookObjects(instance);

        // --- Tab button: clone the last tab and fit all tabs in the original row width ---
        summaryButton = UnityEngine.Object.Instantiate(last, last.transform.parent);
        summaryButton.name = ButtonName;
        summaryButton.gameObject.DestroyTextTranslators();
        LayoutTabs(tabs, summaryButton);

        var label = summaryButton.buttonText;
        if (label == null)
            label = summaryButton.GetComponentInChildren<TextMeshPro>(true);
        if (label != null)
        {
            float size = label.fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.35f;
            label.enableWordWrapping = false;
            label.text = TabLabel;
        }

        summaryButton.OnClick = new();
        summaryButton.OnClick.AddListener(() => ShowSummary());
        summaryButton.SelectButton(false);

        // --- Content panel with the summary text ---
        CreatePanel(instance);
    }

    /// <summary>
    /// Spreads the original tabs plus the new one evenly across the space the
    /// original tabs used, shrinking them uniformly so they all fit.
    /// </summary>
    private static void LayoutTabs(Il2CppSystem.Collections.Generic.List<MatchInfoGuideTabButton> tabs, PassiveButton extra)
    {
        int count = tabs.Count;
        int newCount = count + 1;

        float x0 = tabs[0].transform.localPosition.x;
        float xN = tabs[count - 1].transform.localPosition.x;
        float step = count > 1 ? (xN - x0) / (count - 1) : 2f;
        float left = x0 - step / 2f;
        float newStep = step * count / newCount;
        float scale = (float)count / newCount;

        // Lobby layout: the summary tab alone, in the middle of the row the original tabs use
        var extraPos = extra.transform.localPosition;
        summaryLobbyPosition = new Vector3((x0 + xN) / 2f, extraPos.y, extraPos.z - 0.01f);
        summaryLobbyScale = extra.transform.localScale;

        var all = new List<Transform>();
        for (int i = 0; i < count; i++) all.Add(tabs[i].transform);
        all.Add(extra.transform);

        for (int i = 0; i < all.Count; i++)
        {
            var t = all[i];
            var pos = t.localPosition;
            // Our tab sits slightly in front so it can never be covered by its neighbour
            float z = t == extra.transform ? pos.z - 0.01f : pos.z;
            var newPos = new Vector3(left + newStep * (i + 0.5f), pos.y, z);
            var sc = t.localScale;
            var newScale = new Vector3(sc.x * scale, sc.y * scale, sc.z);
            tabLayout.Add((t, newPos, newScale));
        }

        ApplyTabLayout();
    }

    private static void CreatePanel(MatchInfoGuide instance)
    {
        // Content area: reuse the settings tab's visible region
        SpriteRenderer? area = instance.matchInfoSettingsMaskArea;
        if (area == null)
            area = instance.matchInfoPlayersMaskArea;
        Transform parent = instance.MatchInfoParent != null ? instance.MatchInfoParent.transform : instance.transform;

        summaryPanel = new GameObject("BAU_GameSummaryTab");
        summaryPanel.layer = parent.gameObject.layer;
        summaryPanel.transform.SetParent(parent, false);

        // Use an existing in-guide text as the style source
        TextMeshPro? source = null;
        if (instance.rolesEnabledMessage != null)
            source = instance.rolesEnabledMessage.GetComponentInChildren<TextMeshPro>(true);
        if (source == null && summaryButton != null)
            source = summaryButton.buttonText;
        if (source == null)
        {
            BAUPlugin.Logger.Warning("No text source found for summary tab", "MatchInfoGuidePatch");
            return;
        }

        var textObj = UnityEngine.Object.Instantiate(source.gameObject, summaryPanel.transform);
        textObj.name = "SummaryText";
        textObj.SetActive(true);
        textObj.DestroyTextTranslators();
        for (int i = textObj.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(textObj.transform.GetChild(i).gameObject);

        summaryText = textObj.GetComponent<TextMeshPro>();
        summaryText.richText = true;
        summaryText.alignment = TextAlignmentOptions.TopLeft;
        summaryText.enableWordWrapping = true;
        summaryText.overflowMode = TextOverflowModes.Truncate;
        summaryText.color = Color.white;
        summaryText.outlineWidth = 0.2f;
        summaryText.outlineColor = Color.black;

        float baseSize = Mathf.Max(source.fontSize, 2f);
        summaryText.enableAutoSizing = true;
        summaryText.fontSizeMax = baseSize * 1.2f;
        summaryText.fontSizeMin = baseSize * 0.2f;

        if (area != null)
        {
            var b = GetWorldRect(area);
            var lossy = textObj.transform.lossyScale;
            float zFront = parent.position.z - 4.5f; // in front of the guide background, like the tab panels

            textObj.transform.position = new Vector3(b.center.x, b.center.y, zFront);
            summaryText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            summaryText.rectTransform.sizeDelta = new Vector2(
                b.size.x * 0.94f / Mathf.Max(Mathf.Abs(lossy.x), 0.0001f),
                b.size.y * 0.92f / Mathf.Max(Mathf.Abs(lossy.y), 0.0001f));
        }

        summaryPanel.SetActive(false);
    }

    /// <summary>
    /// World-space rectangle of a sprite, computed from its transform so it also
    /// works while the sprite's panel is inactive (Renderer.bounds is empty then).
    /// </summary>
    private static Bounds GetWorldRect(SpriteRenderer sr)
    {
        var t = sr.transform;
        if (sr.sprite == null)
            return new Bounds(t.position, new Vector3(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y), 0f));

        var local = sr.sprite.bounds;
        var center = t.TransformPoint(local.center);
        var lossy = t.lossyScale;
        var size = new Vector3(Mathf.Abs(local.size.x * lossy.x), Mathf.Abs(local.size.y * lossy.y), 0f);
        return new Bounds(center, size);
    }

    private static void ShowSummary()
    {
        if (guide == null || summaryPanel == null)
            return;

        // Hide every other tab's content
        var contents = guide.settingsTabs;
        if (contents != null)
        {
            for (int i = 0; i < contents.Count; i++)
                Hide(contents[i]);
        }

        // If the players tab isn't part of settingsTabs, hide its area too
        if (contents == null || contents.Count < guide.TabButtons.Count)
        {
            if (guide.matchInfoPlayersMaskArea != null && guide.matchInfoPlayersMaskArea.transform.parent != null)
                Hide(guide.matchInfoPlayersMaskArea.transform.parent.gameObject);
        }

        var tabs = guide.TabButtons;
        for (int i = 0; i < tabs.Count; i++)
            tabs[i].SelectButton(false);

        if (summaryButton != null)
            summaryButton.SelectButton(true);
        summaryActive = true;
        RefreshText();
        summaryPanel.SetActive(true);
    }

    private static void HideSummary()
    {
        if (!summaryActive)
            return;

        summaryActive = false;
        if (summaryPanel != null)
            summaryPanel.SetActive(false);
        if (summaryButton != null)
            summaryButton.SelectButton(false);

        foreach (var go in hiddenByUs)
        {
            if (go != null) go.SetActive(true);
        }
        hiddenByUs.Clear();
    }

    private static void Hide(GameObject? go)
    {
        if (go == null || go == summaryPanel || !go.activeSelf)
            return;

        // Never hide a parent of our own panel or of the tab buttons
        if (summaryPanel != null && summaryPanel.transform.IsChildOf(go.transform))
            return;
        if (summaryButton != null && summaryButton.transform.IsChildOf(go.transform))
            return;

        go.SetActive(false);
        hiddenByUs.Add(go);
    }

    private static void RefreshText()
    {
        if (summaryText == null)
            return;

        summaryText.text = GameSummaryPatch.LastSummary ?? NoGameText;
    }

    // Writes the guide's object tree to the BepInEx log once, to help adjust the layout
    private static void LogHierarchyOnce(MatchInfoGuide instance)
    {
        if (loggedHierarchy)
            return;
        loggedHierarchy = true;

        var sb = new StringBuilder();
        sb.AppendLine($"TabButtons={instance.TabButtons?.Count} settingsTabs={instance.settingsTabs?.Count} numOfTabs={instance.numOfTabs}");
        void Walk(Transform t, int depth)
        {
            if (depth > 5) return;
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name} active={t.gameObject.activeSelf} pos={t.position} scale={t.localScale}");
            for (int i = 0; i < t.childCount; i++)
                Walk(t.GetChild(i), depth + 1);
        }
        Walk(instance.transform, 0);
        BAUPlugin.Logger.Log(sb.ToString(), "MatchInfoGuideTree", logConsole: false);
    }
}
