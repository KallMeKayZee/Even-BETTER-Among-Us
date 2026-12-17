using BetterAmongUs.Farm.Client;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// The Auto Farm window. A title bar (drag to move), the big ACTIONS switch, a side bar (ACTION and LIVE for the round;
/// RUN, KEYS, SETUP and VISUAL for the farm) and a scrolling page of cards. LIVE shows the farm at a glance: colour-coded
/// bars for cracks, the turn (or the drain), the level and beans, the running routine with its phase, the turn dial
/// and the lobby. Colours come from the theme picked on VISUAL.
/// </summary>
internal static class FarmMenu
{
    private const float W = 6.3f;
    private const float H = 5.7f;
    private const float HeadH = 0.5f;
    private const float NavW = 0.98f;
    private const float Gap = 0.09f;

    internal enum Page { Action, Live, Run, Keys, Setup, Visual, Preset }

    private static readonly (Page Page, string Name, string Section)[] Nav =
    {
        (Page.Action, "ACTION", "IN GAME"), (Page.Live, "LIVE", "IN GAME"),
        (Page.Run, "RUN", "FARM"), (Page.Keys, "KEYS", "FARM"), (Page.Setup, "SETUP", "FARM"), (Page.Visual, "VISUAL", "FARM"),
    };

    internal static readonly string[] DefaultRoutineNames = { "Automatic Level Farm", "Level Farm (glitched servers)", "Bean Farm" };

    private static bool _shown;
    private static bool _built;
    private static GameObject? _window;
    private static readonly List<FarmWidget> _chrome = new();
    private static KScroll? _scroll;
    private static Page _page = Page.Live;
    private static bool _dirty = true;
    private static Preset? _editing;
    private static int _presetTab;
    private static string _keyWaiting = "";
    private static bool _dragging;
    private static Vector2 _dragOffset;
    private static Vector2 _position;
    private static bool _blocking;
    private static string _toast = "";
    private static float _toastUntil;
    private static bool _lastTripped;
    private static string _lastTheme = "";
    private static SpriteRenderer? _tipBox;
    private static TextMeshPro? _tipText;
    private static float _keepOffset = -1f;

    internal static bool Visible => _shown || FarmBlocks.Open;

    private static float Scale => Mathf.Clamp(FarmClient.S.MenuScale, 60, 140) / 100f;

    internal static void Show()
    {
        if (BetterAmongUs.Farm.StoreBlock.Blocked)
        {
            BetterNotificationManager.Notify("<b>Auto Farm</b>: " + BetterAmongUs.Farm.StoreBlock.Why, 10f);
            return;
        }
        _shown = true;
        FarmBridge.EnsureRunner();
    }

    internal static void Hide()
    {
        _shown = false;
        _dragging = false;
        _keyWaiting = "";
        KEdit.Unfocus();
    }

    internal static void Toggle()
    {
        if (FarmBlocks.Open)
            FarmBlocks.Close();
        else if (_shown)
            Hide();
        else
            Show();
    }

    internal static void Toast(string text)
    {
        _toast = text ?? "";
        _toastUntil = Time.realtimeSinceStartup + 6f;
        FarmBridge.Log(_toast);
    }

    internal static void Refresh() => _dirty = true;

    /// <summary>Throws the window away so it is built again in the current theme, corners and size.</summary>
    internal static void Restyle()
    {
        var s = FarmClient.S;
        K.Apply(s.Theme);
        _lastTheme = K.ThemeName;
        FarmArt.Animate = s.Animations;
        FarmUi.SetBlocky(s.Blocky);
        KEdit.Unfocus(false);
        // Stay where you were on the page; only the look changes
        if (_scroll != null)
            _keepOffset = _scroll.Offset;
        if (_window != null)
            UnityEngine.Object.Destroy(_window);
        _window = null;
        _chrome.Clear();
        _scroll = null;
        _built = false;
        _dirty = true;
        FarmHud.Restyle();
    }

    internal static void Update()
    {
        FarmBlocks.Update();

        if (_lastTheme != FarmClient.S.Theme && FarmUi.Root != null)
            Restyle();

        if (!_shown || FarmBlocks.Open)
        {
            if (_window != null && _window.activeSelf)
                _window.SetActive(false);
            if (!FarmBlocks.Open)
                Release();
            return;
        }

        if (!FarmUi.Ensure() || FarmUi.Root == null)
            return;
        if (!_built)
            Build();
        if (!_window!.activeSelf)
            _window.SetActive(true);

        bool tripped = FarmClient.B("tripped") && !FarmClient.B("armed");
        if (tripped != _lastTripped)
        {
            _lastTripped = tripped;
            _dirty = true;
        }
        if (_dirty)
            BuildPage();

        float scale = Scale;
        _window.transform.localScale = new Vector3(scale, scale, 1f);
        var mouse = FarmUi.Mouse;
        var input = new FarmInput { Mouse = mouse, Down = Input.GetMouseButtonDown(0), Held = Input.GetMouseButton(0), Up = Input.GetMouseButtonUp(0) };
        Clamp();
        _window.transform.localPosition = new Vector3(_position.x, _position.y, 0f);
        var local = new FarmInput { Mouse = (mouse - _position) / scale, Down = input.Down, Held = input.Held, Up = input.Up };

        FarmTip.Text = "";
        foreach (var w in _chrome)
            w.Update(local);

        bool inHead = Mathf.Abs(local.Mouse.x) <= W / 2f && local.Mouse.y >= H / 2f - HeadH && local.Mouse.y <= H / 2f;
        if (!local.Used && inHead && local.Down)
        {
            _dragging = true;
            _dragOffset = _position - mouse;
            local.Used = true;
        }
        if (_dragging)
        {
            if (local.Held)
            {
                _position = mouse + _dragOffset;
                Clamp();
            }
            else
            {
                _dragging = false;
                FarmClient.S.MenuX = _position.x;
                FarmClient.S.MenuY = _position.y;
                FarmClient.Save();
            }
        }

        _scroll!.Update(local);
        KeyCapture();
        DrainClock.Tick();
        ShowTip(local.Mouse);

        bool over = Mathf.Abs(local.Mouse.x) <= W / 2f && Mathf.Abs(local.Mouse.y) <= H / 2f;
        if (over || _dragging || KEdit.Focused != null)
            Block();
        else
            Release();
    }

    private static void ShowTip(Vector2 mouse)
    {
        if (_tipBox == null || _tipText == null)
            return;
        string tip = FarmTip.Text;
        bool on = tip.Length > 0;
        if (_tipBox.gameObject.activeSelf != on)
        {
            _tipBox.gameObject.SetActive(on);
            _tipText.gameObject.SetActive(on);
        }
        if (!on)
            return;
        if (_tipText.text != tip)
            _tipText.text = tip;
        var size = _tipText.GetPreferredValues(tip, 3.6f, 0f);
        var box = new Vector2(Mathf.Min(3.8f, size.x) + 0.24f, size.y + 0.16f);
        FarmUi.SetSize(_tipBox, box);
        float x = Mathf.Clamp(mouse.x + 0.15f, -W / 2f + 0.05f, W / 2f - box.x - 0.05f);
        float y = Mathf.Clamp(mouse.y - 0.2f, -H / 2f + box.y + 0.05f, H / 2f - 0.05f);
        _tipBox.transform.localPosition = new Vector3(x + box.x / 2f, y - box.y / 2f, -0.05f);
        _tipText.transform.localPosition = new Vector3(x + 0.12f, y - 0.08f, -0.06f);
    }

    // ---------- frame ----------

    private static float Left => -W / 2f;
    private static float Top => H / 2f;
    private static float BodyTop => Top - HeadH - 0.6f;
    private static float Bottom => -H / 2f + 0.3f;
    private static float PageX0 => Left + NavW + 0.2f;
    private static float PageW => W - NavW - 0.32f;
    private static float PageCx => PageX0 + PageW / 2f;

    private static void Build()
    {
        _built = true;
        K.Apply(FarmClient.S.Theme);
        _lastTheme = K.ThemeName;
        FarmArt.Animate = FarmClient.S.Animations;
        FarmUi.SetBlocky(FarmClient.S.Blocky);
        _position = new Vector2(FarmClient.S.MenuX, FarmClient.S.MenuY);
        _window = FarmUi.Group(FarmUi.Root!.transform, "AutoFarmWindow");
        var t = _window.transform;

        _chrome.Add(new KRect(t, Vector2.zero, new Vector2(W, H), K.Window, K.WindowEdge, 990));

        // Title bar
        float hy = Top - HeadH / 2f;
        var title = new KText(t, new Vector2(Left + 0.22f, hy), 2.05f, "Auto Farm", bold: true, color: K.Teal);
        _chrome.Add(title);
        _chrome.Add(new KText(t, new Vector2(Left + 0.32f + title.Width, hy - 0.01f), 1.15f, "", StatusLine));
        _chrome.Add(new KButton(t, new Vector2(W / 2f - 0.3f, hy), new Vector2(0.34f, 0.32f), "x", Hide, KButton.Style.Normal, 1.45f, true));
        _chrome.Add(new KRect(t, new Vector2(0f, Top - HeadH), new Vector2(W - 0.24f, 0.018f), K.A(K.Teal, 0.45f), order: 995));

        // The big switch
        float ay = Top - HeadH - 0.29f;
        var armed = new Func<bool>(() => FarmClient.B("armed"));
        if (FarmClient.S.Glow)
            _chrome.Add(new KRect(t, new Vector2(0f, ay), new Vector2(W - 0.16f, 0.5f), K.A(K.Teal, 0f), order: 991) { FillSource = () => K.A(K.Teal, armed() ? 0.13f + 0.05f * Mathf.Sin(Time.realtimeSinceStartup * 3f) : 0f) });
        _chrome.Add(new KButton(t, new Vector2(0f, ay), new Vector2(W - 0.24f, 0.42f), "", () => FarmClient.SetArmed(!armed()), KButton.Style.Normal, 1.6f, true)
        {
            LabelSource = () => FarmClient.B("locked") ? "LOCKED: NOT HOST" : armed() ? "ACTIONS ACTIVE" : "ACTIONS PAUSED",
            Lit = armed,
            Dim = () => !armed(),
        });

        // Side bar: one small card per section
        float ny = BodyTop;
        string section = "";
        float cardTop = ny;
        void CloseNav(float bottom)
        {
            if (section.Length > 0)
                _chrome.Add(new KRect(t, new Vector2(Left + 0.12f + NavW / 2f, (cardTop + bottom) / 2f), new Vector2(NavW, cardTop - bottom), K.Panel, K.CardEdge, 993));
        }
        foreach (var item in Nav)
        {
            if (item.Section != section)
            {
                CloseNav(ny + 0.04f);
                if (section.Length > 0)
                    ny -= 0.1f;
                section = item.Section;
                cardTop = ny;
                _chrome.Add(new KText(t, new Vector2(Left + 0.12f + NavW / 2f, ny - 0.16f), 1.0f, section, bold: true, align: TextAlignmentOptions.Center, color: K.Muted));
                ny -= 0.32f;
            }
            var page = item.Page;
            float cx = Left + 0.12f + NavW / 2f;
            _chrome.Add(new KButton(t, new Vector2(cx, ny - 0.2f), new Vector2(NavW - 0.12f, 0.38f), item.Name, () => Go(page), KButton.Style.Ghost, 1.25f, true)
            { Lit = () => _page == page || (page == Page.Run && _page == Page.Preset) });
            _chrome.Add(new KRect(t, new Vector2(cx + NavW / 2f - 0.07f, ny - 0.2f), new Vector2(0.03f, 0.26f), K.A(K.Teal, 0f), order: 1125)
            { FillSource = () => _page == page || (page == Page.Run && _page == Page.Preset) ? K.Teal : K.A(K.Teal, 0f) });
            ny -= 0.42f;
        }
        CloseNav(ny - 0.04f);

        _chrome.Add(new KText(t, new Vector2(Left + 0.2f, -H / 2f + 0.16f), 1.05f, "", () =>
            Time.realtimeSinceStartup < _toastUntil ? $"<color={K.BrightHex}>{Short(_toast, 95)}</color>" : $"<color={K.MutedHex}>{KeyHint()}</color>"));

        _scroll = new KScroll(t, new Vector2(PageCx, (BodyTop + Bottom) / 2f), new Vector2(PageW + 0.06f, BodyTop - Bottom));

        // Hover tip, above everything
        _tipBox = FarmUi.Box(t, "TipBox", 1400, K.A(K.Window, 0.97f));
        _tipText = FarmUi.Text(t, "TipText", 1.12f, TextAlignmentOptions.TopLeft, false, 1401);
        _tipText.rectTransform.pivot = new Vector2(0f, 1f);
        _tipText.rectTransform.sizeDelta = new Vector2(3.6f, 2f);
        _tipText.enableWordWrapping = true;
        _tipText.color = K.Bright;
        _tipBox.gameObject.SetActive(false);
        _tipText.gameObject.SetActive(false);

        _window.SetActive(false);
    }

    private static string StatusLine()
    {
        int fps = Mathf.RoundToInt(1f / Mathf.Max(0.001f, Time.smoothDeltaTime));
        if (FarmClient.B("locked"))
            return $"<color={K.YellowHex}>•</color> <color={K.MutedHex}>locked · not your lobby or public</color>";
        string where = !FarmClient.Has ? "linked" : FarmClient.B("inRound") ? "in a round" : FarmClient.T("lobbyCode").Length > 0 ? "in a lobby" : "in the menus";
        string ping = FarmClient.I("ping") > 0 ? $" · {FarmClient.I("ping")} ms" : "";
        return $"<color={K.GreenHex}>•</color> <color={K.MutedHex}>{where}{ping} · {fps}/s</color>";
    }

    private static void Go(Page page)
    {
        KEdit.Unfocus();
        _keyWaiting = "";
        _page = page;
        _dirty = true;
        if (_scroll != null)
            _scroll.Offset = 0f;
    }

    internal static void EditPreset(Preset p)
    {
        _editing = p;
        Go(Page.Preset);
    }

    private static void BuildPage()
    {
        _dirty = false;
        KEdit.Unfocus(false);
        var sc = _scroll!;
        sc.Clear();
        float y = BodyTop;
        switch (_page)
        {
            case Page.Run: y = BuildRun(sc, y); break;
            case Page.Preset: y = BuildPreset(sc, y); break;
            case Page.Live: y = BuildLive(sc, y); break;
            case Page.Action: y = BuildAction(sc, y); break;
            case Page.Keys: y = BuildKeys(sc, y); break;
            case Page.Visual: y = BuildVisual(sc, y); break;
            default: y = BuildSetup(sc, y); break;
        }
        sc.ContentHeight = BodyTop - y + 0.05f;
        if (_keepOffset >= 0f)
        {
            sc.Offset = Mathf.Clamp(_keepOffset, 0f, Mathf.Max(0f, sc.ContentHeight - (BodyTop - Bottom)));
            _keepOffset = -1f;
        }
    }

    // ---------- cards ----------

    private static Transform T => _scroll!.Content.transform;

    /// <summary>
    /// One slice of a card's background. A card is built from slices as tall as its rows, so it scrolls row by row;
    /// only the first and last slices have rounded corners.
    /// </summary>
    private static void Slice(KScroll sc, float cx, float w, float top, float bottom, bool first, bool last, Color? fill = null, Color? edge = null, int order = 1001)
    {
        const float lap = 0.12f;
        const float rim = 0.0125f;
        var f = fill ?? K.Card;
        var e = edge ?? K.CardEdge;
        float t = first ? top : top + (last ? lap : 0f);
        float b = last ? bottom : bottom - (first ? lap : 0f);
        if (!first && !last)
        {
            t = top;
            b = bottom;
        }
        float h = t - b;
        bool square = !first && !last;
        var sprite = square ? FarmUi.Square : null;
        sc.Owner = null;
        var back = sc.Add(new KRect(T, new Vector2(cx, (t + b) / 2f), new Vector2(w + rim * 2f, h + (first ? rim : 0f) + (last ? rim : 0f)), e, order: order - 1, sprite: sprite));
        back.Go.transform.localPosition += new Vector3(0f, (first ? rim : 0f) / 2f - (last ? rim : 0f) / 2f, 0f);
        sc.Owner = back;
        sc.Add(new KRect(T, new Vector2(cx, (t + b) / 2f), new Vector2(w, h), f, order: order, sprite: sprite));
    }

    /// <summary>Opens a card with a small caps title; returns where the first row goes.</summary>
    private static float CardHead(KScroll sc, float y, string title, float cx = float.NaN, float w = float.NaN, string tag = "")
    {
        if (float.IsNaN(cx))
            cx = PageCx;
        if (float.IsNaN(w))
            w = PageW;
        float h = title.Length > 0 ? 0.32f : 0.1f;
        Slice(sc, cx, w, y, y - h, true, false);
        if (title.Length > 0)
        {
            var label = sc.Add(new KText(T, new Vector2(cx - w / 2f + 0.15f, y - 0.17f), 1.0f, title, bold: true, color: K.Muted));
            if (tag.Length > 0)
                sc.Add(new KText(T, new Vector2(cx - w / 2f + 0.28f + label.Width, y - 0.17f), 0.95f, tag, bold: true, color: K.Teal));
        }
        return y - h;
    }

    /// <summary>Background for a row inside an open card.</summary>
    private static void CardRow(KScroll sc, float y, float h, float cx = float.NaN, float w = float.NaN)
    {
        Slice(sc, float.IsNaN(cx) ? PageCx : cx, float.IsNaN(w) ? PageW : w, y, y - h, false, false);
    }

    /// <summary>Closes a card; returns where the next card goes.</summary>
    private static float CardEnd(KScroll sc, float y, float cx = float.NaN, float w = float.NaN)
    {
        Slice(sc, float.IsNaN(cx) ? PageCx : cx, float.IsNaN(w) ? PageW : w, y, y - 0.1f, false, true);
        return y - 0.1f - Gap;
    }

    private static float Row0 => PageX0 + 0.16f;
    private static float RowRight => PageX0 + PageW - 0.16f;

    /// <summary>A row: label (and note) on the left, a switch on the right.</summary>
    private static float SwitchRow(KScroll sc, float y, string label, Func<bool> get, Action<bool> set, string note = "", bool strong = false)
    {
        float h = note.Length > 0 ? 0.5f : 0.36f;
        CardRow(sc, y, h);
        float cy = y - h / 2f;
        sc.Add(new KText(T, new Vector2(Row0, note.Length > 0 ? y - 0.17f : cy), strong ? 1.55f : 1.3f, label, bold: true, color: K.Bright));
        if (note.Length > 0)
            sc.Add(new KText(T, new Vector2(Row0, y - 0.37f), 1.02f, note, color: K.Muted));
        sc.Add(new KSwitch(T, new Vector2(RowRight - 0.26f, cy), get, set));
        return y - h;
    }

    private static float EngineSwitch(KScroll sc, float y, string label, string stateKey, string command, string note = "") =>
        SwitchRow(sc, y, label, () => FarmClient.B(stateKey), v => FarmClient.Send($"{command} {(v ? 1 : 0)}"), note);

    /// <summary>A row: label on the left, "- value +" on the right; the value can be typed.</summary>
    private static float NumberRow(KScroll sc, float y, string label, Func<string> show, Func<string> raw, Action<int> step, Action<string> typed,
        string note = "", Func<string>? side = null, float right = float.NaN)
    {
        float h = note.Length > 0 ? 0.5f : 0.36f;
        CardRow(sc, y, h);
        float cy = y - h / 2f;
        float r = float.IsNaN(right) ? RowRight : right;
        var lab = sc.Add(new KText(T, new Vector2(Row0, note.Length > 0 ? y - 0.17f : cy), 1.3f, label, bold: true, color: K.Bright));
        if (side != null)
            sc.Add(new KText(T, new Vector2(Row0 + lab.Width + 0.12f, note.Length > 0 ? y - 0.17f : cy), 1.05f, "", side, bold: true, color: K.Yellow));
        if (note.Length > 0)
            sc.Add(new KText(T, new Vector2(Row0, y - 0.37f), 1.02f, note, color: K.Muted));
        sc.Add(new KButton(T, new Vector2(r - 0.13f, cy), new Vector2(0.26f, 0.26f), "+", () => step(1), textSize: 1.5f) { Repeat = true });
        sc.Add(new KEdit(T, new Vector2(r - 0.26f - 0.5f, cy), new Vector2(0.84f, 0.28f), show, raw, typed, c => char.IsDigit(c) || c == '.' || c == '-', 9, textSize: 1.25f));
        sc.Add(new KButton(T, new Vector2(r - 0.26f - 1.0f - 0.13f, cy), new Vector2(0.26f, 0.26f), "-", () => step(-1), textSize: 1.5f) { Repeat = true });
        return y - h;
    }

    private static float NoteRow(KScroll sc, float y, Func<string> text, float size = 1.15f, float h = 0.3f)
    {
        CardRow(sc, y, h);
        sc.Add(new KText(T, new Vector2(Row0, y - h / 2f), size, "", text, color: K.Text));
        return y - h;
    }

    private static float Pill(KScroll sc, float x, float y, string text, Color ink, float size = 0.95f)
    {
        float w = 0.16f + text.Length * 0.062f * size / 0.95f;
        sc.Add(new KRect(T, new Vector2(x + w / 2f, y), new Vector2(w, 0.2f), K.A(ink, 0.9f), order: 1110, pill: true));
        sc.Add(new KRect(T, new Vector2(x + w / 2f, y), new Vector2(w - 0.025f, 0.175f), K.Card, order: 1111, pill: true));
        sc.Add(new KText(T, new Vector2(x + w / 2f, y), size, text, bold: true, align: TextAlignmentOptions.Center, color: ink, order: 1112));
        return w;
    }

    private static float StoppedBanner(KScroll sc, float y)
    {
        if (!_lastTripped)
            return y;
        const float h = 0.56f;
        sc.Owner = null;
        sc.Owner = sc.Add(new KRect(T, new Vector2(PageCx, y - h / 2f), new Vector2(PageW, h), K.A(K.Red, 0.12f), K.A(K.Red, 0.8f), 1001));
        sc.Add(new KText(T, new Vector2(Row0, y - 0.18f), 1.3f, "", () => $"STOPPED AT {FarmClient.T("trippedAt")}", bold: true, color: K.Red));
        sc.Add(new KText(T, new Vector2(Row0, y - 0.39f), 1.02f, "", () =>
            $"{Short(FarmClient.T("trippedReason"), 60)} · {FarmClient.I("trippedBeans"):N0} beans · make actions active again to resume.", color: K.Muted));
        return y - h - Gap;
    }

    // ---------- LIVE ----------

    private static float BuildLive(KScroll sc, float y)
    {
        y = StoppedBanner(sc, y);
        const float bh = 0.31f;
        var bars = new List<KBar>
        {
            new(T, new Vector2(PageCx, y - bh / 2f), new Vector2(PageW, bh), "icon_skull", "bar_red",
                () => { float best = FarmClient.F("bestCrackRate"); return best > 0.01f ? FarmClient.F("crackRateLive") / best : 0f; },
                () => "", CrackTip, () => Math.Max(0f, FarmClient.F("crackRateLive")), v => v.ToString("0.00", CultureInfo.InvariantCulture))
            { Ink = () => FarmClient.F("crackRateLive") > 0.01f ? K.Green : K.Muted },
        };
        y -= bh + 0.06f;
        bars.Add(new KBar(T, new Vector2(PageCx, y - bh / 2f), new Vector2(PageW, bh), "icon_timer", "bar_gold", TurnFraction, TurnLabel, TurnTip,
            altTiles: "bar_orange", alt: DrainClock.Showing, altIcon: "icon_sand")
        { Ink = () => DrainClock.Showing() ? K.Rgb("#FFB067") : FarmClient.B("armed") ? K.Rgb("#FFE27A") : K.Yellow });
        y -= bh + 0.06f;
        bars.Add(new KBar(T, new Vector2(PageCx, y - bh / 2f), new Vector2(PageW, bh), "icon_level", "bar_green", LevelFraction,
            () => { int n = FarmClient.ToDrain(out bool unsure); return FarmClient.LobbyReading() && (n > 0 || unsure) ? $"  <color=#C7F464>+{n}{(unsure ? "+" : "")}</color>" : ""; },
            LevelTip, () => Math.Max(0, FarmClient.LevelNow()), v => v <= 0 ? "-" : Math.Round(v).ToString("0", CultureInfo.InvariantCulture),
            altTiles: "bar_lime", alt: FarmClient.LobbyReading)
        { Ink = () => FarmClient.LobbyReading() ? K.Rgb("#E8FFB0") : K.Bright });
        y -= bh + 0.06f;
        bars.Add(new KBar(T, new Vector2(PageCx, y - bh / 2f), new Vector2(PageW, bh), "icon_beans", "bar_bean", () => 0f, () => "",
            () => $"Beans. +{FarmClient.I("sessionBeans"):N0} this session · {FarmClient.F("beansPerMinute"):0.#} a minute · {FarmClient.F("beansPerRound"):0.#} a round.",
            () => Math.Max(0, FarmClient.I("beans", -1)), v => v <= 0 && FarmClient.I("beans", -1) < 0 ? "-" : Math.Round(v).ToString("N0", CultureInfo.InvariantCulture))
        { Ink = () => K.Rgb("#FF7A7A") });
        y -= bh + Gap;
        sc.Owner = null;
        foreach (var b in bars)
            sc.Add(b);

        y = LiveRoutine(sc, y);

        // Turn and lobby, side by side
        float half = (PageW - Gap) / 2f;
        float lx = PageX0 + half / 2f;
        float rx = PageX0 + half + Gap + half / 2f;
        const float ch = 1.08f;
        sc.Owner = null;
        sc.Owner = sc.Add(new KRect(T, new Vector2(lx, y - ch / 2f), new Vector2(half, ch), K.Card, K.CardEdge, 1001));
        sc.Add(new KText(T, new Vector2(lx - half / 2f + 0.15f, y - 0.16f), 1.0f, "TURN", bold: true, color: K.Muted));
        sc.Add(new KText(T, new Vector2(lx - half / 2f + 0.15f, y - 0.33f), 0.92f, "GLOBAL SETTING", bold: true, color: K.Teal));
        sc.Add(new KDial(T, new Vector2(lx, y - 0.66f), 0.3f, DialLit, DialLabel));
        sc.Add(new KButton(T, new Vector2(lx - 0.62f, y - 0.66f), new Vector2(0.28f, 0.28f), "-", () => StepTurn(-1), textSize: 1.5f) { Repeat = true });
        sc.Add(new KButton(T, new Vector2(lx + 0.62f, y - 0.66f), new Vector2(0.28f, 0.28f), "+", () => StepTurn(1), textSize: 1.5f) { Repeat = true });

        sc.Owner = null;
        sc.Owner = sc.Add(new KRect(T, new Vector2(rx, y - ch / 2f), new Vector2(half, ch), K.Card, K.CardEdge, 1001)
        { FillSource = () => LobbyPays() ? Color.Lerp(K.Card, K.Rgb("#7BA428"), 0.28f) : K.Card, EdgeSource = () => LobbyPays() ? K.A(K.Rgb("#A3D64B"), 0.6f) : K.CardEdge });
        sc.Add(new KText(T, new Vector2(rx - half / 2f + 0.15f, y - 0.16f), 1.0f, "LOBBY", bold: true, color: K.Muted));
        sc.Add(new KText(T, new Vector2(rx + half / 2f - 0.15f, y - 0.16f), 1.05f, "", () => LobbyPays() ? "GLITCHED!" : "", bold: true, align: TextAlignmentOptions.Right, color: K.Rgb("#E8FF8A")));
        sc.Add(new KText(T, new Vector2(rx - half / 2f + 0.15f, y - 0.5f), 2.0f, "", () => { string c = FarmClient.T("lobbyCode"); return c.Length > 0 ? c : "-"; }, bold: true, color: K.Bright));
        sc.Add(new KText(T, new Vector2(rx - half / 2f + 0.15f, y - 0.8f), 1.3f, "", () => { string r = FarmClient.T("region"); return r.Length > 0 ? r : "-"; }, bold: true, color: K.Text));
        sc.Add(new KText(T, new Vector2(rx + half / 2f - 0.15f, y - 0.92f), 1.0f, "", () => FarmClient.T("lobbyCode").Length == 0 ? "" : FarmClient.B("amHost") ? "host" : "guest",
            align: TextAlignmentOptions.Right, color: K.Muted));
        y -= ch + Gap;

        // Level goal and session numbers
        y = CardHead(sc, y, "GOAL AND SESSION");
        y = NumberRow(sc, y, "Level goal", () => FarmClient.S.XpGoal <= 0 ? "off" : FarmClient.S.XpGoal.ToString("N0"), () => FarmClient.S.XpGoal.ToString(),
            d => { var s = FarmClient.S; s.XpGoal = Math.Clamp(s.XpGoal + d * (s.XpGoal >= 1000 ? 100 : 10), 0, 100000); FarmClient.Save(); },
            v => { if (int.TryParse(v, out int n)) { FarmClient.S.XpGoal = Math.Clamp(n, 0, 100000); FarmClient.Save(); } }, "Fills the level bar; 0 shows the XP to the next level instead");
        y = SwitchRow(sc, y, "Stop at the goal", () => FarmClient.S.StopAtGoal, v => { FarmClient.S.StopAtGoal = v; FarmClient.Save(); });
        y = NoteRow(sc, y, () => $"<b>{FarmClient.I("sessionXp"):N0}</b> XP · <b>{FarmClient.F("xpPerMinute"):N0}</b> XP/min · <b>{FarmClient.I("sessionLevels")}</b> levels · <b>{FarmClient.I("sessionCracks"):N0}</b> cracks");
        y = NoteRow(sc, y, () => $"<color={K.MutedHex}>Drain:</color> {Short(FarmClient.T("drainStatus"), 70)}");
        y = NoteRow(sc, y, () => $"<color={K.MutedHex}>Bank:</color> {Short(FarmClient.T("bankVerdict"), 70)}");
        return CardEnd(sc, y);
    }

    private static string CrackTip() =>
        $"Cracks a second right now. Best {FarmClient.F("bestCrackRate"):0.00}/s · average {FarmClient.F("crackRate"):0.00}/s · {FarmClient.I("roundCracks"):N0} this round · {FarmClient.I("sessionCracks"):N0} this session · {FarmClient.F("xpPerCrack"):0.####} XP a crack.";

    // The turn bar: what runs out first (the farm turn, a shield or the round), or the drain when one is going
    private static (float Left, float Total, string What) RunsFor()
    {
        bool solo = FarmClient.B("soloFarming") && !FarmClient.B("autoKill");
        float kill = (FarmClient.B("autoKill") || FarmClient.B("soloFarming")) && FarmClient.F("killLeft", -1f) >= 0f ? FarmClient.F("killLeft") : -1f;
        float prot = FarmClient.B("autoProtect") && FarmClient.F("protectLeft", -1f) >= 0f ? FarmClient.F("protectLeft") : -1f;
        float round = FarmClient.F("roundLeft", -1f) >= 0f ? FarmClient.F("roundLeft") : -1f;
        float left = -1f, total = 0f;
        string what = "";
        if (kill >= 0f) { left = kill; total = FarmClient.F("killSeconds"); what = solo ? "turn" : "kill"; }
        if (prot >= 0f && (left < 0f || prot < left)) { left = prot; total = FarmClient.F("protectSeconds"); what = "protect"; }
        if (round >= 0f && !FarmClient.B("autoStart") && (left < 0f || round < left)) { left = round; total = FarmClient.F("roundSeconds"); what = "round"; }
        return (left, total, what);
    }

    private static float TurnFraction()
    {
        if (DrainClock.Showing())
            return DrainClock.Progress;
        if (!FarmClient.B("armed"))
            return 0f;
        var r = RunsFor();
        if (r.Left < 0f)
            return 1f;
        return r.Total > 0.5f ? Mathf.Clamp01(r.Left / r.Total) : 1f;
    }

    private static string TurnLabel()
    {
        if (DrainClock.Showing())
            return DrainClock.Eta;
        if (!FarmClient.B("armed"))
            return "0:00";
        var r = RunsFor();
        return r.Left < 0f ? "no limit" : MinSec(r.Left);
    }

    private static string TurnTip()
    {
        if (DrainClock.Showing())
            return DrainClock.Tip;
        var r = RunsFor();
        return !FarmClient.B("armed") ? "Actions are paused: nothing runs down." :
            r.Left < 0f ? "Nothing is counting down: the round is held open." : $"Time left on the {r.What} before it ends.";
    }

    private static float LevelFraction()
    {
        // While a glitch lobby drains, the bar fills with the levels gained out of the whole drain
        if (FarmClient.LobbyReading())
            return DrainClock.LevelProgress();
        int goal = FarmClient.S.XpGoal;
        if (goal > 0)
            return Mathf.Clamp01(FarmClient.ShownLevel() / (float)goal);
        int need = FarmClient.I("xpForNext");
        return need > 0 && !FarmClient.LobbyReading() ? Mathf.Clamp01(FarmClient.I("xp") / (float)need) : 0f;
    }

    private static string LevelTip()
    {
        if (FarmClient.LobbyReading())
        {
            int n = FarmClient.ToDrain(out bool unsure);
            return $"Pocket {FarmClient.I("pocket"):N0} XP, {n}{(unsure ? "+" : "")} {(n == 1 ? "level" : "levels")} still to come, one a round. This lobby has added {Math.Max(0, FarmClient.I("level") - 1)} so far.{(DrainClock.Eta.Length > 0 ? " Ends in about " + DrainClock.Eta + "." : "")}";
        }
        string goal = FarmClient.S.XpGoal > 0 ? $" Goal: level {FarmClient.S.XpGoal:N0}." : "";
        if (FarmClient.GlitchKnown())
            return $"Level {FarmClient.LevelNow():N0}.{goal}";
        return $"Level {FarmClient.I("level"):N0}: {FarmClient.I("xp"):N0} / {FarmClient.I("xpForNext"):N0} XP to the next. {FarmClient.F("xpPerMinute"):N0} XP a minute.{goal}";
    }

    private static bool LobbyPays() => FarmClient.T("lobbyCode").Length > 0 && (FarmClient.LobbyReading() || FarmClient.B("glitched"));

    // The dial shows the turn setting; the turn bar above shows the time running down
    private static float DialLit() => FarmClient.S.Turn <= 0 ? 0f : 1f;

    private static string DialLabel() => FarmClient.S.Turn <= 0 ? "none" : MinSec(FarmClient.S.Turn);

    private static void StepTurn(int d)
    {
        int t = FarmClient.S.Turn;
        FarmClient.SetTurn(Math.Max(0, t + d * (t > 300 || (t == 300 && d > 0) ? 60 : 15)));
    }

    // ---------- the running routine (LIVE) ----------

    private static float LiveRoutine(KScroll sc, float y)
    {
        var s = FarmClient.S;
        Routine? Shown() => (FarmClient.RoutineRunning ? FarmClient.FindRoutine(FarmClient.T("routineName")) : null)
            ?? FarmClient.FindRoutine(s.LastRoutine) ?? s.Routines.FirstOrDefault();
        var r = Shown();
        const float h = 1.55f;
        float top = y;
        sc.Owner = null;
        sc.Owner = sc.Add(new KRect(T, new Vector2(PageCx, y - h / 2f), new Vector2(PageW, h), K.Card, K.CardEdge, 1001)
        { FillSource = () => Stages.Broken(r) ? K.A(K.Broken, 0.18f) : K.Card, EdgeSource = () => Stages.Broken(r) ? K.Broken : K.CardEdge });
        if (r == null)
        {
            sc.Add(new KText(T, new Vector2(Row0, y - 0.25f), 1.5f, "No routine", bold: true, color: K.Bright));
            sc.Add(new KText(T, new Vector2(Row0, y - 0.55f), 1.1f, "Add one on RUN.", color: K.Muted));
            return y - h - Gap;
        }
        sc.Add(new KText(T, new Vector2(Row0, y - 0.22f), 1.5f, r.Name, bold: true, color: K.Bright));
        sc.Add(new KButton(T, new Vector2(RowRight - 0.4f, y - 0.22f), new Vector2(0.8f, 0.28f), "", () =>
        {
            if (Stages.Running(r))
                FarmBridge.StopFarm();
            else
                FarmClient.StartRoutine(r);
        }, KButton.Style.Normal, 1.15f, true)
        { LabelSource = () => Stages.Running(r) ? "Stop" : "Run" });

        // The coloured band: what the routine is doing now
        float by = y - 0.68f;
        sc.Add(new KRect(T, new Vector2(PageCx, by), new Vector2(PageW - 0.3f, 0.56f), K.Card, K.CardEdge, 1103)
        { FillSource = () => Color.Lerp(K.Card, Stages.Ink(r), 0.16f), EdgeSource = () => K.A(Stages.Ink(r), 0.45f) });
        sc.Add(new KRect(T, new Vector2(Row0 + 0.17f, by), new Vector2(0.1f, 0.1f), K.Muted, order: 1106, pill: true)
        { FillSource = () => K.A(Stages.Ink(r), Stages.Running(r) ? 0.65f + 0.35f * Mathf.Sin(Time.realtimeSinceStartup * 4f) : 1f) });
        sc.Add(new KText(T, new Vector2(Row0 + 0.33f, by + 0.08f), 1.55f, "", () => Stages.Headline(r), bold: true, order: 1150) { InkSource = () => Stages.Ink(r) });
        sc.Add(new KText(T, new Vector2(Row0 + 0.33f, by - 0.15f), 1.0f, "", () => Short(Stages.Hint(r), 90), color: K.Muted));

        // Phase chips
        float cx = Row0;
        foreach (int st in Stages.In(r))
        {
            string name = Stages.Names[st];
            float w = KStageChip.WidthFor(name);
            int stage = st;
            sc.Add(new KStageChip(T, new Vector2(cx + w / 2f, y - 1.14f), new Vector2(w, 0.22f), name, stage, () => Stages.Now(r), () => Stages.Broken(r), () => FarmBlocks.Edit(r)));
            cx += w + 0.07f;
        }
        sc.Add(new KText(T, new Vector2(Row0, y - 1.39f), 1.0f, "", () => Stages.Since(r), color: K.Muted));
        return top - h - Gap;
    }

    // ---------- RUN ----------

    private static float BuildRun(KScroll sc, float y)
    {
        var s = FarmClient.S;
        y = StoppedBanner(sc, y);
        y = CardHead(sc, y, "ROUTINES");
        CardRow(sc, y, 0.3f);
        sc.Add(new KText(T, new Vector2(Row0, y - 0.15f), 1.25f, "", () =>
            FarmClient.RoutineRunning ? $"<color={K.GreenHex}>•</color> <b>{FarmClient.T("routineName")}</b> is running, lap {FarmClient.I("routineLoops") + 1}" : "No routine running.",
            bold: true, color: K.Bright));
        y -= 0.3f;
        y = SwitchRow(sc, y, "Restart on freezes, crashes and login failures", () => s.RestartOnHang, v => { s.RestartOnHang = v; FarmClient.Save(); });

        foreach (var r in s.Routines)
            y = RoutineCard(sc, y, r);

        CardRow(sc, y, 0.42f);
        sc.Add(new KButton(T, new Vector2(PageCx, y - 0.21f), new Vector2(PageW - 0.3f, 0.3f), "+  Add routine", () =>
        {
            var r = new Routine { Name = UniqueName("Routine", n => FarmClient.FindRoutine(n) != null), AutoArm = true };
            s.Routines.Add(r);
            FarmClient.Save();
            FarmBlocks.Edit(r);
        }, KButton.Style.Normal, 1.15f));
        y -= 0.42f;
        y = CardEnd(sc, y);

        // Spoof: the level other players see
        y = CardHead(sc, y, "SPOOF", tag: "GLOBAL SETTING");
        CardRow(sc, y, 0.36f);
        sc.Add(new KText(T, new Vector2(Row0, y - 0.18f), 1.3f, "Level Spoof", bold: true, color: K.Bright));
        float r0 = RowRight - 0.6f;
        sc.Add(new KButton(T, new Vector2(r0 - 0.13f, y - 0.18f), new Vector2(0.24f, 0.24f), "+", () => SetSpoofLevel(s.SpoofLevel + 1), textSize: 1.4f) { Repeat = true });
        sc.Add(new KEdit(T, new Vector2(r0 - 0.26f - 0.33f, y - 0.18f), new Vector2(0.5f, 0.26f), () => s.SpoofLevel.ToString(), () => s.SpoofLevel.ToString(),
            v => { if (int.TryParse(v, out int n)) SetSpoofLevel(n); }, char.IsDigit, 3, textSize: 1.2f));
        sc.Add(new KButton(T, new Vector2(r0 - 0.26f - 0.66f - 0.13f, y - 0.18f), new Vector2(0.24f, 0.24f), "-", () => SetSpoofLevel(s.SpoofLevel - 1), textSize: 1.4f) { Repeat = true });
        sc.Add(new KSwitch(T, new Vector2(RowRight - 0.26f, y - 0.18f), () => s.SpoofOn, v => { s.SpoofOn = v; FarmClient.Save(); FarmClient.PushSpoof(); }));
        y -= 0.36f;
        y = SwitchRow(sc, y, "Automatic Spoof", () => s.SpoofAuto, v => { s.SpoofAuto = v; FarmClient.Save(); FarmClient.PushSpoof(); }, "Only while a routine connects");
        y = EngineSwitch(sc, y, "Client Side Glitch Lobby spoof", "playstation", "playstation", "Shown from the lobby you join next");
        y = CardEnd(sc, y);

        // Presets
        y = CardHead(sc, y, "PRESETS");
        float cw = (PageW - 0.3f - 0.1f) / 2f;
        for (int i = 0; i < s.Presets.Count; i += 2)
        {
            const float ph = 0.62f;
            CardRow(sc, y, ph + 0.08f);
            for (int k = 0; k < 2 && i + k < s.Presets.Count; k++)
                PresetCard(sc, s.Presets[i + k], PageX0 + 0.15f + cw / 2f + k * (cw + 0.1f), y - ph / 2f, cw, ph);
            y -= ph + 0.08f;
        }
        CardRow(sc, y, 0.42f);
        sc.Add(new KButton(T, new Vector2(PageCx, y - 0.21f), new Vector2(PageW - 0.3f, 0.3f), "+  Add New Preset", () =>
        {
            var basis = FarmClient.FindPreset(s.ActivePreset) ?? s.Presets.FirstOrDefault() ?? Preset.Off();
            var c = basis.Copy();
            c.Name = UniqueName("Preset", n => FarmClient.FindPreset(n) != null);
            s.Presets.Add(c);
            FarmClient.Save();
            EditPreset(c);
        }, KButton.Style.Normal, 1.15f));
        y -= 0.42f;
        return CardEnd(sc, y);
    }

    private static void SetSpoofLevel(int level)
    {
        FarmClient.S.SpoofLevel = Math.Clamp(level, 1, 100);
        FarmClient.Save();
        FarmClient.PushSpoof();
    }

    private static void PresetCard(KScroll sc, Preset p, float cx, float cy, float w, float h)
    {
        var s = FarmClient.S;
        bool Active() => s.ActivePreset == p.Name;
        KRect? area = null;
        sc.Add(new KRect(T, new Vector2(cx, cy), new Vector2(w, h), K.Panel, K.CardEdge, 1003)
        {
            FillSource = () => area != null && area.Hovered ? K.CardHover : K.Panel,
            EdgeSource = () => Active() ? K.Teal : K.CardEdge,
        });
        string icon = p.Name switch { "Solo Farm" => "icon_crew", "Drain" => "icon_skull", "OFF" => "icon_tools", _ => "icon_sliders" };
        sc.Add(new KImage(T, new Vector2(cx - w / 2f + 0.3f, cy), 0.36f, icon, p.Name == "Drain" ? new Color(0.75f, 0.78f, 0.82f) : (Color?)null, 1130));
        var name = sc.Add(new KText(T, new Vector2(cx - w / 2f + 0.56f, cy + (IsDefaultPreset(p.Name) ? 0.09f : 0f)), 1.35f, Short(p.Name, 14), bold: true, color: K.Bright));
        if (IsDefaultPreset(p.Name))
            Pill(sc, cx - w / 2f + 0.56f, cy - 0.15f, "Essential", K.Teal, 0.85f);
        sc.Add(new KText(T, new Vector2(cx + w / 2f - 0.62f, cy + 0.18f), 0.9f, "", () => Active() ? "active" : "", bold: true, align: TextAlignmentOptions.Right, color: K.Teal));
        sc.Add(new KButton(T, new Vector2(cx + w / 2f - 0.42f, cy - 0.05f), new Vector2(0.26f, 0.26f), "", () => EditPreset(p), KButton.Style.Ghost, 1.2f));
        sc.Add(new KImage(T, new Vector2(cx + w / 2f - 0.42f, cy - 0.05f), 0.17f, "icon_sliders", K.Muted, 1140));
        sc.Add(new KButton(T, new Vector2(cx + w / 2f - 0.15f, cy - 0.05f), new Vector2(0.22f, 0.26f), "x", () =>
        {
            if (s.Presets.Count <= 1 || IsDefaultPreset(p.Name))
            {
                Toast(IsDefaultPreset(p.Name) ? "The essential presets stay; make a copy to change them freely." : "The last preset stays.");
                return;
            }
            s.Presets.Remove(p);
            FarmClient.Save();
            _dirty = true;
        }, KButton.Style.Ghost, 1.2f));
        area = sc.Add(new KRect(T, new Vector2(cx, cy), new Vector2(w, h), Color.clear, null, 1002, () =>
        {
            FarmClient.ApplyPreset(p);
            Toast($"{p.Name} applied.");
        }));
        area.Fill = Color.clear;
        area.Hover = Color.clear;
    }

    private static bool IsDefaultPreset(string name) => name is "Solo Farm" or "Drain" or "OFF";

    private static float RoutineCard(KScroll sc, float y, Routine r)
    {
        const float h = 0.86f;
        CardRow(sc, y, h + 0.08f);
        float cy = y - h / 2f;
        float x0 = PageX0 + 0.15f;
        float w = PageW - 0.3f;
        KRect? area = null;
        sc.Add(new KRect(T, new Vector2(PageCx, cy), new Vector2(w, h), K.Panel, K.CardEdge, 1003)
        {
            EdgeSource = () => Stages.Running(r) ? K.Teal : Stages.Broken(r) ? K.Broken : K.CardEdge,
            FillSource = () => area != null && area.Hovered ? K.CardHover : K.Panel,
        });
        sc.Add(new KText(T, new Vector2(x0 + 0.14f, y - 0.19f), 1.0f, ">", bold: true, color: K.Muted));
        var title = sc.Add(new KText(T, new Vector2(x0 + 0.3f, y - 0.19f), 1.35f, Short(r.Name, 30), bold: true, color: K.Bright));
        if (DefaultRoutineNames.Contains(r.Name))
            Pill(sc, x0 + 0.42f + title.Width, y - 0.19f, "Essential", K.Teal, 0.85f);

        float chx = x0 + 0.3f;
        foreach (int st in Stages.In(r))
        {
            string name = Stages.Names[st];
            float cw = KStageChip.WidthFor(name, 1.0f);
            int stage = st;
            sc.Add(new KStageChip(T, new Vector2(chx + cw / 2f, y - 0.44f), new Vector2(cw, 0.2f), name, stage, () => Stages.Now(r), () => Stages.Broken(r), () => FarmBlocks.Edit(r), 1.0f, true));
            chx += cw + 0.06f;
        }

        sc.Add(new KText(T, new Vector2(x0 + 0.3f, y - 0.68f), 1.0f, "", () =>
            Stages.Running(r) ? Short(Stages.Headline(r), 60) : r.Steps.Count == 0 ? "Empty. Click to add blocks." : Stages.Broken(r) ? Short(Stages.Hint(r), 60) : "Not running. Press Run to start farming.")
        { InkSource = () => Stages.Running(r) ? Stages.Ink(r) : Stages.Broken(r) ? K.Broken : K.Muted });

        sc.Add(new KButton(T, new Vector2(x0 + w - 0.5f, cy), new Vector2(0.78f, 0.3f), "", () =>
        {
            if (Stages.Running(r))
            {
                FarmBridge.StopFarm();
            }
            else
            {
                FarmClient.StartRoutine(r);
                // Out of the way while it farms; the menu key brings it back
                if (FarmClient.RoutineRunning || FarmClient.LastMessage.EndsWith("started."))
                    Hide();
            }
        }, KButton.Style.Normal, 1.2f, true)
        { LabelSource = () => Stages.Running(r) ? "Stop" : "Run", Lit = () => Stages.Running(r) });

        // Clicking anywhere else on the card opens the block editor; added last so Run gets the click first
        area = sc.Add(new KRect(T, new Vector2(PageCx, cy), new Vector2(w, h), Color.clear, null, 1002, () => FarmBlocks.Edit(r)));
        area.Fill = Color.clear;
        area.Hover = Color.clear;
        return y - h - 0.08f;
    }

    private static Routine? _ownersFor;
    private static List<int> _owners = new();
    private static float _ownersAt;

    // The engine counts compiled lines (a preset becomes many); find the block that line came from
    internal static int CurrentBlock(Routine r)
    {
        if (_ownersFor != r || Time.unscaledTime > _ownersAt + 1f)
        {
            _owners = FarmClient.StepOwners(r);
            _ownersFor = r;
            _ownersAt = Time.unscaledTime;
        }
        int i = FarmClient.I("routineStep") - 1;
        return i >= 0 && i < _owners.Count ? _owners[i] : -1;
    }

    internal static List<(string Name, int From, int To)> Chips(Routine r)
    {
        var list = new List<(string, int, int)>();
        string Phase(RoutineStep st) => st.Kind switch
        {
            "leave" or "region" or "server" or "create" or "until" or "waitgl" or "altjoin" or "checkgl" => "Find lobby",
            "testround" or "faketest" => "Test",
            "drained" or "drainrounds" => "Drain",
            "repeat" => "Retry",
            "preset" => st.Text.IndexOf("drain", StringComparison.OrdinalIgnoreCase) >= 0 ? "Drain" : "Farm",
            "arm" or "begin" => "Farm",
            _ => "",
        };
        string current = "";
        for (int i = 0; i < r.Steps.Count; i++)
        {
            string p = Phase(r.Steps[i]);
            if (p.Length == 0)
            {
                if (list.Count > 0)
                    list[^1] = (list[^1].Item1, list[^1].Item2, i);
                continue;
            }
            if (p == current)
            {
                list[^1] = (list[^1].Item1, list[^1].Item2, i);
                continue;
            }
            current = p;
            list.Add((p, i, i));
        }
        return list;
    }

    // ---------- PRESET EDITOR ----------

    private static readonly string[] PresetTabs = { "ACTION", "ROUNDS", "DRAIN" };
    private static readonly string[] PresetGroups = { "Solo", "Rounds", "Drain" };

    private static float BuildPreset(KScroll sc, float y)
    {
        var s = FarmClient.S;
        var p = _editing;
        if (p == null || !s.Presets.Contains(p))
        {
            Go(Page.Run);
            return y;
        }

        y = CardHead(sc, y, "EDITING PRESET");
        CardRow(sc, y, 0.46f);
        sc.Add(new KEdit(T, new Vector2(Row0 + 1.2f, y - 0.22f), new Vector2(2.4f, 0.32f), () => p.Name, () => p.Name, v => RenamePreset(p, v), c => c != '|', 24, textSize: 1.35f));
        sc.Add(new KButton(T, new Vector2(RowRight - 0.4f, y - 0.22f), new Vector2(0.8f, 0.32f), "Done", () => Go(Page.Run), KButton.Style.Normal, 1.25f, true));
        sc.Add(new KButton(T, new Vector2(RowRight - 1.3f, y - 0.22f), new Vector2(0.9f, 0.32f), "Apply", () => { FarmClient.ApplyPreset(p); Toast($"{p.Name} applied."); }, KButton.Style.Accent, 1.25f, true));
        y -= 0.46f;
        CardRow(sc, y, 0.4f);
        float tw = (PageW - 0.3f - 0.12f) / PresetTabs.Length;
        for (int i = 0; i < PresetTabs.Length; i++)
        {
            int idx = i;
            sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + tw / 2f + i * (tw + 0.06f), y - 0.2f), new Vector2(tw, 0.3f), PresetTabs[i],
                () => { _presetTab = idx; _dirty = true; }, KButton.Style.Normal, 1.15f, true)
            { Lit = () => _presetTab == idx });
        }
        y -= 0.4f;
        y = NoteRow(sc, y, () => $"<color={K.MutedHex}>A lit <b>keep</b> leaves that setting as it is when this preset is applied.</color>", 1.0f, 0.28f);

        _presetTab = Math.Clamp(_presetTab, 0, PresetTabs.Length - 1);
        var fields = PresetField.All.Where(f => !f.Hidden && !Preset.IsGlobal(f.Command) && f.Group == PresetGroups[_presetTab]).ToList();
        foreach (var f in fields)
            y = FieldRow(sc, y, p, f);
        return CardEnd(sc, y);
    }

    private static float FieldRow(KScroll sc, float y, Preset p, PresetField f)
    {
        const float h = 0.4f;
        CardRow(sc, y, h);
        float cy = y - h / 2f;
        string cmd = f.Command;
        sc.Add(new KText(T, new Vector2(Row0, cy), 1.3f, f.Label, bold: true, color: K.Bright));

        sc.Add(new KButton(T, new Vector2(RowRight - 0.27f, cy), new Vector2(0.54f, 0.26f), "keep", () => { p.SetLeave(cmd, !p.Leaves(cmd)); FarmClient.Save(); },
            KButton.Style.Normal, 1.0f, true)
        { Lit = () => p.Leaves(cmd) });
        float x = RowRight - 0.66f;
        if (f.Kind == PresetKind.Toggle)
        {
            sc.Add(new KSwitch(T, new Vector2(x - 0.28f, cy), () => p.Get(cmd, f.Default) >= 0.5, v =>
            {
                p.Set(cmd, v ? 1.0 : 0.0);
                FarmClient.Save();
            }));
        }
        else if (f.Kind == PresetKind.Choice)
        {
            sc.Add(new KButton(T, new Vector2(x - 0.13f, cy), new Vector2(0.26f, 0.26f), ">", () => { p.Set(cmd, f.Nudge(p.Get(cmd, f.Default), 1)); FarmClient.Save(); }, textSize: 1.35f));
            sc.Add(new KRect(T, new Vector2(x - 0.26f - 0.5f, cy), new Vector2(0.84f, 0.28f), K.Button, K.CardEdge, 1110));
            sc.Add(new KText(T, new Vector2(x - 0.26f - 0.5f, cy), 1.2f, "", () => f.Show(p.Get(cmd, f.Default)), true, TextAlignmentOptions.Center, K.Bright, 1150));
            sc.Add(new KButton(T, new Vector2(x - 0.26f - 1.0f - 0.13f, cy), new Vector2(0.26f, 0.26f), "<", () => { p.Set(cmd, f.Nudge(p.Get(cmd, f.Default), -1)); FarmClient.Save(); }, textSize: 1.35f));
        }
        else
        {
            sc.Add(new KButton(T, new Vector2(x - 0.13f, cy), new Vector2(0.26f, 0.26f), "+", () => { p.Set(cmd, f.Nudge(p.Get(cmd, f.Default), 1)); FarmClient.Save(); }, textSize: 1.5f) { Repeat = true });
            sc.Add(new KEdit(T, new Vector2(x - 0.26f - 0.5f, cy), new Vector2(0.84f, 0.28f), () => f.Show(p.Get(cmd, f.Default)),
                () => f.Wire(p.Get(cmd, f.Default)), v =>
                {
                    if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double n))
                    {
                        p.Set(cmd, f.Clamp(n));
                        FarmClient.Save();
                    }
                }, c => char.IsDigit(c) || c == '.', 9, textSize: 1.2f));
            sc.Add(new KButton(T, new Vector2(x - 0.26f - 1.0f - 0.13f, cy), new Vector2(0.26f, 0.26f), "-", () => { p.Set(cmd, f.Nudge(p.Get(cmd, f.Default), -1)); FarmClient.Save(); }, textSize: 1.5f) { Repeat = true });
        }
        return y - h;
    }

    private static void RenamePreset(Preset p, string name)
    {
        name = (name ?? "").Replace("|", " ").Trim();
        if (name.Length == 0 || name == p.Name || FarmClient.FindPreset(name) != null)
            return;
        string old = p.Name;
        p.Name = name;
        foreach (var r in FarmClient.S.Routines)
        {
            foreach (var st in r.Steps)
            {
                if (st.Kind == "preset" && string.Equals(st.Text, old, StringComparison.OrdinalIgnoreCase))
                    st.Text = name;
            }
        }
        if (FarmClient.S.ActivePreset == old)
            FarmClient.S.ActivePreset = name;
        FarmClient.Save();
    }

    // ---------- ACTION ----------

    private static float BuildAction(KScroll sc, float y)
    {
        // Solo farm: the crack loop and how many cracks have landed
        y = CardHead(sc, y, "SOLO FARM");
        CardRow(sc, y, 0.5f);
        sc.Add(new KSwitch(T, new Vector2(Row0 + 0.28f, y - 0.25f), () => FarmClient.B("soloFarming"), v => FarmClient.Send("sololoop " + (v ? 1 : 0))));
        sc.Add(new KText(T, new Vector2(Row0 + 0.66f, y - 0.25f), 1.6f, "Crack Loop", bold: true, color: K.Bright));
        sc.Add(new KText(T, new Vector2(RowRight - 0.62f, y - 0.25f), 1.0f, "CRACKS", bold: true, align: TextAlignmentOptions.Right, color: K.Muted));
        sc.Add(new KText(T, new Vector2(RowRight, y - 0.24f), 2.1f, "", () => FarmClient.I("roundCracks").ToString("N0"), bold: true, align: TextAlignmentOptions.Right, color: K.Teal));
        y -= 0.5f;
        CardRow(sc, y, 0.42f);
        sc.Add(new KRect(T, new Vector2(PageCx, y - 0.2f), new Vector2(PageW - 0.3f, 0.32f), K.A(K.Window, 0.9f), K.CardEdge, 1105));
        sc.Add(new KText(T, new Vector2(Row0 + 0.1f, y - 0.2f), 1.0f, "", () => Short(FarmClient.T("soloStatus"), 86), color: K.Green, order: 1150));
        y -= 0.42f;
        y = CardEnd(sc, y);

        // The impostor (this client) in the round
        y = CardHead(sc, y, "IMPOSTOR");
        y = NoteRow(sc, y, () => FarmClient.T("lobbyCode").Length == 0 && !FarmClient.B("inRound") ? $"<color={K.MutedHex}>no lobby</color>" :
            !FarmClient.B("inRound") ? $"<color={K.MutedHex}>in the lobby, waiting for a round</color>" :
            $"<b>{FarmClient.T("role")}</b> · {(FarmClient.B("alive") ? $"<color={K.GreenHex}>alive</color>" : $"<color={K.RedHex}>dead</color>")} · {FarmClient.I("aliveNow")} alive · round {MinSec(FarmClient.F("roundElapsed"))}" +
            (FarmClient.T("farmTargetName").Length > 0 ? $" · target <b>{FarmClient.T("farmTargetName")}</b> {(FarmClient.B("farmTargetProtected") ? $"<color={K.GreenHex}>shielded</color>" : $"<color={K.MutedHex}>no shield</color>")}" : ""));
        CardRow(sc, y, 0.42f);
        float bw = (PageW - 0.3f - 0.25f) / 6f;
        (string, string)[] acts = { ("Angel", "soloangel"), ("Shield", "soloshield"), ("Force", "soloforce"), ("Kill", "solomurder"), ("Revive", "solorevive"), ("Look", "sololook") };
        for (int i = 0; i < acts.Length; i++)
        {
            string cmd = acts[i].Item2;
            sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + bw / 2f + i * (bw + 0.05f), y - 0.21f), new Vector2(bw, 0.3f), acts[i].Item1, () => FarmClient.Send(cmd), KButton.Style.Normal, 1.05f, true));
        }
        y -= 0.42f;
        y = CardEnd(sc, y);

        // Rate
        y = CardHead(sc, y, "RATE");
        y = NumberRow(sc, y, "Crack Interval", () => FarmClient.I("soloGapMs") + " ms", () => FarmClient.I("soloGapMs").ToString(),
            d => FarmClient.Send("sologap " + Math.Max(1, FarmClient.I("soloGapMs") + d)),
            v => { if (int.TryParse(v, out int n)) FarmClient.Send("sologap " + Math.Max(1, n)); });
        y = NumberRow(sc, y, "Packet Size", () => Math.Max(1, FarmClient.I("soloBurst")).ToString(), () => FarmClient.I("soloBurst").ToString(),
            d => { int b = Math.Max(1, FarmClient.I("soloBurst")); FarmClient.Send("soloburst " + Math.Max(1, d > 0 ? (b < 60 ? b + 1 : b + 10) : (b <= 60 ? b - 1 : b - 10))); },
            v => { if (int.TryParse(v, out int n)) FarmClient.Send("soloburst " + Math.Max(1, n)); },
            side: () => { int g = Math.Max(1, FarmClient.I("soloGapMs")); int b = Math.Max(1, FarmClient.I("soloBurst")); return $"{b * 1000f / (g + 3):N0}/s at {g + 3}ms"; });
        y = EngineSwitch(sc, y, "Pack the Packets", "soloPack", "solopack");
        y = EngineSwitch(sc, y, "Adaptive crack rate", "soloAdaptive", "soloadaptive", "Aims for a number of cracks a second");
        y = NumberRow(sc, y, "Target cracks a second", () => FarmClient.I("soloTarget").ToString("N0"), () => FarmClient.I("soloTarget").ToString(),
            d => FarmClient.Send("solotarget " + Math.Max(50, FarmClient.I("soloTarget") + d * 50)),
            v => { if (int.TryParse(v, out int n)) FarmClient.Send("solotarget " + Math.Max(50, n)); });
        y = CardEnd(sc, y);

        // Round switches
        y = CardHead(sc, y, "ROUND");
        y = EngineSwitch(sc, y, "Don't end round", "keepAlive", "keepalive");
        y = EngineSwitch(sc, y, "Force roles", "forceRoles", "forceroles");
        y = EngineSwitch(sc, y, "Auto-start", "autoStart", "autostart");
        y = EngineSwitch(sc, y, "Quick next", "autoNext", "autonext");
        y = EngineSwitch(sc, y, "Auto-kill", "autoKill", "autokill");
        y = EngineSwitch(sc, y, "Auto-protect", "autoProtect", "autoprotect");
        y = EngineSwitch(sc, y, "Kill guard", "killGuard", "killguard", "Never kills a player who is not shielded");
        CardRow(sc, y, 0.46f);
        float hw = (PageW - 0.3f - 0.1f) / 2f;
        sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + hw / 2f, y - 0.22f), new Vector2(hw, 0.34f), "END ROUND", () => FarmClient.Send("endround"), KButton.Style.Normal, 1.25f, true));
        sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + hw * 1.5f + 0.1f, y - 0.22f), new Vector2(hw, 0.34f), "DEAD SWITCH", FarmClient.DeadSwitch, KButton.Style.Danger, 1.25f, true));
        y -= 0.46f;
        y = CardEnd(sc, y);

        y = CardHead(sc, y, "LOBBY RULES");
        y = EngineSwitch(sc, y, "Disable vote kick", "disableVoteKick", "disablevotekick");
        return CardEnd(sc, y);
    }

    // ---------- KEYS ----------

    private static readonly (string Key, string Label)[] ManagementKeys =
    {
        ("Menu", "Show / hide this window"), ("DeadSwitch", "Dead switch"), ("Arm", "Actions active / paused"),
        ("KeepAlive", "Dont end Round on/off"), ("EndRound", "End Round once"), ("AutoStart", "Auto-start on/off"),
    };

    private static readonly (string Key, string Label)[] FarmKeys =
    {
        ("Routine", "Run / stop routine"), ("SoloLoop", "Crack Loop on/off"), ("AutoNext", "Quick Next on/off"),
        ("ForceRoles", "Force roles on/off"), ("VoteKick", "Vote kick block on/off"),
    };

    private static float BuildKeys(KScroll sc, float y)
    {
        float w = (PageW - Gap) / 2f;
        float lx = PageX0 + w / 2f;
        float rx = PageX0 + w + Gap + w / 2f;
        float a = KeyColumn(sc, y, "MANAGEMENT", ManagementKeys, lx, w);
        float b = KeyColumn(sc, y, "FARM", FarmKeys, rx, w);
        y = Mathf.Min(a, b);
        sc.Owner = null;
        sc.Add(new KText(T, new Vector2(PageX0 + 0.05f, y - 0.14f), 1.0f, "Click a key, then press the new one. Esc clears it. They work even when the game is not in front.", color: K.Muted));
        return y - 0.3f;
    }

    private static float KeyColumn(KScroll sc, float y, string title, (string Key, string Label)[] rows, float cx, float w)
    {
        y = CardHead(sc, y, title, cx, w);
        float x0 = cx - w / 2f + 0.15f;
        float r = cx + w / 2f - 0.15f;
        bool firstRow = true;
        foreach (var row in rows)
        {
            string key = row.Key;
            const float h = 0.36f;
            CardRow(sc, y, h, cx, w);
            sc.Add(new KText(T, new Vector2(x0, y - h / 2f), 1.15f, row.Label, bold: firstRow, color: firstRow ? K.Bright : K.Text));
            sc.Add(new KButton(T, new Vector2(r - 0.4f, y - h / 2f), new Vector2(0.8f, 0.26f), "", () => { _keyWaiting = _keyWaiting == key ? "" : key; },
                KButton.Style.Normal, 1.05f, true)
            {
                LabelSource = () => _keyWaiting == key ? "press a key" : KeyName(FarmClient.S.Keys.GetValueOrDefault(key)),
                Lit = () => _keyWaiting == key,
                Dim = () => FarmClient.S.Keys.GetValueOrDefault(key) <= 0 && _keyWaiting != key,
            });
            y -= h;
            firstRow = false;
        }
        return CardEnd(sc, y, cx, w);
    }

    private static void KeyCapture()
    {
        if (_keyWaiting.Length == 0)
            return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetKey(_keyWaiting, 0);
            return;
        }
        for (int vk = 8; vk < 255; vk++)
        {
            if (vk is 16 or 17 or 18 or 1 or 2 or 4)
                continue;
            if (Input.anyKeyDown && KeyDown(vk))
            {
                SetKey(_keyWaiting, vk);
                return;
            }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private static bool KeyDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    private static void SetKey(string name, int vk)
    {
        FarmClient.S.Keys[name] = vk;
        FarmClient.Save();
        _keyWaiting = "";
    }

    internal static string KeyName(int vk)
    {
        if (vk <= 0)
            return "none";
        if (vk >= 112 && vk <= 135)
            return "F" + (vk - 111);
        if (vk >= 65 && vk <= 90 || vk >= 48 && vk <= 57)
            return ((char)vk).ToString();
        if (vk >= 96 && vk <= 105)
            return "Num " + (vk - 96);
        return vk switch
        {
            45 => "Insert", 46 => "Delete", 36 => "Home", 35 => "End", 33 => "Page Up", 34 => "Page Down",
            19 => "Pause", 145 => "Scroll Lock", 192 => "`", _ => "key " + vk,
        };
    }

    // ---------- SETUP ----------

    private static float BuildSetup(KScroll sc, float y)
    {
        var s = FarmClient.S;
        y = CardHead(sc, y, "UNATTENDED");
        y = SwitchRow(sc, y, "Keep the PC awake", () => s.KeepAwake, v => { s.KeepAwake = v; FarmClient.Save(); }, "While the farm works, Windows does not sleep");
        y = SwitchRow(sc, y, "Resume after a restart", () => s.ResumeAfterRestart, v => { s.ResumeAfterRestart = v; FarmClient.Save(); });
        y = NumberRow(sc, y, "A freeze counts after", () => s.HangSeconds + "s", () => s.HangSeconds.ToString(),
            d => { s.HangSeconds = Math.Clamp(s.HangSeconds + d * 5, 20, 600); FarmClient.Save(); },
            v => { if (int.TryParse(v, out int n)) { s.HangSeconds = Math.Clamp(n, 20, 600); FarmClient.Save(); } });
        y = SwitchRow(sc, y, "Farm bar while farming", () => s.ShowHud, v => { s.ShowHud = v; FarmClient.Save(); });
        y = CardEnd(sc, y);

        y = CardHead(sc, y, "SOUND");
        y = EngineSwitch(sc, y, "Mute Join Audio", "muteJoin", "mutejoin");
        y = EngineSwitch(sc, y, "Mute Role Audio", "muteRole", "muterole");
        y = EngineSwitch(sc, y, "Mute Countdown Audio", "muteStart", "mutestart");
        y = EngineSwitch(sc, y, "Mute End Screen Audio", "muteEnd", "muteend");
        y = EngineSwitch(sc, y, "Mute Crack Audio", "soloQuiet", "soloquiet");
        y = EngineSwitch(sc, y, "Hide the Crack", "soloHide", "solohide");
        y = EngineSwitch(sc, y, "Mute All Game Audio", "muteAll", "muteall");
        y = CardEnd(sc, y);

        y = CardHead(sc, y, "LOBBY");
        y = EngineSwitch(sc, y, "No leave penalty", "noLeavePenalty", "noleavepenalty");
        y = EngineSwitch(sc, y, "Safe mode", "safeMode", "safemode", "Keeps the crack speed to limits that have run full rounds");
        y = NumberRow(sc, y, "Strangers who join", () => new[] { "allow", "kick", "ban" }[Math.Clamp(FarmClient.I("autoKickMode"), 0, 2)], () => FarmClient.I("autoKickMode").ToString(),
            d => FarmClient.Send("autokickmode " + ((FarmClient.I("autoKickMode") + (d > 0 ? 1 : 2)) % 3)),
            v => { if (int.TryParse(v, out int n)) FarmClient.Send("autokickmode " + Math.Clamp(n, 0, 2)); });
        y = CardEnd(sc, y);

        y = CardHead(sc, y, "GLITCHED SERVERS");
        CardRow(sc, y, 0.5f);
        sc.Add(new KText(T, new Vector2(Row0, y - 0.17f), 1.3f, "List address", bold: true, color: K.Bright));
        sc.Add(new KText(T, new Vector2(Row0, y - 0.37f), 1.02f, "Empty uses the public glitched-server list", color: K.Muted));
        sc.Add(new KEdit(T, new Vector2(RowRight - 1.1f, y - 0.25f), new Vector2(2.2f, 0.3f), () => s.GlitchUrl.Length == 0 ? "default" : Short(s.GlitchUrl, 28),
            () => s.GlitchUrl, v => { s.GlitchUrl = v.Trim(); FarmClient.Save(); }, c => c != ' ', 160, textSize: 1.1f));
        y -= 0.5f;
        return CardEnd(sc, y);
    }

    // ---------- VISUAL ----------

    private static float BuildVisual(KScroll sc, float y)
    {
        var s = FarmClient.S;
        y = CardHead(sc, y, "WINDOW SIZE");
        CardRow(sc, y, 0.36f);
        sc.Add(new KText(T, new Vector2(RowRight, y - 0.18f), 1.3f, "", () => Math.Clamp(s.MenuScale, 60, 140) + "%", bold: true, align: TextAlignmentOptions.Right, color: K.Bright));
        sc.Add(new KSlider(T, new Vector2(Row0 + (PageW - 1.1f) / 2f, y - 0.18f), PageW - 1.1f, 60f, 140f, () => s.MenuScale, v =>
        {
            s.MenuScale = Mathf.RoundToInt(v / 5f) * 5;
        }));
        y -= 0.36f;
        CardRow(sc, y, 0.4f);
        float hw = (PageW - 0.3f - 0.1f) / 2f;
        sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + hw / 2f, y - 0.2f), new Vector2(hw, 0.28f), "save size", () => { FarmClient.Save(); Toast($"Window size {s.MenuScale}% saved."); }, KButton.Style.Normal, 1.1f));
        sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + hw * 1.5f + 0.1f, y - 0.2f), new Vector2(hw, 0.28f), "reset to 100%", () => { s.MenuScale = 100; FarmClient.Save(); }, KButton.Style.Normal, 1.1f)
        { Lit = () => s.MenuScale == 100 });
        y -= 0.4f;
        y = SwitchRow(sc, y, "Glow", () => s.Glow, v => { s.Glow = v; FarmClient.Save(); Restyle(); }, "The ACTIONS switch glows while actions are active");
        y = SwitchRow(sc, y, "Animations", () => s.Animations, v => { s.Animations = v; FarmArt.Animate = v; FarmClient.Save(); }, "Bars slide and numbers count up and down");
        y = CardEnd(sc, y);

        y = CardHead(sc, y, "DESIGN");
        CardRow(sc, y, 0.4f);
        sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + hw / 2f, y - 0.2f), new Vector2(hw, 0.3f), "SMOOTH", () => { s.Blocky = false; FarmClient.Save(); Restyle(); }, KButton.Style.Normal, 1.1f, true)
        { Lit = () => !s.Blocky });
        sc.Add(new KButton(T, new Vector2(PageX0 + 0.15f + hw * 1.5f + 0.1f, y - 0.2f), new Vector2(hw, 0.3f), "BLOCKY", () => { s.Blocky = true; FarmClient.Save(); Restyle(); }, KButton.Style.Normal, 1.1f, true)
        { Lit = () => s.Blocky });
        y -= 0.4f;
        y = CardEnd(sc, y);

        y = CardHead(sc, y, "THEME");
        foreach (var theme in K.Themes)
        {
            string name = theme[0];
            const float h = 0.44f;
            CardRow(sc, y, h + 0.06f);
            float cy = y - h / 2f;
            float w = PageW - 0.3f;
            bool Picked() => s.Theme == name || (s.Theme.Length == 0 && name == "EBAU");
            sc.Add(new KRect(T, new Vector2(PageCx, cy), new Vector2(w, h), K.Rgb(theme[2]), K.Rgb(theme[3]), 1003, () =>
            {
                s.Theme = name;
                FarmClient.Save();
                Restyle();
            })
            { EdgeSource = () => Picked() ? K.Teal : K.Rgb(theme[3]), FillSource = () => Picked() ? Color.Lerp(K.Rgb(theme[2]), K.Rgb(theme[6]), 0.18f) : K.Rgb(theme[2]) });
            sc.Add(new KText(T, new Vector2(Row0 + 0.12f, cy), 1.25f, name, bold: true, color: K.Rgb(theme[4]), order: 1150));
            // A small picture of the theme: its panel with lines of text in its accent and its text colour
            float px = RowRight - 0.75f;
            sc.Add(new KRect(T, new Vector2(px, cy), new Vector2(0.8f, 0.32f), K.Rgb(theme[1]), K.Rgb(theme[3]), 1104));
            sc.Add(new KRect(T, new Vector2(px - 0.3f, cy), new Vector2(0.05f, 0.2f), K.Rgb(theme[6]), order: 1106, pill: true));
            sc.Add(new KRect(T, new Vector2(px + 0.03f, cy + 0.05f), new Vector2(0.42f, 0.045f), K.Rgb(theme[4]), order: 1106, pill: true));
            sc.Add(new KRect(T, new Vector2(px - 0.03f, cy - 0.05f), new Vector2(0.3f, 0.04f), K.Rgb(theme[6]), order: 1106, pill: true));
            for (int i = 0; i < 3; i++)
                sc.Add(new KRect(T, new Vector2(RowRight - 0.2f, cy + 0.1f - i * 0.1f), new Vector2(0.065f, 0.065f), K.Rgb(theme[8 + i]), order: 1106, pill: true));
            y -= h + 0.06f;
        }
        return CardEnd(sc, y);
    }

    // ---------- helpers ----------

    private static string KeyHint()
    {
        var k = FarmClient.S.Keys;
        return $"{KeyName(k.GetValueOrDefault("Menu"))} show / hide · {KeyName(k.GetValueOrDefault("Arm"))} actions · {KeyName(k.GetValueOrDefault("Routine"))} routine · {KeyName(k.GetValueOrDefault("DeadSwitch"))} dead switch";
    }

    internal static string Clock(float seconds)
    {
        int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return s < 60 ? s + "s" : s < 3600 ? $"{s / 60}m {s % 60:00}s" : $"{s / 3600}h {s / 60 % 60:00}m";
    }

    /// <summary>A countdown the way a clock shows it: 1:05.</summary>
    internal static string MinSec(float seconds)
    {
        int s = Mathf.Max(0, (int)seconds);
        return s / 60 + ":" + (s % 60).ToString("00");
    }

    internal static string Short(string text, int max)
    {
        if (text == null)
            return "";
        return text.Length <= max ? text : text.Substring(0, max - 1) + "…";
    }

    internal static string UniqueName(string name, Func<string, bool> taken)
    {
        if (!taken(name))
            return name;
        for (int i = 2; ; i++)
        {
            if (!taken($"{name} {i}"))
                return $"{name} {i}";
        }
    }

    private static void Clamp()
    {
        float scale = Scale;
        float maxX = Mathf.Max(0f, FarmUi.HalfWidth - W * scale / 2f);
        float maxY = Mathf.Max(0f, FarmUi.HalfHeight - H * scale / 2f);
        _position = new Vector2(Mathf.Clamp(_position.x, -maxX, maxX), Mathf.Clamp(_position.y, -maxY, maxY));
    }

    internal static void Block()
    {
        try
        {
            if (!PassiveButtonManager.InstanceExists)
                return;
            var manager = PassiveButtonManager.Instance;
            if (manager != null && manager.enabled)
            {
                manager.enabled = false;
                _blocking = true;
            }
        }
        catch
        {
            // No button manager in this scene
        }
    }

    internal static void Release()
    {
        if (!_blocking)
            return;
        _blocking = false;
        try
        {
            if (!PassiveButtonManager.InstanceExists)
                return;
            var manager = PassiveButtonManager.Instance;
            if (manager != null)
                manager.enabled = true;
        }
        catch
        {
            // Gone with its scene
        }
    }

    /// <summary>One-line description of a step, for the farm bar.</summary>
    internal static string Describe(RoutineStep st) => FarmBlocks.Words(st);
}
