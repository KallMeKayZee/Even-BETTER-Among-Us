using BetterAmongUs.Utilities;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>Icons and bar tiles of the Auto Farm window, loaded once from EBAU's embedded images.</summary>
internal static class FarmArt
{
    private const string Folder = "BetterAmongUs.Resources.Images.Farm.";
    private static readonly Dictionary<string, Sprite?> _cache = new();

    /// <summary>Whether bars slide and numbers count (VISUAL page).</summary>
    internal static bool Animate = true;

    /// <summary>An icon, 1 unit tall before sizing.</summary>
    internal static Sprite? Icon(string name) => Load(name, 0f);

    /// <summary>A bar tile drawn crisp and repeated along the bar, as tall as the bar.</summary>
    internal static Sprite? Tile(string name, float height) => Load(name, height);

    private static Sprite? Load(string name, float tileHeight)
    {
        string key = name + "|" + tileHeight.ToString("0.###");
        if (_cache.TryGetValue(key, out var cached))
            return cached;
        Sprite? sprite = null;
        try
        {
            var tex = Utils.LoadTextureFromResources(Folder + name + ".png");
            if (tex != null)
            {
                tex.hideFlags |= HideFlags.HideAndDontSave;
                bool tile = tileHeight > 0f;
                tex.filterMode = tile ? FilterMode.Point : FilterMode.Bilinear;
                tex.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                float ppu = tile ? tex.height / tileHeight : tex.height;
                sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
                sprite.hideFlags |= HideFlags.HideAndDontSave;
            }
        }
        catch (Exception ex)
        {
            FarmBridge.Log($"Could not load {name}: {ex.Message}");
        }
        _cache[key] = sprite;
        return sprite;
    }
}

/// <summary>The hover tip: a widget under the mouse sets it each frame, the window draws it.</summary>
internal static class FarmTip
{
    internal static string Text = "";

    internal static void Set(string text)
    {
        if (!string.IsNullOrEmpty(text))
            Text = text;
    }
}

/// <summary>An icon, optionally tinted.</summary>
internal sealed class KImage : FarmWidget
{
    internal readonly SpriteRenderer? Renderer;

    internal KImage(Transform parent, Vector2 center, float size, string icon, Color? tint = null, int order = 1130)
    {
        Go = FarmUi.Group(parent, "Icon");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = new Vector2(size, size);
        var sprite = FarmArt.Icon(icon);
        if (sprite == null)
            return;
        Renderer = FarmUi.Box(Go.transform, "Image", order, tint ?? Color.white, sprite);
        // Keep the picture's shape inside a size x size square
        var b = sprite.bounds.size;
        float k = size / Mathf.Max(b.x, b.y);
        Renderer.drawMode = SpriteDrawMode.Simple;
        Renderer.transform.localScale = new Vector3(k, k, 1f);
    }

    internal override void Update(FarmInput input)
    {
    }
}

/// <summary>
/// A stat bar like the farm's LIVE page: an icon, a segmented bar that slides to its value and a number on a dark
/// plate in the middle that counts up or down. The row lights up under the mouse and shows a tip.
/// </summary>
internal sealed class KBar : FarmWidget
{
    private readonly SpriteRenderer _card;
    private readonly SpriteRenderer? _empty;
    private readonly SpriteRenderer? _full;
    private readonly SpriteRenderer _plate;
    private readonly TextMeshPro _text;
    private readonly float _trackLeft;
    private readonly float _trackW;
    private readonly float _trackH;
    private readonly Func<float> _fraction;
    private readonly Func<string> _label;
    private readonly Func<string>? _tip;
    private readonly Func<double>? _number;
    private readonly Func<double, string>? _format;
    private readonly Func<bool>? _alt;
    private readonly Sprite? _fullSprite;
    private readonly Sprite? _emptySprite;
    private readonly Sprite? _altFull;
    private readonly Sprite? _altEmpty;
    internal Func<Color>? Ink;
    private readonly GameObject _icon;
    private readonly GameObject? _altIcon;
    private float _shown = -1f;
    private double _count = double.NaN;
    private bool _hover;
    private bool _altOn;

    internal KBar(Transform parent, Vector2 center, Vector2 size, string icon, string tiles, Func<float> fraction, Func<string> label,
        Func<string>? tip = null, Func<double>? number = null, Func<double, string>? format = null, string altTiles = "", Func<bool>? alt = null,
        string altIcon = "", int order = 1001)
    {
        Go = FarmUi.Group(parent, "Bar");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = size;
        _fraction = fraction;
        _label = label;
        _tip = tip;
        _number = number;
        _format = format;
        _alt = alt;

        _card = FarmUi.Box(Go.transform, "Card", order, K.Card);
        FarmUi.SetSize(_card, size);
        var edge = FarmUi.Box(Go.transform, "Edge", order - 1, K.CardEdge);
        edge.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        FarmUi.SetSize(edge, size + new Vector2(0.025f, 0.025f));

        float iconSize = size.y * 0.66f;
        var iconAt = new Vector2(-size.x / 2f + 0.07f + iconSize / 2f, 0f);
        _icon = new KImage(Go.transform, iconAt, iconSize, icon, null, order + 4).Go;
        if (altIcon.Length > 0)
        {
            _altIcon = new KImage(Go.transform, iconAt, iconSize, altIcon, null, order + 4).Go;
            _altIcon.SetActive(false);
        }

        _trackH = Mathf.Clamp(size.y * 0.27f, 0.05f, 0.1f);
        _trackLeft = -size.x / 2f + 0.14f + iconSize;
        _trackW = size.x / 2f - 0.1f - _trackLeft;
        _fullSprite = FarmArt.Tile(tiles + "_full", _trackH);
        _emptySprite = FarmArt.Tile(tiles + "_empty", _trackH);
        if (altTiles.Length > 0)
        {
            _altFull = FarmArt.Tile(altTiles + "_full", _trackH);
            _altEmpty = FarmArt.Tile(altTiles + "_empty", _trackH) ?? _emptySprite;
        }
        _empty = TileRenderer("Empty", _emptySprite, order + 1);
        _full = TileRenderer("Full", _fullSprite, order + 2);
        if (_empty != null)
        {
            _empty.size = new Vector2(_trackW, _trackH);
            _empty.transform.localPosition = new Vector3(_trackLeft + _trackW / 2f, 0f, 0f);
        }

        _plate = FarmUi.Box(Go.transform, "Plate", order + 3, K.A(K.Window, 0.82f));
        _plate.transform.localPosition = new Vector3(_trackLeft + _trackW / 2f, 0f, 0f);
        _text = FarmUi.Text(Go.transform, "Value", Mathf.Clamp(size.y * 4.6f, 1.15f, 1.6f), TextAlignmentOptions.Center, true, order + 5);
        _text.transform.localPosition = new Vector3(_trackLeft + _trackW / 2f, 0f, 0f);
        _text.characterSpacing = 4f;
        Paint(true);
    }

    private SpriteRenderer? TileRenderer(string name, Sprite? sprite, int order)
    {
        if (sprite == null)
            return null;
        var r = FarmUi.Box(Go.transform, name, order, Color.white, sprite);
        r.drawMode = SpriteDrawMode.Tiled;
        r.tileMode = SpriteTileMode.Continuous;
        r.transform.localScale = Vector3.one;
        return r;
    }

    private void Paint(bool snap)
    {
        float target = Mathf.Clamp01(_fraction());
        float dt = Time.unscaledDeltaTime;
        if (snap || _shown < 0f || !FarmArt.Animate)
            _shown = target;
        else
            _shown = Mathf.Lerp(_shown, target, 1f - Mathf.Exp(-dt * 5.5f));
        if (Mathf.Abs(_shown - target) < 0.001f)
            _shown = target;

        bool alt = _alt != null && _alt() && _altFull != null;
        if (alt != _altOn || snap)
        {
            _altOn = alt;
            if (_altIcon != null)
            {
                _altIcon.SetActive(alt);
                _icon.SetActive(!alt);
            }
            if (_full != null)
                _full.sprite = alt ? _altFull : _fullSprite;
            if (_empty != null && _altEmpty != null)
                _empty.sprite = alt ? _altEmpty : _emptySprite;
        }

        if (_full != null)
        {
            float w = _trackW * _shown;
            _full.enabled = w > 0.004f;
            _full.size = new Vector2(Mathf.Max(0.004f, w), _trackH);
            _full.transform.localPosition = new Vector3(_trackLeft + w / 2f, 0f, -0.001f);
        }

        string text;
        if (_number != null && _format != null)
        {
            double goal = _number();
            if (double.IsNaN(_count) || snap || !FarmArt.Animate || double.IsNaN(goal) || Math.Abs(goal - _count) > 1e7)
                _count = goal;
            else
                _count += (goal - _count) * (1.0 - Math.Exp(-dt * 6.0));
            if (Math.Abs(goal - _count) < 0.5)
                _count = goal;
            text = _format(_count) + _label();
        }
        else
        {
            text = _label();
        }
        if (_text.text != text)
        {
            _text.text = text;
            float tw = _text.GetPreferredValues(text).x;
            FarmUi.SetSize(_plate, new Vector2(Mathf.Min(_trackW, tw + 0.22f), Mathf.Max(_trackH + 0.08f, Size.y * 0.62f)));
            _plate.enabled = text.Length > 0;
        }
        _text.color = Ink != null ? Ink() : K.Bright;
        _card.color = _hover ? Color.Lerp(K.Card, K.Teal, 0.16f) : K.Card;
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;
        _hover = !input.Used && Contains(input.Mouse);
        if (_hover && _tip != null)
            FarmTip.Set(_tip());
        Paint(false);
    }
}

/// <summary>One phase chip of a routine: lit in its colour now, outlined once passed, grey still to come.</summary>
internal sealed class KStageChip : FarmWidget
{
    private readonly SpriteRenderer _edge;
    private readonly SpriteRenderer _fill;
    private readonly TextMeshPro _text;
    private readonly int _stage;
    private readonly Func<int> _now;
    private readonly Func<bool> _broken;
    private readonly Action? _click;
    private readonly bool _onPanel;

    internal KStageChip(Transform parent, Vector2 center, Vector2 size, string label, int stage, Func<int> now, Func<bool> broken, Action? click = null, float textSize = 1.1f, bool onPanel = false)
    {
        _onPanel = onPanel;
        Go = FarmUi.Group(parent, "Stage");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = size;
        _stage = stage;
        _now = now;
        _broken = broken;
        _click = click;
        _edge = FarmUi.Box(Go.transform, "Edge", 1110, K.CardEdge);
        FarmUi.SetSize(_edge, size);
        _fill = FarmUi.Box(Go.transform, "Fill", 1111, K.Card);
        _fill.transform.localPosition = new Vector3(0f, 0f, -0.001f);
        FarmUi.SetSize(_fill, size - new Vector2(0.03f, 0.03f));
        _text = FarmUi.Text(Go.transform, "Label", textSize, TextAlignmentOptions.Center, true, 1112);
        _text.text = label;
        Paint();
    }

    internal static float WidthFor(string label, float textSize = 1.1f) => 0.2f + label.Length * 0.068f * textSize / 1.1f;

    private void Paint()
    {
        int now = _now();
        bool broken = _broken();
        var bg = _onPanel ? K.Panel : K.Card;
        var ink = broken ? K.Broken : K.Stage[Math.Clamp(_stage, 0, K.Stage.Length - 1)];
        if (_stage == now)
        {
            _fill.color = ink;
            _edge.color = ink;
            _text.color = broken ? Color.white : new Color(0.05f, 0.05f, 0.07f);
        }
        else if (now >= 0 && _stage < now && !broken)
        {
            _fill.color = Color.Lerp(bg, ink, 0.1f);
            _edge.color = K.A(ink, 0.9f);
            _text.color = K.A(ink, 0.95f);
        }
        else
        {
            _fill.color = bg;
            _edge.color = Color.Lerp(bg, K.Muted, 0.6f);
            _text.color = K.A(K.Muted, 0.8f);
        }
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;
        if (_click != null && !input.Used && Contains(input.Mouse) && input.Down)
        {
            input.Used = true;
            FarmUi.PlayClick();
            _click();
        }
        Paint();
    }
}

/// <summary>The farm turn dial: ticks round a clock face that empty as the turn runs down.</summary>
internal sealed class KDial : FarmWidget
{
    private const int Ticks = 16;
    private readonly SpriteRenderer[] _ticks = new SpriteRenderer[Ticks];
    private readonly TextMeshPro _text;
    private readonly Func<float> _lit;
    private readonly Func<string> _label;

    internal KDial(Transform parent, Vector2 center, float radius, Func<float> lit, Func<string> label)
    {
        Go = FarmUi.Group(parent, "Dial");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = new Vector2(radius * 2f, radius * 2f);
        _lit = lit;
        _label = label;
        for (int i = 0; i < Ticks; i++)
        {
            float a = Mathf.PI / 2f - i * Mathf.PI * 2f / Ticks;
            var t = FarmUi.Box(Go.transform, "Tick", 1120, K.Teal);
            FarmUi.SetSize(t, new Vector2(0.025f, radius * 0.28f));
            t.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            t.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
            _ticks[i] = t;
        }
        _text = FarmUi.Text(Go.transform, "Time", 1.75f, TextAlignmentOptions.Center, true, 1122);
        Paint();
    }

    private void Paint()
    {
        float lit = Mathf.Clamp01(_lit());
        int on = Mathf.CeilToInt(lit * Ticks - 0.001f);
        for (int i = 0; i < Ticks; i++)
            _ticks[i].color = i < on ? K.Teal : K.A(K.Muted, 0.3f);
        string v = _label();
        if (_text.text != v)
            _text.text = v;
        _text.color = K.Bright;
    }

    internal override void Update(FarmInput input)
    {
        if (Visible)
            Paint();
    }
}

/// <summary>A horizontal slider; dragging the knob sets a value between min and max.</summary>
internal sealed class KSlider : FarmWidget
{
    private readonly SpriteRenderer _fill;
    private readonly SpriteRenderer _knob;
    private readonly Func<float> _get;
    private readonly Action<float> _set;
    private readonly float _min;
    private readonly float _max;
    private bool _drag;

    internal KSlider(Transform parent, Vector2 center, float width, float min, float max, Func<float> get, Action<float> set)
    {
        Go = FarmUi.Group(parent, "Slider");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = new Vector2(width, 0.3f);
        _get = get;
        _set = set;
        _min = min;
        _max = max;
        var track = FarmUi.Box(Go.transform, "Track", 1110, K.A(K.Muted, 0.35f), FarmUi.Circle);
        FarmUi.SetSize(track, new Vector2(width, 0.05f));
        _fill = FarmUi.Box(Go.transform, "Fill", 1111, K.Teal, FarmUi.Circle);
        _knob = FarmUi.Box(Go.transform, "Knob", 1113, Color.white, FarmUi.Rounded);
        FarmUi.SetSize(_knob, new Vector2(0.1f, 0.22f));
        Paint();
    }

    private void Paint()
    {
        float f = Mathf.InverseLerp(_min, _max, _get());
        float x = -Size.x / 2f + Size.x * f;
        _knob.transform.localPosition = new Vector3(x, 0f, -0.002f);
        FarmUi.SetSize(_fill, new Vector2(Mathf.Max(0.05f, Size.x * f), 0.05f));
        _fill.transform.localPosition = new Vector3(-Size.x / 2f + Size.x * f / 2f, 0f, -0.001f);
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;
        bool over = !input.Used && Contains(input.Mouse);
        if (over && input.Down)
            _drag = true;
        if (_drag)
        {
            if (!input.Held)
            {
                _drag = false;
            }
            else
            {
                float f = Mathf.Clamp01((input.Mouse.x - (Center.x - Size.x / 2f)) / Size.x);
                _set(Mathf.Lerp(_min, _max, f));
            }
            input.Used = true;
        }
        if (over)
            input.Used = true;
        Paint();
    }
}
