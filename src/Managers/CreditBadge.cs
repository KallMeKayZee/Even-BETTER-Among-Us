using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace BetterAmongUs.Managers;

/// <summary>
/// The "By Seanneverleft [Discord logo]" credit shown on the main menu and in the welcome message.
/// The logo is the Discord logo the game already has inside it (the one on its own Discord button). It is
/// copied once into a small TextMeshPro sprite so it can sit inside a line of text, at the size of the text.
/// If the game's logo can't be found, the credit is shown without the logo.
/// </summary>
internal static class CreditBadge
{
    internal const string Author = "Seanneverleft";

    /// <summary>The credit in the same green as the mod name on the main menu.</summary>
    internal const string MenuColor = "#0dff00";

    private const string Tag = "CreditBadge";
    private const string SpriteName = "Discord-Logo-Color";
    private const int IconHeight = 64;

    private static TMP_SpriteAsset? _asset;
    private static bool _loggedMissing;

    private static void Log(string message) => BAUPlugin.Logger.Log(message, Tag, logConsole: false);

    /// <summary>
    /// The inline logo, or nothing when the logo isn't available. Use together with <see cref="Attach"/>.
    /// </summary>
    internal static string IconTag => EnsureAsset() != null ? "<sprite=0>" : "";

    /// <summary>
    /// Lets the text show the inline logo. Returns false when the logo isn't available (the text then has no tag).
    /// </summary>
    internal static bool Attach(TMP_Text? text)
    {
        if (text == null)
            return false;

        var asset = EnsureAsset();
        if (asset == null)
            return false;

        try
        {
            if (text.spriteAsset != asset)
                text.spriteAsset = asset;
            return true;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
            return false;
        }
    }

    private static TMP_SpriteAsset? EnsureAsset()
    {
        if (_asset != null)
            return _asset;

        try
        {
            if (!TryCopyGameLogo(out var texture) || texture == null)
            {
                if (!_loggedMissing)
                {
                    _loggedMissing = true;
                    Log("The game's Discord logo isn't loaded yet, the credit is shown without it");
                }
                return null;
            }

            _asset = BuildSpriteAsset(texture);
            if (_asset != null)
                Log($"Discord logo ready ({texture.width}x{texture.height})");
            return _asset;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
            return null;
        }
    }

    // Finds the game's Discord logo among the loaded sprites and copies it into a texture of our own
    private static bool TryCopyGameLogo(out Texture2D? copy)
    {
        copy = null;

        Texture? source = null;
        Rect rect = default;

        foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
        {
            var sprite = obj == null ? null : obj.TryCast<Sprite>();
            if (sprite == null || sprite.texture == null)
                continue;

            if (string.Equals(sprite.name, SpriteName, StringComparison.OrdinalIgnoreCase))
            {
                source = sprite.texture;
                rect = sprite.textureRect;
                break;
            }
        }

        if (source == null)
        {
            foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Texture2D>()))
            {
                var texture = obj == null ? null : obj.TryCast<Texture2D>();
                if (texture != null && string.Equals(texture.name, SpriteName, StringComparison.OrdinalIgnoreCase))
                {
                    source = texture;
                    rect = new Rect(0f, 0f, texture.width, texture.height);
                    break;
                }
            }
        }

        if (source == null || rect.width < 1f || rect.height < 1f)
            return false;

        // Draw the logo (only its own part of the texture) into a small render texture and read it back
        int height = IconHeight;
        int width = Mathf.Max(1, Mathf.RoundToInt(IconHeight * rect.width / rect.height));

        var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        try
        {
            var scale = new Vector2(rect.width / source.width, rect.height / source.height);
            var offset = new Vector2(rect.x / source.width, rect.y / source.height);
            Graphics.Blit(source, target, scale, offset);

            RenderTexture.active = target;
            var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
            result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            result.Apply();
            result.filterMode = FilterMode.Bilinear;
            result.wrapMode = TextureWrapMode.Clamp;
            result.name = "EvenBAU_DiscordLogo";
            result.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
            copy = result;
            return true;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    // One sprite (index 0) that can be placed in text with <sprite=0>
    private static TMP_SpriteAsset? BuildSpriteAsset(Texture2D texture)
    {
        // The game's own sprite asset (emoji) is used as the reference for sizes and for the material
        var reference = TMP_Settings.defaultSpriteAsset;

        var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        asset.name = "EvenBAU_DiscordLogo";
        asset.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
        asset.hashCode = TMP_TextUtilities.GetSimpleHashCode(asset.name);
        asset.spriteSheet = texture;

        var material = asset.GetDefaultSpriteMaterial();
        if ((material == null || material.shader == null) && reference != null && reference.material != null)
        {
            material = new Material(reference.material);
            material.mainTexture = texture;
        }

        if (material == null)
        {
            Log("No sprite material available, the credit is shown without the logo");
            return null;
        }

        material.name = "EvenBAU_DiscordLogo";
        material.mainTexture = texture;

        // The game's sprite shader only draws inside a stencil mask by default (reference 1, "less or equal"), and the main menu has none,
        // so nothing would be drawn. "Always" with reference 0 draws everywhere.
        if (material.HasProperty("_StencilComp")) material.SetFloat("_StencilComp", 8f);
        if (material.HasProperty("_Stencil")) material.SetFloat("_Stencil", 0f);

        material.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
        asset.material = material;
        asset.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(material.name);

        // Same text scale and sprite size as the game's emoji, so the logo is as tall as the text around it
        float aspect = (float)texture.width / texture.height;
        float glyphHeight = IconHeight;
        float bearingY = IconHeight * 0.82f;

        if (reference != null)
        {
            asset.faceInfo = reference.faceInfo;

            var glyphs = reference.spriteGlyphTable;
            if (glyphs != null && glyphs.Count > 0 && glyphs[0] != null)
            {
                var metrics = glyphs[0].metrics;
                if (metrics.height > 0f)
                {
                    glyphHeight = metrics.height;
                    bearingY = metrics.horizontalBearingY;
                }
            }
        }
        else
        {
            var face = asset.faceInfo;
            face.pointSize = IconHeight;
            face.scale = 1f;
            face.lineHeight = IconHeight;
            face.ascentLine = bearingY;
            asset.faceInfo = face;
        }

        float glyphWidth = glyphHeight * aspect;
        var glyph = new TMP_SpriteGlyph(
            0u,
            new GlyphMetrics(glyphWidth, glyphHeight, 0f, bearingY, glyphWidth),
            new GlyphRect(0, 0, texture.width, texture.height),
            1f,
            0);

        var glyphTable = new Il2CppSystem.Collections.Generic.List<TMP_SpriteGlyph>();
        glyphTable.Add(glyph);
        asset.spriteGlyphTable = glyphTable;

        var character = new TMP_SpriteCharacter(0xFFFEu, asset, glyph);
        character.name = "discord";
        character.scale = 1f;

        var characterTable = new Il2CppSystem.Collections.Generic.List<TMP_SpriteCharacter>();
        characterTable.Add(character);
        asset.spriteCharacterTable = characterTable;

        // Marked as the current format, otherwise TextMeshPro tries to upgrade an old-format asset that doesn't exist
        asset.version = "1.1.0";
        asset.UpdateLookupTables();
        return asset;
    }
}
