using AmongUs.Data;
using BetterAmongUs.Data;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Data.Json;
using BetterAmongUs.Interfaces;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Patches.Client.Managers;
using BetterAmongUs.Utilities;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

[HarmonyPatch]
internal static class PlayerTabPatch
{
    private const int PerPage = 6; // Presets shown per page

    private static readonly List<PassiveButton?> _presetButtons = []; // Outfit preset buttons (one per slot on the current page)
    private static readonly List<PoolablePlayer?> _presetPreviews = []; // Outfit previews (one per slot)
    private static readonly List<TextMeshPro?> _presetLabels = []; // Preset name labels (one per slot)
    private static readonly List<PassiveButton?> _removeButtons = []; // Red minus buttons (one per slot)
    private static readonly List<bool> _hoverSlot = []; // Is the mouse over the preset button of this slot
    private static readonly List<bool> _hoverRemove = []; // Is the mouse over the remove button of this slot
    private static readonly List<float> _hoverTimer = []; // Time since the slot (or its remove button) was last hovered

    private static PassiveButton? _prevButton;
    private static PassiveButton? _nextButton;
    private static SpriteRenderer? _prevArrow;
    private static SpriteRenderer? _nextArrow;
    private static bool _hoverPrev;
    private static bool _hoverNext;
    private static PassiveButton? _addButton;
    private static TextMeshPro? _pageText;
    private static int _page;

    private static PlayerTab? _presetTabSetup;
    private static readonly List<SpriteRenderer?> _favoriteIcons = [];
    private static float cooldown = 0f; // Button click cooldown
    private static float removeCooldown = 0f; // Remove click cooldown

    private static Sprite? _removeSprite;
    private static Sprite? _arrowSpriteRight;
    private static Sprite? _arrowSpriteLeft;

    private static int PresetCount => BetterDataManager.Files.BetterDataFile.OutfitData.Count;
    private static int PageCount => Math.Max(1, (PresetCount + PerPage - 1) / PerPage);

    [HarmonyPatch(typeof(PlayerTab), nameof(PlayerTab.OnEnable))]
    [HarmonyPrefix]
    private static void PlayerTab_OnEnable_Prefix(PlayerTab __instance)
    {
        if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_OutfitPresets))
            return;

        _hoverPrev = false;
        _hoverNext = false;

        if (_presetTabSetup == null)
        {
            _presetTabSetup = __instance;
            _page = Math.Clamp(BetterDataManager.Files.BetterDataFile.SelectedOutfitPreset / PerPage, 0, PageCount - 1);
            SetupOutfitPresets(__instance);
        }
        else
        {
            _page = Math.Clamp(BetterDataManager.Files.BetterDataFile.SelectedOutfitPreset / PerPage, 0, PageCount - 1);
            RefreshPresetPage();
        }
    }

    [HarmonyPatch(typeof(PlayerTab), nameof(PlayerTab.OnEnable))]
    [HarmonyPostfix]
    private static void PlayerTab_OnEnable_Postfix(PlayerTab __instance)
    {
        if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_FavoriteColor))
            return;

        SetupFavoriteColor(__instance);
    }

    private static void SetupOutfitPresets(PlayerTab playerTab)
    {
        // Clean up old preset buttons and previews
        _presetButtons.Clear();
        _presetPreviews.Clear();
        _presetLabels.Clear();
        _removeButtons.Clear();
        _hoverSlot.Clear();
        _hoverRemove.Clear();
        _hoverTimer.Clear();

        // Create one button per slot on a page. Which preset a slot shows depends on the current page
        for (int i = 0; i < PerPage; i++)
        {
            int slot = i;
            var pos = new Vector3(2.5f, 1.55f - slot * 0.45f, 0f);

            var button = playerTab.CreateOutfitPresetButton("", pos, out var playerPreview, () => OnPresetClicked(slot));

            // Fix rendering order of the previews
            playerPreview.ToggleName(false);
            playerPreview.transform.position += new Vector3(0f, 0f, -1f * slot);

            _presetPreviews.Add(playerPreview);
            _presetButtons.Add(button);
            _presetLabels.Add(button.GetComponentInChildren<TextMeshPro>());

            _hoverSlot.Add(false);
            _hoverRemove.Add(false);
            _hoverTimer.Add(99f);

            // Track hover on the preset button (keeps the default hover highlight intact)
            Action over = () => _hoverSlot[slot] = true;
            Action out_ = () => _hoverSlot[slot] = false;
            button.OnMouseOver.AddListener(over);
            button.OnMouseOut.AddListener(out_);

            // Red circle with a minus that shows on hover, placed at the right end of the preset button
            var box = button.GetComponent<BoxCollider2D>();
            float halfWidth = box != null ? box.size.x * button.transform.localScale.x * 0.5f : 0.85f;
            var removePos = pos + new Vector3(halfWidth - 0.22f, 0f, -12f);

            var removeButton = CreateHitButton(playerTab, $"BAU_RemovePreset_{slot}", removePos, new Vector2(0.3f, 0.3f), () => OnRemoveClicked(slot));
            AddSpriteChild(removeButton.transform, "Icon", GetRemoveSprite(), Vector3.zero, 0.42f);

            Action rOver = () => _hoverRemove[slot] = true;
            Action rOut = () => _hoverRemove[slot] = false;
            removeButton.OnMouseOver.AddListener(rOver);
            removeButton.OnMouseOut.AddListener(rOut);
            removeButton.gameObject.SetActive(false);
            _removeButtons.Add(removeButton);
        }

        // Page arrows and page number below the presets
        // The arrows sit closer to the camera than the game's "Bottom Gradient" square, which otherwise covers the back arrow on the left
        float arrowY = 1.55f - PerPage * 0.45f - 0.5f;
        _prevButton = CreateArrowButton(playerTab, "BAU_PrevPage", new Vector3(2.5f - 0.55f, arrowY, -20f), true, () => _page > 0, () => ChangePage(-1), out _prevArrow);
        _nextButton = CreateArrowButton(playerTab, "BAU_NextPage", new Vector3(2.5f + 0.55f, arrowY, -20f), false, () => _page < PageCount - 1, () => ChangePage(1), out _nextArrow);
        _pageText = CreatePageText(playerTab, new Vector3(2.5f, arrowY, -3f));

        // Add outfit button below the arrows (placed closer to the camera than the shading behind the tab)
        _addButton = playerTab.CreateTextButton("Add Outfit", new Vector3(2.5f, arrowY - 0.5f, -20f), OnAddClicked);

        // Draw all extra controls in front of everything else in the tab (the game has a shading square over this area)
        foreach (var removeButton in _removeButtons)
        {
            if (removeButton != null) BringToFront(removeButton.transform, FrontSortingOrder);
        }
        BringToFront(_prevButton.transform, FrontSortingOrder);
        BringToFront(_nextButton.transform, FrontSortingOrder);
        BringToFront(_addButton.transform, FrontSortingOrder);
        if (_pageText != null) BringToFront(_pageText.transform, FrontSortingOrder);

        RefreshPresetPage();
    }

    private const int FrontSortingOrder = 500;

    // Makes every sprite and text under the object render in front of the rest of the tab
    private static void BringToFront(Transform root, int order)
    {
        foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sprite.sortingOrder = order;
        }
        foreach (var text in root.GetComponentsInChildren<TextMeshPro>(true))
        {
            text.sortingOrder = order + 1;
        }
    }

    // Updates everything shown for the current page
    private static void RefreshPresetPage()
    {
        if (_presetButtons.Count == 0)
            return;

        _page = Math.Clamp(_page, 0, PageCount - 1);
        var file = BetterDataManager.Files.BetterDataFile;

        for (int slot = 0; slot < _presetButtons.Count; slot++)
        {
            var button = _presetButtons[slot];
            if (button == null) continue;

            _hoverSlot[slot] = false;
            _hoverRemove[slot] = false;
            _hoverTimer[slot] = 99f;
            _removeButtons[slot]?.gameObject.SetActive(false);

            int index = _page * PerPage + slot;
            bool valid = index < PresetCount;
            button.gameObject.SetActive(valid);
            if (!valid) continue;

            _presetLabels[slot]?.SetText(index == 0 ? "Among Us Preset" : $"Preset {index}");

            var preview = _presetPreviews[slot];
            if (preview != null)
            {
                var data = OutfitData.GetOutfitDataAt(index);
                preview.UpdateFromPlayerOutfit(data.ToPlayerOutfit(), PlayerMaterial.MaskType.None, false, true);
            }

            if (index != file.SelectedOutfitPreset)
                button.SetPassiveButtonHoverStateInactive();
        }

        _pageText?.SetText($"{_page + 1}");
        // The back arrow is hidden on the first page, the forward arrow on the last page
        UpdateArrowColors();
        // Presets have no limit, so Add Outfit is always there
        _addButton?.gameObject.SetActive(true);
    }

    private static void ChangePage(int direction)
    {
        int newPage = Math.Clamp(_page + direction, 0, PageCount - 1);
        if (newPage == _page) return;

        _page = newPage;
        RefreshPresetPage();
    }

    private static void OnPresetClicked(int slot)
    {
        int index = _page * PerPage + slot;
        if (index >= PresetCount)
            return;

        // The red minus sits on top of the preset button, don't select the preset when removing it
        if (_hoverRemove[slot])
            return;

        if (BetterDataManager.Files.BetterDataFile.SelectedOutfitPreset == index)
            return;

        // Ignore if cooldown active
        if (cooldown > 0f)
            return;

        cooldown = 0.5f;

        // Update selected preset
        BetterDataManager.Files.BetterDataFile.SelectedOutfitPreset = index;

        // Reset all button hover states
        foreach (var button in _presetButtons)
        {
            if (button == null) continue;
            button.SetPassiveButtonHoverStateInactive();
        }

        ApplyPreset(OutfitData.GetOutfitDataAt(index));
    }

    private static void OnRemoveClicked(int slot)
    {
        if (removeCooldown > 0f)
            return;

        removeCooldown = 0.3f;

        int index = _page * PerPage + slot;
        if (!OutfitData.RemovePresetAt(index, out bool removedSelected))
            return;

        // If the selected preset was removed, go back to the default preset
        if (removedSelected)
        {
            ApplyPreset(OutfitData.GetOutfitDataAt(0));
        }

        RefreshPresetPage();
    }

    private static void OnAddClicked()
    {
        int index = OutfitData.AddCurrentOutfitAsPreset();
        if (index < 0)
            return;

        // Show the page the new preset is on
        _page = index / PerPage;

        foreach (var button in _presetButtons)
        {
            if (button == null) continue;
            button.SetPassiveButtonHoverStateInactive();
        }

        RefreshPresetPage();
    }

    // Load and apply outfit from preset
    private static void ApplyPreset(OutfitData data)
    {
        var playerTab = _presetTabSetup;

        data.ApplyToCustomizationData(() =>
        {
            if (playerTab == null) return;

            if (LoadPlayerOutfit(data))
            {
                playerTab.PlayerPreview.UpdateFromLocalPlayer(PlayerMaterial.MaskType.None);
            }
            else
            {
                playerTab.PlayerPreview.UpdateFromDataManager(PlayerMaterial.MaskType.None);
            }
        });
    }

    private static void SetupFavoriteColor(PlayerTab playerTab)
    {
        foreach (var icon in _favoriteIcons)
        {
            if (icon == null) continue;
            UnityEngine.Object.Destroy(icon);
        }
        _favoriteIcons.Clear();

        // Add favorite functionality to color chips
        for (int i = 0; i < playerTab.ColorChips.Count; i++)
        {
            var index = i;
            var colorChip = playerTab.ColorChips[i];

            // Override click behavior
            var extendedPassiveButton = IMonoExtension.AddExtension<ExtendedPassiveButton>(colorChip.Button);
            extendedPassiveButton.OnHoldOrShiftClick += () =>
            {
                if (BAUConfigs.FavoriteColor.Value == index)
                {
                    BAUConfigs.FavoriteColor.Value = -1; // Remove favorite
                }
                else
                {
                    BAUConfigs.FavoriteColor.Value = index; // Set favorite
                }

                UpdateFavorite();
            };

            // Add favorite star indicator
            var checkBox = colorChip.PlayerEquippedForeground.transform.Find("CheckMark").GetComponentInChildren<SpriteRenderer>();
            var favoriteIcon = UnityEngine.Object.Instantiate(checkBox, colorChip.transform);
            favoriteIcon.color = Color.yellow;
            favoriteIcon.transform.localPosition -= new Vector3(0f, 0f, 15f);
            _favoriteIcons.Add(favoriteIcon);
        }

        UpdateFavorite();
    }

    // Update favorite star visibility
    private static void UpdateFavorite()
    {
        for (int i = 0; i < _favoriteIcons.Count; i++)
        {
            SpriteRenderer? fav = _favoriteIcons[i];
            fav.gameObject.SetActive(i == BAUConfigs.FavoriteColor.Value);
        }
    }

    // Apply outfit to local player
    private static bool LoadPlayerOutfit(OutfitData data)
    {
        var player = PlayerControl.LocalPlayer;
        if (player != null)
        {
            player.RpcSetHat(data.HatId);
            player.RpcSetPet(data.PetId);
            player.RpcSetSkin(data.SkinId);
            player.RpcSetVisor(data.VisorId);
            player.RpcSetNamePlate(data.NamePlateId);
            return true;
        }

        return false;
    }

    // Helper to create preset buttons
    private static PassiveButton CreateOutfitPresetButton(this PlayerTab __instance, string name, Vector3 pos, out PoolablePlayer playerPreview, Action callback)
    {
        var button = UnityEngine.Object.Instantiate(MainMenuManagerPatch.ButtonPrefab, __instance.transform);
        button.gameObject.SetActive(true);
        button.gameObject.SetLayers("UI");
        button.transform.localPosition = pos;
        button.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

        // Create preview
        button.transform.Find("Highlight/Icon")?.gameObject.DestroyObj();
        button.transform.Find("Inactive/Icon")?.gameObject.DestroyObj();
        var outfitPreview = UnityEngine.Object.Instantiate(__instance.PlayerPreview);
        outfitPreview.transform.SetParent(button.transform);
        outfitPreview.transform.localPosition = new Vector3(-1.3f, 0.15f, -10f);
        outfitPreview.transform.localScale = Vector3.one * 0.45f;
        outfitPreview.ResetCosmetics();
        foreach (var pet in outfitPreview.GetComponentsInChildren<PetBehaviour>(true))
        {
            pet.gameObject.DestroyObj();
        }
        playerPreview = outfitPreview;

        button.ResetOnClick();
        button.OnClick.AddListener(callback);
        button.DestroyTextTranslators();
        var text = button.GetComponentInChildren<TextMeshPro>();
        text?.SetText(name);

        return button;
    }

    // Helper to create a plain text button that looks like a preset button (without outfit preview)
    private static PassiveButton CreateTextButton(this PlayerTab __instance, string name, Vector3 pos, Action callback)
    {
        // Match the size of the preset buttons
        float width = 1.7f;
        float height = 0.45f;
        var reference = _presetButtons.FirstOrDefault(b => b != null);
        var referenceBox = reference != null ? reference.GetComponent<BoxCollider2D>() : null;
        if (reference != null && referenceBox != null)
        {
            width = referenceBox.size.x * reference.transform.localScale.x;
            height = referenceBox.size.y * reference.transform.localScale.y;
        }

        var button = CreateHitButton(__instance, "BAU_AddOutfit", pos, new Vector2(width, height), callback);

        // One flat rounded shape so the button isn't split into a dark and a bright half
        var background = AddSpriteChild(button.transform, "Background", GetButtonSprite(), Vector3.zero, 1f);
        background.transform.localScale = new Vector3(width / 1.28f, height / 0.32f, 1f);
        var normal = new Color(0.1f, 0.5f, 0.42f, 1f);
        var hover = new Color(0.2f, 0.95f, 0.78f, 1f);
        background.color = normal;

        var textObject = new GameObject("Label");
        textObject.layer = button.gameObject.layer;
        textObject.transform.SetParent(button.transform, false);
        textObject.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        var text = textObject.AddComponent<TextMeshPro>();
        var referenceLabel = _presetLabels.FirstOrDefault(l => l != null);
        if (referenceLabel != null)
        {
            text.font = referenceLabel.font;
            text.fontSharedMaterial = referenceLabel.fontSharedMaterial;
            text.fontSize = referenceLabel.fontSize * reference!.transform.localScale.x;
        }
        else
        {
            text.fontSize = 2.2f;
        }
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.rectTransform.sizeDelta = new Vector2(width, height);
        text.SetText(name);

        Action over = () => { background.color = hover; text.color = new Color(0.05f, 0.2f, 0.18f, 1f); };
        Action out_ = () => { background.color = normal; text.color = Color.white; };
        button.OnMouseOver.AddListener(over);
        button.OnMouseOut.AddListener(out_);

        return button;
    }

    // Rounded rectangle, 128x32 pixels = 1.28 x 0.32 units
    private static Sprite? _buttonSprite;
    private static Sprite GetButtonSprite()
    {
        if (_buttonSprite != null)
            return _buttonSprite;

        const int w = 128, h = 32;
        const float r = 10f;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Max(r - x - 0.5f, 0f, x + 0.5f - (w - r));
                float dy = Mathf.Max(r - y - 0.5f, 0f, y + 0.5f - (h - r));
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r + 0.5f - distance)));
            }
        }
        texture.Apply();
        return _buttonSprite = MakeSprite(texture);
    }

    // Creates an invisible clickable area (the visuals are drawn by sprites added as children)
    private static PassiveButton CreateHitButton(PlayerTab tab, string name, Vector3 localPos, Vector2 size, Action callback)
    {
        var button = UnityEngine.Object.Instantiate(MainMenuManagerPatch.ButtonPrefab, tab.transform);
        button.name = name;
        button.gameObject.SetActive(true);
        button.gameObject.SetLayers("UI");
        button.transform.localPosition = localPos;
        button.transform.localScale = Vector3.one;

        // Hide the visuals of the prefab, only keep the click handling
        foreach (var renderer in button.GetComponentsInChildren<SpriteRenderer>(true))
        {
            renderer.enabled = false;
        }
        foreach (var text in button.GetComponentsInChildren<TextMeshPro>(true))
        {
            text.enabled = false;
        }

        var box = button.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.size = size;
            box.offset = Vector2.zero;
        }

        button.ResetOnClick();
        button.OnClick.AddListener(callback);
        return button;
    }

    private static PassiveButton CreateArrowButton(PlayerTab tab, string name, Vector3 localPos, bool pointLeft, Func<bool> isEnabled, Action callback, out SpriteRenderer arrowRenderer)
    {
        // The click always goes through so the button plays its normal click sound, but it only changes the page when there is one to go to
        var button = CreateHitButton(tab, name, localPos, new Vector2(0.45f, 0.45f), callback);
        // The left arrow has its own mirrored picture, it is not the right arrow flipped by the renderer
        var arrow = AddSpriteChild(button.transform, "Arrow", GetArrowSprite(pointLeft), Vector3.zero, 0.45f);

        Action over = () => { if (pointLeft) _hoverPrev = true; else _hoverNext = true; UpdateArrowColors(); };
        Action out_ = () => { if (pointLeft) _hoverPrev = false; else _hoverNext = false; UpdateArrowColors(); };
        button.OnMouseOver.AddListener(over);
        button.OnMouseOut.AddListener(out_);

        arrowRenderer = arrow;
        return button;
    }

    // The back arrow is only there when there is an earlier page, the forward arrow only when there is a later page.
    // Arrows are light gray (white when hovered).
    private static void UpdateArrowColors()
    {
        bool hasPrev = _page > 0;
        bool hasNext = _page < PageCount - 1;

        if (!hasPrev) _hoverPrev = false;
        if (!hasNext) _hoverNext = false;

        SetArrowShown(_prevButton, hasPrev);
        SetArrowShown(_nextButton, hasNext);

        if (_prevArrow != null)
            _prevArrow.color = ArrowColor(_hoverPrev);
        if (_nextArrow != null)
            _nextArrow.color = ArrowColor(_hoverNext);
    }

    private static void SetArrowShown(PassiveButton? button, bool shown)
    {
        if (button != null && button.gameObject.activeSelf != shown)
            button.gameObject.SetActive(shown);
    }

    private static Color ArrowColor(bool hover)
    {
        return hover ? Color.white : new Color(0.92f, 0.92f, 0.92f, 1f);
    }

    private static TextMeshPro CreatePageText(PlayerTab tab, Vector3 localPos)
    {
        var go = new GameObject("BAU_PageText");
        go.layer = tab.gameObject.layer;
        go.transform.SetParent(tab.transform, false);
        go.transform.localPosition = localPos;

        var text = go.AddComponent<TextMeshPro>();
        var reference = _presetLabels.FirstOrDefault(l => l != null);
        if (reference != null)
        {
            text.font = reference.font;
            text.fontSharedMaterial = reference.fontSharedMaterial;
        }
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 2.4f;
        text.color = Color.white;
        text.rectTransform.sizeDelta = new Vector2(1f, 0.5f);
        text.SetText("1");
        return text;
    }

    private static SpriteRenderer AddSpriteChild(Transform parent, string name, Sprite sprite, Vector3 localPos, float scale)
    {
        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * scale;

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        return renderer;
    }

    // Red circle with a white minus in the middle
    private static Sprite GetRemoveSprite()
    {
        if (_removeSprite != null)
            return _removeSprite;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var red = new Color(0.86f, 0.13f, 0.13f, 1f);
        float center = (size - 1) / 2f;
        float radius = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                float alpha = Mathf.Clamp01(radius + 0.5f - distance);
                var color = new Color(red.r, red.g, red.b, alpha);

                // White minus bar
                if (alpha > 0f && x >= 15 && x <= size - 16 && y >= 29 && y <= 34)
                {
                    color = new Color(1f, 1f, 1f, alpha);
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return _removeSprite = MakeSprite(texture);
    }

    // White triangle pointing right, or its mirror image pointing left
    private static Sprite GetArrowSprite(bool pointLeft)
    {
        if (pointLeft && _arrowSpriteLeft != null)
            return _arrowSpriteLeft;
        if (!pointLeft && _arrowSpriteRight != null)
            return _arrowSpriteRight;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);

        // Triangle corners (the left one is the right one mirrored around the middle of the picture)
        var a = new Vector2(20f, 8f);
        var b = new Vector2(20f, 56f);
        var c = new Vector2(52f, 32f);
        if (pointLeft)
        {
            a.x = size - a.x;
            b.x = size - b.x;
            c.x = size - c.x;
        }

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 3x3 supersampling for smooth edges
                int hits = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        var p = new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f);
                        if (InsideTriangle(p, a, b, c)) hits++;
                    }
                }

                texture.SetPixel(x, y, new Color(1f, 1f, 1f, hits / 9f));
            }
        }

        texture.Apply();
        var sprite = MakeSprite(texture);
        if (pointLeft)
            _arrowSpriteLeft = sprite;
        else
            _arrowSpriteRight = sprite;
        return sprite;
    }

    private static bool InsideTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
        float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);

        bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
        bool hasPos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(hasNeg && hasPos);
    }

    private static Sprite MakeSprite(Texture2D texture)
    {
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;

        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
        return sprite;
    }

    [HarmonyPatch(typeof(PlayerTab), nameof(PlayerTab.Update))]
    [HarmonyPrefix]
    private static void PlayerTab_Updatee_Postfix(PlayerTab __instance)
    {
        // Handle cooldowns
        if (cooldown > 0f)
        {
            cooldown -= Time.deltaTime;
        }
        else
        {
            cooldown = 0f;
        }

        if (removeCooldown > 0f)
        {
            removeCooldown -= Time.deltaTime;
        }
        else
        {
            removeCooldown = 0f;
        }

        var file = BetterDataManager.Files.BetterDataFile;

        // Update preset button hover states
        for (int i = 0; i < _presetButtons.Count; i++)
        {
            PassiveButton? button = _presetButtons[i];
            if (button == null || !button.gameObject.activeSelf) continue;

            int index = _page * PerPage + i;

            if (index == file.SelectedOutfitPreset)
            {
                button.SetPassiveButtonHoverStateActive(); // Highlight selected preset
            }

            // Update preview color
            var preview = _presetPreviews[i];
            if (preview != null && preview.Cosmetics.ColorId != DataManager.Player.Customization.Color)
            {
                preview.SetBodyColor(DataManager.Player.Customization.Color);
            }

            // Show the red minus while the preset (or the minus itself) is hovered. The default preset can't be removed.
            var removeButton = _removeButtons[i];
            if (removeButton != null)
            {
                if (_hoverSlot[i] || _hoverRemove[i])
                    _hoverTimer[i] = 0f;
                else
                    _hoverTimer[i] += Time.deltaTime;

                bool show = index > 0 && index < PresetCount && _hoverTimer[i] < 0.15f;
                if (removeButton.gameObject.activeSelf != show)
                {
                    removeButton.gameObject.SetActive(show);
                    if (!show) _hoverRemove[i] = false;
                }
            }
        }
    }
}
