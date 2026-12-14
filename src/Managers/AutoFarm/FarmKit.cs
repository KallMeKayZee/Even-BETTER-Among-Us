using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// Colours of the Auto Farm window. They come from the chosen theme (VISUAL page); every page is rebuilt when it changes.
/// Text is kept bright against dark panels so everything reads at a glance.
/// </summary>
internal static class K
{
    internal static Color Window, WindowEdge, Card, CardHover, CardEdge, Panel, Button, ButtonHover;
    internal static Color Teal, TealDark, Accent2, Green, Red, RedDark, Yellow, Text, Bright, Muted, Faint;

    /// <summary>Colours of the routine phases: Find lobby, Test, Farm, Drain, Retry.</summary>
    internal static readonly Color[] Stage = { Rgb("#FFD24A"), Rgb("#4C97FF"), Rgb("#FF5A5A"), Rgb("#FFFFFF"), Rgb("#9A7BFF") };
    internal static readonly Color Broken = Rgb("#E04040");

    internal static string MutedHex => Hex(Muted);
    internal static string TealHex => Hex(Teal);
    internal static string GreenHex => Hex(Green);
    internal static string RedHex => Hex(Red);
    internal static string YellowHex => Hex(Yellow);
    internal static string TextHex => Hex(Text);
    internal static string BrightHex => Hex(Bright);

    internal static string ThemeName { get; private set; } = "";

    static K() => Apply("EBAU");

    internal static Color Rgb(string hex, float alpha = 1f)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        c.a = alpha;
        return c;
    }

    /// <summary>Name, background, panel, edge, text, muted, accent, accent 2, good, warn, bad.</summary>
    internal static readonly string[][] Themes =
    {
        new[] { "EBAU", "#0B0E13", "#141922", "#252E3B", "#E4E9F0", "#8794A6", "#2BE0BD", "#1E9C86", "#4ADE80", "#FBBF24", "#F87171" },
        new[] { "Midnight Blue", "#0B0E13", "#141922", "#222A36", "#D8DEE9", "#7A8798", "#4FC3F7", "#2A7FB8", "#4ADE80", "#FBBF24", "#F87171" },
        new[] { "Tokyo Night", "#1A1B26", "#24283B", "#343B58", "#C0CAF5", "#565F89", "#7AA2F7", "#BB9AF7", "#9ECE6A", "#E0AF68", "#F7768E" },
        new[] { "Catppuccin", "#1E1E2E", "#313244", "#45475A", "#CDD6F4", "#6C7086", "#89B4FA", "#CBA6F7", "#A6E3A1", "#F9E2AF", "#F38BA8" },
        new[] { "Gruvbox", "#282828", "#3C3836", "#504945", "#EBDBB2", "#928374", "#83A598", "#D3869B", "#B8BB26", "#FABD2F", "#FB4934" },
        new[] { "Nord", "#2E3440", "#3B4252", "#4C566A", "#ECEFF4", "#7B88A1", "#88C0D0", "#81A1C1", "#A3BE8C", "#EBCB8B", "#BF616A" },
        new[] { "Everforest", "#2D353B", "#343F44", "#475258", "#D3C6AA", "#859289", "#A7C080", "#7FBBB3", "#A7C080", "#DBBC7F", "#E67E80" },
        new[] { "Rose Pine", "#191724", "#1F1D2E", "#403D52", "#E0DEF4", "#6E6A86", "#C4A7E7", "#EBBCBA", "#9CCFD8", "#F6C177", "#EB6F92" },
        new[] { "Kanagawa", "#1F1F28", "#2A2A37", "#363646", "#DCD7BA", "#727169", "#7E9CD8", "#957FB8", "#98BB6C", "#E6C384", "#E46876" },
        new[] { "Osaka Jade", "#111C18", "#16231E", "#22332C", "#D2E3D8", "#6F8B7D", "#54CEA0", "#2EA68A", "#6FD08C", "#E0B070", "#E06C75" },
        new[] { "Matte Black", "#0C0C0C", "#161616", "#2A2A2A", "#E5E5E5", "#8A8A8A", "#B8B8B8", "#6E6E6E", "#8EC07C", "#D8A657", "#EA6962" },
        new[] { "Dracula", "#1A1B25", "#282A36", "#44475A", "#F8F8F2", "#6272A4", "#BD93F9", "#FF79C6", "#50FA7B", "#F1FA8C", "#FF5555" },
        new[] { "One Dark", "#1E222A", "#282C34", "#3E4451", "#ABB2BF", "#5C6370", "#61AFEF", "#C678DD", "#98C379", "#E5C07B", "#E06C75" },
        new[] { "Synthwave", "#1A1026", "#241A38", "#3B2A57", "#F4EEFF", "#7C6A9C", "#FF2E97", "#00E5FF", "#42E6A4", "#FFC857", "#FF4365" },
        new[] { "Monokai", "#1D1E19", "#272822", "#3E3D32", "#F8F8F2", "#75715E", "#66D9EF", "#AE81FF", "#A6E22E", "#E6DB74", "#F92672" },
        new[] { "Ayu Dark", "#0D1017", "#131721", "#232834", "#BFBDB6", "#5C6773", "#39BAE6", "#FFB454", "#AAD94C", "#FFB454", "#F26D78" },
        new[] { "Solarized", "#00212B", "#073642", "#0F4B5C", "#EEE8D5", "#657B83", "#268BD2", "#2AA198", "#859900", "#B58900", "#DC322F" },
        new[] { "Nightfox", "#151823", "#192330", "#29394F", "#CDCECF", "#71839B", "#719CD6", "#9D79D6", "#81B29A", "#DBC074", "#C94F6D" },
        new[] { "Ember", "#160F0C", "#211713", "#3A2620", "#F2E4DC", "#96786C", "#FF8A4C", "#FFC46B", "#9BCF6B", "#FFC857", "#F2615C" },
        new[] { "Nebula", "#11132A", "#1C1F3D", "#2E3260", "#DDE3FF", "#7C84B8", "#6C8CFF", "#B07CFF", "#6FE3A8", "#FFC857", "#FF6B8A" },
        new[] { "Aurora", "#07181F", "#0F2530", "#1B3A47", "#DCF2F6", "#6B93A0", "#3FE0C8", "#6C7BFF", "#63E08C", "#FFCB6B", "#FF6B81" },
        new[] { "Abyss", "#07101F", "#0D1A2E", "#183048", "#D8E6F5", "#63819E", "#3FA9FF", "#2FE0D0", "#5FD98C", "#FFC24C", "#FF6B7D" },
        new[] { "Toxic", "#0A1A0E", "#112714", "#1E4022", "#E2FBE4", "#71976F", "#8CE05C", "#2FE0C0", "#8CE05C", "#E8D45C", "#FF6B6B" },
        new[] { "Bubblegum", "#1B1226", "#281A36", "#3E2A50", "#FFE8F6", "#A487AE", "#FF7FD1", "#6FD2FF", "#6FE3A8", "#FFD166", "#FF6B8A" },
    };

    internal static string[] Find(string name) => Themes.FirstOrDefault(t => t[0] == name) ?? Themes[0];

    internal static void Apply(string name)
    {
        var t = Find(name);
        ThemeName = t[0];
        var bg = Rgb(t[1]);
        var panel = Rgb(t[2]);
        var edge = Rgb(t[3]);
        var text = Rgb(t[4]);
        var muted = Rgb(t[5]);
        Window = new Color(bg.r, bg.g, bg.b, 0.97f);
        Panel = Color.Lerp(bg, panel, 0.55f);
        Card = panel;
        CardHover = Color.Lerp(panel, edge, 0.55f);
        CardEdge = edge;
        WindowEdge = Color.Lerp(edge, text, 0.12f);
        Button = Color.Lerp(bg, panel, 0.45f);
        ButtonHover = Color.Lerp(panel, edge, 0.85f);
        Teal = Rgb(t[6]);
        Accent2 = Rgb(t[7]);
        TealDark = Color.Lerp(panel, Teal, 0.22f);
        Green = Rgb(t[8]);
        Yellow = Rgb(t[9]);
        Red = Rgb(t[10]);
        RedDark = Color.Lerp(panel, Red, 0.22f);
        // Brighter than the theme's own text so it stands out from the panels
        Text = Color.Lerp(text, Color.white, 0.25f);
        Bright = Color.Lerp(text, Color.white, 0.6f);
        Muted = Color.Lerp(muted, text, 0.22f);
        Faint = Color.Lerp(muted, panel, 0.25f);
    }

    /// <summary>A colour with a different alpha.</summary>
    internal static Color A(Color c, float alpha) => new(c.r, c.g, c.b, alpha);

    internal static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    /// <summary>Block colours of the routine editor (fill), Scratch style.</summary>
    internal static Color Block(string group) => group switch
    {
        "Start" => Rgb("#FFBF00"),
        "Control" => Rgb("#FFAB19"),
        "Lobby" => Rgb("#9966FF"),
        "Basic" => Rgb("#4C97FF"),
        "Settings" => Rgb("#FF6680"),
        "Audio" => Rgb("#CF63CF"),
        _ => Rgb("#8A8F99"),
    };

    /// <summary>Block outline colours of the routine editor.</summary>
    internal static Color BlockEdge(string group) => group switch
    {
        "Start" => Rgb("#CC9900"),
        "Control" => Rgb("#CF8B17"),
        "Lobby" => Rgb("#774DCB"),
        "Basic" => Rgb("#3373CC"),
        "Settings" => Rgb("#E64D6B"),
        "Audio" => Rgb("#BD42BD"),
        _ => Rgb("#6B7079"),
    };
}

/// <summary>A rounded rectangle; with a click action it lights up under the mouse like a card.</summary>
internal sealed class KRect : FarmWidget
{
    private readonly SpriteRenderer _fill;
    private readonly SpriteRenderer? _edge;
    private readonly Action? _click;
    internal Color Fill;
    internal Color Hover;
    internal Func<Color>? FillSource;
    internal Func<Color>? EdgeSource;
    private bool _hover;
    internal bool Hovered => _hover;

    internal KRect(Transform parent, Vector2 center, Vector2 size, Color fill, Color? edge = null, int order = 1001, Action? click = null, bool pill = false, Sprite? sprite = null)
    {
        Go = FarmUi.Group(parent, "Rect");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = size;
        Fill = fill;
        Hover = click != null ? K.CardHover : fill;
        _click = click;
        if (sprite == null)
            sprite = pill ? FarmUi.Circle : FarmUi.Rounded;
        if (edge.HasValue)
        {
            _edge = FarmUi.Box(Go.transform, "Edge", order, edge.Value, sprite);
            _edge.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            FarmUi.SetSize(_edge, size);
        }
        _fill = FarmUi.Box(Go.transform, "Fill", order + 1, fill, sprite);
        _fill.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        FarmUi.SetSize(_fill, edge.HasValue ? size - new Vector2(0.03f, 0.03f) : size);
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;

        bool over = _click != null && !input.Used && Contains(input.Mouse);
        if (over && input.Down)
        {
            input.Used = true;
            FarmUi.PlayClick();
            _click!();
        }
        _hover = over;
        var c = FillSource != null ? FillSource() : (_hover ? Hover : Fill);
        if (_fill.color != c)
            _fill.color = c;
        if (_edge != null && EdgeSource != null)
            _edge.color = EdgeSource();
    }
}

/// <summary>Text with any alignment, optionally refreshed every frame.</summary>
internal sealed class KText : FarmWidget
{
    internal readonly TextMeshPro Tmp;
    private readonly Func<string>? _source;
    internal Func<Color>? InkSource;

    internal KText(Transform parent, Vector2 anchor, float size, string text, Func<string>? source = null, bool bold = false,
        TextAlignmentOptions align = TextAlignmentOptions.Left, Color? color = null, int order = 1150)
    {
        Go = FarmUi.Group(parent, "Text");
        Tmp = FarmUi.Text(Go.transform, "T", size, align, bold, order);
        Tmp.rectTransform.pivot = align switch
        {
            TextAlignmentOptions.Right or TextAlignmentOptions.MidlineRight => new Vector2(1f, 0.5f),
            TextAlignmentOptions.Center or TextAlignmentOptions.Midline => new Vector2(0.5f, 0.5f),
            _ => new Vector2(0f, 0.5f),
        };
        Go.transform.localPosition = new Vector3(anchor.x, anchor.y, 0f);
        Tmp.text = text;
        Tmp.color = color ?? K.Text;
        _source = source;
        Center = anchor;
        Size = new Vector2(0.01f, 0.3f);
    }

    internal float Width => Tmp.GetPreferredValues(Tmp.text).x;

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;
        if (InkSource != null)
            Tmp.color = InkSource();
        if (_source == null)
            return;
        string value = _source();
        if (Tmp.text != value)
            Tmp.text = value;
    }
}

/// <summary>A rounded button. Lit shows it as chosen; Accent and Danger colour it.</summary>
internal sealed class KButton : FarmWidget
{
    internal enum Style { Normal, Accent, Danger, Ghost, Chip }

    private readonly SpriteRenderer _edge;
    private readonly SpriteRenderer _fill;
    private readonly TextMeshPro _text;
    private readonly Action _click;
    private readonly Style _style;
    internal Func<string>? LabelSource;
    internal Func<bool>? Lit;
    internal Func<bool>? Enabled;
    internal Func<bool>? Dim;
    internal Color? Tint;
    internal Color? TextTint;
    internal bool Repeat;
    private bool _hover;
    private bool _pressed;
    private float _repeatAt;

    internal KButton(Transform parent, Vector2 center, Vector2 size, string label, Action click, Style style = Style.Normal,
        float textSize = 1.55f, bool bold = false, int order = 1110, bool pill = false)
    {
        Go = FarmUi.Group(parent, "Button");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = size;
        _click = click;
        _style = style;
        var sprite = pill ? FarmUi.Circle : FarmUi.Rounded;
        _edge = FarmUi.Box(Go.transform, "Edge", order, K.CardEdge, sprite);
        _edge.transform.localPosition = new Vector3(0f, 0f, 0.02f);
        FarmUi.SetSize(_edge, size);
        _fill = FarmUi.Box(Go.transform, "Fill", order + 1, K.Button, sprite);
        _fill.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        FarmUi.SetSize(_fill, size - new Vector2(0.03f, 0.03f));
        _text = FarmUi.Text(Go.transform, "Label", textSize, TextAlignmentOptions.Center, bold, order + 2);
        _text.text = label;
        Apply();
    }

    internal void SetLabel(string label)
    {
        if (_text.text != label)
            _text.text = label;
    }

    private void Apply()
    {
        bool on = Enabled == null || Enabled();
        bool lit = Lit != null && Lit();
        Color fill, edge, text;
        switch (_style)
        {
            case Style.Accent:
                fill = _hover ? Color.Lerp(K.Teal, Color.white, 0.2f) : K.Teal;
                edge = fill;
                text = new Color(0.03f, 0.08f, 0.08f);
                break;
            case Style.Danger:
                fill = _hover ? Color.Lerp(K.RedDark, K.Red, 0.3f) : K.RedDark;
                edge = K.Red;
                text = K.Bright;
                break;
            case Style.Ghost:
                fill = lit ? K.TealDark : (_hover ? K.ButtonHover : new Color(0, 0, 0, 0));
                edge = new Color(0, 0, 0, 0);
                text = lit ? K.Teal : (_hover ? K.Bright : K.Muted);
                break;
            case Style.Chip:
                fill = lit ? K.A(K.Yellow, 0.15f) : new Color(0, 0, 0, 0);
                edge = lit ? K.Yellow : K.CardEdge;
                text = lit ? K.Yellow : K.Muted;
                break;
            default:
                fill = lit ? K.TealDark : (_hover ? K.ButtonHover : K.Button);
                edge = lit ? K.Teal : (_hover ? Color.Lerp(K.CardEdge, K.Text, 0.25f) : K.CardEdge);
                text = lit ? K.Teal : K.Bright;
                break;
        }
        if (Dim != null && Dim() && !lit)
            text = K.Muted;
        if (Tint.HasValue)
        {
            var c = Tint.Value;
            fill = _hover && c.a > 0.01f ? Color.Lerp(c, Color.white, 0.15f) : c;
            edge = c.a > 0.01f ? new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, c.a) : c;
            text = Color.white;
        }
        if (TextTint.HasValue)
            text = _hover ? Color.Lerp(TextTint.Value, Color.white, 0.5f) : TextTint.Value;
        if (_pressed)
            fill *= 0.8f;
        if (!on)
        {
            fill.a *= 0.5f;
            text = K.Faint;
        }
        _fill.color = fill;
        _edge.color = edge;
        _text.color = text;
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;
        if (LabelSource != null)
            SetLabel(LabelSource());

        bool enabled = Enabled == null || Enabled();
        bool over = !input.Used && Contains(input.Mouse);
        if (over && !_hover && _style != Style.Chip)
            FarmUi.PlayHover();
        _hover = over && _style != Style.Chip;

        if (over && input.Down && enabled && _style != Style.Chip)
        {
            input.Used = true;
            _pressed = true;
            FarmUi.PlayClick();
            _click();
            _repeatAt = Time.realtimeSinceStartup + 0.45f;
        }
        else if (_pressed && input.Held && over && Repeat && Time.realtimeSinceStartup >= _repeatAt)
        {
            _click();
            _repeatAt = Time.realtimeSinceStartup + 0.06f;
        }
        if (!input.Held)
            _pressed = false;
        if (over)
            input.Used = true;
        Apply();
    }
}

/// <summary>An on/off switch: a pill with a knob.</summary>
internal sealed class KSwitch : FarmWidget
{
    private readonly SpriteRenderer _track;
    private readonly SpriteRenderer _knob;
    private readonly Func<bool> _get;
    private readonly Action<bool> _set;
    private float _pos;

    internal KSwitch(Transform parent, Vector2 center, Func<bool> get, Action<bool> set, int order = 1120)
    {
        Go = FarmUi.Group(parent, "Switch");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = new Vector2(0.56f, 0.3f);
        _get = get;
        _set = set;
        _track = FarmUi.Box(Go.transform, "Track", order, K.Faint, FarmUi.Circle);
        FarmUi.SetSize(_track, Size);
        _knob = FarmUi.Box(Go.transform, "Knob", order + 1, Color.white, FarmUi.Circle);
        FarmUi.SetSize(_knob, new Vector2(0.22f, 0.22f));
        _pos = get() ? 1f : 0f;
        Apply();
    }

    private void Apply()
    {
        bool on = _get();
        _pos = Mathf.MoveTowards(_pos, on ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        _track.color = Color.Lerp(K.A(K.Muted, 0.45f), K.Teal, _pos);
        _knob.transform.localPosition = new Vector3(Mathf.Lerp(-0.13f, 0.13f, _pos), 0f, -0.01f);
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;
        bool over = !input.Used && Contains(input.Mouse);
        if (over && input.Down)
        {
            input.Used = true;
            FarmUi.PlayClick();
            _set(!_get());
        }
        if (over)
            input.Used = true;
        Apply();
    }
}

/// <summary>A value that can be clicked and typed into (numbers or text). Enter keeps it, Esc cancels.</summary>
internal sealed class KEdit : FarmWidget
{
    internal static KEdit? Focused { get; private set; }

    private readonly SpriteRenderer _edge;
    private readonly SpriteRenderer _fill;
    private readonly TextMeshPro _text;
    private readonly Func<string> _show;
    private readonly Func<string> _raw;
    private readonly Action<string> _commit;
    private readonly Func<char, bool> _allowed;
    private readonly int _max;
    private readonly bool _pill;
    private readonly bool _game;
    private readonly Color _ink;
    /// <summary>Called with the text on every keystroke while editing (and with an empty text on Escape).</summary>
    internal Action<string>? Live;
    internal Color? FillTint;
    internal Color? EdgeTint;
    private string _typed = "";
    private bool _hover;

    internal KEdit(Transform parent, Vector2 center, Vector2 size, Func<string> show, Func<string> raw, Action<string> commit,
        Func<char, bool> allowed, int max = 12, bool pill = false, float textSize = 1.55f, int order = 1120, Color? ink = null, bool game = false)
    {
        _game = game;
        Go = FarmUi.Group(parent, "Edit");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = size;
        _show = show;
        _raw = raw;
        _commit = commit;
        _allowed = allowed;
        _max = max;
        _pill = pill;
        _ink = ink ?? K.Text;
        var sprite = pill ? FarmUi.Circle : FarmUi.Rounded;
        _edge = FarmUi.Box(Go.transform, "Edge", order, K.CardEdge, sprite);
        _edge.transform.localPosition = new Vector3(0f, 0f, 0.02f);
        FarmUi.SetSize(_edge, size);
        _fill = FarmUi.Box(Go.transform, "Fill", order + 1, pill ? Color.white : K.Button, sprite);
        _fill.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        // The game's own boxes: black with a thick white outline
        FarmUi.SetSize(_fill, size - (game ? new Vector2(0.05f, 0.05f) : new Vector2(0.03f, 0.03f)));
        _text = FarmUi.Text(Go.transform, "Value", textSize, TextAlignmentOptions.Center, pill || game, order + 2);
        _text.text = show();
        Paint();
    }

    internal static void Unfocus(bool save = true)
    {
        var f = Focused;
        Focused = null;
        if (f != null && save && f._typed.Length > 0)
            f._commit(f._typed);
    }

    private void Paint()
    {
        bool focused = Focused == this;
        if (FillTint.HasValue)
        {
            _edge.color = focused ? Color.white : (EdgeTint ?? K.CardEdge);
            _fill.color = FillTint.Value;
            _text.color = _ink;
            string o = focused ? _typed + (Time.realtimeSinceStartup % 1f < 0.5f ? "|" : " ") : _show();
            if (_text.text != o)
                _text.text = o;
            return;
        }
        if (_game)
        {
            _edge.color = Color.white;
            _fill.color = _hover && !focused ? new Color(0.09f, 0.09f, 0.09f, 1f) : Color.black;
            _text.color = Color.white;
            string g = focused ? _typed + (Time.realtimeSinceStartup % 1f < 0.5f ? "|" : " ") : _show();
            if (_text.text != g)
                _text.text = g;
            return;
        }
        _edge.color = focused ? K.Teal : (_hover ? K.Muted : (_pill ? new Color(0, 0, 0, 0.25f) : K.CardEdge));
        _fill.color = _pill ? Color.white : (focused ? K.Panel : K.Button);
        _text.color = _pill ? new Color(0.1f, 0.1f, 0.12f) : _ink;
        string v = focused ? _typed + (Time.realtimeSinceStartup % 1f < 0.5f ? "|" : " ") : _show();
        if (_text.text != v)
            _text.text = v;
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
        {
            if (Focused == this)
                Unfocus();
            return;
        }

        bool over = !input.Used && Contains(input.Mouse);
        _hover = over;
        if (input.Down)
        {
            if (over)
            {
                input.Used = true;
                if (Focused != this)
                {
                    Unfocus();
                    Focused = this;
                    _typed = _raw();
                    FarmUi.PlayClick();
                }
            }
            else if (Focused == this)
            {
                Unfocus();
            }
        }

        if (Focused == this)
        {
            foreach (char c in Input.inputString)
            {
                if (c == '\b')
                {
                    if (_typed.Length > 0)
                    {
                        _typed = _typed.Substring(0, _typed.Length - 1);
                        Live?.Invoke(_typed);
                    }
                }
                else if (c == '\n' || c == '\r')
                {
                    Unfocus();
                    break;
                }
                else if (_typed.Length < _max && _allowed(c))
                {
                    _typed += c;
                    Live?.Invoke(_typed);
                }
            }
            if (Focused == this && Input.GetKeyDown(KeyCode.Escape))
            {
                _typed = "";
                Focused = null;
                Live?.Invoke("");
            }
        }

        if (over)
            input.Used = true;
        Paint();
    }
}

/// <summary>
/// A scrolling area: widgets inside move with the mouse wheel and are hidden outside the visible band.
/// </summary>
internal sealed class KScroll
{
    internal readonly GameObject Content;
    internal readonly List<FarmWidget> Widgets = new();
    private readonly Vector2 _center;
    private readonly Vector2 _size;
    internal float ContentHeight;
    internal float Offset;
    /// <summary>Widgets added while this is set sit on it and scroll out with it.</summary>
    internal FarmWidget? Owner;

    internal KScroll(Transform parent, Vector2 center, Vector2 size)
    {
        Content = FarmUi.Group(parent, "Scroll");
        _center = center;
        _size = size;
    }

    internal float Top => _center.y + _size.y / 2f;
    internal float Bottom => _center.y - _size.y / 2f;

    internal T Add<T>(T widget) where T : FarmWidget
    {
        if (Owner != null && !ReferenceEquals(widget, Owner) && widget.Owner == null)
            widget.Owner = Owner;
        Widgets.Add(widget);
        return widget;
    }

    internal void Clear()
    {
        Owner = null;
        Widgets.Clear();
        for (int i = Content.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(Content.transform.GetChild(i).gameObject);
    }

    internal bool Inside(Vector2 mouse) =>
        Mathf.Abs(mouse.x - _center.x) <= _size.x / 2f && Mathf.Abs(mouse.y - _center.y) <= _size.y / 2f;

    internal void Update(FarmInput input)
    {
        float max = Mathf.Max(0f, ContentHeight - _size.y);
        if (Inside(input.Mouse))
        {
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f)
                Offset -= wheel * 0.6f;
        }
        Offset = Mathf.Clamp(Offset, 0f, max);
        Content.transform.localPosition = new Vector3(0f, Offset, 0f);

        bool inside = Inside(input.Mouse);
        var local = new FarmInput
        {
            Mouse = input.Mouse - new Vector2(0f, Offset),
            Down = input.Down && inside,
            Held = input.Held,
            Up = input.Up,
            Used = input.Used || !inside,
        };
        foreach (var w in Widgets.ToList())
        {
            float y = w.Center.y + Offset;
            float half = Mathf.Max(0.05f, w.Size.y / 2f);
            bool show = w.Owner != null ? w.Owner.Visible && y - half >= Bottom - 0.3f && y + half <= Top + 0.3f
                : y - half >= Bottom - 0.02f && y + half <= Top + 0.02f;
            if (show != w.Visible)
                w.SetVisible(show);
            w.Update(local);
        }
        if (local.Used && inside)
            input.Used = true;
    }
}
