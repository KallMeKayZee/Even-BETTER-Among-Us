using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Modules;

/// <summary>
/// Hover a Better Options button for 2 seconds without moving the mouse and a description pops up beside
/// the mouse in an Among Us style box. It goes away as soon as the mouse moves (and comes back after another
/// 2 seconds of keeping still over a button).
/// </summary>
[HarmonyPatch]
internal static class OptionTooltips
{
    private const float Delay = 2f;
    private const float MoveTolerance = 3f;

    internal static readonly Dictionary<string, string> Descriptions = new()
    {
        ["BetterOption.AntiCheat"] = "Watches other players for cheats and impossible actions. In your own lobby it tells you who was caught and asks before kicking or banning them.",
        ["BetterOption.SendBetterRpc"] = "Lets other EBAU and BetterAmongUs players see that you use the mod (the tag above your name), and lets you see theirs.",
        ["BetterOption.BetterNotifications"] = "Shows EBAU's pop-up notifications at the top of the screen, such as anti-cheat warnings.",
        ["BetterOption.ForceOwnLanguage"] = "Shows EBAU's text in your computer's language instead of the game's language setting.",
        ["BetterOption.ChatDarkMode"] = "Gives the chat a dark background.",
        ["BetterOption.ChatInGame"] = "Keeps the chat open to use during the round, not only in the lobby and meetings.",
        ["BetterOption.LobbyInfo"] = "Shows each player's platform, level, friend code and ID above their head in the lobby.",
        ["BetterOption.LobbyTheme"] = "Turns off the music that plays in the lobby.",
        ["BetterOption.UnlockFPS"] = "Lets the game run above 60 frames per second.",
        ["BetterOption.MinimapIcons"] = "Shows vents, consoles and sabotage fixes as icons on the map.",
        ["BetterOption.VentColorGroups"] = "Colours the vent icons on the map by which vents connect to each other.",
        ["BetterOption.BetterColorblindText"] = "Shows each player's colour name under them, written in their colour.",
        ["BetterOption.CompressSettingFiles"] = "Saves your EBAU settings files in a smaller format.",
        ["BetterOption.PlayVictoryMusic"] = "Plays the victory and defeat music on the end screen. It follows the SFX volume.",
        ["BetterOption.ColoredMapRooms"] = "Colours the rooms on the map that show up on the admin table. Hallways and outside areas keep the normal map colour.",
        ["BetterOption.SaveData"] = "Opens the file EBAU keeps your data in.",
    };

    private static PassiveButton? _hovered;
    private static string _text = "";
    private static Vector3 _lastMouse;
    private static float _still;
    private static GameObject? _popup;
    private static TextMeshPro? _popupText;
    private static SpriteRenderer? _back;
    private static SpriteRenderer? _border;
    private static Sprite? _white;

    /// <summary>Gives a Better Options button its hover description.</summary>
    internal static void Attach(ToggleButtonBehaviour toggle, string key)
    {
        if (toggle == null || !Descriptions.TryGetValue(key, out var description))
            return;

        var button = toggle.GetComponent<PassiveButton>();
        if (button == null)
            return;

        button.OnMouseOver.AddListener((Action)(() =>
        {
            _hovered = button;
            _text = description;
            _still = 0f;
            _lastMouse = Input.mousePosition;
        }));
        button.OnMouseOut.AddListener((Action)(() =>
        {
            if (_hovered == button)
            {
                _hovered = null;
                Hide();
            }
        }));
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Update))]
    [HarmonyPostfix]
    private static void OptionsMenuBehaviour_Update_Postfix(OptionsMenuBehaviour __instance)
    {
        try
        {
            if (_hovered == null || !_hovered.gameObject.activeInHierarchy)
            {
                _hovered = null;
                Hide();
                return;
            }

            Vector3 mouse = Input.mousePosition;
            if ((mouse - _lastMouse).sqrMagnitude > MoveTolerance * MoveTolerance)
            {
                _lastMouse = mouse;
                _still = 0f;
                Hide();
                return;
            }

            _still += Time.unscaledDeltaTime;
            if (_still >= Delay && (_popup == null || !_popup.activeSelf))
                Show(__instance, mouse);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "OptionTooltips");
            _hovered = null;
        }
    }

    private static void Hide()
    {
        if (_popup != null)
            _popup.SetActive(false);
    }

    private static Sprite WhiteSprite()
    {
        if (_white != null)
            return _white;

        var texture = new Texture2D(4, 4);
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.Apply();
        _white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        _white.hideFlags = HideFlags.HideAndDontSave;
        texture.hideFlags = HideFlags.HideAndDontSave;
        return _white;
    }

    private static void Show(OptionsMenuBehaviour menu, Vector3 mouse)
    {
        if (_popup == null || _popup.transform.parent != menu.transform)
        {
            if (_popup != null)
                UnityEngine.Object.Destroy(_popup);

            _popup = new GameObject("EBAU_OptionTooltip") { layer = menu.gameObject.layer };
            _popup.transform.SetParent(menu.transform, false);

            _border = new GameObject("Border") { layer = _popup.layer }.AddComponent<SpriteRenderer>();
            _border.transform.SetParent(_popup.transform, false);
            _border.sprite = WhiteSprite();
            _border.color = Color.white;

            _back = new GameObject("Back") { layer = _popup.layer }.AddComponent<SpriteRenderer>();
            _back.transform.SetParent(_popup.transform, false);
            _back.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            _back.sprite = WhiteSprite();
            _back.color = new Color(0.1f, 0.1f, 0.12f, 0.96f);

            var template = menu.DisableMouseMovement != null ? menu.DisableMouseMovement.Text : null;
            _popupText = new GameObject("Text") { layer = _popup.layer }.AddComponent<TextMeshPro>();
            _popupText.transform.SetParent(_popup.transform, false);
            _popupText.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            if (template != null)
            {
                _popupText.font = template.font;
                _popupText.fontSharedMaterial = template.fontSharedMaterial;
            }
            _popupText.fontSize = 1.6f;
            _popupText.color = Color.white;
            _popupText.alignment = TextAlignmentOptions.Left;
            _popupText.enableWordWrapping = true;
            _popupText.rectTransform.sizeDelta = new Vector2(3.2f, 1f);
        }

        _popupText!.text = _text;
        _popupText.ForceMeshUpdate();
        var size = _popupText.GetPreferredValues(_text, 3.2f, 0f);
        float width = Mathf.Min(3.2f, size.x) + 0.3f;
        float height = size.y + 0.25f;
        _popupText.rectTransform.sizeDelta = new Vector2(width - 0.3f, size.y);
        _back!.transform.localScale = new Vector3(width, height, 1f);
        _border!.transform.localScale = new Vector3(width + 0.08f, height + 0.08f, 1f);

        // Beside the mouse, kept on screen
        var camera = Camera.main;
        if (camera == null)
            return;
        Vector3 world = camera.ScreenToWorldPoint(new Vector3(mouse.x, mouse.y, -camera.transform.position.z));
        Vector3 local = menu.transform.InverseTransformPoint(world);
        float x = local.x + 0.25f + width / 2f;
        float y = local.y - 0.15f - height / 2f;
        Vector3 rightEdge = menu.transform.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(1f, 0f, 0f)));
        if (x + width / 2f > rightEdge.x)
            x = local.x - 0.25f - width / 2f;
        if (y - height / 2f < rightEdge.y)
            y = local.y + 0.15f + height / 2f;

        _popup!.transform.localPosition = new Vector3(x, y, -30f);
        _popup.SetActive(true);
    }
}
