using BetterAmongUs.Farm.Client;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// The routine editor: Scratch-style blocks in the game's colours. Categories on the left, their blocks next to
/// them (click one to add it), and the routine on the right as a stack under "when Run is pressed", wrapped in
/// "repeat forever" when it loops. Values in a block are typed into or clicked to change; a block is dragged
/// to move it, or dropped on the palette to delete it.
/// </summary>
internal static class FarmBlocks
{
    private static float W => Mathf.Min(12.4f, FarmUi.HalfWidth * 2f - 0.3f);
    private const float H = 6.95f;
    private const float TopH = 0.62f;
    private const float BlockH = 0.44f;
    private const float Gap = 0.015f;

    private static readonly string[] Groups = { "Control", "Lobby", "Basic", "Settings", "Audio" };

    private static Routine? _routine;
    private static bool _built;
    private static GameObject? _window;
    private static readonly List<FarmWidget> _chrome = new();
    private static KScroll? _palette;
    private static KScroll? _canvas;
    private static string _group = "Control";
    private static bool _dirty = true;
    private static readonly List<(float Top, float Bottom, int Start, int Count, bool Side)> _slots = new();
    private static int _dragStart = -1;
    private static int _dragCount;
    private static bool _dragSide;
    private static bool _dragging;
    private static Vector2 _dragFrom;
    private static GameObject? _ghost;
    private static KText? _ghostText;
    private static GameObject? _marker;

    internal static bool Open => _routine != null;

    internal static void Edit(Routine r)
    {
        _routine = r;
        _dirty = true;
        FarmBridge.EnsureRunner();
    }

    internal static void Close()
    {
        KEdit.Unfocus();
        _routine = null;
        EndDrag();
        if (_window != null)
            _window.SetActive(false);
        FarmClient.Save();
        FarmMenu.Refresh();
        FarmMenu.Release();
    }

    private static float Left => -W / 2f;
    private static float Top => H / 2f;
    private static float CatX => Left + 0.15f;
    private const float CatW = 1.15f;
    private static float PalX => CatX + CatW + 0.12f;
    private const float PalW = 4.0f;
    private static float CanX => PalX + PalW + 0.12f;
    private static float CanW => W / 2f - 0.15f - CanX;
    private static float BodyTop => Top - TopH - 0.12f;
    private static float BodyBottom => -H / 2f + 0.15f;

    internal static void Update()
    {
        if (_routine == null)
            return;
        if (!FarmUi.Ensure() || FarmUi.Root == null)
            return;
        if (!_built)
            Build();
        if (!_window!.activeSelf)
            _window.SetActive(true);
        if (_dirty)
            Rebuild();

        var mouse = FarmUi.Mouse;
        var input = new FarmInput { Mouse = mouse, Down = Input.GetMouseButtonDown(0), Held = Input.GetMouseButton(0), Up = Input.GetMouseButtonUp(0) };
        foreach (var w in _chrome)
            w.Update(input);
        _palette!.Update(input);
        _canvas!.Update(input);
        Drag(input);
        FarmMenu.Block();
    }

    // ---------- frame ----------

    private static void Build()
    {
        _built = true;
        _window = FarmUi.Group(FarmUi.Root!.transform, "RoutineEditor");
        var t = _window.transform;
        _chrome.Add(new KRect(t, Vector2.zero, new Vector2(W, H), Color.white, Ink("#CCCCCC"), 990));
        _chrome.Add(new KRect(t, new Vector2(0f, Top - TopH / 2f), new Vector2(W, TopH), Ink("#855CD6"), order: 992));
        _chrome.Add(new KRect(t, new Vector2(0f, Top - TopH + 0.06f), new Vector2(W, 0.12f), Ink("#855CD6"), order: 992, sprite: FarmUi.Square));
        float hy = Top - TopH / 2f;
        _chrome.Add(new KEdit(t, new Vector2(Left + 2.0f, hy), new Vector2(3.6f, 0.4f), () => _routine != null ? _routine.Name : "", () => _routine != null ? _routine.Name : "",
            v => Rename(v), c => c != '|', 32, textSize: 1.55f, ink: Color.white)
        { FillTint = new Color(1f, 1f, 1f, 0.2f), EdgeTint = new Color(1f, 1f, 1f, 0.35f) });

        float bx = W / 2f - 0.15f;
        void Btn(string label, float width, Action a, KButton.Style style)
        {
            _chrome.Add(new KButton(t, new Vector2(bx - width / 2f, hy), new Vector2(width, 0.42f), label, a, style, 1.45f, true)
            { Tint = style == KButton.Style.Danger ? Ink("#E64D6B") : Ink("#6B46C1") });
            bx -= width + 0.1f;
        }
        Btn("Done", 1.0f, Close, KButton.Style.Accent);
        Btn("Delete", 1.1f, () =>
        {
            var s = FarmClient.S;
            if (_routine == null || s.Routines.Count <= 1)
                return;
            s.Routines.Remove(_routine);
            Close();
        }, KButton.Style.Danger);
        Btn("+ Duplicate", 1.5f, () =>
        {
            if (_routine == null)
                return;
            var c = new Routine
            {
                Name = FarmMenu.UniqueName(_routine.Name + " copy", n => FarmClient.FindRoutine(n) != null),
                AutoArm = _routine.AutoArm,
                Steps = _routine.Steps.Select(Copy).ToList(),
                Sides = _routine.Sides.Select(sd => new SideStack { Start = sd.Start, Key = sd.Key, Steps = sd.Steps.Select(Copy).ToList() }).ToList(),
            };
            FarmClient.S.Routines.Add(c);
            FarmClient.Save();
            Edit(c);
        }, KButton.Style.Normal);
        Btn("Reset", 1.0f, () =>
        {
            if (_routine == null)
                return;
            var d = FarmClient.DefaultRoutines().FirstOrDefault(x => x.Name == _routine.Name);
            if (d == null)
            {
                FarmMenu.Toast("Only the ready-made routines can be reset.");
                return;
            }
            _routine.Steps = d.Steps;
            _routine.Sides = d.Sides;
            _routine.AutoArm = d.AutoArm;
            Changed();
        }, KButton.Style.Normal);

        // Categories
        float cy = BodyTop - 0.1f;
        _chrome.Add(new KRect(t, new Vector2(CatX + CatW / 2f, (BodyTop + BodyBottom) / 2f), new Vector2(CatW, BodyTop - BodyBottom), Color.white, order: 994, sprite: FarmUi.Square));
        _chrome.Add(new KRect(t, new Vector2(CatX + CatW + 0.005f, (BodyTop + BodyBottom) / 2f), new Vector2(0.012f, BodyTop - BodyBottom), Ink("#E0E0E0"), order: 995, sprite: FarmUi.Square));
        foreach (string g in Groups)
        {
            string group = g;
            _chrome.Add(new KRect(t, new Vector2(CatX + CatW / 2f, cy - 0.42f), new Vector2(CatW - 0.02f, 0.8f), Color.white, order: 996, click: () => { _group = group; _dirty = true; }, sprite: FarmUi.Square)
            { FillSource = () => _group == group ? Ink("#E9EEF2") : Color.white });
            _chrome.Add(new KRect(t, new Vector2(CatX + CatW / 2f, cy - 0.3f), new Vector2(0.34f, 0.34f), K.Block(g), K.BlockEdge(g), 1003, pill: true));
            _chrome.Add(new KText(t, new Vector2(CatX + CatW / 2f, cy - 0.62f), 1.2f, g, bold: true, align: TextAlignmentOptions.Center, order: 1160)
            { InkSource = () => _group == group ? Ink("#4C97FF") : Ink("#575E75") });
            cy -= 0.84f;
        }

        _chrome.Add(new KRect(t, new Vector2(PalX + PalW / 2f, (BodyTop + BodyBottom) / 2f), new Vector2(PalW, BodyTop - BodyBottom), Ink("#F9F9F9"), order: 994, sprite: FarmUi.Square));
        _chrome.Add(new KRect(t, new Vector2(PalX + PalW + 0.005f, (BodyTop + BodyBottom) / 2f), new Vector2(0.012f, BodyTop - BodyBottom), Ink("#E0E0E0"), order: 995, sprite: FarmUi.Square));
        _chrome.Add(new KRect(t, new Vector2(CanX + CanW / 2f, (BodyTop + BodyBottom) / 2f), new Vector2(CanW, BodyTop - BodyBottom), Color.white, order: 994, sprite: FarmUi.Square));
        Dots(t, new Vector2(CanX + CanW / 2f, (BodyTop + BodyBottom) / 2f), new Vector2(CanW, BodyTop - BodyBottom));
        _palette = new KScroll(t, new Vector2(PalX + PalW / 2f, (BodyTop + BodyBottom) / 2f), new Vector2(PalW, BodyTop - BodyBottom - 0.1f));
        _canvas = new KScroll(t, new Vector2(CanX + CanW / 2f, (BodyTop + BodyBottom) / 2f), new Vector2(CanW, BodyTop - BodyBottom - 0.1f));

        _ghost = FarmUi.Group(t, "Ghost");
        var gr = FarmUi.Box(_ghost.transform, "Fill", 1300, new Color(1f, 1f, 1f, 0.85f));
        FarmUi.SetSize(gr, new Vector2(3.2f, 0.4f));
        _ghostText = new KText(_ghost.transform, new Vector2(-1.5f, 0f), 1.4f, "", color: new Color(0.1f, 0.1f, 0.12f), order: 1301);
        _ghost.SetActive(false);
        _marker = FarmUi.Group(t, "DropMarker");
        var mr = FarmUi.Box(_marker.transform, "Line", 1290, Ink("#4C97FF"));
        FarmUi.SetSize(mr, new Vector2(3.4f, 0.06f));
        _marker.SetActive(false);
        _window.SetActive(false);
    }

    private static RoutineStep Copy(RoutineStep st) => new() { Kind = st.Kind, Text = st.Text, Number = st.Number, Number2 = st.Number2, Flag = st.Flag };

    private static void Rename(string name)
    {
        if (_routine == null)
            return;
        name = (name ?? "").Replace("|", " ").Trim();
        if (name.Length == 0 || name == _routine.Name || FarmClient.FindRoutine(name) != null)
            return;
        if (FarmClient.S.LastRoutine == _routine.Name)
            FarmClient.S.LastRoutine = name;
        _routine.Name = name;
        FarmClient.Save();
    }

    private static void Changed()
    {
        FarmClient.Save();
        _dirty = true;
    }

    private static void Rebuild()
    {
        _dirty = false;
        KEdit.Unfocus(false);
        BuildPalette();
        BuildCanvas();
    }

    // ---------- palette ----------

    private sealed class Template
    {
        internal string Group = "";
        internal string Words = "";
        internal Func<RoutineStep[]> Make = () => Array.Empty<RoutineStep>();
        internal bool Side;
    }

    private static RoutineStep S(string kind, string text = "", int n = 0, int n2 = 0, bool flag = false) =>
        new() { Kind = kind, Text = text, Number = n, Number2 = n2, Flag = flag };

    private static readonly Template[] Templates =
    {
        new() { Group = "Control", Words = "repeat forever", Make = () => new[] { S("repeat") } },
        new() { Group = "Control", Words = "repeat until  code is glitched  max 20", Make = () => new[] { S("until", "", 300, 20, true) } },
        new() { Group = "Control", Words = "wait 3 seconds", Make = () => new[] { S("wait", "", 3) } },
        new() { Group = "Control", Words = "wait  farm turn  + 8 s", Make = () => new[] { S("wait", "", 8, 0, true) } },
        new() { Group = "Control", Words = "wait until  # glitch lobbies > 0  max 0", Make = () => new[] { S("waitgl") } },
        new() { Group = "Control", Words = "use fast drain 80 times", Make = () => new[] { S("drainrounds", "", 80) } },
        new() { Group = "Control", Words = "wait until  not draining  max 10", Make = () => new[] { S("drained", "", 10) } },
        new() { Group = "Control", Words = "stop if the code is not glitched", Make = () => new[] { S("checkgl") } },
        new() { Group = "Lobby", Words = "leave the lobby", Make = () => new[] { S("leave") } },
        new() { Group = "Lobby", Words = "make lobby on Europe for 15 players", Make = () => new[] { S("region", "Europe"), S("create", "", 15) } },
        new() { Group = "Lobby", Words = "make lobby on a glitched server", Make = () => new[] { S("server", "auto"), S("create", "", 15) } },
        new() { Group = "Lobby", Words = "make lobby with IP and Port", Make = () => new[] { S("server", "", 22023), S("create", "", 15) } },
        new() { Group = "Lobby", Words = "start game 1 seconds countdown", Make = () => new[] { S("set", "startcountdown 1"), S("begin") } },
        new() { Group = "Lobby", Words = "end game", Make = () => new[] { S("set", "endround") } },
        new() { Group = "Lobby", Words = "skip the end screen", Make = () => new[] { S("nextonce") } },
        new() { Group = "Lobby", Words = "test round, max 10 tries", Make = () => new[] { S("testround", "", 0, 10) } },
        new() { Group = "Lobby", Words = "join another glitched lobby", Make = () => new[] { S("altjoin") } },
        new() { Group = "Lobby", Words = "fake glitch lobby test", Make = () => new[] { S("faketest") } },
        new() { Group = "Lobby", Words = "choose map Skeld", Make = () => new[] { S("set", "map 0") } },
        new() { Group = "Basic", Words = "use preset Solo Farm", Make = () => new[] { S("preset", FarmClient.S.Presets.Count > 0 ? FarmClient.S.Presets[0].Name : "Solo Farm") } },
        new() { Group = "Basic", Words = "actions active", Make = () => new[] { S("arm") } },
        new() { Group = "Basic", Words = "actions paused", Make = () => new[] { S("set", "arm 0") } },
        new() { Group = "Basic", Words = "reset the counters", Make = () => new[] { S("set", "resetsession") } },
        new() { Group = "Settings", Words = "turn  setting  on", Make = () => new[] { S("set", "sololoop 1") }, Side = true },
        new() { Group = "Settings", Words = "set  setting  to 40", Make = () => new[] { S("set", "soloburst 40") }, Side = true },
        new() { Group = "Settings", Words = "choose  setting  value", Make = () => new[] { S("set", "drainspeed 3") }, Side = true },
        new() { Group = "Settings", Words = "turn Client Side Glitch Lobby spoof on", Make = () => new[] { S("set", "playstation 1") }, Side = true },
        new() { Group = "Settings", Words = "keep the round going on", Make = () => new[] { S("set", "keepalive 1") }, Side = true },
        new() { Group = "Settings", Words = "make me impostor on", Make = () => new[] { S("set", "forceroles 1") }, Side = true },
        new() { Group = "Settings", Words = "start rounds by themselves on", Make = () => new[] { S("set", "autostart 1") }, Side = true },
        new() { Group = "Settings", Words = "skip end screens by themselves on", Make = () => new[] { S("set", "autonext 1") }, Side = true },
        new() { Group = "Audio", Words = "mute crack on", Make = () => new[] { S("set", "soloquiet 1") }, Side = true },
        new() { Group = "Audio", Words = "hide and mute crack on", Make = () => new[] { S("set", "crackoff 1") }, Side = true },
        new() { Group = "Audio", Words = "mute join sound on", Make = () => new[] { S("set", "mutejoin 1") }, Side = true },
        new() { Group = "Audio", Words = "mute role sounds on", Make = () => new[] { S("set", "muterole 1") }, Side = true },
        new() { Group = "Audio", Words = "mute countdown sound on", Make = () => new[] { S("set", "mutestart 1") }, Side = true },
        new() { Group = "Audio", Words = "mute end screen sound on", Make = () => new[] { S("set", "muteend 1") }, Side = true },
        new() { Group = "Audio", Words = "mute all game sound on", Make = () => new[] { S("set", "muteall 1") }, Side = true },
    };

    private static void BuildPalette()
    {
        var sc = _palette!;
        sc.Clear();
        var t = sc.Content.transform;
        float y = BodyTop - 0.12f;
        sc.Add(new KText(t, new Vector2(PalX + 0.2f, y - 0.16f), 1.85f, _group, bold: true, color: Ink("#575E75")));
        y -= 0.5f;
        foreach (var tp in Templates.Where(x => x.Group == _group))
        {
            var template = tp;
            var probe = sc.Add(new KText(t, new Vector2(PalX + 0.32f, y - BlockH / 2f), 1.4f, tp.Words, bold: true, color: Color.white, order: 1112));
            float w = Mathf.Min(PalW - 0.3f, probe.Width * 1.06f + 0.4f);
            sc.Add(new KRect(t, new Vector2(PalX + 0.15f + w / 2f, y - BlockH / 2f), new Vector2(w, BlockH), K.Block(tp.Group), K.BlockEdge(tp.Group), 1100, () => Add(template)));
            Tab(sc, t, PalX + 0.15f, y - BlockH, tp.Group);
            y -= BlockH + 0.14f;
        }
        sc.Add(new KText(t, new Vector2(PalX + 0.2f, y - 0.2f), 1.15f, "Click a block to add it. Drag a block here to delete it.", color: Ink("#575E75")));
        y -= 0.4f;
        sc.ContentHeight = BodyTop - y;
        sc.Offset = 0f;
    }

    private static void Add(Template tp)
    {
        if (_routine == null)
            return;
        var steps = tp.Make();
        int at = _routine.Steps.Count;
        if (tp.Words == "repeat forever")
        {
            if (_routine.Steps.Count > 0 && _routine.Steps[^1].Kind == "repeat")
                return;
            _routine.Steps.Add(steps[0]);
            Changed();
            return;
        }
        if (at > 0 && _routine.Steps[^1].Kind == "repeat")
            at--;
        _routine.Steps.InsertRange(at, steps);
        Changed();
    }

    private static Color Darker(Color c) => new(c.r * 0.72f, c.g * 0.72f, c.b * 0.72f, 1f);

    private static Color Ink(string hex) => K.Rgb(hex);

    /// <summary>The little tab under a stack block, like a puzzle piece.</summary>
    private static void Tab(KScroll sc, Transform t, float x, float bottom, string group)
    {
        sc.Add(new KRect(t, new Vector2(x + 0.42f, bottom - 0.02f), new Vector2(0.32f, 0.08f), K.Block(group), K.BlockEdge(group), 1101));
    }

    private static Sprite? _dot;

    /// <summary>The dotted background of the canvas.</summary>
    private static void Dots(Transform t, Vector2 center, Vector2 size)
    {
        if (_dot == null)
        {
            const int n = 24;
            var tex = new Texture2D(n, n, TextureFormat.ARGB32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
            var dot = Ink("#D9D9D9");
            for (int py = 0; py < n; py++)
            {
                for (int px = 0; px < n; px++)
                {
                    float d = Mathf.Sqrt((px - 2f) * (px - 2f) + (py - 2f) * (py - 2f));
                    tex.SetPixel(px, py, d < 1.3f ? dot : d < 2f ? new Color(dot.r, dot.g, dot.b, 2f - d) : new Color(1f, 1f, 1f, 0f));
                }
            }
            tex.Apply();
            _dot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 0.24f, 0, SpriteMeshType.FullRect);
            _dot.hideFlags |= HideFlags.HideAndDontSave;
        }
        var r = FarmUi.Box(t, "Dots", 995, Color.white, _dot);
        r.drawMode = SpriteDrawMode.Tiled;
        r.size = size - new Vector2(0.04f, 0.04f);
        r.transform.localPosition = new Vector3(center.x, center.y, 0f);
    }

    // ---------- the stack ----------

    private static Transform CT => _canvas!.Content.transform;
    private static float _maxRight;
    private static float _sideX;
    private static float _sideTop;
    private static bool _sideBelow;

    private static void BuildCanvas()
    {
        var sc = _canvas!;
        sc.Clear();
        _slots.Clear();
        if (_routine == null)
            return;
        var r = _routine;
        _maxRight = 0f;
        float x0 = CanX + 0.3f;
        float y = BodyTop - 0.15f;

        // Hat
        Hat(sc, x0, y, "when  Run is pressed");
        y -= 0.62f;

        bool loops = r.Steps.Count > 0 && r.Steps[^1].Kind == "repeat";
        int end = loops ? r.Steps.Count - 1 : r.Steps.Count;
        float bx = x0;
        float loopTop = y;
        if (loops)
        {
            var head = BlockAt(sc, x0, y, "Control", new List<Seg> { Word("repeat forever") }, () => { r.Steps.RemoveAt(r.Steps.Count - 1); Changed(); }, r.Steps.Count - 1, 1, false);
            y -= BlockH + Gap;
            bx = x0 + 0.3f;
        }

        _slots.Add((y + Gap, y + Gap, 0, 0, false));
        int i = 0;
        while (i < end)
        {
            int start = i;
            var segs = Parse(r.Steps, ref i, end, out string group);
            int count = i - start;
            int s0 = start, c0 = count;
            BlockAt(sc, bx, y, group, segs, () => { r.Steps.RemoveRange(s0, c0); Changed(); }, s0, c0, false);
            _slots.Add((y, y - BlockH, s0, c0, false));
            y -= BlockH + Gap;
        }

        if (loops)
        {
            float barTop = loopTop - BlockH;
            float barH = Mathf.Max(0.2f, barTop - y);
            sc.Add(new KRect(CT, new Vector2(x0 + 0.15f, barTop - barH / 2f), new Vector2(0.3f, barH + 0.04f), K.Block("Control"), K.BlockEdge("Control"), 1099, sprite: FarmUi.Square));
            sc.Add(new KRect(CT, new Vector2(x0 + 0.9f, y - 0.14f), new Vector2(1.8f, 0.28f), K.Block("Control"), K.BlockEdge("Control"), 1099));
            y -= 0.4f;
        }
        if (end == 0)
        {
            sc.Add(new KText(CT, new Vector2(bx + 0.1f, y - 0.2f), 1.35f, "Click blocks on the left to build the routine.", color: Ink("#575E75")));
            y -= 0.5f;
        }

        // Things done once when Run is pressed (sounds and settings)
        var side = r.Sides.FirstOrDefault(sd => (sd.Start ?? "") == "");
        float sideX = Mathf.Max(CanX + CanW * 0.55f, _maxRight + 0.4f);
        float sy = BodyTop - 0.15f;
        _sideBelow = sideX + 3.4f > CanX + CanW;
        if (_sideBelow)
        {
            sideX = x0;
            sy = y - 0.3f;
        }
        _sideX = sideX;
        _sideTop = sy;
        Hat(sc, sideX, sy, "when  Run is pressed  (at once)");
        sy -= 0.62f;
        if (side != null)
        {
            for (int k = 0; k < side.Steps.Count; k++)
            {
                int idx = k;
                int j = k;
                var segs = Parse(side.Steps, ref j, side.Steps.Count, out string group);
                BlockAt(sc, sideX, sy, group, segs, () => { side.Steps.RemoveAt(idx); Changed(); }, idx, 1, true);
                _slots.Add((sy, sy - BlockH, idx, 1, true));
                sy -= BlockH + Gap;
            }
        }
        sc.Add(new KText(CT, new Vector2(sideX + 0.05f, sy - 0.2f), 1.1f, "Drag settings and sound blocks here to set them once at the start.", color: Ink("#575E75")));

        sc.ContentHeight = BodyTop - Mathf.Min(y, sy) + 0.3f;
    }

    private static void Hat(KScroll sc, float x, float y, string words)
    {
        var text = sc.Add(new KText(CT, new Vector2(x + 0.2f, y - 0.3f), 1.45f, words, bold: true, order: 1112, color: Color.white));
        float w = text.Width + 0.45f;
        // A hat block: a rounded cap over a flat body
        sc.Add(new KRect(CT, new Vector2(x + 0.55f, y - 0.1f), new Vector2(1.1f, 0.22f), K.Block("Start"), K.BlockEdge("Start"), 1099, pill: true));
        sc.Add(new KRect(CT, new Vector2(x + w / 2f, y - 0.3f), new Vector2(w, 0.44f), K.Block("Start"), K.BlockEdge("Start"), 1100));
        Tab(sc, CT, x, y - 0.52f, "Start");
    }

    // ---------- segments ----------

    private abstract class Seg
    {
    }

    private sealed class WordSeg : Seg
    {
        internal string Text = "";
    }

    private sealed class NumSeg : Seg
    {
        internal Func<int> Get = () => 0;
        internal Action<int> Set = _ => { };
        internal int Min;
        internal int Max = 99999;
    }

    private sealed class TextSeg : Seg
    {
        internal Func<string> Get = () => "";
        internal Action<string> Set = _ => { };
        internal Func<char, bool> Allowed = _ => true;
    }

    private sealed class DropSeg : Seg
    {
        internal Func<string> Show = () => "";
        internal Action<int> Step = _ => { };
    }

    private sealed class BoolSeg : Seg
    {
        internal string Text = "";
        // A value (like the farm turn) is drawn as a light blue reporter, a yes/no check as a green one
        internal bool Value;
    }

    private static WordSeg Word(string t) => new() { Text = t };

    private static NumSeg Num(Func<int> get, Action<int> set, int min = 0, int max = 99999) => new() { Get = get, Set = v => { set(Math.Clamp(v, min, max)); Changed(); }, Min = min, Max = max };

    private static DropSeg Drop(Func<string> show, Action<int> step) => new() { Show = show, Step = d => { step(d); Changed(); } };

    private static T Cycle<T>(IList<T> list, T current, int by)
    {
        if (list.Count == 0)
            return current;
        int i = list.IndexOf(current);
        return list[((i < 0 ? 0 : i + by) % list.Count + list.Count) % list.Count];
    }

    private static readonly string[] Maps = { "Skeld", "Mira HQ", "Polus", "dlekS", "Airship", "Fungle" };

    private static readonly (string Cmd, string Label)[] AudioSet =
    {
        ("soloquiet", "mute crack"), ("crackoff", "hide and mute crack"), ("mutejoin", "mute join sound"), ("muterole", "mute role sounds"),
        ("mutestart", "mute countdown sound"), ("muteend", "mute end screen sound"), ("muteall", "mute all game sound"),
    };

    private static readonly (string Cmd, string Label)[] ExtraToggles =
    {
        ("playstation", "Client Side Glitch Lobby spoof"), ("noleavepenalty", "No leave penalty"), ("solohide", "Hide the Crack"),
        ("safemode", "Safe mode"), ("muteall", "Mute all game sound"),
    };

    private static List<(string Cmd, string Label)> Settings(PresetKind? kind)
    {
        var list = new List<(string, string)>();
        foreach (var f in PresetField.All)
        {
            bool toggle = f.Kind == PresetKind.Toggle;
            bool choice = f.Kind == PresetKind.Choice;
            if (kind == PresetKind.Toggle && toggle || kind == PresetKind.Choice && choice || kind == null && !toggle && !choice)
                list.Add((f.Command, f.Label));
        }
        if (kind == PresetKind.Toggle)
            list.AddRange(ExtraToggles.Where(e => list.All(l => l.Item1 != e.Cmd)));
        if (kind == null)
            list.Add(("startcountdown", "Start countdown"));
        return list;
    }

    private static string Label(string cmd)
    {
        foreach (var f in PresetField.All)
        {
            if (f.Command == cmd)
                return f.Label;
        }
        foreach (var e in ExtraToggles)
        {
            if (e.Cmd == cmd)
                return e.Label;
        }
        return cmd;
    }

    private static void SplitSet(string text, out string cmd, out string arg)
    {
        string t = (text ?? "").Trim();
        int sp = t.IndexOf(' ');
        cmd = (sp < 0 ? t : t.Substring(0, sp)).ToLowerInvariant();
        arg = sp < 0 ? "" : t.Substring(sp + 1).Trim();
    }

    private static int ArgInt(RoutineStep st)
    {
        SplitSet(st.Text, out _, out string arg);
        return int.TryParse(arg, out int n) ? n : 0;
    }

    private static void SetArg(RoutineStep st, string arg)
    {
        SplitSet(st.Text, out string cmd, out _);
        st.Text = cmd + (arg.Length > 0 ? " " + arg : "");
    }

    /// <summary>Reads one block (one or two steps) at <paramref name="i"/> and moves past it.</summary>
    private static List<Seg> Parse(List<RoutineStep> steps, ref int i, int end, out string group)
    {
        var st = steps[i];
        var next = i + 1 < end ? steps[i + 1] : null;
        var segs = new List<Seg>();
        group = "Basic";

        if (st.Kind == "region" && next != null && next.Kind == "create")
        {
            var c = next;
            group = "Lobby";
            segs.Add(Word("make lobby on"));
            segs.Add(Drop(() => st.Text.Length == 0 ? "Europe" : st.Text, d => st.Text = Cycle(FarmClient.RegionNames, st.Text, d)));
            segs.Add(Word("for"));
            segs.Add(Num(() => c.Number <= 0 ? 15 : c.Number, v => c.Number = v, 4, 15));
            segs.Add(Word("players"));
            i += 2;
            return segs;
        }
        if (st.Kind == "server" && next != null && next.Kind == "create")
        {
            var c = next;
            group = "Lobby";
            if (FarmClient.IsServerAuto(st))
            {
                segs.Add(Word("make lobby on a glitched server"));
                segs.Add(Drop(() => st.Flag ? "in this region" : "nearest", _ => st.Flag = !st.Flag));
            }
            else
            {
                segs.Add(Word("make lobby with IP"));
                segs.Add(new TextSeg { Get = () => st.Text, Set = v => { st.Text = v.Trim(); Changed(); }, Allowed = ch => char.IsDigit(ch) || ch == '.' });
                segs.Add(Word("and Port"));
                segs.Add(Num(() => st.Number, v => st.Number = v, 1, 65535));
            }
            segs.Add(Word("for"));
            segs.Add(Num(() => c.Number <= 0 ? 15 : c.Number, v => c.Number = v, 4, 15));
            segs.Add(Word("players"));
            i += 2;
            return segs;
        }
        if (st.Kind == "set" && next != null && next.Kind == "begin")
        {
            SplitSet(st.Text, out string cmd0, out _);
            if (cmd0 == "startcountdown")
            {
                group = "Lobby";
                segs.Add(Word("start game"));
                segs.Add(Num(() => ArgInt(st), v => SetArg(st, v.ToString()), 0, 10));
                segs.Add(Word("seconds countdown"));
                i += 2;
                return segs;
            }
        }

        i += 1;
        switch (st.Kind)
        {
            case "leave": group = "Lobby"; segs.Add(Word("leave the lobby")); break;
            case "region":
                group = "Lobby";
                segs.Add(Word("use region"));
                segs.Add(Drop(() => st.Text.Length == 0 ? "Europe" : st.Text, d => st.Text = Cycle(FarmClient.RegionNames, st.Text, d)));
                break;
            case "server":
                group = "Lobby";
                if (FarmClient.IsServerAuto(st))
                {
                    segs.Add(Word("use a glitched server"));
                    segs.Add(Drop(() => st.Flag ? "in this region" : "nearest", _ => st.Flag = !st.Flag));
                }
                else
                {
                    segs.Add(Word("use IP"));
                    segs.Add(new TextSeg { Get = () => st.Text, Set = v => { st.Text = v.Trim(); Changed(); }, Allowed = ch => char.IsDigit(ch) || ch == '.' });
                    segs.Add(Word("and Port"));
                    segs.Add(Num(() => st.Number, v => st.Number = v, 1, 65535));
                }
                break;
            case "create":
                group = "Lobby";
                segs.Add(Word("make lobby for"));
                segs.Add(Num(() => st.Number <= 0 ? 15 : st.Number, v => st.Number = v, 4, 15));
                segs.Add(Word("players"));
                break;
            case "begin": group = "Lobby"; segs.Add(Word("start game")); break;
            case "testround":
                group = "Lobby";
                segs.Add(Word("test round, max"));
                segs.Add(Num(() => st.Number2 <= 0 ? 10 : st.Number2, v => st.Number2 = v, 1, 99));
                segs.Add(Word("tries"));
                break;
            case "until":
                group = "Control";
                segs.Add(Word("repeat until"));
                segs.Add(new BoolSeg { Text = "code is glitched" });
                segs.Add(Word("max"));
                segs.Add(Num(() => st.Number2 <= 0 ? 10 : st.Number2, v => st.Number2 = v, 1, 999));
                break;
            case "waitgl":
                group = "Control";
                segs.Add(Word("wait until"));
                segs.Add(new BoolSeg { Text = "# glitch lobbies > 0" });
                segs.Add(Word("max"));
                segs.Add(Num(() => st.Number, v => st.Number = v, 0, 36000));
                break;
            case "checkgl": group = "Control"; segs.Add(Word("stop if the code is not glitched")); break;
            case "altjoin": group = "Lobby"; segs.Add(Word("join another glitched lobby")); break;
            case "nextonce": group = "Lobby"; segs.Add(Word("skip the end screen")); break;
            case "faketest": group = "Lobby"; segs.Add(Word("fake glitch lobby test")); break;
            case "preset":
                group = "Basic";
                segs.Add(Word("use preset"));
                segs.Add(Drop(() => st.Text, d =>
                {
                    var names = FarmClient.S.Presets.Select(p => p.Name).ToList();
                    st.Text = Cycle(names, st.Text, d);
                }));
                break;
            case "arm":
                group = "Basic";
                segs.Add(Word("actions"));
                segs.Add(Drop(() => "active", _ => { st.Kind = "set"; st.Text = "arm 0"; }));
                break;
            case "wait":
                group = "Control";
                segs.Add(Word("wait"));
                if (st.Flag)
                {
                    segs.Add(new BoolSeg { Text = $"farm turn {FarmClient.S.Turn}s", Value = true });
                    segs.Add(Word("+ maintenance"));
                }
                segs.Add(Num(() => st.Number, v => st.Number = v, 0, 36000));
                segs.Add(Drop(() => st.Number2 == 1 ? "minutes" : "seconds", _ => st.Number2 = st.Number2 == 1 ? 0 : 1));
                break;
            case "drained":
                group = "Control";
                segs.Add(Word("wait until"));
                segs.Add(new BoolSeg { Text = "not draining" });
                segs.Add(Word("max"));
                segs.Add(Num(() => st.Number <= 0 ? 20 : st.Number, v => st.Number = v, 1, 600));
                segs.Add(Word("min"));
                break;
            case "drainrounds":
                group = "Control";
                segs.Add(Word("use fast drain"));
                segs.Add(Num(() => st.Number <= 0 ? 80 : st.Number, v => st.Number = v, 1, 100000));
                segs.Add(Word("times"));
                break;
            case "repeat": group = "Control"; segs.Add(Word("repeat forever")); break;
            case "set": SetBlock(st, segs, out group); break;
            default: segs.Add(Word(st.Kind)); break;
        }
        return segs;
    }

    private static void SetBlock(RoutineStep st, List<Seg> segs, out string group)
    {
        SplitSet(st.Text, out string cmd, out string arg);
        bool on = arg == "1" || arg.Equals("true", StringComparison.OrdinalIgnoreCase);
        DropSeg OnOff() => Drop(() => on ? "on" : "off", _ => SetArg(st, on ? "0" : "1"));

        if (cmd == "arm")
        {
            group = "Basic";
            segs.Add(Word("actions"));
            segs.Add(Drop(() => on ? "active" : "paused", _ => { if (!on) { st.Kind = "arm"; st.Text = ""; } else SetArg(st, "0"); }));
            return;
        }
        if (cmd == "endround") { group = "Lobby"; segs.Add(Word("end game")); return; }
        if (cmd == "resetsession") { group = "Basic"; segs.Add(Word("reset the counters")); return; }
        if (cmd == "map")
        {
            group = "Lobby";
            segs.Add(Word("choose map"));
            segs.Add(Drop(() => Maps[Math.Clamp(ArgInt(st), 0, Maps.Length - 1)], d => SetArg(st, (((ArgInt(st) + d) % Maps.Length + Maps.Length) % Maps.Length).ToString())));
            return;
        }
        if (cmd == "startcountdown")
        {
            group = "Lobby";
            segs.Add(Word("countdown"));
            segs.Add(Num(() => ArgInt(st), v => SetArg(st, v.ToString()), 0, 10));
            segs.Add(Word("seconds"));
            return;
        }
        foreach (var a in AudioSet)
        {
            if (a.Cmd == cmd)
            {
                group = "Audio";
                segs.Add(Word(a.Label));
                segs.Add(OnOff());
                return;
            }
        }

        var field = PresetField.All.FirstOrDefault(f => f.Command == cmd);
        bool isToggle = field != null ? field.Kind == PresetKind.Toggle : ExtraToggles.Any(e => e.Cmd == cmd);
        group = "Settings";
        if (isToggle)
        {
            var list = Settings(PresetKind.Toggle);
            segs.Add(Word("turn"));
            segs.Add(Drop(() => Label(cmd), d => { var n = Cycle(list, list.FirstOrDefault(l => l.Cmd == cmd), d); st.Text = n.Cmd + " " + (on ? "1" : "0"); }));
            segs.Add(OnOff());
            return;
        }
        if (field != null && field.Kind == PresetKind.Choice)
        {
            var list = Settings(PresetKind.Choice);
            segs.Add(Word("choose"));
            segs.Add(Drop(() => field.Label, d => { var n = Cycle(list, list.FirstOrDefault(l => l.Cmd == cmd), d); st.Text = n.Cmd + " 0"; }));
            segs.Add(Drop(() => field.Show(ArgInt(st)), d => SetArg(st, ((int)field.Nudge(ArgInt(st), d)).ToString())));
            return;
        }
        if (field != null)
        {
            var list = Settings(null);
            segs.Add(Word("set"));
            segs.Add(Drop(() => field.Label, d => { var n = Cycle(list, list.FirstOrDefault(l => l.Cmd == cmd), d); st.Text = n.Cmd + " " + ArgInt(st); }));
            segs.Add(Word("to"));
            segs.Add(Num(() => ArgInt(st), v => SetArg(st, v.ToString()), 0, 1000000));
            return;
        }
        group = "Settings";
        segs.Add(Word("do"));
        segs.Add(new TextSeg { Get = () => st.Text, Set = v => { st.Text = v.Trim(); Changed(); }, Allowed = ch => ch != '|' });
    }

    /// <summary>A step in plain words, for the farm bar and status lines.</summary>
    internal static string Words(RoutineStep st)
    {
        var list = new List<RoutineStep> { st };
        int i = 0;
        var segs = Parse(list, ref i, 1, out _);
        return string.Join(" ", segs.Select(s => s switch
        {
            WordSeg w => w.Text,
            NumSeg n => n.Get().ToString(),
            TextSeg t => t.Get(),
            DropSeg d => d.Show(),
            BoolSeg b => b.Text,
            _ => "",
        }));
    }

    // ---------- drawing a block ----------

    private static KRect BlockAt(KScroll sc, float x, float y, string group, List<Seg> segs, Action remove, int start, int count, bool side)
    {
        var color = K.Block(group);
        var dark = K.BlockEdge(group);
        float cy = y - BlockH / 2f;
        float cx = x + 0.16f;
        foreach (var seg in segs)
        {
            switch (seg)
            {
                case WordSeg w:
                {
                    var t = sc.Add(new KText(CT, new Vector2(cx, cy), 1.4f, w.Text, bold: true, color: Color.white, order: 1112));
                    cx += t.Width * 1.06f + 0.14f;
                    break;
                }
                case BoolSeg b:
                {
                    var t = sc.Add(new KText(CT, new Vector2(cx + 0.14f, cy), 1.3f, b.Text, bold: true, color: Color.white, order: 1112));
                    float bw = t.Width * 1.06f + 0.3f;
                    sc.Add(new KRect(CT, new Vector2(cx + bw / 2f, cy), new Vector2(bw, 0.32f), b.Value ? Ink("#5CB1D6") : Ink("#59C059"), b.Value ? Ink("#2E8EB8") : Ink("#389438"), 1106, pill: true));
                    cx += bw + 0.1f;
                    break;
                }
                case NumSeg n:
                {
                    float nw = Mathf.Max(0.5f, 0.2f + n.Get().ToString().Length * 0.11f);
                    var ns = n;
                    sc.Add(new KEdit(CT, new Vector2(cx + nw / 2f, cy), new Vector2(nw, 0.32f), () => ns.Get().ToString(), () => ns.Get().ToString(),
                        v => { if (int.TryParse(v, out int val)) ns.Set(val); }, char.IsDigit, 7, pill: true, textSize: 1.35f, order: 1108));
                    cx += nw + 0.1f;
                    break;
                }
                case TextSeg tx:
                {
                    float tw = Mathf.Max(1.4f, 0.25f + tx.Get().Length * 0.1f);
                    var ts = tx;
                    sc.Add(new KEdit(CT, new Vector2(cx + tw / 2f, cy), new Vector2(tw, 0.32f), () => ts.Get().Length == 0 ? " " : ts.Get(), ts.Get,
                        ts.Set, ts.Allowed, 64, pill: true, textSize: 1.3f, order: 1108));
                    cx += tw + 0.1f;
                    break;
                }
                case DropSeg d:
                {
                    var ds = d;
                    var probe = FarmUi.Text(CT, "probe", 1.35f, TextAlignmentOptions.Left, true);
                    float dw = probe.GetPreferredValues(d.Show() + "  v").x + 0.3f;
                    UnityEngine.Object.Destroy(probe.gameObject);
                    sc.Add(new KDrop(CT, new Vector2(cx + dw / 2f, cy), new Vector2(dw, 0.32f), ds.Show, ds.Step, dark));
                    cx += dw + 0.1f;
                    break;
                }
            }
        }

        sc.Add(new KButton(CT, new Vector2(cx + 0.16f, cy), new Vector2(0.28f, 0.28f), "x", remove, KButton.Style.Ghost, 1.3f) { Tint = new Color(0f, 0f, 0f, 0f), TextTint = new Color(1f, 1f, 1f, 0.75f) });
        cx += 0.36f;
        float width = cx - x;
        _maxRight = Mathf.Max(_maxRight, x + width);
        var bg = sc.Add(new KRect(CT, new Vector2(x + width / 2f, cy), new Vector2(width, BlockH), color, dark, 1100));
        Tab(sc, CT, x, y - BlockH, group);
        if (!side)
        {
            // Outline the block the farm is on right now
            var shown = _routine;
            bg.EdgeSource = () =>
            {
                if (shown == null || !FarmClient.RoutineRunning || FarmClient.T("routineName") != shown.Name)
                    return dark;
                int at = FarmMenu.CurrentBlock(shown);
                return at >= start && at < start + count ? Color.white : dark;
            };
        }
        sc.Add(new DragHandle(bg, start, count, side));
        return bg;
    }

    /// <summary>A dropdown in a block: click for the next choice, right-click for the previous.</summary>
    private sealed class KDrop : FarmWidget
    {
        private readonly SpriteRenderer _fill;
        private readonly TextMeshPro _text;
        private readonly Func<string> _show;
        private readonly Action<int> _step;
        private readonly Color _color;

        internal KDrop(Transform parent, Vector2 center, Vector2 size, Func<string> show, Action<int> step, Color color)
        {
            Go = FarmUi.Group(parent, "Drop");
            Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
            Center = center;
            Size = size;
            _show = show;
            _step = step;
            _color = color;
            _fill = FarmUi.Box(Go.transform, "Fill", 1106, color);
            FarmUi.SetSize(_fill, size);
            _text = FarmUi.Text(Go.transform, "T", 1.35f, TextAlignmentOptions.Center, true, 1108);
            _text.text = show() + "  v";
        }

        internal override void Update(FarmInput input)
        {
            if (!Visible)
                return;
            bool over = !input.Used && Contains(input.Mouse);
            _fill.color = over ? _color * 1.25f : _color;
            if (over && (input.Down || Input.GetMouseButtonDown(1)))
            {
                input.Used = true;
                FarmUi.PlayClick();
                _step(Input.GetMouseButtonDown(1) ? -1 : 1);
            }
            if (over)
                input.Used = true;
            string v = _show() + "  v";
            if (_text.text != v)
                _text.text = v;
        }
    }

    /// <summary>Starts dragging a block when its body (not a value) is pressed.</summary>
    private sealed class DragHandle : FarmWidget
    {
        private readonly KRect _bg;
        private readonly int _start;
        private readonly int _count;
        private readonly bool _side;

        internal DragHandle(KRect bg, int start, int count, bool side)
        {
            _bg = bg;
            _start = start;
            _count = count;
            _side = side;
            Go = bg.Go;
            Center = bg.Center;
            Size = bg.Size;
        }

        internal override void Update(FarmInput input)
        {
            if (!Visible || _dragStart >= 0)
                return;
            if (!input.Used && input.Down && Contains(input.Mouse))
            {
                input.Used = true;
                _dragStart = _start;
                _dragCount = _count;
                _dragSide = _side;
                _dragging = false;
                _dragFrom = FarmUi.Mouse;
            }
        }
    }

    private static void EndDrag()
    {
        _dragStart = -1;
        _dragging = false;
        if (_ghost != null)
            _ghost.SetActive(false);
        if (_marker != null)
            _marker.SetActive(false);
    }

    private static void Drag(FarmInput input)
    {
        if (_dragStart < 0 || _routine == null)
            return;
        var mouse = FarmUi.Mouse;
        if (!_dragging && (mouse - _dragFrom).magnitude > 0.12f)
        {
            _dragging = true;
            var list = _dragSide ? SideSteps() : _routine.Steps;
            if (list != null && _dragStart < list.Count)
                _ghostText!.Tmp.text = FarmMenu.Short(Words(list[_dragStart]), 40);
            _ghost!.SetActive(true);
        }

        if (_dragging)
        {
            _ghost!.transform.localPosition = new Vector3(mouse.x + 1.4f, mouse.y, 0f);
            var target = Target(mouse, out float lineY, out float lineX, out bool toSide, out bool delete);
            _marker!.SetActive(!delete && target >= 0);
            if (target >= 0)
                _marker.transform.localPosition = new Vector3(lineX + 1.7f, lineY, 0f);
        }

        if (!Input.GetMouseButton(0))
        {
            if (_dragging)
                Drop(mouse);
            EndDrag();
        }
    }

    private static List<RoutineStep>? SideSteps()
    {
        var side = _routine!.Sides.FirstOrDefault(sd => (sd.Start ?? "") == "");
        return side != null ? side.Steps : null;
    }

    private static int Target(Vector2 mouse, out float lineY, out float lineX, out bool toSide, out bool delete)
    {
        lineY = 0f;
        lineX = 0f;
        toSide = false;
        delete = mouse.x < CanX;
        if (delete || _routine == null)
            return -1;
        float off = _canvas!.Offset;
        float sideX = _sideX;
        bool side = _sideBelow ? mouse.y < _sideTop + off : mouse.x >= sideX - 0.2f;
        toSide = side;
        var slots = _slots.Where(s => s.Side == side && s.Count > 0).ToList();
        int index = 0;
        float y0 = (side ? _sideTop - 0.62f : BodyTop - 0.77f) + off;
        lineX = side ? sideX : CanX + 0.3f;
        lineY = y0;
        foreach (var s in slots)
        {
            float mid = (s.Top + s.Bottom) / 2f + off;
            if (mouse.y < mid)
            {
                index = s.Start + s.Count;
                lineY = s.Bottom + off - Gap / 2f;
            }
        }
        return index;
    }

    private static void Drop(Vector2 mouse)
    {
        var r = _routine!;
        var from = _dragSide ? SideSteps() : r.Steps;
        if (from == null || _dragStart >= from.Count)
            return;
        int count = Math.Min(_dragCount, from.Count - _dragStart);
        var moving = from.GetRange(_dragStart, count);
        int target = Target(mouse, out _, out _, out bool toSide, out bool delete);

        if (delete)
        {
            from.RemoveRange(_dragStart, count);
            Changed();
            return;
        }
        if (target < 0)
            return;

        if (toSide)
        {
            if (!moving.All(m => m.Kind == "set" || m.Kind == "arm"))
            {
                FarmMenu.Toast("Only settings, sound and actions blocks go in the at-once stack.");
                return;
            }
            var side = r.Sides.FirstOrDefault(sd => (sd.Start ?? "") == "");
            if (side == null)
            {
                side = new SideStack();
                r.Sides.Add(side);
            }
            from.RemoveRange(_dragStart, count);
            if (from == side.Steps && target > _dragStart)
                target -= count;
            side.Steps.InsertRange(Math.Clamp(target, 0, side.Steps.Count), moving);
        }
        else
        {
            from.RemoveRange(_dragStart, count);
            if (from == r.Steps && target > _dragStart)
                target -= count;
            int max = r.Steps.Count;
            if (max > 0 && r.Steps[^1].Kind == "repeat")
                max--;
            r.Steps.InsertRange(Math.Clamp(target, 0, max), moving);
        }
        Changed();
    }
}
