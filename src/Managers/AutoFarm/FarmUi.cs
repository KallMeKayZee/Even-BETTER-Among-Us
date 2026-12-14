using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// A tiny UI kit for the Auto Farm menu and its Stop button, made from the game's own look: the sprites,
/// font and click/hover sounds of the game's Create Game button (picked up when you press Auto Farm), the
/// game's panel colours, and its green hover highlight. It is drawn by a camera of its own on top of
/// everything, so it works the same on the main menu, in lobbies and in games.
/// </summary>
internal static class FarmUi
{
    internal const int UiLayer = 5;
    internal const float HalfHeight = 3.6f;
    private const float OffScreen = 31000f;

    // The game's menu colours
    internal static readonly Color PanelFill = new(0.086f, 0.086f, 0.094f, 0.97f);
    internal static readonly Color PanelInner = new(0.15f, 0.15f, 0.165f, 1f);
    internal static readonly Color Outline = new(0.93f, 0.93f, 0.95f, 1f);
    internal static readonly Color OutlineDim = new(0.45f, 0.45f, 0.48f, 1f);
    internal static readonly Color Green = new(0.22f, 0.84f, 0.33f, 1f);
    internal static readonly Color GreenDark = new(0.12f, 0.52f, 0.2f, 1f);
    internal static readonly Color Red = new(0.86f, 0.18f, 0.2f, 1f);
    internal static readonly Color RedDark = new(0.55f, 0.1f, 0.12f, 1f);
    internal static readonly Color Muted = new(0.66f, 0.66f, 0.7f, 1f);
    internal static readonly Color Yellow = new(1f, 0.82f, 0.25f, 1f);

    internal static GameObject? Root { get; private set; }
    internal static Camera? Cam { get; private set; }
    internal static Sprite? Rounded { get; private set; }
    internal static Sprite? Square { get; private set; }
    private static bool _blocky;

    /// <summary>Square or rounded corners for everything built after this (DESIGN on the VISUAL page).</summary>
    internal static void SetBlocky(bool blocky)
    {
        if (blocky == _blocky && Rounded != null)
            return;
        _blocky = blocky;
        if (Root != null)
            Rounded = MakeRoundedSprite(48, blocky ? 3f : 12f);
    }
    internal static Sprite? Circle { get; private set; }

    private static Material? _spriteMaterial;
    private static TMP_FontAsset? _font;
    private static Material? _fontMaterial;
    private static TMP_FontAsset? _boldFont;
    // Barlow Bold reads better than the game's title font at small sizes
    private static TMP_FontAsset? _strongFont;
    internal const float TitleFontMin = 2.4f;

    // From the game's Create Game button
    internal static Sprite? ButtonSprite { get; private set; }
    internal static Sprite? ButtonHoverSprite { get; private set; }
    private static AudioClip? _clickSound;
    private static AudioClip? _hoverSound;
    private static bool _failedOnce;

    internal static float HalfWidth => HalfHeight * Mathf.Max(0.5f, (float)Screen.width / Mathf.Max(1, Screen.height));

    /// <summary>The mouse in this UI's world units (0,0 is the middle of the screen).</summary>
    internal static Vector2 Mouse
    {
        get
        {
            if (Cam == null)
                return new Vector2(-9999f, -9999f);

            var w = Cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 10f));
            return new Vector2(w.x - OffScreen, w.y - OffScreen);
        }
    }

    /// <summary>A screen position in this UI's world units.</summary>
    internal static Vector2 FromScreen(Vector3 screen)
    {
        if (Cam == null)
            return Vector2.zero;

        var w = Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
        return new Vector2(w.x - OffScreen, w.y - OffScreen);
    }

    #region Setup

    /// <summary>
    /// Takes the look and sounds of a game button (the Create Game button), so our buttons match it.
    /// </summary>
    internal static void CaptureTheme(PassiveButton? button)
    {
        if (button == null)
            return;

        try
        {
            if (button.ClickSound != null)
                _clickSound = button.ClickSound;
            if (button.HoverSound != null)
                _hoverSound = button.HoverSound;

            var normal = FirstSprite(button.inactiveSprites);
            var hover = FirstSprite(button.activeSprites);
            if (normal == null)
            {
                var r = button.GetComponent<SpriteRenderer>();
                if (r != null)
                    normal = r.sprite;
            }

            if (normal != null)
            {
                ButtonSprite = normal;
                ButtonHoverSprite = hover != null ? hover : normal;
            }

            if (button.buttonText != null && button.buttonText.font != null)
            {
                _boldFont = button.buttonText.font;
            }

            BAUPlugin.Logger.Log($"Auto Farm look taken from '{button.name}': sprite {(ButtonSprite != null ? ButtonSprite.name : "none")} " +
                $"(border {(ButtonSprite != null ? ButtonSprite.border : Vector4.zero)}), hover {(ButtonHoverSprite != null ? ButtonHoverSprite.name : "none")}, " +
                $"font {(_boldFont != null ? _boldFont.name : "none")}, sounds {(_clickSound != null)}/{(_hoverSound != null)}.", "AutoFarm", logConsole: false);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "AutoFarm");
        }
    }

    private static Sprite? FirstSprite(GameObject? holder)
    {
        if (holder == null)
            return null;

        foreach (var r in holder.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r != null && r.sprite != null)
                return r.sprite;
        }

        return null;
    }

    /// <summary>Makes the root, the camera and the shared sprites. False until the scene has what it needs.</summary>
    internal static bool Ensure()
    {
        if (Root != null)
            return true;

        if (_failedOnce)
            return false;

        try
        {
            if (_spriteMaterial == null)
            {
                foreach (var renderer in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>())
                {
                    if (renderer != null && renderer.sprite != null && renderer.sharedMaterial != null
                        && renderer.sharedMaterial.shader != null && renderer.sharedMaterial.shader.name.Contains("Sprite"))
                    {
                        _spriteMaterial = renderer.sharedMaterial;
                        break;
                    }
                }

                if (_spriteMaterial == null)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader != null)
                        _spriteMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
            }

            if (_font == null)
                PickFont();

            if (_spriteMaterial == null || _font == null)
                return false; // the scene is not ready yet, try again next frame

            Root = new GameObject("AutoFarmUi(BAU)");
            Root.transform.position = new Vector3(OffScreen, OffScreen, 0f);
            UnityEngine.Object.DontDestroyOnLoad(Root);

            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(Root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            Cam = cameraObject.AddComponent<Camera>();
            Cam.orthographic = true;
            Cam.orthographicSize = HalfHeight;
            Cam.clearFlags = CameraClearFlags.Depth;
            Cam.cullingMask = 1 << UiLayer;
            Cam.depth = 510f;
            Cam.nearClipPlane = 0.3f;
            Cam.farClipPlane = 50f;

            Rounded = MakeRoundedSprite(48, _blocky ? 3f : 12f);
            Square = MakeRoundedSprite(16, 0.5f);
            Circle = MakeRoundedSprite(64, 32f);
            return true;
        }
        catch (Exception ex)
        {
            _failedOnce = true;
            BAUPlugin.Logger.Error(ex, "AutoFarm");
            if (Root != null)
                UnityEngine.Object.Destroy(Root);
            Root = null;
            return false;
        }
    }

    // The game's clean menu font (Barlow), not the "Masked" variants that only draw inside a mask
    private static void PickFont()
    {
        try
        {
            var fonts = new List<TMP_FontAsset>();
            foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
            {
                var f = obj != null ? obj.TryCast<TMP_FontAsset>() : null;
                if (f != null)
                    fonts.Add(f);
            }

            foreach (string wanted in new[] { "Barlow-SemiBold SDF", "Barlow-Medium SDF", "Barlow-Regular SDF", "Barlow-Bold SDF" })
            {
                foreach (var f in fonts)
                {
                    if (f != null && f.name.Equals(wanted, StringComparison.OrdinalIgnoreCase))
                    {
                        _font = f;
                        _fontMaterial = f.material;
                        break;
                    }
                }

                if (_font != null)
                    break;
            }

            foreach (var f in fonts)
            {
                if (f != null && f.name.Equals("Barlow-Bold SDF", StringComparison.OrdinalIgnoreCase))
                    _strongFont = f;
            }
            if (_boldFont == null)
                _boldFont = _strongFont;

            if (_font == null)
            {
                foreach (var f in fonts)
                {
                    if (f != null && f.name.IndexOf("Mask", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        _font = f;
                        _fontMaterial = f.material;
                        break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Log($"Could not list fonts: {ex.Message}", "AutoFarm", logConsole: false);
        }
    }

    // A white rounded square, 9-sliced so the corners keep their shape at any size
    private static Sprite MakeRoundedSprite(int size, float radius)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float dx = Mathf.Max(radius - px, 0f, px - (size - radius));
                float dy = Mathf.Max(radius - py, 0f, py - (size - radius));
                float distance = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance)));
            }
        }

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply();
        texture.hideFlags |= HideFlags.HideAndDontSave;

        float b = Mathf.Min(radius + 2f, size / 2f - 1f);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 280f, 0,
            SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }

    #endregion

    #region Building blocks

    internal static GameObject Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        return go;
    }

    internal static SpriteRenderer Box(Transform parent, string name, int order, Color color, Sprite? sprite = null)
    {
        var go = Group(parent, name);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite != null ? sprite : Rounded;
        if (_spriteMaterial != null)
            r.sharedMaterial = _spriteMaterial;
        r.drawMode = SpriteDrawMode.Sliced;
        r.sortingOrder = order;
        r.color = color;
        return r;
    }

    /// <summary>Sizes a box; sprites without 9-slice borders are scaled instead.</summary>
    internal static void SetSize(SpriteRenderer r, Vector2 size)
    {
        var sprite = r.sprite;
        if (sprite != null && sprite.border == Vector4.zero && sprite != Rounded && sprite != Circle)
        {
            r.drawMode = SpriteDrawMode.Simple;
            var b = sprite.bounds.size;
            r.transform.localScale = new Vector3(size.x / Mathf.Max(0.01f, b.x), size.y / Mathf.Max(0.01f, b.y), 1f);
        }
        else
        {
            r.drawMode = SpriteDrawMode.Sliced;
            r.transform.localScale = Vector3.one;
            r.size = size;
        }
    }

    internal static TextMeshPro Text(Transform parent, string name, float size, TextAlignmentOptions align, bool bold = false, int order = 1150)
    {
        var go = Group(parent, name);
        var t = go.AddComponent<TextMeshPro>();
        var boldFont = size < TitleFontMin && _strongFont != null ? _strongFont : _boldFont;
        var font = bold && boldFont != null ? boldFont : _font;
        if (font != null)
        {
            t.font = font;
            t.fontSharedMaterial = bold && boldFont != null ? boldFont.material : (_fontMaterial != null ? _fontMaterial : font.material);
        }
        if (bold && font != null && font == _strongFont)
            size *= 0.92f;

        t.fontSize = size;
        t.alignment = align;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true;
        t.color = Color.white;
        t.sortingOrder = order;
        t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        t.rectTransform.sizeDelta = new Vector2(8f, 0.5f);
        return t;
    }

    internal static void PlayClick()
    {
        try
        {
            if (_clickSound != null && SoundManager.Instance != null)
                SoundManager.Instance.PlaySound(_clickSound, false, 1f, null);
        }
        catch
        {
            // No sound is fine
        }
    }

    internal static void PlayHover()
    {
        try
        {
            if (_hoverSound != null && SoundManager.Instance != null)
                SoundManager.Instance.PlaySound(_hoverSound, false, 1f, null);
        }
        catch
        {
            // No sound is fine
        }
    }

    #endregion
}

/// <summary>Mouse state for one frame, in the coordinates of the panel being updated.</summary>
internal sealed class FarmInput
{
    internal Vector2 Mouse;
    internal bool Down;
    internal bool Held;
    internal bool Up;
    internal bool Used;
}

/// <summary>Something in the menu: it has an area it reacts to.</summary>
internal abstract class FarmWidget
{
    internal GameObject Go = null!;
    internal Vector2 Center;
    internal Vector2 Size;
    internal bool Visible = true;
    /// <summary>In a scrolling page: the card or row this sits on; it shows and hides with it.</summary>
    internal FarmWidget? Owner;

    internal bool Contains(Vector2 p) =>
        Visible && Mathf.Abs(p.x - Center.x) <= Size.x / 2f && Mathf.Abs(p.y - Center.y) <= Size.y / 2f;

    internal void SetVisible(bool visible)
    {
        Visible = visible;
        if (Go != null && Go.activeSelf != visible)
            Go.SetActive(visible);
    }

    internal abstract void Update(FarmInput input);
}

internal sealed class FarmLabel : FarmWidget
{
    internal readonly TextMeshPro Text;
    private readonly Func<string>? _source;

    internal FarmLabel(Transform parent, Vector2 leftCenter, float size, string text, Func<string>? source = null, bool bold = false,
        TextAlignmentOptions align = TextAlignmentOptions.Left, Color? color = null)
    {
        Go = FarmUi.Group(parent, "Label");
        Text = FarmUi.Text(Go.transform, "Text", size, align, bold);
        Text.rectTransform.pivot = align == TextAlignmentOptions.Center ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 0.5f);
        Go.transform.localPosition = new Vector3(leftCenter.x, leftCenter.y, 0f);
        Text.text = text;
        Text.color = color ?? Color.white;
        _source = source;
        Center = leftCenter;
    }

    internal override void Update(FarmInput input)
    {
        if (_source == null)
            return;

        string value = _source();
        if (Text.text != value)
            Text.text = value;
    }
}

/// <summary>A button in the game's style: its Create Game button look, green on hover, the game's sounds.</summary>
internal sealed class FarmButton : FarmWidget
{
    private readonly SpriteRenderer _bg;
    private readonly SpriteRenderer _outline;
    private readonly TextMeshPro _text;
    private readonly Action _onClick;
    private readonly bool _gameSprite;
    private bool _hover;
    private bool _pressed;
    private float _repeatAt;
    internal Color Tint = Color.white;
    internal bool Repeat;
    internal Func<string>? LabelSource;
    internal Func<bool>? Highlighted;

    internal FarmButton(Transform parent, Vector2 center, Vector2 size, string label, Action onClick, float textSize = 1.9f,
        bool useGameSprite = true, Color? tint = null)
    {
        Go = FarmUi.Group(parent, "Button");
        Go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        Center = center;
        Size = size;
        _onClick = onClick;
        if (tint.HasValue)
            Tint = tint.Value;

        _gameSprite = useGameSprite && FarmUi.ButtonSprite != null;
        _outline = FarmUi.Box(Go.transform, "Outline", 1100, FarmUi.Outline);
        _outline.transform.localPosition = new Vector3(0f, 0f, 0.02f);
        FarmUi.SetSize(_outline, size);
        _outline.gameObject.SetActive(!_gameSprite);

        _bg = FarmUi.Box(Go.transform, "Fill", 1101, FarmUi.PanelInner, _gameSprite ? FarmUi.ButtonSprite : null);
        _bg.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        FarmUi.SetSize(_bg, _gameSprite ? size : size - new Vector2(0.05f, 0.05f));

        _text = FarmUi.Text(Go.transform, "Text", textSize, TextAlignmentOptions.Center, true, 1102);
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
        bool lit = _hover || (Highlighted != null && Highlighted());
        if (_gameSprite)
        {
            var sprite = lit && FarmUi.ButtonHoverSprite != null ? FarmUi.ButtonHoverSprite : FarmUi.ButtonSprite;
            if (_bg.sprite != sprite)
            {
                _bg.sprite = sprite;
                FarmUi.SetSize(_bg, Size);
            }

            _bg.color = _pressed ? Tint * 0.8f : Tint;
            _text.color = lit ? FarmUi.Green : Color.white;
            if (Tint != Color.white)
                _text.color = Color.white;
        }
        else
        {
            _outline.color = lit ? FarmUi.Green : FarmUi.Outline;
            _bg.color = Tint != Color.white ? (_pressed ? Tint * 0.8f : Tint) : (_pressed ? FarmUi.GreenDark : FarmUi.PanelInner);
            _text.color = lit && Tint == Color.white ? FarmUi.Green : Color.white;
        }
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;

        if (LabelSource != null)
            SetLabel(LabelSource());

        bool over = !input.Used && Contains(input.Mouse);
        if (over && !_hover)
            FarmUi.PlayHover();
        _hover = over;

        if (over && input.Down)
        {
            input.Used = true;
            _pressed = true;
            FarmUi.PlayClick();
            _onClick();
            _repeatAt = Time.realtimeSinceStartup + 0.45f;
        }
        else if (_pressed && input.Held && over && Repeat && Time.realtimeSinceStartup >= _repeatAt)
        {
            _onClick();
            _repeatAt = Time.realtimeSinceStartup + 0.06f;
        }

        if (!input.Held)
            _pressed = false;

        if (over)
            input.Used = true;

        Apply();
    }
}

/// <summary>A check box with its label, like the toggles in the game's settings.</summary>
internal sealed class FarmToggle : FarmWidget
{
    private readonly SpriteRenderer _box;
    private readonly SpriteRenderer _fill;
    private readonly SpriteRenderer _check;
    private readonly TextMeshPro _label;
    private readonly Func<bool> _get;
    private readonly Action<bool> _set;
    private bool _hover;

    internal FarmToggle(Transform parent, Vector2 leftCenter, float width, string label, Func<bool> get, Action<bool> set)
    {
        Go = FarmUi.Group(parent, "Toggle");
        Go.transform.localPosition = new Vector3(leftCenter.x, leftCenter.y, 0f);
        Center = new Vector2(leftCenter.x + width / 2f, leftCenter.y);
        Size = new Vector2(width, 0.36f);
        _get = get;
        _set = set;

        const float box = 0.3f;
        _box = FarmUi.Box(Go.transform, "Box", 1100, FarmUi.Outline);
        _box.transform.localPosition = new Vector3(box / 2f, 0f, 0.02f);
        FarmUi.SetSize(_box, new Vector2(box, box));
        _fill = FarmUi.Box(Go.transform, "Fill", 1101, FarmUi.PanelInner);
        _fill.transform.localPosition = new Vector3(box / 2f, 0f, 0.01f);
        FarmUi.SetSize(_fill, new Vector2(box - 0.05f, box - 0.05f));
        _check = FarmUi.Box(Go.transform, "Check", 1102, FarmUi.Green);
        _check.transform.localPosition = new Vector3(box / 2f, 0f, 0f);
        FarmUi.SetSize(_check, new Vector2(box - 0.12f, box - 0.12f));

        _label = FarmUi.Text(Go.transform, "Text", 1.75f, TextAlignmentOptions.Left);
        _label.rectTransform.pivot = new Vector2(0f, 0.5f);
        _label.transform.localPosition = new Vector3(box + 0.12f, 0f, 0f);
        _label.text = label;
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;

        bool over = !input.Used && Contains(input.Mouse);
        if (over && !_hover)
            FarmUi.PlayHover();
        _hover = over;

        if (over && input.Down)
        {
            input.Used = true;
            FarmUi.PlayClick();
            _set(!_get());
        }

        if (over)
            input.Used = true;

        bool on = _get();
        if (_check.gameObject.activeSelf != on)
            _check.gameObject.SetActive(on);
        _box.color = over ? FarmUi.Green : FarmUi.Outline;
        _label.color = over ? FarmUi.Green : Color.white;
    }
}

/// <summary>
/// A number with − and + buttons, like the game's number settings. Hold to repeat, Shift for big steps.
/// With an edit action the number itself can be clicked and typed: the first digit replaces it, Enter or a
/// click elsewhere saves, Esc cancels.
/// </summary>
internal sealed class FarmStepper : FarmWidget
{
    /// <summary>The stepper whose number is being typed, if any.</summary>
    internal static FarmStepper? Editing { get; private set; }

    private const float Btn = 0.32f;
    private const float ValueWidth = 1.05f;
    private const int MaxDigits = 9;

    private readonly FarmButton _minus;
    private readonly FarmButton _plus;
    private readonly TextMeshPro _value;
    private readonly TextMeshPro _label;
    private readonly Func<string> _show;
    private readonly Action<string>? _edit;
    private readonly SpriteRenderer? _outline;
    private readonly SpriteRenderer? _fill;
    private readonly float _valueCenter;
    private string _typed = "";
    private bool _fresh;
    private bool _hover;

    internal FarmStepper(Transform parent, Vector2 leftCenter, float width, string label, Func<string> show, Action<int> step,
        Action<string>? edit = null)
    {
        Go = FarmUi.Group(parent, "Stepper");
        Go.transform.localPosition = new Vector3(leftCenter.x, leftCenter.y, 0f);
        Center = new Vector2(leftCenter.x + width / 2f, leftCenter.y);
        Size = new Vector2(width, 0.38f);
        _show = show;
        _edit = edit;

        _label = FarmUi.Text(Go.transform, "Label", 1.75f, TextAlignmentOptions.Left);
        _label.rectTransform.pivot = new Vector2(0f, 0.5f);
        _label.transform.localPosition = Vector3.zero;
        _label.text = label;

        float right = width;
        _valueCenter = right - Btn - ValueWidth / 2f;
        _plus = new FarmButton(Go.transform, new Vector2(right - Btn / 2f, 0f), new Vector2(Btn, Btn), "+", () => step(Big() ? 10 : 1), 2.9f, false) { Repeat = true };
        _value = FarmUi.Text(Go.transform, "Value", 1.8f, TextAlignmentOptions.Center, true);
        _value.transform.localPosition = new Vector3(_valueCenter, 0f, 0f);
        _minus = new FarmButton(Go.transform, new Vector2(right - Btn - ValueWidth - Btn / 2f, 0f), new Vector2(Btn, Btn), "−", () => step(Big() ? -10 : -1), 2.2f, false) { Repeat = true };

        if (edit != null)
        {
            // A box around the number, shown while it is hovered or typed in
            _outline = FarmUi.Box(Go.transform, "ValueOutline", 1100, FarmUi.Outline);
            _outline.transform.localPosition = new Vector3(_valueCenter, 0f, 0.02f);
            FarmUi.SetSize(_outline, new Vector2(ValueWidth - 0.08f, 0.32f));
            _fill = FarmUi.Box(Go.transform, "ValueFill", 1101, FarmUi.PanelInner);
            _fill.transform.localPosition = new Vector3(_valueCenter, 0f, 0.01f);
            FarmUi.SetSize(_fill, new Vector2(ValueWidth - 0.13f, 0.27f));
            _outline.gameObject.SetActive(false);
            _fill.gameObject.SetActive(false);
        }
    }

    private static bool Big() => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

    /// <summary>Ends typing. Saves what was typed unless <paramref name="save"/> is false.</summary>
    internal static void StopEditing(bool save = true)
    {
        var editing = Editing;
        Editing = null;
        if (editing != null && save && editing._typed.Length > 0 && !editing._fresh)
            editing._edit!(editing._typed);
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
        {
            if (Editing == this)
                StopEditing(false);
            return;
        }

        var local = new FarmInput { Mouse = input.Mouse - Center + new Vector2(Size.x / 2f, 0f), Down = input.Down, Held = input.Held, Up = input.Up, Used = input.Used };

        if (_edit != null)
        {
            bool over = !local.Used && Mathf.Abs(local.Mouse.x - _valueCenter) <= ValueWidth / 2f && Mathf.Abs(local.Mouse.y) <= 0.17f;
            if (over && !_hover)
                FarmUi.PlayHover();
            _hover = over;

            if (local.Down)
            {
                if (over)
                {
                    if (Editing != this)
                    {
                        FarmTextField.Unfocus();
                        StopEditing();
                        Editing = this;
                        _typed = new string(_show().Where(char.IsDigit).ToArray());
                        _fresh = true;
                        FarmUi.PlayClick();
                    }
                }
                else if (Editing == this)
                {
                    StopEditing();
                }
            }

            if (over)
                local.Used = true;
        }

        _plus.Update(local);
        _minus.Update(local);
        input.Used |= local.Used;

        if (Editing == this)
            ReadKeys();

        bool editing = Editing == this;
        string v;
        if (editing)
        {
            string cursor = (int)(Time.realtimeSinceStartup * 2f) % 2 == 0 ? "<color=#3EE07A>|</color>" : " ";
            v = _fresh && _typed.Length > 0 ? $"<mark=#3EE07A55>{_typed}</mark>{cursor}" : _typed + cursor;
        }
        else
        {
            v = _show();
        }

        if (_value.text != v)
            _value.text = v;

        if (_outline != null && _fill != null)
        {
            bool box = editing || _hover;
            if (_outline.gameObject.activeSelf != box)
            {
                _outline.gameObject.SetActive(box);
                _fill.gameObject.SetActive(box);
            }
            _outline.color = editing ? FarmUi.Green : FarmUi.OutlineDim;
            _value.color = _hover && !editing ? FarmUi.Green : Color.white;
        }
    }

    private void ReadKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            StopEditing(false);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            StopEditing();
            FarmUi.PlayClick();
            return;
        }

        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        if (ctrl && Input.GetKeyDown(KeyCode.V))
        {
            foreach (char c in GUIUtility.systemCopyBuffer ?? "")
                Add(c);
            return;
        }

        foreach (char c in Input.inputString)
        {
            if (c == '\b')
            {
                if (_fresh)
                    _typed = "";
                else if (_typed.Length > 0)
                    _typed = _typed[..^1];
                _fresh = false;
            }
            else
            {
                Add(c);
            }
        }
    }

    private void Add(char c)
    {
        if (!char.IsDigit(c))
            return;

        if (_fresh)
        {
            _typed = "";
            _fresh = false;
        }

        if (_typed.Length < MaxDigits)
            _typed += c;
    }
}

/// <summary>A slider like the game's volume sliders: drag the knob or click the track.</summary>
internal sealed class FarmSlider : FarmWidget
{
    private readonly SpriteRenderer _track;
    private readonly SpriteRenderer _fill;
    private readonly SpriteRenderer _knob;
    private readonly TextMeshPro _label;
    private readonly TextMeshPro _value;
    private readonly float _min;
    private readonly float _max;
    private readonly float _stepSize;
    private readonly Func<float> _get;
    private readonly Action<float> _set;
    private readonly Func<float, string> _format;
    private readonly float _trackLeft;
    private readonly float _trackWidth;
    private bool _dragging;
    private bool _hover;

    internal FarmSlider(Transform parent, Vector2 leftCenter, float width, string label, float min, float max, float stepSize,
        Func<float> get, Action<float> set, Func<float, string> format)
    {
        Go = FarmUi.Group(parent, "Slider");
        Go.transform.localPosition = new Vector3(leftCenter.x, leftCenter.y, 0f);
        Center = new Vector2(leftCenter.x + width / 2f, leftCenter.y);
        Size = new Vector2(width, 0.4f);
        _min = min;
        _max = max;
        _stepSize = stepSize;
        _get = get;
        _set = set;
        _format = format;

        _label = FarmUi.Text(Go.transform, "Label", 1.75f, TextAlignmentOptions.Left);
        _label.rectTransform.pivot = new Vector2(0f, 0.5f);
        _label.text = label;

        const float valueWidth = 0.7f;
        _trackWidth = Mathf.Min(1.9f, width * 0.45f);
        _trackLeft = width - valueWidth - _trackWidth - 0.1f;

        _track = FarmUi.Box(Go.transform, "Track", 1100, FarmUi.OutlineDim);
        _track.transform.localPosition = new Vector3(_trackLeft + _trackWidth / 2f, 0f, 0.02f);
        FarmUi.SetSize(_track, new Vector2(_trackWidth, 0.09f));
        _fill = FarmUi.Box(Go.transform, "Fill", 1101, FarmUi.Green);
        _knob = FarmUi.Box(Go.transform, "Knob", 1102, Color.white, FarmUi.Circle);
        FarmUi.SetSize(_knob, new Vector2(0.24f, 0.24f));

        _value = FarmUi.Text(Go.transform, "Value", 1.75f, TextAlignmentOptions.Right, true);
        _value.rectTransform.pivot = new Vector2(1f, 0.5f);
        _value.transform.localPosition = new Vector3(width, 0f, 0f);
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;

        var p = input.Mouse - Center + new Vector2(Size.x / 2f, 0f); // 0 = left edge of the row
        bool overTrack = !input.Used && p.x >= _trackLeft - 0.15f && p.x <= _trackLeft + _trackWidth + 0.15f && Mathf.Abs(p.y) <= 0.2f;
        if (overTrack && !_hover)
            FarmUi.PlayHover();
        _hover = overTrack;

        if (overTrack && input.Down)
        {
            _dragging = true;
            FarmUi.PlayClick();
        }

        if (!input.Held)
            _dragging = false;

        if (_dragging)
        {
            input.Used = true;
            float t = Mathf.Clamp01((p.x - _trackLeft) / _trackWidth);
            float v = _min + t * (_max - _min);
            v = Mathf.Round(v / _stepSize) * _stepSize;
            if (!Mathf.Approximately(v, _get()))
                _set(v);
        }
        else if (overTrack)
        {
            input.Used = true;
        }

        float value = Mathf.Clamp(_get(), _min, _max);
        float k = (_max - _min) > 0f ? (value - _min) / (_max - _min) : 0f;
        float knobX = _trackLeft + k * _trackWidth;
        _knob.transform.localPosition = new Vector3(knobX, 0f, 0f);
        _knob.color = _hover || _dragging ? FarmUi.Green : Color.white;
        float fillWidth = Mathf.Max(0.09f, k * _trackWidth);
        _fill.transform.localPosition = new Vector3(_trackLeft + fillWidth / 2f, 0f, 0.01f);
        FarmUi.SetSize(_fill, new Vector2(fillWidth, 0.09f));

        string text = _format(value);
        if (_value.text != text)
            _value.text = text;
    }
}

/// <summary>A text box for the server IP. Click it, type, Enter to keep, Esc to cancel, Ctrl+V pastes.</summary>
internal sealed class FarmTextField : FarmWidget
{
    internal static FarmTextField? Focused { get; private set; }

    private readonly SpriteRenderer _outline;
    private readonly SpriteRenderer _bg;
    private readonly TextMeshPro _text;
    private readonly TextMeshPro _label;
    private readonly Func<string> _get;
    private readonly Action<string> _set;
    private readonly Func<char, bool> _allowed;
    private readonly int _maxLength;
    private readonly float _boxLeft;
    private readonly float _boxWidth;
    private string _editing = "";
    private bool _hover;

    internal FarmTextField(Transform parent, Vector2 leftCenter, float width, string label, float boxWidth, Func<string> get, Action<string> set,
        Func<char, bool> allowed, int maxLength)
    {
        Go = FarmUi.Group(parent, "TextField");
        Go.transform.localPosition = new Vector3(leftCenter.x, leftCenter.y, 0f);
        Center = new Vector2(leftCenter.x + width / 2f, leftCenter.y);
        Size = new Vector2(width, 0.4f);
        _get = get;
        _set = set;
        _allowed = allowed;
        _maxLength = maxLength;
        _boxWidth = boxWidth;
        _boxLeft = width - boxWidth;

        _label = FarmUi.Text(Go.transform, "Label", 1.75f, TextAlignmentOptions.Left);
        _label.rectTransform.pivot = new Vector2(0f, 0.5f);
        _label.text = label;

        _outline = FarmUi.Box(Go.transform, "Outline", 1100, FarmUi.Outline);
        _outline.transform.localPosition = new Vector3(_boxLeft + boxWidth / 2f, 0f, 0.02f);
        FarmUi.SetSize(_outline, new Vector2(boxWidth, 0.34f));
        _bg = FarmUi.Box(Go.transform, "Fill", 1101, FarmUi.PanelInner);
        _bg.transform.localPosition = new Vector3(_boxLeft + boxWidth / 2f, 0f, 0.01f);
        FarmUi.SetSize(_bg, new Vector2(boxWidth - 0.05f, 0.29f));

        _text = FarmUi.Text(Go.transform, "Value", 1.8f, TextAlignmentOptions.Left);
        _text.rectTransform.pivot = new Vector2(0f, 0.5f);
        _text.transform.localPosition = new Vector3(_boxLeft + 0.1f, 0f, 0f);
    }

    internal static void Unfocus()
    {
        if (Focused != null)
            Focused.Commit();
        Focused = null;
    }

    private void Commit()
    {
        if (_editing.Length > 0)
            _set(_editing);
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
        {
            if (Focused == this)
                Focused = null;
            return;
        }

        var p = input.Mouse - Center + new Vector2(Size.x / 2f, 0f);
        bool over = !input.Used && p.x >= _boxLeft && p.x <= _boxLeft + _boxWidth && Mathf.Abs(p.y) <= 0.17f;
        if (over && !_hover)
            FarmUi.PlayHover();
        _hover = over;

        if (input.Down)
        {
            if (over)
            {
                input.Used = true;
                if (Focused != this)
                {
                    Unfocus();
                    FarmStepper.StopEditing();
                    Focused = this;
                    _editing = _get();
                    FarmUi.PlayClick();
                }
            }
            else if (Focused == this)
            {
                Unfocus();
            }
        }

        if (over)
            input.Used = true;

        if (Focused == this)
            ReadKeys();

        string shown = Focused == this
            ? _editing + ((int)(Time.realtimeSinceStartup * 2f) % 2 == 0 ? "<color=#3EE07A>|</color>" : " ")
            : _get();
        if (_text.text != shown)
            _text.text = shown;
        _outline.color = Focused == this || over ? FarmUi.Green : FarmUi.Outline;
    }

    private void ReadKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Focused = null;
            return;
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Unfocus();
            FarmUi.PlayClick();
            return;
        }

        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        if (ctrl && Input.GetKeyDown(KeyCode.V))
        {
            foreach (char c in GUIUtility.systemCopyBuffer ?? "")
                Add(c);
            return;
        }

        foreach (char c in Input.inputString)
        {
            if (c == '\b')
            {
                if (_editing.Length > 0)
                    _editing = _editing[..^1];
            }
            else if (c != '\n' && c != '\r')
            {
                Add(c);
            }
        }
    }

    private void Add(char c)
    {
        if (_editing.Length < _maxLength && _allowed(c))
            _editing += c;
    }
}

/// <summary>A progress bar in the game's task bar colours, with text on it.</summary>
internal sealed class FarmProgressBar : FarmWidget
{
    private readonly SpriteRenderer _fill;
    private readonly TextMeshPro _text;
    private readonly Func<float> _value;
    private readonly Func<string> _label;

    internal FarmProgressBar(Transform parent, Vector2 leftCenter, float width, Func<float> value, Func<string> label)
    {
        Go = FarmUi.Group(parent, "Progress");
        Go.transform.localPosition = new Vector3(leftCenter.x, leftCenter.y, 0f);
        Center = new Vector2(leftCenter.x + width / 2f, leftCenter.y);
        Size = new Vector2(width, 0.34f);
        _value = value;
        _label = label;

        var outline = FarmUi.Box(Go.transform, "Outline", 1100, FarmUi.Outline);
        outline.transform.localPosition = new Vector3(width / 2f, 0f, 0.03f);
        FarmUi.SetSize(outline, Size);
        var bg = FarmUi.Box(Go.transform, "Back", 1101, new Color(0.2f, 0.2f, 0.22f, 1f));
        bg.transform.localPosition = new Vector3(width / 2f, 0f, 0.02f);
        FarmUi.SetSize(bg, Size - new Vector2(0.05f, 0.05f));
        _fill = FarmUi.Box(Go.transform, "Fill", 1102, FarmUi.Green);
        _text = FarmUi.Text(Go.transform, "Text", 1.7f, TextAlignmentOptions.Center, true, 1103);
        _text.transform.localPosition = new Vector3(width / 2f, 0f, 0f);
    }

    internal override void Update(FarmInput input)
    {
        if (!Visible)
            return;

        float v = Mathf.Clamp01(_value());
        float inner = Size.x - 0.05f;
        float w = Mathf.Max(0.001f, inner * v);
        _fill.gameObject.SetActive(v > 0.005f);
        _fill.transform.localPosition = new Vector3(0.025f + w / 2f, 0f, 0.01f);
        FarmUi.SetSize(_fill, new Vector2(w, Size.y - 0.05f));
        string t = _label();
        if (_text.text != t)
            _text.text = t;
    }
}
