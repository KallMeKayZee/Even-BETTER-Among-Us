using BetterAmongUs.Managers.AutoFarm;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// A search box in the cosmetics screen (hats, skins, visors, pets, nameplates and cosmicubes).
/// It always sits in the same place, at the top right above the items, whatever tab is open.
/// Typing hides the items that do not match (see <see cref="CosmeticTags"/>) and moves the rest
/// up into the first places of the grid, the way the game lays them out.
/// </summary>
internal static class WardrobeSearch
{
    private static GameObject? _group;
    private static readonly List<FarmWidget> _widgets = new();
    private static KEdit? _box;
    private static string _query = "";
    private static string _applied = "";
    private static InventoryTab? _tab;
    private static int _sig;
    private static int _shown = -1;
    private static int _total;
    private static float _rowH;
    private static float _boxW;
    private static bool _blocking;
    // a tile's own place in the grid, by its object ID
    private static readonly Dictionary<int, Vector3> _home = new();

    internal static void Tick()
    {
        // The index is built as soon as the game's cosmetics are loaded, so the first search is instant
        CosmeticTags.Ensure();

        InventoryTab? tab = null;
        try
        {
            tab = ActiveTab();
        }
        catch
        {
            tab = null;
        }

        if (tab == null)
        {
            Hide();
            if (!MenuOpen())
            {
                // Closed: every tile back in place, start empty next time
                if (_tab != null && _applied.Length > 0)
                    Restore(_tab);
                _query = "";
                _applied = "";
                _tab = null;
            }
            return;
        }

        if (!FarmUi.Ensure() || FarmUi.Root == null)
            return;

        try
        {
            if (!Place(tab, out var anchor))
            {
                Hide();
                return;
            }
            if (!_group!.activeSelf)
                _group.SetActive(true);

            var input = new FarmInput { Mouse = FarmUi.Mouse - anchor, Down = Input.GetMouseButtonDown(0), Held = Input.GetMouseButton(0), Up = Input.GetMouseButtonUp(0) };
            foreach (var w in _widgets)
                w.Update(input);
            bool over = Mathf.Abs(input.Mouse.x) <= _boxW / 2f + 0.05f && Mathf.Abs(input.Mouse.y) <= _rowH / 2f + 0.05f;
            Block(KEdit.Focused == _box || over);

            CosmeticTags.Ensure();
            int sig = Signature(tab);
            if (tab != _tab || sig != _sig || _query != _applied)
            {
                if (tab != _tab && _tab != null)
                    Restore(_tab);
                _tab = tab;
                _sig = sig;
                _applied = _query;
                Apply(tab);
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Log("Cosmetic search failed: " + ex.Message, "CosmeticSearch");
            Hide();
        }
    }

    // ---------- which item a tile shows ----------

    // tile object ID -> product ID
    private static readonly Dictionary<int, string> _ids = new();

    /// <summary>
    /// The item a tile shows. Skins, visors and cosmicubes name it on the tile; the hats, pets and nameplates
    /// tabs leave that empty, so it comes from the hat drawn on the tile, the tile's tag, or else the game's
    /// list of unlocked items, which the tab lays out in the same order.
    /// </summary>
    private static string ChipId(InventoryTab tab, ColorChip chip, int index, List<string>? order)
    {
        int key = chip.GetInstanceID();
        if (_ids.TryGetValue(key, out var known))
            return known;
        string id = "";
        try
        {
            id = chip.ProductId ?? "";
        }
        catch
        {
            id = "";
        }
        if (id.Length == 0)
        {
            try
            {
                var tagObj = chip.Tag;
                if (tagObj != null)
                {
                    var data = tagObj.TryCast<CosmeticData>();
                    if (data != null)
                        id = data.ProductId ?? "";
                }
            }
            catch
            {
                // No tag
            }
        }
        if (id.Length == 0)
        {
            try
            {
                if (chip.Inner != null && chip.Inner.Hat != null)
                    id = chip.Inner.Hat.ProductId ?? "";
            }
            catch
            {
                // Not a hat tile
            }
        }
        if (id.Length == 0 && order != null && index < order.Count)
            id = order[index];
        if (id.Length > 0)
            _ids[key] = id;
        return id;
    }

    private static List<string>? _order;
    private static string _orderFor = "";

    // The tab's items in the order the game lays them out, when the count matches the tiles
    private static List<string>? Unlocked(InventoryTab tab, int tiles)
    {
        string kind;
        if (tab.TryCast<PetsTab>() != null)
            kind = "pets";
        else if (tab.TryCast<NameplatesTab>() != null)
            kind = "nameplates";
        else if (tab.TryCast<HatsTab>() != null)
            kind = "hats";
        else
            return null;
        string tag = kind + tiles;
        if (_orderFor == tag)
            return _order;
        _orderFor = tag;
        _order = null;
        try
        {
            var hm = HatManager.Instance;
            var list = new List<string>();
            if (kind == "pets")
                foreach (var x in hm.GetUnlockedPets()) list.Add(x != null ? x.ProductId : "");
            else if (kind == "nameplates")
                foreach (var x in hm.GetUnlockedNamePlates()) list.Add(x != null ? x.ProductId : "");
            else
                foreach (var x in hm.GetUnlockedHats()) list.Add(x != null ? x.ProductId : "");
            if (list.Count == tiles)
                _order = list;
            else
                BAUPlugin.Logger.Log($"Cosmetic search: {kind} tab has {tiles} tiles but {list.Count} unlocked items; matching by tile only", "CosmeticSearch", logConsole: false);
        }
        catch
        {
            _order = null;
        }
        return _order;
    }

    // ---------- for WardrobeSelfTest ----------

    private static Vector2 _lastAnchor;
    private static bool _titleFound;

    internal static void TestQuery(string query)
    {
        _query = query;
    }

    /// <summary>What the open tab shows now: counts, the first items shown, and where the box sits.</summary>
    internal static string TestReport()
    {
        var tab = _tab;
        if (tab == null)
            return "no tab";
        var chips = tab.ColorChips;
        int active = 0;
        var first = new List<string>();
        var slots = new List<Vector3>();
        for (int i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            if (chip == null || !chip.gameObject.activeSelf)
                continue;
            active++;
            if (first.Count < 8)
            {
                first.Add(ChipId(tab, chip, i, Unlocked(tab, chips.Count)));
                slots.Add(chip.transform.localPosition);
            }
        }
        bool ordered = true;
        for (int i = 1; i < slots.Count; i++)
        {
            var a = slots[i - 1];
            var b = slots[i];
            if (b.y > a.y + 0.01f || (Mathf.Abs(b.y - a.y) < 0.01f && b.x < a.x))
                ordered = false;
        }
        return $"shown={_shown} total={_total} activeTiles={active} gridOrder={(ordered ? "ok" : "BROKEN")} " +
               $"box={(_group != null && _group.activeSelf ? "visible" : "HIDDEN")} at=({_lastAnchor.x:0.00},{_lastAnchor.y:0.00}) title={(_titleFound ? "found" : "not found")} " +
               $"first=[{string.Join(", ", first)}]";
    }

    // ---------- which tab is open ----------

    private static bool MenuOpen()
    {
        try
        {
            var menu = PlayerCustomizationMenu.Instance;
            return menu != null && menu.gameObject.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    private static InventoryTab? ActiveTab()
    {
        var menu = PlayerCustomizationMenu.Instance;
        if (menu == null || !menu.gameObject.activeInHierarchy)
            return null;
        // Looking inside one cosmicube: its own screen, no grid to search
        if (menu.cosmicubeMenu != null && menu.cosmicubeMenu.activeInHierarchy)
            return null;
        if (menu.Tabs == null)
            return null;
        foreach (var button in menu.Tabs)
        {
            var tab = button != null ? button.Tab : null;
            if (tab == null || !tab.gameObject.activeInHierarchy)
                continue;
            // Colours have no names to search
            if (tab.TryCast<PlayerTab>() != null)
                return null;
            return tab;
        }
        if (menu.cubesTab != null && menu.cubesTab.gameObject.activeInHierarchy)
            return menu.cubesTab;
        return null;
    }

    private static int Signature(InventoryTab tab)
    {
        var chips = tab.ColorChips;
        if (chips == null || chips.Count == 0)
            return 0;
        var first = chips[0];
        return chips.Count * 397 ^ (first != null ? first.GetInstanceID() : 0);
    }

    // ---------- filtering ----------

    private static void Apply(InventoryTab tab)
    {
        var chips = tab.ColorChips;
        if (chips == null)
            return;
        var terms = CosmeticTags.Terms(_query);
        var phrase = CosmeticTags.Phrase(_query);
        var order = terms.Length > 0 ? Unlocked(tab, chips.Count) : null;

        // The places in the grid, in the game's order
        var slots = new List<Vector3>(chips.Count);
        for (int i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            if (chip == null)
                continue;
            int id = chip.GetInstanceID();
            if (!_home.TryGetValue(id, out var home))
                _home[id] = home = chip.transform.localPosition;
            slots.Add(home);
        }

        // Exact words first; only when nothing matches, allow one wrong letter ("avtar")
        bool typos = false;
        if (terms.Length > 0)
        {
            bool any = false;
            for (int i = 0; i < chips.Count && !any; i++)
            {
                var chip = chips[i];
                any = chip != null && CosmeticTags.Matches(ChipId(tab, chip, i, order), terms, phrase);
            }
            typos = !any;
        }

        int shown = 0;
        int n = 0;
        for (int i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            if (chip == null)
                continue;
            bool match = terms.Length == 0 || CosmeticTags.Matches(ChipId(tab, chip, i, order), terms, phrase, typos);
            if (chip.gameObject.activeSelf != match)
                chip.gameObject.SetActive(match);
            if (match)
                chip.transform.localPosition = slots[shown++];
            n++;
        }
        _shown = terms.Length == 0 ? -1 : shown;
        _total = n;
        if (terms.Length > 0)
        {
            int unknown = 0;
            for (int i = 0; i < chips.Count; i++)
            {
                var chip = chips[i];
                if (chip != null && !CosmeticTags.Known(ChipId(tab, chip, i, order)))
                    unknown++;
            }
            BAUPlugin.Logger.Log($"Cosmetic search \"{_query}\" in {tab.GetIl2CppType().Name}: {shown} of {n} shown ({unknown} tiles not in the index)", "CosmeticSearch", logConsole: false);
        }

        var scroller = tab.scroller;
        if (scroller == null)
            return;
        if (terms.Length == 0)
            tab.SetScrollerBounds();
        else
            scroller.CalculateAndSetYBounds(Mathf.Max(shown, 1), tab.NumPerRow, tab.NumRowsVisible, tab.YOffset);
        // Back to the top, so the first results show
        var inner = scroller.Inner;
        if (inner != null)
        {
            var p = inner.localPosition;
            inner.localPosition = new Vector3(p.x, scroller.ContentYBounds.min, p.z);
        }
    }

    // Every tile back in its own place
    private static void Restore(InventoryTab tab)
    {
        try
        {
            var chips = tab.ColorChips;
            if (chips == null)
                return;
            for (int i = 0; i < chips.Count; i++)
            {
                var chip = chips[i];
                if (chip == null)
                    continue;
                if (_home.TryGetValue(chip.GetInstanceID(), out var home))
                    chip.transform.localPosition = home;
                if (!chip.gameObject.activeSelf)
                    chip.gameObject.SetActive(true);
            }
            tab.SetScrollerBounds();
        }
        catch
        {
            // The tab is gone
        }
    }

    // ---------- the box ----------

    // The tab titles the game shows above the grid
    private static readonly string[] Titles = { "HATS", "SKINS", "VISORS", "PETS", "NAMEPLATES", "NAME PLATES", "COSMICUBES", "CUBES" };

    // Puts the box at the top right of the item grid, level with the tab's title (HATS, PETS ...)
    private static bool Place(InventoryTab tab, out Vector2 anchor)
    {
        anchor = default;
        var cam = Camera.main;
        var scroller = tab.scroller;
        if (cam == null || scroller == null || scroller.Hitbox == null)
            return false;

        var grid = scroller.Hitbox.bounds;
        float right = grid.max.x;
        try
        {
            if (scroller.ScrollbarY != null)
            {
                foreach (var r in scroller.ScrollbarY.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    if (r != null && r.enabled)
                        right = Mathf.Max(right, r.bounds.max.x);
                }
            }
        }
        catch
        {
            // Grid edge only
        }

        // The title: a heading text above the grid, looked for in the whole menu
        Bounds? title = FindTitle(tab, grid);

        var gridTop = FarmUi.FromScreen(cam.WorldToScreenPoint(new Vector3(right, grid.max.y, grid.center.z)));
        var gridLeft = FarmUi.FromScreen(cam.WorldToScreenPoint(new Vector3(grid.min.x, grid.max.y, grid.center.z)));
        float gridW = Mathf.Max(1f, gridTop.x - gridLeft.x);
        float rowH = 0.5f;
        float centerY = gridTop.y + rowH / 2f + 0.15f;
        if (title.HasValue)
        {
            var t = title.Value;
            var a = FarmUi.FromScreen(cam.WorldToScreenPoint(new Vector3(t.center.x, t.max.y, t.center.z)));
            var b = FarmUi.FromScreen(cam.WorldToScreenPoint(new Vector3(t.center.x, t.min.y, t.center.z)));
            float h = a.y - b.y;
            rowH = Mathf.Clamp(h * 0.6f, 0.42f, 0.58f);
            float mid = (a.y + b.y) / 2f;
            // Only trust a title that really sits above the grid
            if (mid > gridTop.y)
                centerY = mid;
        }
        float boxW = Mathf.Clamp(gridW * 0.45f, 2.8f, 4.4f);

        if (_group == null || Mathf.Abs(rowH - _rowH) > 0.02f || Mathf.Abs(boxW - _boxW) > 0.05f)
            Build(rowH, boxW);

        anchor = new Vector2(gridTop.x - boxW / 2f, centerY);
        _lastAnchor = anchor;
        _titleFound = title.HasValue && centerY != gridTop.y + rowH / 2f + 0.15f;
        _group!.transform.localPosition = new Vector3(anchor.x, anchor.y, 0f);
        return true;
    }

    private static Bounds? FindTitle(InventoryTab tab, Bounds grid)
    {
        Transform root = tab.transform;
        try
        {
            var menu = PlayerCustomizationMenu.Instance;
            if (menu != null)
                root = menu.transform;
        }
        catch
        {
            // The tab only
        }

        Bounds? best = null;
        float bestY = float.MaxValue;
        foreach (var tmp in root.GetComponentsInChildren<TextMeshPro>(false))
        {
            if (tmp == null || !tmp.enabled || string.IsNullOrWhiteSpace(tmp.text))
                continue;
            if (_group != null && tmp.transform.IsChildOf(_group.transform))
                continue;
            string text = tmp.text.Trim().ToUpperInvariant();
            if (Array.IndexOf(Titles, text) < 0)
                continue;
            var b = tmp.bounds;
            // Above the grid and over its left part; the lowest such heading is the one for this grid
            if (b.center.y < grid.max.y || b.center.x > grid.max.x || b.max.x < grid.min.x - 1f)
                continue;
            if (b.center.y < bestY)
            {
                bestY = b.center.y;
                best = b;
            }
        }
        return best;
    }

    private static string Kind()
    {
        try
        {
            var t = _tab;
            if (t == null)
                return "items";
            if (t.TryCast<HatsTab>() != null) return "hats";
            if (t.TryCast<SkinsTab>() != null) return "skins";
            if (t.TryCast<VisorsTab>() != null) return "visors";
            if (t.TryCast<PetsTab>() != null) return "pets";
            if (t.TryCast<NameplatesTab>() != null) return "nameplates";
            if (t.TryCast<CubesTab>() != null) return "cosmicubes";
        }
        catch
        {
            // Plain wording
        }
        return "items";
    }

    // Styled like the game's item tiles: a rounded teal box with a dark outline, clear letters
    private static readonly Color BoxFill = new(0.62f, 0.78f, 0.78f, 1f);
    private static readonly Color BoxEdge = new(0.20f, 0.33f, 0.35f, 1f);
    private static readonly Color BoxInk = new(0.08f, 0.14f, 0.15f, 1f);

    private static void Build(float rowH, float boxW)
    {
        bool focused = _box != null && KEdit.Focused == _box;
        if (focused)
            KEdit.Unfocus(false);
        _widgets.Clear();
        if (_group != null)
            UnityEngine.Object.Destroy(_group);
        _rowH = rowH;
        _boxW = boxW;
        _group = FarmUi.Group(FarmUi.Root!.transform, "CosmeticSearch");
        var t = _group.transform;
        float textSize = Mathf.Clamp(rowH * 3.6f, 1.6f, 2.05f);

        _box = new KEdit(t, Vector2.zero, new Vector2(boxW, rowH),
            () => _query.Length == 0 ? $"<color=#43616A>Search {Kind()}...</color>" : _query, () => _query,
            v => _query = v.Trim(), c => !char.IsControl(c), 32, textSize: textSize, ink: BoxInk)
        {
            Live = v => _query = v.Trim(),
            FillTint = BoxFill,
            EdgeTint = BoxEdge,
        };
        _widgets.Add(_box);

        // How many items match, just left of the box
        _widgets.Add(new KText(t, new Vector2(-boxW / 2f - 0.18f, 0f), textSize * 0.85f, "", () =>
            _shown < 0 ? "" : _shown == 0 ? "<color=#FF6B6B>No matches</color>" : $"{_shown} of {_total}",
            align: TextAlignmentOptions.Right, color: Color.white));
    }

    private static void Hide()
    {
        if (_box != null && KEdit.Focused == _box)
            KEdit.Unfocus(false);
        Block(false);
        if (_group != null && _group.activeSelf)
            _group.SetActive(false);
    }

    // Clicks and typing in the box do not reach the game's buttons behind it
    private static void Block(bool on)
    {
        if (on == _blocking)
            return;
        _blocking = on;
        if (on)
            FarmMenu.Block();
        else if (!FarmMenu.Visible)
            FarmMenu.Release();
    }
}
