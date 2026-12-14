using BetterAmongUs.Farm.Client;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// "Spoof IP": an extra choice in the region dropdown. While it is picked, lobbies are made through the
/// matching official region but the game connects to the IP and port typed beside the dropdown, so a lobby
/// can be forced onto a chosen (glitched) server without running the Auto Farm. The last IP and port are kept.
/// </summary>
internal static class SpoofIp
{
    internal const string RegionName = "Spoof IP";
    private static readonly string[] Official = { "Europe", "North America", "Asia" };

    private static string _sent = "";
    private static GameObject? _group;
    private static readonly List<FarmWidget> _widgets = new();

    internal static bool Picked
    {
        get
        {
            try
            {
                var region = ServerManager.Instance != null ? ServerManager.Instance.CurrentRegion : null;
                return region != null && region.Name == RegionName;
            }
            catch
            {
                return false;
            }
        }
    }

    internal static bool Valid(out string target)
    {
        target = "";
        var s = FarmClient.S;
        string ip = (s.SpoofIp ?? "").Trim();
        if (ip.Length == 0 || s.SpoofPort <= 0 || s.SpoofPort > 65535)
            return false;
        if (!System.Net.IPAddress.TryParse(ip, out _))
            return false;
        target = ip + ":" + s.SpoofPort;
        return true;
    }

    /// <summary>Makes sure the region list has the Spoof IP entry, based on the official region the IP belongs to.</summary>
    internal static void EnsureRegion()
    {
        try
        {
            var manager = ServerManager.Instance;
            if (manager == null || manager.AvailableRegions == null)
                return;

            string baseName = BaseRegion();
            IRegionInfo? baseRegion = null;
            IRegionInfo? existing = null;
            foreach (var region in manager.AvailableRegions)
            {
                if (region == null)
                    continue;
                if (region.Name == baseName)
                    baseRegion = region;
                if (region.Name == RegionName)
                    existing = region;
            }

            if (baseRegion == null)
                return;

            if (existing != null && existing.PingServer == baseRegion.PingServer)
                return;

            var clone = new StaticHttpRegionInfo(RegionName, StringNames.NoTranslation, baseRegion.PingServer, baseRegion.Servers, null).Cast<IRegionInfo>();
            var before = manager.CurrentRegion;
            bool wasPicked = before != null && before.Name == RegionName;
            manager.AddOrUpdateRegion(clone);
            // Adding a region makes the game switch to it; only keep that if Spoof IP was already the choice
            if (wasPicked)
                manager.SetRegion(clone);
            else if (before != null && manager.CurrentRegion != null && manager.CurrentRegion.Name != before.Name)
                manager.SetRegion(before);
            FarmBridge.Log($"Spoof IP region uses {baseName} for making lobbies.");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, FarmBridge.Tag);
        }
    }

    /// <summary>The official region whose servers the typed IP belongs to; the last official region otherwise.</summary>
    private static string BaseRegion()
    {
        string ip = (FarmClient.S.SpoofIp ?? "").Trim();
        if (ip.StartsWith("170.23.") || ip.StartsWith("176.58."))
            return "Europe";
        if (ip.StartsWith("156.59.") || ip.StartsWith("129.227."))
            return "Asia";
        if (ip.StartsWith("192.155."))
            return "North America";

        string last = FarmClient.S.SpoofBaseRegion;
        return Official.Contains(last) ? last : "Europe";
    }

    /// <summary>Every frame: remember the last official region and point the connection at the spoofed server.</summary>
    internal static void Tick()
    {
        if (!FarmClient.Ready)
            return;

        try
        {
            var manager = ServerManager.Instance;
            var current = manager != null ? manager.CurrentRegion : null;
            if (current != null && Official.Contains(current.Name) && FarmClient.S.SpoofBaseRegion != current.Name)
            {
                FarmClient.S.SpoofBaseRegion = current.Name;
                FarmClient.Save();
            }
        }
        catch
        {
            // No server manager yet
        }

        string want = Picked && Valid(out string target) ? target : "off";
        if (want != _sent)
        {
            if (want != "off" || _sent.Length > 0)
                FarmClient.Send("customserver " + want);
            _sent = want == "off" ? "" : want;
        }

        UpdateFields();
    }

    // ---------- the IP and port boxes beside the region dropdown ----------

    private static void UpdateFields()
    {
        var screen = OpenCreateScreen(out var dropdown);
        bool on = Picked && screen != null && dropdown != null && !FarmMenu.Visible && !ListOpen(dropdown);
        if (!on)
        {
            if (_group != null && _group.activeSelf)
            {
                KEdit.Unfocus();
                _group.SetActive(false);
            }
            return;
        }

        if (!FarmUi.Ensure() || FarmUi.Root == null)
            return;

        if (_group == null)
            Build();

        if (!_group!.activeSelf)
            _group.SetActive(true);

        var anchor = Anchor(dropdown!);
        if (_group == null)
            return;
        _group.transform.localPosition = new Vector3(anchor.x, anchor.y, 0f);
        var input = new FarmInput { Mouse = FarmUi.Mouse - anchor, Down = Input.GetMouseButtonDown(0), Held = Input.GetMouseButton(0), Up = Input.GetMouseButtonUp(0) };
        foreach (var w in _widgets)
            w.Update(input);
        if (KEdit.Focused != null || (input.Mouse.x >= 0f && input.Mouse.x <= PanelW && input.Mouse.y <= 0f && input.Mouse.y >= -PanelH))
            FarmMenu.Block();
        else if (!FarmMenu.Visible)
            FarmMenu.Release();
    }

    private const float TileW = 0.78f;
    private const float Gap = 0.09f;
    private const float BoxW = 2.15f;
    private const float PanelW = TileW + Gap + BoxW;
    private static float _rowH = 0.42f;
    private static float RowStep => _rowH + 0.1f;
    private static float PanelH => RowStep * 2f + 0.34f;
    private static TMPro.TMP_FontAsset? _gameFont;

    // Laid out like the game's own rows: a dark label tile, then a black box with a white outline
    private static void Build()
    {
        _group = FarmUi.Group(FarmUi.Root!.transform, "SpoofIpFields");
        var t = _group.transform;
        var s = FarmClient.S;
        var tile = new Color(0.137f, 0.137f, 0.137f, 1f);
        float boxX = TileW + Gap + BoxW / 2f;

        float y = -_rowH / 2f;
        _widgets.Add(new KRect(t, new Vector2(TileW / 2f, y), new Vector2(TileW, _rowH), tile, null, 1001));
        _widgets.Add(new KText(t, new Vector2(TileW / 2f, y), 2.0f, "IP", bold: true, align: TMPro.TextAlignmentOptions.Center, order: 1110));
        _widgets.Add(new KEdit(t, new Vector2(boxX, y), new Vector2(BoxW, _rowH),
            () => s.SpoofIp.Length == 0 ? "<color=#8C8C8C>IP address</color>" : s.SpoofIp, () => s.SpoofIp, v =>
        {
            s.SpoofIp = v.Trim();
            FarmClient.Save();
            EnsureRegion();
        }, c => char.IsDigit(c) || c == '.', 15, textSize: 2.0f, game: true));

        y -= RowStep;
        _widgets.Add(new KRect(t, new Vector2(TileW / 2f, y), new Vector2(TileW, _rowH), tile, null, 1001));
        _widgets.Add(new KText(t, new Vector2(TileW / 2f, y), 2.0f, "PORT", bold: true, align: TMPro.TextAlignmentOptions.Center, order: 1110));
        _widgets.Add(new KEdit(t, new Vector2(boxX, y), new Vector2(BoxW, _rowH), () => s.SpoofPort.ToString(), () => s.SpoofPort.ToString(), v =>
        {
            if (int.TryParse(v, out int port))
            {
                s.SpoofPort = Math.Clamp(port, 1, 65535);
                FarmClient.Save();
            }
        }, char.IsDigit, 5, textSize: 2.0f, game: true));

        y -= _rowH / 2f + 0.17f;
        _widgets.Add(new KText(t, new Vector2(0.04f, y), 1.6f, "", () =>
            Valid(out string target) ? $"<color={K.GreenHex}>Lobbies go to {target}</color>" : $"<color=#FF5A5A>Type an IP and a port</color>", bold: true));

        UseGameFont();
    }

    // Same letters as the region box
    private static void UseGameFont()
    {
        if (_group == null || _gameFont == null)
            return;
        foreach (var tmp in _group.GetComponentsInChildren<TMPro.TextMeshPro>(true))
        {
            tmp.font = _gameFont;
            tmp.fontSharedMaterial = _gameFont.material;
        }
    }

    private static bool ListOpen(ServerDropdown? dropdown)
    {
        try
        {
            // Region choices only exist as active buttons while the list is open
            return UnityEngine.Object.FindObjectsOfType<ServerListButton>().Count > 0;
        }
        catch
        {
            return false;
        }
    }

    // The region box the player sees: the active label that shows the region name
    private static bool VisibleBox(out Bounds box)
    {
        box = default;
        try
        {
            var screen = UnityEngine.Object.FindObjectOfType<CreateGameOptions>();
            if (screen == null)
                return false;
            // The region box shows one of the region names (the label can lag behind a change)
            var names = new HashSet<string> { RegionName };
            try
            {
                foreach (var region in ServerManager.Instance.AvailableRegions)
                {
                    if (region != null)
                    {
                        names.Add(region.Name);
                        try
                        {
                            names.Add(TranslationController.Instance.GetStringWithDefault(region.TranslateName, region.Name, new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>(0)));
                        }
                        catch
                        {
                            // Name only
                        }
                    }
                }
            }
            catch
            {
                // Spoof IP only
            }
            foreach (var tmp in screen.GetComponentsInChildren<TMPro.TextMeshPro>(false))
            {
                if (tmp == null || tmp.text == null || !names.Contains(tmp.text.Trim()))
                    continue;
                if (_gameFont == null && tmp.font != null)
                {
                    _gameFont = tmp.font;
                    UseGameFont();
                }
                var parent = tmp.transform.parent != null ? tmp.transform.parent : tmp.transform;
                bool any = false;
                foreach (var r in parent.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    if (r == null || !r.enabled)
                        continue;
                    if (!any)
                        box = r.bounds;
                    else
                        box.Encapsulate(r.bounds);
                    any = true;
                }
                if (!any)
                    box = tmp.bounds;
                return true;
            }
        }
        catch
        {
            // Fall back to the dropdown
        }
        return false;
    }

    private static void Rebuild()
    {
        KEdit.Unfocus();
        _widgets.Clear();
        if (_group != null)
            UnityEngine.Object.Destroy(_group);
        _group = null;
        Build();
    }

    private static Vector2 Anchor(ServerDropdown dropdown)
    {
        var main = Camera.main;
        if (main != null && VisibleBox(out var b))
        {
            var topRight = FarmUi.FromScreen(main.WorldToScreenPoint(new Vector3(b.max.x, b.max.y, b.center.z)));
            var bottom = FarmUi.FromScreen(main.WorldToScreenPoint(new Vector3(b.max.x, b.min.y, b.center.z)));
            float h = Mathf.Clamp(topRight.y - bottom.y, 0.3f, 0.6f);
            if (Mathf.Abs(h - _rowH) > 0.02f && _group != null)
            {
                // Rebuild so the rows match the region box's height
                _rowH = h;
                Rebuild();
            }
            _rowH = h;
            float x = Mathf.Min(topRight.x + 0.15f, FarmUi.HalfWidth - PanelW - 0.1f);
            // The IP row lines up with the region row
            return new Vector2(x, topRight.y);
        }

        var cam = Camera.main;
        float right = dropdown.transform.position.x + 1.4f;
        try
        {
            var r = dropdown.firstOption != null ? dropdown.firstOption.GetComponentInChildren<SpriteRenderer>() : null;
            if (r != null)
                right = r.bounds.max.x;
        }
        catch
        {
            // Use the estimate
        }

        if (cam == null)
            return new Vector2(2f, 0f);
        var sp = cam.WorldToScreenPoint(new Vector3(right, dropdown.transform.position.y, dropdown.transform.position.z));
        return FarmUi.FromScreen(sp) + new Vector2(0.25f, 0f);
    }

    private static CreateGameOptions? OpenCreateScreen(out ServerDropdown? dropdown)
    {
        dropdown = null;
        try
        {
            var screen = UnityEngine.Object.FindObjectOfType<CreateGameOptions>();
            if (screen == null || !screen.isActiveAndEnabled)
                return null;
            dropdown = screen.GetComponentInChildren<ServerDropdown>(true);
            return dropdown != null ? screen : null;
        }
        catch
        {
            return null;
        }
    }
}
