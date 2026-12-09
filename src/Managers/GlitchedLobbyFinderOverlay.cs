using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// The Find GL status panel: a small rounded panel at the top of the screen, styled like the game's own
/// panels (dark fill, light border, the game's menu font). It shows the attempt, what the search is doing,
/// the verdict on the XP screen, and a STOP button (or press F8). When a glitched lobby is found it turns
/// green and stays until you press OK.
///
/// The game's build has no IMGUI, so this is drawn with the game's own text and sprite objects, by a small
/// camera of its own that only sees this panel.
/// </summary>
internal static class GlitchedLobbyFinderOverlay
{
    private const int UiLayer = 5;
    private const float HalfHeight = 3f;
    private const float OffScreen = 30000f;
    private const KeyCode StopKey = KeyCode.F8;

    // Layout, in camera units (the screen is 6 units tall)
    // Distance from the top of the screen in the lobby and in a game (under the lobby timer)
    private const float TopGap = 0.86f;
    // In the menus the panel sits in the empty middle of the game's top bar
    private const float MenuTopGap = 0.08f;
    private const float PadX = 0.16f;
    private const float PadY = 0.1f;
    private const float HeaderLine = 0.17f;
    private const float StatusLine = 0.22f;
    private const float LineGap = 0.03f;
    private const float Border = 0.022f;
    private const float ButtonGap = 0.24f;
    private const float ButtonPadX = 0.12f;
    private const float ButtonHeight = 0.3f;

    private static readonly Color Fill = new(0.14f, 0.14f, 0.15f, 0.96f);
    private static readonly Color BorderGrey = new(0.80f, 0.80f, 0.82f, 1f);
    private static readonly Color BorderGreen = new(0.24f, 0.88f, 0.48f, 1f);
    private static readonly Color StopRed = new(0.86f, 0.22f, 0.24f, 1f);
    private static readonly Color OkGrey = new(0.34f, 0.34f, 0.36f, 1f);

    private const string Accent = "#2FE0B4";
    private const string Muted = "#A8A8A8";
    private const string Green = "#3EE07A";
    private const string Amber = "#FFC44D";

    private static GameObject? _root;
    private static Camera? _camera;
    private static TextMeshPro? _header;
    private static TextMeshPro? _status;
    private static TextMeshPro? _buttonText;
    private static SpriteRenderer? _border;
    private static SpriteRenderer? _fill;
    private static SpriteRenderer? _button;
    private static Sprite? _rounded;
    private static bool _failedOnce;
    private static string _lastLayoutKey = "";

    private enum Anchor { Game, Menu, EndScreen }
    private static Anchor _anchor = Anchor.Game;
    private static float _nextAnchorCheck;

    // Where the panel goes depends on the screen, so it never covers the game's own titles and buttons
    private static Anchor CurrentAnchor()
    {
        if (Time.realtimeSinceStartup < _nextAnchorCheck)
            return _anchor;

        _nextAnchorCheck = Time.realtimeSinceStartup + 0.4f;
        try
        {
            if (UnityEngine.Object.FindObjectOfType<EndGameManager>() != null)
                _anchor = Anchor.EndScreen;
            else if (UnityEngine.Object.FindObjectOfType<MainMenuManager>() != null)
                _anchor = Anchor.Menu;
            else
                _anchor = Anchor.Game;
        }
        catch
        {
            _anchor = Anchor.Game;
        }

        return _anchor;
    }

    /// <summary>
    /// Called every frame by the runner.
    /// </summary>
    internal static void Update()
    {
        if (!GlitchedLobbyFinder.OverlayVisible)
        {
            if (_root != null && _root.activeSelf)
                _root.SetActive(false);
            return;
        }

        if (_root == null && !Create())
            return;

        if (!_root!.activeSelf)
        {
            _root.SetActive(true);
            _lastLayoutKey = "";
        }

        SetTexts();
        Layout();
        HandleInput();
    }

    #region Building

    private static bool Create()
    {
        if (_failedOnce)
            return false;

        try
        {
            TextMeshPro? reference = null;
            foreach (var candidate in UnityEngine.Object.FindObjectsOfType<TextMeshPro>())
            {
                if (candidate == null || candidate.font == null || candidate.fontSharedMaterial == null)
                    continue;

                if (candidate.fontSharedMaterial.name.IndexOf("Mask", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                reference = candidate;
                break;
            }

            Material? spriteMaterial = null;
            foreach (var renderer in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>())
            {
                if (renderer != null && renderer.sprite != null && renderer.sharedMaterial != null)
                {
                    spriteMaterial = renderer.sharedMaterial;
                    break;
                }
            }

            if (reference == null || spriteMaterial == null)
                return false; // nothing in this scene yet, try again next frame

            var font = PickFont(reference);

            _root = new GameObject("GlitchedLobbyFinderOverlay(BAU)");
            _root.transform.position = new Vector3(OffScreen, OffScreen, 0f);
            UnityEngine.Object.DontDestroyOnLoad(_root);

            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(_root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = HalfHeight;
            _camera.clearFlags = CameraClearFlags.Depth;
            _camera.cullingMask = 1 << UiLayer;
            _camera.depth = 500f;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 50f;

            _rounded = MakeRoundedSprite();
            _border = CreateSprite("Border", spriteMaterial, 900);
            _fill = CreateSprite("Fill", spriteMaterial, 901);
            _button = CreateSprite("Button", spriteMaterial, 902);

            _header = CreateText("Header", font, reference, 1.55f, new Vector2(0f, 1f), TextAlignmentOptions.TopLeft);
            _status = CreateText("Status", font, reference, 2.1f, new Vector2(0f, 1f), TextAlignmentOptions.TopLeft);
            _buttonText = CreateText("ButtonText", font, reference, 1.8f, new Vector2(0.5f, 0.5f), TextAlignmentOptions.Center);

            BAUPlugin.Logger.Log($"Find GL status panel created (font '{(font != null ? font.name : reference.font.name)}').", "GLFinder", logConsole: false);
            return true;
        }
        catch (Exception ex)
        {
            _failedOnce = true;
            BAUPlugin.Logger.Error(ex, "GLFinder");
            if (_root != null)
                UnityEngine.Object.Destroy(_root);
            _root = null;
            return false;
        }
    }

    // The game's clean menu font (the one used in its settings panels), if it is loaded
    private static TMP_FontAsset? PickFont(TextMeshPro reference)
    {
        try
        {
            var fonts = new List<TMP_FontAsset>();
            var names = new List<string>();
            foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
            {
                var f = obj != null ? obj.TryCast<TMP_FontAsset>() : null;
                if (f == null)
                    continue;

                fonts.Add(f);
                names.Add(f.name);
            }

            BAUPlugin.Logger.Log($"Fonts loaded: {string.Join(", ", names)}", "GLFinder", logConsole: false);

            // The "Masked" variants only draw inside a mask, so they would be invisible here
            foreach (string wanted in new[] { "Barlow-SemiBold SDF", "Barlow-Bold SDF", "Barlow-Medium SDF", "Barlow-Regular SDF" })
            {
                foreach (var f in fonts)
                {
                    if (f != null && f.name.Equals(wanted, StringComparison.OrdinalIgnoreCase))
                        return f;
                }
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Log($"Could not list fonts: {ex.Message}", "GLFinder", logConsole: false);
        }

        return null;
    }

    private static SpriteRenderer CreateSprite(string name, Material material, int order)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(_root!.transform, false);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = _rounded;
        renderer.sharedMaterial = material;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static TextMeshPro CreateText(string name, TMP_FontAsset? font, TextMeshPro reference, float size, Vector2 pivot, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(_root!.transform, false);

        var text = go.AddComponent<TextMeshPro>();
        if (font != null)
        {
            text.font = font;
            text.fontSharedMaterial = font.material;
        }
        else
        {
            text.font = reference.font;
            text.fontSharedMaterial = reference.fontSharedMaterial;
        }

        text.fontSize = size;
        text.alignment = alignment;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.richText = true;
        text.color = Color.white;
        text.sortingOrder = 1000;
        text.rectTransform.pivot = pivot;
        text.rectTransform.sizeDelta = new Vector2(12f, 1f);
        return text;
    }

    // A white rounded square, drawn 9-sliced so the corners keep their shape at any panel size
    private static Sprite MakeRoundedSprite()
    {
        const int size = 48;
        const float radius = 14f;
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
                float alpha = Mathf.Clamp01(0.5f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply();
        texture.hideFlags |= HideFlags.HideAndDontSave;

        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 280f, 0,
            SpriteMeshType.FullRect, new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }

    #endregion

    #region Content

    private static bool Found => GlitchedLobbyFinder.ShowFoundBanner && !string.IsNullOrEmpty(GlitchedLobbyFinder.FoundCode);

    private static void SetTexts()
    {
        if (_header == null || _status == null || _buttonText == null)
            return;

        string header;
        string status;
        string button;

        if (Found)
        {
            header = $"<color={Green}><b>GLITCHED LOBBY FOUND</b></color>";
            status = $"Code <b>{GlitchedLobbyFinder.FoundCode}</b>  <color={Muted}>{GlitchedLobbyFinder.FoundDetail}</color>";
            button = "<b>OK</b>";
        }
        else
        {
            string head = GlitchedLobbyFinder.Head;
            header = $"<color={Accent}><b>FIND GL</b></color>" + (string.IsNullOrEmpty(head) ? "" : $"  <color={Muted}>{head}</color>");

            status = GlitchedLobbyFinder.Status;
            var verdict = GlitchedLobbyFinder.StatusVerdict;
            if (verdict == FinderVerdict.Glitched)
                status = $"<color={Green}>{status}</color>";
            else if (verdict == FinderVerdict.Inconclusive)
                status = $"<color={Amber}>{status}</color>";

            button = GlitchedLobbyFinder.Running ? $"<b>STOP</b> <size=75%><alpha=#B4>{StopKey}</size>" : "";
        }

        if (_header.text != header)
            _header.text = header;
        if (_status.text != status)
            _status.text = status;
        if (_buttonText.text != button)
            _buttonText.text = button;
    }

    #endregion

    #region Layout and input

    private static float Width(TextMeshPro text)
    {
        if (string.IsNullOrEmpty(text.text))
            return 0f;

        text.ForceMeshUpdate();
        return Mathf.Max(0f, text.textBounds.size.x);
    }

    private static void Layout()
    {
        if (_header == null || _status == null || _buttonText == null || _border == null || _fill == null || _button == null)
            return;

        var anchor = CurrentAnchor();
        string key = _header.text + "|" + _status.text + "|" + _buttonText.text + "|" + Screen.width + "x" + Screen.height + "|" + anchor;
        if (key == _lastLayoutKey)
            return;
        _lastLayoutKey = key;

        float textWidth = Mathf.Max(Width(_header), Width(_status));
        bool hasButton = !string.IsNullOrEmpty(_buttonText.text);
        float buttonWidth = hasButton ? Width(_buttonText) + ButtonPadX * 2f : 0f;

        float width = PadX + textWidth + (hasButton ? ButtonGap + buttonWidth : 0f) + PadX;
        float height = PadY + HeaderLine + LineGap + StatusLine + PadY;

        float halfScreenWidth = HalfHeight * Mathf.Max(0.5f, (float)Screen.width / Mathf.Max(1, Screen.height));
        float top;
        float cx;
        switch (anchor)
        {
            case Anchor.EndScreen:
                top = HalfHeight - MenuTopGap;
                cx = 0f;
                break;
            case Anchor.Menu:
                top = HalfHeight - MenuTopGap;
                cx = 0f;
                break;
            default:
                top = HalfHeight - TopGap;
                cx = 0f;
                break;
        }

        float centerY = top - height / 2f;
        float left = cx - width / 2f;

        _border.transform.localPosition = new Vector3(cx, centerY, 0.3f);
        _border.size = new Vector2(width, height);
        _border.color = Found ? BorderGreen : BorderGrey;

        _fill.transform.localPosition = new Vector3(cx, centerY, 0.2f);
        _fill.size = new Vector2(width - Border * 2f, height - Border * 2f);
        _fill.color = Fill;

        _header.transform.localPosition = new Vector3(left + PadX, top - PadY + 0.02f, 0f);
        _status.transform.localPosition = new Vector3(left + PadX, top - PadY - HeaderLine - LineGap + 0.02f, 0f);

        _button.gameObject.SetActive(hasButton);
        _buttonText.gameObject.SetActive(hasButton);
        if (hasButton)
        {
            float buttonX = cx + width / 2f - PadX - buttonWidth / 2f;
            _button.transform.localPosition = new Vector3(buttonX, centerY, 0.1f);
            _button.size = new Vector2(buttonWidth, ButtonHeight);
            _button.color = Found ? OkGrey : StopRed;
            _buttonText.transform.localPosition = new Vector3(buttonX, centerY, 0f);
        }
    }

    private static void HandleInput()
    {
        if (GlitchedLobbyFinder.Running && Input.GetKeyDown(StopKey))
        {
            GlitchedLobbyFinder.Stop("Stopped by you (F8).");
            return;
        }

        if (!Input.GetMouseButtonDown(0) || _camera == null || _button == null || !_button.gameObject.activeSelf)
            return;

        var world = _camera.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 10f));
        var bounds = _button.bounds;
        bounds.Expand(new Vector3(0.08f, 0.08f, 100f));

        if (!bounds.Contains(new Vector3(world.x, world.y, bounds.center.z)))
            return;

        if (Found)
            GlitchedLobbyFinder.ShowFoundBanner = false;
        else if (GlitchedLobbyFinder.Running)
            GlitchedLobbyFinder.Stop("Stopped by you.");
    }

    #endregion
}
