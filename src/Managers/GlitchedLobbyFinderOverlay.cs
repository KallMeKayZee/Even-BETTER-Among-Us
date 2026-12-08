using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// The status box of the Find GL search: what it is doing right now, the glitched code when it finds one,
/// and a STOP button (click it, or press F8). It stays on screen in every scene.
///
/// The game's build has no IMGUI, so this is made from the same text objects the game uses, drawn by its own
/// small camera that only sees this box.
/// </summary>
internal static class GlitchedLobbyFinderOverlay
{
    private const int UiLayer = 5;
    private const float HalfHeight = 3f;
    private const float Margin = 0.25f;
    private const float OffScreen = 30000f;
    private const KeyCode StopKey = KeyCode.F8;

    private static GameObject? _root;
    private static Camera? _camera;
    private static TextMeshPro? _info;
    private static TextMeshPro? _action;
    private static SpriteRenderer? _infoBack;
    private static SpriteRenderer? _actionBack;
    private static Sprite? _backSprite;
    private static bool _dirty;
    private static bool _failedOnce;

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
            _root.SetActive(true);

        Layout();
        SetTexts();
        FitBackings();
        HandleInput();
    }

    // A dark box behind each text so it can be read on top of anything the game draws
    private static void CreateBackings()
    {
        try
        {
            Material? material = null;
            foreach (var renderer in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>())
            {
                if (renderer != null && renderer.sprite != null && renderer.sharedMaterial != null)
                {
                    material = renderer.sharedMaterial;
                    break;
                }
            }

            if (material == null)
                return;

            var texture = Texture2D.whiteTexture;
            _backSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            _infoBack = CreateBacking("InfoBack", material);
            _actionBack = CreateBacking("ActionBack", material);
            BAUPlugin.Logger.Log($"Find GL status box backing uses material '{material.name}' (shader '{material.shader.name}').", "GLFinder", logConsole: false);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Log($"Find GL status box has no backing: {ex.Message}", "GLFinder", logConsole: false);
            _infoBack = null;
            _actionBack = null;
        }
    }

    private static SpriteRenderer CreateBacking(string name, Material material)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(_root!.transform, false);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = _backSprite;
        renderer.sharedMaterial = material;
        renderer.color = new Color(0f, 0f, 0f, 0.8f);
        renderer.sortingOrder = 900;
        return renderer;
    }

    private static void FitBackings()
    {
        FitBacking(_info, _infoBack);
        FitBacking(_action, _actionBack);
        _dirty = false;
    }

    private static void FitBacking(TextMeshPro? text, SpriteRenderer? back)
    {
        if (text == null || back == null)
            return;

        bool has = !string.IsNullOrEmpty(text.text);
        if (back.gameObject.activeSelf != has)
            back.gameObject.SetActive(has);

        if (!has)
            return;

        if (_dirty)
            text.ForceMeshUpdate();

        var bounds = text.textBounds;
        var center = text.transform.TransformPoint(bounds.center);
        back.transform.position = new Vector3(center.x, center.y, text.transform.position.z + 0.1f);
        back.transform.localScale = new Vector3(bounds.size.x + 0.3f, bounds.size.y + 0.15f, 1f);
    }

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

            if (reference == null)
                return false; // no text in this scene yet, try again next frame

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

            _info = CreateText("Info", reference, 3.2f, TextAlignmentOptions.BottomLeft, new Vector2(9f, 2f));
            _action = CreateText("Action", reference, 3.2f, TextAlignmentOptions.BottomLeft, new Vector2(9f, 0.6f));
            CreateBackings();

            BAUPlugin.Logger.Log("Find GL status box created.", "GLFinder", logConsole: false);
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

    private static TextMeshPro CreateText(string name, TextMeshPro reference, float size, TextAlignmentOptions alignment, Vector2 box)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(_root!.transform, false);

        var text = go.AddComponent<TextMeshPro>();
        text.font = reference.font;
        text.fontSharedMaterial = reference.fontSharedMaterial;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.richText = true;
        text.outlineWidth = 0.1f;
        text.outlineColor = Color.black;
        text.sortingOrder = 1000;
        text.rectTransform.pivot = new Vector2(0f, 0f);
        text.rectTransform.sizeDelta = box;
        return text;
    }

    // Bottom left corner, the same place whatever the window size
    private static void Layout()
    {
        if (_camera == null || _info == null || _action == null)
            return;

        float halfWidth = HalfHeight * Mathf.Max(0.5f, (float)Screen.width / Mathf.Max(1, Screen.height));
        float left = -halfWidth + Margin;
        float bottom = -HalfHeight + Margin;

        _action.transform.localPosition = new Vector3(left, bottom, 0f);
        _info.transform.localPosition = new Vector3(left, bottom + 0.65f, 0f);
    }

    private static void SetTexts()
    {
        if (_info == null || _action == null)
            return;

        bool found = GlitchedLobbyFinder.ShowFoundBanner && !string.IsNullOrEmpty(GlitchedLobbyFinder.FoundCode);

        string title = found
            ? $"<size=140%><color=#B8FFC0>GLITCHED LOBBY FOUND: {GlitchedLobbyFinder.FoundCode}</color></size>"
            : GlitchedLobbyFinder.Status;
        string detail = GlitchedLobbyFinder.Detail;

        string text = title;
        if (!string.IsNullOrEmpty(detail))
            text += $"\n<size=65%><color=#E6E6E6>{detail}</color></size>";

        if (_info.text != text)
        {
            _info.text = text;
            _dirty = true;
        }

        if (_infoBack != null)
            _infoBack.color = found ? new Color(0.04f, 0.36f, 0.12f, 0.92f) : new Color(0f, 0f, 0f, 0.8f);

        string action = GlitchedLobbyFinder.Running
            ? $"<color=#FF6666>[ STOP ]</color> <size=60%><color=#D0D0D0>click here or press {StopKey}</color></size>"
            : found ? "<color=#FFD54A>[ DISMISS ]</color>" : "";

        if (_action.text != action)
        {
            _action.text = action;
            _dirty = true;
        }
    }

    private static void HandleInput()
    {
        if (GlitchedLobbyFinder.Running && Input.GetKeyDown(StopKey))
        {
            GlitchedLobbyFinder.Stop("Stopped by you (F8).");
            return;
        }

        if (!Input.GetMouseButtonDown(0) || _camera == null || _action == null || string.IsNullOrEmpty(_action.text))
            return;

        var renderer = _action.GetComponent<Renderer>();
        if (renderer == null)
            return;

        var world = _camera.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 10f));
        var bounds = renderer.bounds;
        bounds.Expand(new Vector3(0.2f, 0.2f, 100f));

        if (!bounds.Contains(new Vector3(world.x, world.y, bounds.center.z)))
            return;

        if (GlitchedLobbyFinder.Running)
            GlitchedLobbyFinder.Stop("Stopped by you.");
        else
            GlitchedLobbyFinder.ShowFoundBanner = false;
    }
}
