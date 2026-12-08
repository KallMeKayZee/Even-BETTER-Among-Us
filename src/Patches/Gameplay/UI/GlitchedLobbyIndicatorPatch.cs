using BetterAmongUs.Modules;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Shows a green check after the room code when the lobby code ends with a known glitched ending, or a red X when it doesn't.
/// </summary>
[HarmonyPatch]
internal static class GlitchedLobbyIndicatorPatch
{
    private const int SpriteSize = 64;

    private static SpriteRenderer? _icon;
    private static Sprite? _checkSprite;
    private static Sprite? _crossSprite;
    private static string _lastCode = "";

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start))]
    [HarmonyPostfix]
    private static void GameStartManager_Start_Postfix()
    {
        // The old icon belongs to the previous lobby screen
        _icon = null;
        _lastCode = "";
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    [HarmonyPostfix]
    private static void GameStartManager_Update_Postfix(GameStartManager __instance)
    {
        var codeText = __instance.GameRoomNameCode;
        if (codeText == null)
            return;

        if (_icon == null)
        {
            var go = new GameObject("BAU_GlitchedLobbyIndicator");
            go.layer = codeText.gameObject.layer;
            go.transform.SetParent(codeText.transform, false);
            _icon = go.AddComponent<SpriteRenderer>();
        }

        string? code = null;
        try
        {
            code = GameCode.IntToGameName(AmongUsClient.Instance.GameId);
        }
        catch
        {
            // No valid game yet
        }

        bool? glitched = GlitchedLobbyCodes.IsGlitched(code);

        // Hide the mark when the code can't be checked or isn't shown (streamer mode hides the code)
        string shownText = codeText.text == null ? "" : codeText.text;
        if (glitched == null || code == null || !shownText.Contains(code))
        {
            _icon.gameObject.SetActive(false);
            return;
        }

        _icon.gameObject.SetActive(true);
        _icon.sprite = glitched == true ? GetCheckSprite() : GetCrossSprite();

        // Place it right after the code text
        var bounds = codeText.textBounds;
        float height = bounds.size.y;
        if (height <= 0.001f)
            return;

        float scale = height * 0.95f / (SpriteSize / 100f);
        _icon.transform.localScale = new Vector3(scale, scale, 1f);
        _icon.transform.localPosition = new Vector3(bounds.max.x + height * 0.6f, bounds.center.y, -0.1f);

        var textRenderer = codeText.GetComponent<MeshRenderer>();
        _icon.sortingLayerID = textRenderer != null ? textRenderer.sortingLayerID : 0;
        _icon.sortingOrder = (textRenderer != null ? textRenderer.sortingOrder : 0) + 1;
        _lastCode = code;
    }

    private static Sprite GetCheckSprite()
    {
        if (_checkSprite != null)
            return _checkSprite;

        var green = new Color(0.15f, 0.85f, 0.2f, 1f);
        var texture = NewClearTexture();
        DrawLine(texture, new Vector2(8f, 34f), new Vector2(24f, 16f), 6f, green);
        DrawLine(texture, new Vector2(24f, 16f), new Vector2(56f, 52f), 6f, green);
        texture.Apply();
        return _checkSprite = MakeSprite(texture);
    }

    private static Sprite GetCrossSprite()
    {
        if (_crossSprite != null)
            return _crossSprite;

        var red = new Color(0.9f, 0.15f, 0.15f, 1f);
        var texture = NewClearTexture();
        DrawLine(texture, new Vector2(14f, 14f), new Vector2(50f, 50f), 6f, red);
        DrawLine(texture, new Vector2(14f, 50f), new Vector2(50f, 14f), 6f, red);
        texture.Apply();
        return _crossSprite = MakeSprite(texture);
    }

    private static Texture2D NewClearTexture()
    {
        var texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false);
        var clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < SpriteSize; y++)
        {
            for (int x = 0; x < SpriteSize; x++)
            {
                texture.SetPixel(x, y, clear);
            }
        }
        return texture;
    }

    // Draws a thick line with rounded ends and a soft edge
    private static void DrawLine(Texture2D texture, Vector2 a, Vector2 b, float thickness, Color color)
    {
        float radius = thickness / 2f;
        var ab = b - a;
        float lengthSquared = ab.sqrMagnitude;

        for (int y = 0; y < SpriteSize; y++)
        {
            for (int x = 0; x < SpriteSize; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared) : 0f;
                float distance = (p - (a + ab * t)).magnitude;
                float alpha = Mathf.Clamp01(radius + 0.5f - distance);
                if (alpha <= 0f) continue;

                var existing = texture.GetPixel(x, y);
                float newAlpha = Mathf.Max(existing.a, alpha);
                texture.SetPixel(x, y, new Color(color.r, color.g, color.b, newAlpha));
            }
        }
    }

    private static Sprite MakeSprite(Texture2D texture)
    {
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;

        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
        return sprite;
    }
}
