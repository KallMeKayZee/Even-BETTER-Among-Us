using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI.Settings;

/// <summary>
/// Three custom preset buttons under the game's own CORE SETTINGS / ROLES GALORE presets on the Game Presets
/// tab. Left-click applies a preset (after the game's own confirm popup). Right-click opens a small menu:
/// apply, save the current game settings, save the current role settings, rename, reset. Only the host can
/// use them, and only in Classic games. Everything is made from clones of the game's own buttons and popup.
/// </summary>
[HarmonyPatch]
internal static class SettingsPresetsPatch
{
    private const string Tag = "Presets";
    private const string SlotPrefix = "BAU_PresetSlot";
    private const float Gap = 0.12f;

    private static GamePresetsTab? _tab;
    private static readonly PassiveButton?[] _slots = new PassiveButton?[SettingsPresetStore.SlotCount];
    private static string _defaultDescription = "";
    private static string _lastFeedback = "";
    private static float _feedbackUntil;
    private static bool _dumped;

    // Context menu
    private static GameObject? _menu;
    private static int _menuSlot = -1;

    // Confirm popup (a clone of the game's preset confirm popup)
    private static GameObject? _confirm;
    private static TextMeshPro? _confirmText;
    private static PassiveButton? _confirmOk;
    private static Action? _confirmAction;

    // Rename
    private static int _renameSlot = -1;
    private static string _renameBuffer = "";
    private static int _escapeFrame = -1;
    private static bool _escapeRelease;
    private static int _escapeReleaseFrame = -1;

    private static void Log(string message) => BAUPlugin.Logger.Log(message, Tag, logConsole: false);

    internal static bool Renaming => _renameSlot >= 0;

    #region Building

    [HarmonyPatch(typeof(GamePresetsTab), nameof(GamePresetsTab.Start))]
    [HarmonyPostfix]
    private static void GamePresetsTab_Start_Postfix(GamePresetsTab __instance)
    {
        try
        {
            Build(__instance);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    [HarmonyPatch(typeof(GamePresetsTab), nameof(GamePresetsTab.OnEnable))]
    [HarmonyPostfix]
    private static void GamePresetsTab_OnEnable_Postfix(GamePresetsTab __instance)
    {
        if (_tab == __instance)
            RefreshSlots();
    }

    [HarmonyPatch(typeof(GamePresetsTab), nameof(GamePresetsTab.OnDisable))]
    [HarmonyPostfix]
    private static void GamePresetsTab_OnDisable_Postfix()
    {
        CloseAll();
    }

    private static void Build(GamePresetsTab tab)
    {
        _tab = tab;
        CloseAll();

        var menu = GameSettingMenu.Instance;
        var template = menu != null ? menu.GameSettingsButton : null;
        if (template == null || tab.StandardPresetButton == null || tab.SecondPresetButton == null)
        {
            Log("The preset tab or the button template is missing, no custom presets.");
            return;
        }

        if (tab.PresetDescriptionText != null)
            _defaultDescription = tab.PresetDescriptionText.text;

        DumpTab(tab);

        // The area under the two big preset cards
        var cards = Bounds(tab.StandardPresetButton.gameObject);
        cards.Encapsulate(Bounds(tab.SecondPresetButton.gameObject));
        var templateBounds = Bounds(template.gameObject);

        float width = (cards.size.x - Gap * 2f) / SettingsPresetStore.SlotCount;
        float scale = width / Mathf.Max(0.01f, templateBounds.size.x);
        float height = templateBounds.size.y * scale;
        float y = cards.min.y - Gap - height / 2f;

        for (int i = 0; i < SettingsPresetStore.SlotCount; i++)
        {
            var old = tab.transform.Find(SlotPrefix + i);
            if (old != null)
                UnityEngine.Object.Destroy(old.gameObject);

            var slot = CloneButton(template, tab.transform, SlotPrefix + i);
            slot.transform.localScale = Vector3.Scale(template.transform.lossyScale, new Vector3(scale, scale, 1f));
            slot.transform.localScale = new Vector3(
                slot.transform.localScale.x / tab.transform.lossyScale.x,
                slot.transform.localScale.y / tab.transform.lossyScale.y, 1f);

            float x = cards.min.x + width / 2f + i * (width + Gap);
            var center = Bounds(slot.gameObject).center;
            var shift = new Vector3(x - center.x, y - center.y, 0f);
            slot.transform.position += shift;
            slot.transform.position = new Vector3(slot.transform.position.x, slot.transform.position.y, tab.StandardPresetButton.transform.position.z);

            int index = i;
            slot.OnClick.AddListener(() => OnSlotClicked(index));
            slot.OnMouseOver.AddListener(() => ShowSlotInfo(index));
            slot.OnMouseOut.AddListener(() => SetDescription(_defaultDescription));
            CenterText(slot);
            _slots[i] = slot;
        }

        RefreshSlots();
        Log($"Custom preset buttons added under the preset cards (width {width:0.00}, scale {scale:0.00}).");
    }

    private static PassiveButton CloneButton(PassiveButton template, Transform parent, string name)
    {
        var clone = UnityEngine.Object.Instantiate(template, parent);
        clone.name = name;
        clone.gameObject.DestroyTextTranslators();
        clone.ResetOnClick();
        GcSafe.SetField(clone, nameof(PassiveButton.OnMouseOver), new UnityEngine.Events.UnityEvent());
        GcSafe.SetField(clone, nameof(PassiveButton.OnMouseOut), new UnityEngine.Events.UnityEvent());
        clone.gameObject.SetActive(true);
        clone.enabled = true;
        clone.SelectButton(false);
        return clone;
    }

    // The game's tab buttons have their text on the right; ours is centred and shrinks for long names
    private static void CenterText(PassiveButton button)
    {
        var text = button.buttonText != null ? button.buttonText : button.GetComponentInChildren<TextMeshPro>(true);
        if (text == null)
            return;

        var spriteBounds = Bounds(button.gameObject);
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.enableAutoSizing = true;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = text.fontSize * 0.35f;

        var rect = text.rectTransform;
        float lossyX = Mathf.Max(0.0001f, Mathf.Abs(text.transform.lossyScale.x));
        rect.sizeDelta = new Vector2(spriteBounds.size.x * 0.88f / lossyX, rect.sizeDelta.y);
        rect.pivot = new Vector2(0.5f, rect.pivot.y);
        text.transform.position = new Vector3(spriteBounds.center.x, text.transform.position.y, text.transform.position.z);
    }

    private static Bounds Bounds(GameObject go)
    {
        bool any = false;
        var result = new Bounds(go.transform.position, Vector3.zero);
        foreach (var renderer in go.GetComponentsInChildren<SpriteRenderer>(false))
        {
            if (renderer == null || !renderer.enabled || renderer.sprite == null)
                continue;

            if (!any)
            {
                result = renderer.bounds;
                any = true;
            }
            else
            {
                result.Encapsulate(renderer.bounds);
            }
        }

        return result;
    }

    private static void DumpTab(GamePresetsTab tab)
    {
        if (_dumped)
            return;

        _dumped = true;
        try
        {
            foreach (var child in tab.GetComponentsInChildren<Transform>(true))
            {
                if (child.parent != tab.transform)
                    continue;
                var b = Bounds(child.gameObject);
                Log($"Preset tab child '{child.name}' active={child.gameObject.activeSelf} pos={child.position} bounds={b.min}..{b.max}");
            }
        }
        catch (Exception ex)
        {
            Log($"Could not list the preset tab: {ex.Message}");
        }
    }

    #endregion

    #region Slot state

    private static bool Usable(out string why)
    {
        if (!GameState.IsHost)
        {
            why = "Only the host can use presets";
            return false;
        }

        if (!GameState.IsNormalGame)
        {
            why = "Custom presets work in Classic games only";
            return false;
        }

        why = "";
        return true;
    }

    private static void RefreshSlots()
    {
        bool usable = Usable(out _);
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            if (slot == null)
                continue;

            var data = SettingsPresetStore.Get(i);
            string label = i == _renameSlot ? RenameLabel() : data.Name;
            SetLabel(slot, label, data.IsEmpty && i != _renameSlot);

            slot.enabled = usable;
            var inactive = slot.inactiveSprites != null ? slot.inactiveSprites.GetComponent<SpriteRenderer>() : null;
            if (inactive != null)
                inactive.color = usable ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);

            slot.SelectButton(i == _menuSlot || i == _renameSlot);
        }
    }

    private static void SetLabel(PassiveButton slot, string label, bool dim)
    {
        var text = slot.buttonText != null ? slot.buttonText : slot.GetComponentInChildren<TextMeshPro>(true);
        if (text == null)
            return;

        if (text.text != label)
            text.text = label;

        var color = text.color;
        float alpha = dim ? 0.55f : 1f;
        if (!Mathf.Approximately(color.a, alpha))
            text.color = new Color(color.r, color.g, color.b, alpha);
    }

    private static void ShowSlotInfo(int index)
    {
        if (Renaming || _menu != null)
            return;

        if (!Usable(out string why))
        {
            SetDescription(why);
            return;
        }

        var data = SettingsPresetStore.Get(index);
        string game = data.HasGame ? $"game settings ({data.GameSavedAt:MMM d, HH:mm})" : "no game settings";
        string roles = data.HasRoles ? $"role settings ({data.RolesSavedAt:MMM d, HH:mm})" : "no role settings";
        string action = data.IsEmpty ? "Right-click to save the current settings here." : "Click to apply. Right-click for options.";
        SetDescription($"<b>{data.Name}</b>: {game}, {roles}.\n{action}");
    }

    private static void SetDescription(string text)
    {
        if (_tab != null && _tab.PresetDescriptionText != null)
            _tab.PresetDescriptionText.text = text;
    }

    private static void Feedback(string text, bool ok, bool notify = false)
    {
        _lastFeedback = ok ? text : $"<color=#FF7A7A>{text}</color>";
        _feedbackUntil = Time.realtimeSinceStartup + 8f;
        SetDescription(_lastFeedback);
        Log(text);
    }

    #endregion

    #region Clicks

    private static void OnSlotClicked(int index)
    {
        if (Renaming)
        {
            if (index != _renameSlot)
                CancelRename();
            return;
        }

        CloseMenu();

        if (!Usable(out string why))
        {
            Feedback(why, false);
            return;
        }

        var data = SettingsPresetStore.Get(index);
        if (data.IsEmpty)
        {
            Feedback($"{data.Name} is empty. Right-click it to save the current settings here.", false);
            return;
        }

        string parts = data.HasGame && data.HasRoles ? "game settings and role settings" : data.HasGame ? "game settings" : "role settings";
        Confirm($"Apply <b>{data.Name}</b>?\nThis replaces your current {parts}.", () =>
        {
            bool ok = SettingsPresetStore.Apply(index, out string message);
            Feedback(message, ok, true);
            if (ok)
                RefreshOpenTabs();
        });
    }

    private static void RefreshOpenTabs()
    {
        var menu = GameSettingMenu.Instance;
        if (menu == null)
            return;

        try
        {
            if (menu.GameSettingsTab != null)
                menu.GameSettingsTab.RefreshChildren();
        }
        catch (Exception ex)
        {
            Log($"Game settings tab refresh: {ex.Message}");
        }

        try
        {
            if (menu.RoleSettingsTab != null)
                menu.RoleSettingsTab.RefreshChildren();
        }
        catch (Exception ex)
        {
            Log($"Role settings tab refresh: {ex.Message}");
        }
    }

    #endregion

    #region Context menu

    private static void OpenMenu(int index)
    {
        CloseMenu();
        if (_tab == null || _slots[index] == null)
            return;

        if (!Usable(out string why))
        {
            Feedback(why, false);
            return;
        }

        var template = GameSettingMenu.Instance != null ? GameSettingMenu.Instance.GameSettingsButton : null;
        if (template == null)
            return;

        var data = SettingsPresetStore.Get(index);
        var items = new List<(string label, Action action)>();
        if (!data.IsEmpty)
            items.Add(("Apply", () => OnSlotClicked(index)));
        items.Add(("Save game settings", () => SaveFromMenu(index, false)));
        items.Add(("Save role settings", () => SaveFromMenu(index, true)));
        items.Add(("Rename", () => StartRename(index)));
        items.Add(("Reset", () => ResetFromMenu(index)));

        _menuSlot = index;
        _menu = new GameObject("BAU_PresetMenu");
        _menu.layer = _tab.gameObject.layer;
        _menu.transform.SetParent(_tab.transform, false);

        var slotBounds = Bounds(_slots[index]!.gameObject);
        float itemWidth = slotBounds.size.x * 1.05f;
        float templateWidth = Bounds(template.gameObject).size.x;
        float itemScale = itemWidth / Mathf.Max(0.01f, templateWidth);
        float itemHeight = Bounds(template.gameObject).size.y * itemScale;
        float spacing = itemHeight * 0.18f;
        float pad = itemHeight * 0.35f;
        float menuHeight = pad * 2f + items.Count * itemHeight + (items.Count - 1) * spacing;
        float menuWidth = itemWidth + pad * 2f;

        // Above the slot, kept inside the settings panel
        float z = _slots[index]!.transform.position.z - 30f;
        var center = new Vector3(slotBounds.center.x, slotBounds.max.y + Gap + menuHeight / 2f, z);
        var panel = PanelBounds();
        if (panel.HasValue)
        {
            float halfW = menuWidth / 2f;
            center.x = Mathf.Clamp(center.x, panel.Value.min.x + halfW, panel.Value.max.x - halfW);
            center.y = Mathf.Min(center.y, panel.Value.max.y - menuHeight / 2f);
        }

        // Invisible blocker over the whole screen: a click outside the menu closes it and reaches nothing else
        var blocker = CloneButton(template, _menu.transform, "Blocker");
        HideGraphics(blocker);
        blocker.transform.localScale = new Vector3(60f, 40f, 1f);
        blocker.transform.position = new Vector3(center.x, center.y, z + 1f);
        blocker.OnClick.AddListener(() => CloseMenu());

        var panelGo = MakePanel(_menu.transform, template, new Vector2(menuWidth, menuHeight));
        panelGo.transform.position = new Vector3(center.x, center.y, z + 0.5f);

        float top = center.y + menuHeight / 2f - pad - itemHeight / 2f;
        for (int i = 0; i < items.Count; i++)
        {
            var (label, action) = items[i];
            var item = CloneButton(template, _menu.transform, "Item_" + label);
            item.transform.localScale = new Vector3(
                template.transform.lossyScale.x * itemScale / _menu.transform.lossyScale.x,
                template.transform.lossyScale.y * itemScale / _menu.transform.lossyScale.y, 1f);

            var b = Bounds(item.gameObject).center;
            float itemY = top - i * (itemHeight + spacing);
            item.transform.position += new Vector3(center.x - b.x, itemY - b.y, 0f);
            item.transform.position = new Vector3(item.transform.position.x, item.transform.position.y, z);
            CenterText(item);
            SetLabel(item, label, false);

            if (label == "Reset")
                TintText(item, new Color(1f, 0.55f, 0.55f, 1f));

            item.OnClick.AddListener(() =>
            {
                CloseMenu();
                action();
            });
        }

        RefreshSlots();
        SetDescription($"<b>{data.Name}</b>: choose what to do.");
        Log($"Context menu opened for slot {index + 1}.");
    }

    private static void TintText(PassiveButton button, Color color)
    {
        var text = button.buttonText != null ? button.buttonText : button.GetComponentInChildren<TextMeshPro>(true);
        if (text != null)
            text.color = color;
    }

    private static void HideGraphics(PassiveButton button)
    {
        foreach (var renderer in button.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;
    }

    // The settings window's own panel, so the menu never sticks out of it
    private static Bounds? PanelBounds()
    {
        var menu = GameSettingMenu.Instance;
        if (menu == null)
            return null;

        var panel = menu.transform.Find("PanelSprite");
        if (panel == null)
            return null;

        var renderer = panel.GetComponent<SpriteRenderer>();
        return renderer != null ? renderer.bounds : null;
    }

    // A dark panel with a light border, built like the game's own popups
    private static GameObject MakePanel(Transform parent, PassiveButton template, Vector2 size)
    {
        var go = new GameObject("Panel");
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);

        Material? material = null;
        foreach (var r in template.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r != null && r.sharedMaterial != null)
            {
                material = r.sharedMaterial;
                break;
            }
        }

        var sprite = RoundedSprite();
        var border = MakeSprite(go.transform, "Border", sprite, material, size, new Color(0.85f, 0.85f, 0.87f, 1f), 0f);
        MakeSprite(go.transform, "Fill", sprite, material, size - new Vector2(0.05f, 0.05f), new Color(0.11f, 0.11f, 0.12f, 0.98f), -0.01f);
        return go;
    }

    private static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Material? material, Vector2 size, Color color, float z)
    {
        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, z);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (material != null)
            renderer.sharedMaterial = material;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = new Vector2(size.x / Mathf.Max(0.0001f, parent.lossyScale.x), size.y / Mathf.Max(0.0001f, parent.lossyScale.y));
        renderer.color = color;
        return renderer;
    }

    private static Sprite? _rounded;

    private static Sprite RoundedSprite()
    {
        if (_rounded != null)
            return _rounded;

        const int size = 48;
        const float radius = 12f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float dx = Mathf.Max(radius - px, 0f, px - (size - radius));
                float dy = Mathf.Max(radius - py, 0f, py - (size - radius));
                float alpha = Mathf.Clamp01(0.5f - (Mathf.Sqrt(dx * dx + dy * dy) - radius));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply();
        texture.hideFlags |= HideFlags.HideAndDontSave;
        _rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0,
            SpriteMeshType.FullRect, new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
        _rounded.hideFlags |= HideFlags.HideAndDontSave;
        return _rounded;
    }

    private static void CloseMenu()
    {
        if (_menu != null)
        {
            UnityEngine.Object.Destroy(_menu);
            _menu = null;
        }

        if (_menuSlot >= 0)
        {
            _menuSlot = -1;
            RefreshSlots();
        }
    }

    private static void SaveFromMenu(int index, bool roles)
    {
        var data = SettingsPresetStore.Get(index);
        bool overwrite = roles ? data.HasRoles : data.HasGame;
        string what = roles ? "role settings" : "game settings";

        void DoSave()
        {
            bool ok = SettingsPresetStore.SaveCurrent(index, roles, out string message);
            Feedback(message, ok, true);
            RefreshSlots();
        }

        if (overwrite)
            Confirm($"<b>{data.Name}</b> already has saved {what}.\nReplace them with the current {what}?", DoSave);
        else
            DoSave();
    }

    private static void ResetFromMenu(int index)
    {
        var data = SettingsPresetStore.Get(index);
        Confirm($"Reset <b>{data.Name}</b>?\nIts name goes back to {SettingsPresetStore.DefaultName(index)} and its saved settings are deleted.", () =>
        {
            bool ok = SettingsPresetStore.Reset(index, out string message);
            Feedback(message, ok, true);
            RefreshSlots();
        });
    }

    #endregion

    #region Confirm popup

    private static void Confirm(string text, Action onYes)
    {
        if (_tab == null || _tab.ConfirmPresetPopUp == null || _tab.PresetConfirmButton == null)
        {
            onYes();
            return;
        }

        if (_confirm == null && !BuildConfirm())
        {
            onYes();
            return;
        }

        _confirmAction = onYes;
        if (_confirmText != null)
            _confirmText.text = text;

        _confirm!.SetActive(true);
        Log("Confirm popup opened.");
    }

    private static bool BuildConfirm()
    {
        var original = _tab!.ConfirmPresetPopUp.gameObject;
        string okPath = RelativePath(original.transform, _tab.PresetConfirmButton.transform);
        if (okPath == null!)
            return false;

        var clone = UnityEngine.Object.Instantiate(original, original.transform.parent);
        clone.name = "BAU_PresetConfirmPopUp";
        clone.DestroyTextTranslators();
        clone.SetActive(false);

        PassiveButton? ok = null;
        var okTransform = okPath.Length == 0 ? clone.transform : clone.transform.Find(okPath);
        if (okTransform != null)
            ok = okTransform.GetComponent<PassiveButton>();

        foreach (var button in clone.GetComponentsInChildren<PassiveButton>(true))
        {
            button.ResetOnClick();
            if (button == ok)
                button.OnClick.AddListener(() => CloseConfirm(true));
            else
                button.OnClick.AddListener(() => CloseConfirm(false));
        }

        // The body text is the longest text in the popup that is not on a button
        TextMeshPro? body = null;
        foreach (var text in clone.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (text.GetComponentInParent<PassiveButton>() != null)
                continue;
            if (body == null || (text.text != null && body.text != null && text.text.Length > body.text.Length))
                body = text;
        }

        _confirm = clone;
        _confirmOk = ok;
        _confirmText = body;
        Log($"Confirm popup cloned (confirm button {(ok != null ? "found" : "missing")}, text {(body != null ? "found" : "missing")}).");
        return ok != null;
    }

    private static string RelativePath(Transform root, Transform target)
    {
        var parts = new List<string>();
        var t = target;
        while (t != null && t != root)
        {
            parts.Insert(0, t.name);
            t = t.parent;
        }

        return t == root ? string.Join("/", parts) : null!;
    }

    private static void CloseConfirm(bool yes)
    {
        var action = _confirmAction;
        _confirmAction = null;
        if (_confirm != null)
            _confirm.SetActive(false);

        if (yes && action != null)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                BAUPlugin.Logger.Error(ex, Tag);
            }
        }
    }

    #endregion

    #region Rename

    private static string RenameLabel()
    {
        bool caret = (Time.unscaledTime * 2f % 2f) < 1f;
        return _renameBuffer + (caret ? "|" : "<alpha=#00>|<alpha=#FF>");
    }

    private static void StartRename(int index)
    {
        CloseMenu();
        if (!Usable(out string why))
        {
            Feedback(why, false);
            return;
        }

        _renameSlot = index;
        _renameBuffer = SettingsPresetStore.Get(index).Name;
        SetDescription($"Type a new name (up to {SettingsPresetStore.MaxNameLength} characters).\n<b>Enter</b> saves, <b>Esc</b> cancels.");
        RefreshSlots();
        Log($"Renaming slot {index + 1}.");
    }

    private static void CancelRename()
    {
        if (!Renaming)
            return;

        Log($"Rename of slot {_renameSlot + 1} cancelled.");
        _renameSlot = -1;
        _renameBuffer = "";
        SetDescription(_defaultDescription);
        RefreshSlots();
    }

    private static void FinishRename()
    {
        int index = _renameSlot;
        bool ok = SettingsPresetStore.Rename(index, _renameBuffer, out string message);
        if (!ok)
        {
            // Stay in rename mode so the name can be fixed
            Feedback($"{message}. Type a name, or press Esc to cancel.", false);
            return;
        }

        _renameSlot = -1;
        _renameBuffer = "";
        Feedback(message, true, true);
        RefreshSlots();
    }

    private static void HandleTyping()
    {
        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        if (ctrl && Input.GetKeyDown(KeyCode.V))
        {
            string pasted = "";
            try
            {
                pasted = GUIUtility.systemCopyBuffer ?? "";
            }
            catch (Exception ex)
            {
                Log($"Paste is not available: {ex.Message}");
            }

            foreach (char p in pasted)
            {
                if (SettingsPresetStore.IsAllowedNameChar(p) && _renameBuffer.Length < SettingsPresetStore.MaxNameLength)
                    _renameBuffer += p;
            }
            return;
        }

        if (ctrl)
            return;

        foreach (char c in Input.inputString)
        {
            if (c == '\b')
            {
                if (_renameBuffer.Length > 0)
                    _renameBuffer = _renameBuffer.Substring(0, _renameBuffer.Length - 1);
            }
            else if (c == '\n' || c == '\r')
            {
                FinishRename();
                return;
            }
            else if (SettingsPresetStore.IsAllowedNameChar(c))
            {
                if (_renameBuffer.Length < SettingsPresetStore.MaxNameLength)
                    _renameBuffer += c;
            }
        }
    }

    /// <summary>
    /// True when this Esc press is used by the preset UI (cancel a rename, close the right-click menu or the
    /// confirm popup), so the game must not also close the settings window with it.
    /// </summary>
    internal static bool TryConsumeEscape()
    {
        int frame = Time.frameCount;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_escapeFrame == frame)
                return true;

            bool used = false;
            if (Renaming)
            {
                CancelRename();
                used = true;
            }
            else if (_confirm != null && _confirm.activeSelf)
            {
                CloseConfirm(false);
                used = true;
            }
            else if (_menu != null)
            {
                CloseMenu();
                SetDescription(_defaultDescription);
                used = true;
            }

            if (used)
            {
                _escapeFrame = frame;
                _escapeRelease = true;
            }

            return used;
        }

        if (Input.GetKeyUp(KeyCode.Escape))
        {
            if (_escapeRelease)
            {
                _escapeRelease = false;
                _escapeReleaseFrame = frame;
            }

            return _escapeReleaseFrame == frame;
        }

        return false;
    }

    #endregion

    #region Per frame

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Update))]
    [HarmonyPostfix]
    private static void GameSettingMenu_Update_Postfix()
    {
        try
        {
            if (_tab == null || !_tab.isActiveAndEnabled)
                return;

            KeepFeedbackVisible();

            if (Renaming)
            {
                HandleTyping();
                if (Renaming)
                {
                    var slot = _slots[_renameSlot];
                    if (slot != null)
                        SetLabel(slot, RenameLabel(), false);
                }

                if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                {
                    var under = SlotUnderMouse();
                    if (under != _renameSlot)
                        CancelRename();
                }

                return;
            }

            if (Input.GetMouseButtonDown(1) && (_confirm == null || !_confirm.activeSelf))
            {
                int index = SlotUnderMouse();
                if (index >= 0)
                    OpenMenu(index);
                else if (_menu != null)
                    CloseMenu();
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    // The game blanks the description line when the mouse leaves its own preset cards; put the last message back
    private static void KeepFeedbackVisible()
    {
        if (string.IsNullOrEmpty(_lastFeedback) || _tab == null || _tab.PresetDescriptionText == null)
            return;

        if (Time.realtimeSinceStartup > _feedbackUntil)
        {
            if (_tab.PresetDescriptionText.text == _lastFeedback)
                _tab.PresetDescriptionText.text = _defaultDescription;
            _lastFeedback = "";
            return;
        }

        string current = _tab.PresetDescriptionText.text;
        if (string.IsNullOrEmpty(current) || current == _defaultDescription)
            _tab.PresetDescriptionText.text = _lastFeedback;
    }

    private static int SlotUnderMouse()
    {
        var cam = Camera.main;
        if (cam == null)
            return -1;

        Vector2 point = cam.ScreenToWorldPoint(Input.mousePosition);
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            if (slot == null || !slot.gameObject.activeInHierarchy)
                continue;

            foreach (var collider in slot.GetComponentsInChildren<Collider2D>())
            {
                if (collider != null && collider.OverlapPoint(point))
                    return i;
            }
        }

        return -1;
    }

    private static void CloseAll()
    {
        _lastFeedback = "";
        CancelRename();
        CloseMenu();
        if (_confirm != null && _confirm.activeSelf)
            CloseConfirm(false);
    }

    // While a name is typed the keyboard belongs to the name box, and Esc is handled above
    [HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.Update))]
    [HarmonyPrefix]
    private static bool ControllerManager_Update_Prefix()
    {
        if (TryConsumeEscape())
            return false;
        return !Renaming;
    }

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Close))]
    [HarmonyPrefix]
    private static bool GameSettingMenu_Close_Prefix()
    {
        if (TryConsumeEscape())
            return false;

        CloseAll();
        return true;
    }

    #endregion
}
