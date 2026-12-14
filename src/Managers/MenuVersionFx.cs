using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// The version line in the bottom left of the main menu: the mod name and version, and "By Seanneverleft",
/// shimmer through shades of green; "By Seanneverleft [Discord logo]" opens the EBAU Discord server in the browser when clicked (it is
/// underlined under the mouse).
/// </summary>
internal static class MenuVersionFx
{
    internal const string DiscordInvite = "https://discord.gg/Kbn5WJqfwt";
    private const string LinkId = "ebau-discord";

    // Shades the name moves through, end to end
    private static readonly Color[] Greens =
    {
        new(0.05f, 1f, 0f), new(0.0f, 0.9f, 0.46f), new(0.0f, 0.7f, 0.28f), new(0.46f, 1f, 0.01f), new(0.6f, 1f, 0.6f), new(0.05f, 1f, 0f),
    };

    private static TMP_Text? _text;
    private static string _name = "";
    private static string _rest = "";
    private static string _credit = "";
    private static string _icon = "";
    private static float _next;
    private static bool _hover;
    private static bool _built;

    /// <summary>Takes over the version text: name (animated), the rest of the line, and the clickable credit (animated) with its logo.</summary>
    internal static void Attach(TMP_Text text, string name, string rest, string credit, string icon = "")
    {
        _text = text;
        _name = name;
        _rest = rest;
        _credit = credit;
        _icon = icon;
        _hover = false;
        _next = 0f;
        _built = false;
        Paint();
    }

    internal static void Tick()
    {
        if (_text == null || !_text.isActiveAndEnabled)
            return;

        bool hover = false;
        try
        {
            var cam = Camera.main;
            if (cam != null && !AutoFarm.FarmMenu.Visible)
            {
                int link = TMP_TextUtilities.FindIntersectingLink(_text, Input.mousePosition, cam);
                if (link >= 0 && link < _text.textInfo.linkCount && _text.textInfo.linkInfo[link].GetLinkID() == LinkId)
                {
                    hover = true;
                    if (Input.GetMouseButtonDown(0))
                    {
                        Application.OpenURL(DiscordInvite);
                        BAUPlugin.Logger.Log("Opened the EBAU Discord invite from the main menu", "MenuVersion", logConsole: false);
                    }
                }
            }
        }
        catch
        {
            // Text not laid out yet
        }

        if (hover != _hover || Time.realtimeSinceStartup >= _next)
        {
            _hover = hover;
            Paint();
        }
    }

    private static void Paint()
    {
        if (_text == null)
            return;
        _next = Time.realtimeSinceStartup + 0.05f;
        float t = Time.realtimeSinceStartup * 0.45f;
        var sb = new System.Text.StringBuilder(_name.Length * 24 + _rest.Length + _credit.Length + 64);
        int visible = 0;
        Gradient(sb, _name, t, ref visible, 0f);
        sb.Append(_rest);
        sb.Append(" <link=\"").Append(LinkId).Append("\">");
        if (_hover)
            sb.Append("<u>");
        // The credit moves through the same greens, a little lighter while the mouse is on it
        Gradient(sb, _credit, t, ref visible, _hover ? 0.35f : 0f);
        sb.Append(_icon);
        if (_hover)
            sb.Append("</u>");
        sb.Append("</link>");
        string value = sb.ToString();
        if (_text.text != value)
            _text.text = value;
        _built = true;
    }

    // Each letter a little further along the gradient, all of it drifting over time
    private static void Gradient(System.Text.StringBuilder sb, string text, float t, ref int visible, float light)
    {
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                sb.Append(c);
                continue;
            }
            float p = Mathf.Repeat(t - visible * 0.045f, 1f) * (Greens.Length - 1);
            int i = Mathf.FloorToInt(p);
            var col = Color.Lerp(Greens[i], Greens[Mathf.Min(i + 1, Greens.Length - 1)], Mathf.SmoothStep(0f, 1f, p - i));
            if (light > 0f)
                col = Color.Lerp(col, Color.white, light);
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(col)).Append('>').Append(c).Append("</color>");
            visible++;
        }
    }

    internal static bool Ready => _built;
}
