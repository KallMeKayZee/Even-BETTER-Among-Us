using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Utilities;
using HarmonyLib;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Client;

/// <summary>
/// The CREDITS screen shows Even BETTER Among Us credits, with the EBAU logo in place of the Innersloth logo.
/// The game's own credit layouts (formats) are reused, so it scrolls and looks like the normal credits.
/// </summary>
[HarmonyPatch]
internal static class CreditsPatch
{
    // (format, first column, second column). The game's own layouts: "image", "title" and "person" (name | role)
    private static readonly (string format, string a, string b)[] Entries =
    [
        ("image", "logoImage", ""),
        ("title", "", ""),
        ("title", "Even BETTER Among Us", ""),
        ("person", "Seanneverleft", "Creator / Developer"),
        ("person", "D1GQ", "BetterAmongUs, the mod EBAU is built on"),
        ("person", "Nyx & At0mBomba", "BetterAmongUs contributors"),
        ("person", "BepInEx & Harmony", "Mod loader and patching"),
        ("title", "", ""),
        ("title", "What EBAU Adds", ""),
        ("person", "Auto Farm", "Farms XP and beans in your own lobby"),
        ("person", "Outfit Presets", "As many saved outfits as you like"),
        ("person", "Lobby Commands", "/explain, /leaderboard, /sendsummary, /maxplayers"),
        ("person", "Cosmetics Search", "Find any cosmetic by name or tag"),
        ("person", "Spoof IP", "Pick the server your lobbies go to"),
        ("person", "Lobby Timer", "How long the lobby has left"),
        ("person", "/scan & Anti-Cheat", "Find and remove cheaters"),
        ("person", "/afk", "Keeps playing while you're away"),
        ("person", "Live Ghost Votes", "Ghosts see votes as they happen"),
        ("person", "Coloured Map", "Rooms coloured on the map"),
        ("person", "CustomRoleTimers", "Exact cooldowns and vision"),
        ("title", "", ""),
        ("title", "Community", ""),
        ("person", "discord.gg/Kbn5WJqfwt", "Downloads, help and bug reports"),
        ("person", "EBAU Testers", "Everyone who reports bugs and suggests features"),
        ("title", "", ""),
        ("title", "Among Us", ""),
        ("person", "Innersloth", "Makers of Among Us"),
        ("person", "EBAU is unofficial", "Not affiliated with Innersloth"),
    ];

    [HarmonyPatch(typeof(CreditsScreenPopUp), nameof(CreditsScreenPopUp.OnEnable))]
    [HarmonyPostfix]
    private static void CreditsScreenPopUp_OnEnable_Postfix(CreditsScreenPopUp __instance)
    {
        if (__instance.CreditsController != null)
            __instance.StartCoroutine(CoRewrite(__instance.CreditsController));
        __instance.StartCoroutine(CoSocials(__instance));
    }

    internal const string DiscordUrl = "https://discord.gg/Kbn5WJqfwt";
    internal const string GitHubUrl = "https://github.com/KallMeKayZee/Even-BETTER-Among-Us";

    private static Sprite? _gitHubIcon;

    // The social buttons beside the credits link to EBAU: Discord to the EBAU Discord, Facebook becomes GitHub
    // (the EBAU repository), and X is removed. The two that are left are centred where the three were.
    private static IEnumerator CoSocials(CreditsScreenPopUp popup)
    {
        yield return null;
        yield return null;
        if (popup == null)
            yield break;
        try
        {
            FixSocials(popup.transform);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "Credits");
        }

        // Once the opening animation is over the icons have their real size: keep them inside the screen
        yield return new WaitForSeconds(0.6f);
        if (popup == null || _keepOnScreen.Count == 0)
            yield break;
        try
        {
            KeepOnScreen(_keepOnScreenGroup!, _keepOnScreen);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "Credits");
        }
    }

    private static readonly List<TwitterLink> _keepOnScreen = [];
    private static Transform? _keepOnScreenGroup;

    private enum Social { None, Discord, Facebook, X }

    // The game's social icons (under "FollowUs") each have a TwitterLink with the address they open
    private static Social KindOf(Component link)
    {
        var names = new List<string> { link.gameObject.name };
        var renderer = link.GetComponent<SpriteRenderer>();
        if (renderer != null && renderer.sprite != null)
            names.Add(renderer.sprite.name);
        string all = string.Join("|", names).ToLowerInvariant();
        if (all.Contains("discord")) return Social.Discord;
        if (all.Contains("facebook") || all.Contains("fb-")) return Social.Facebook;
        if (all.Contains("twitter") || all.Contains("x-logo")) return Social.X;
        return Social.None;
    }

    private static void FixSocials(Transform root)
    {
        var found = new List<(TwitterLink Link, Social Kind)>();
        foreach (var link in root.GetComponentsInChildren<TwitterLink>(true))
        {
            var kind = KindOf(link);
            if (kind != Social.None)
                found.Add((link, kind));
        }
        if (found.Count == 0)
        {
            BAUPlugin.Logger.Warning("Credits: no social buttons found", "Credits");
            return;
        }

        // The spots the icons took, top to bottom, before X goes
        var spots = found.Select(f => f.Link.transform.localPosition).OrderByDescending(p => p.y).ToList();
        var parent = found[0].Link.transform.parent;

        TwitterLink? discord = null, github = null;
        foreach (var (link, kind) in found)
        {
            switch (kind)
            {
                case Social.X:
                    link.gameObject.SetActive(false);
                    break;
                case Social.Discord:
                    link.LinkUrl = DiscordUrl;
                    discord = link;
                    break;
                case Social.Facebook:
                    link.LinkUrl = GitHubUrl;
                    SetIcon(link);
                    link.gameObject.name = "EBAU_GitHubIcon";
                    github = link;
                    break;
            }
        }

        // Discord on top, GitHub under it, centred on the space the three icons used
        var kept = new List<TwitterLink>();
        if (discord != null) kept.Add(discord);
        if (github != null) kept.Add(github);
        if (spots.Count >= 2 && kept.Count > 0)
        {
            float top = spots[0].y, bottom = spots[^1].y;
            float step = (top - bottom) / (spots.Count - 1);
            float centre = (top + bottom) / 2f;
            for (int i = 0; i < kept.Count; i++)
            {
                var p = kept[i].transform.localPosition;
                kept[i].transform.localPosition = new Vector3(p.x, centre + ((kept.Count - 1) / 2f - i) * step, p.z);
            }
        }

        if (parent != null)
        {
            _keepOnScreen.Clear();
            _keepOnScreen.AddRange(kept);
            _keepOnScreenGroup = parent;
            foreach (var link in kept)
                SetCaption(parent, link, link == discord ? "Discord" : "GitHub");
        }
        BAUPlugin.Logger.Log($"Credits: social icons now {string.Join(", ", kept.Select(l => $"{l.gameObject.name} -> {l.LinkUrl}"))}", "Credits");
    }

    // On narrower screens the icons stuck out past the right edge; move the group in just enough to show them whole
    private static void KeepOnScreen(Transform group, List<TwitterLink> icons)
    {
        if (icons.Count == 0)
            return;
        // The camera that draws the icons (the menu's own camera, not always Camera.main)
        int layer = icons[0].gameObject.layer;
        Camera? camera = null;
        foreach (var cam in Camera.allCameras)
        {
            if (cam != null && cam.isActiveAndEnabled && (cam.cullingMask & (1 << layer)) != 0)
            {
                camera = cam;
                break;
            }
        }
        if (camera == null)
            camera = Camera.main;
        if (camera == null)
            return;
        float depth = Mathf.Abs(icons[0].transform.position.z - camera.transform.position.z);
        float screenRight = camera.ViewportToWorldPoint(new Vector3(1f, 0.5f, depth)).x - 0.12f;
        float iconsRight = float.MinValue;
        foreach (var icon in icons)
        {
            var renderer = icon.GetComponent<SpriteRenderer>();
            if (renderer != null)
                iconsRight = Mathf.Max(iconsRight, renderer.bounds.max.x);
        }
        BAUPlugin.Logger.Log($"Credits: icons reach {iconsRight:0.00}, screen edge {screenRight:0.00}", "Credits");
        if (iconsRight > screenRight)
            group.position -= new Vector3(iconsRight - screenRight, 0f, 0f);
    }

    private static void SetIcon(Component link)
    {
        if (_gitHubIcon == null)
            _gitHubIcon = Utils.LoadSprite("BetterAmongUs.Resources.Images.GitHub-Icon.png", 512f);
        var renderer = link.GetComponent<SpriteRenderer>();
        if (_gitHubIcon == null || renderer == null)
            return;
        renderer.sprite = _gitHubIcon;
        renderer.color = Color.white;
        link.transform.localScale = Vector3.one;
        // The click area matches the new icon (half a unit, like the Facebook one)
        var box = link.GetComponent<BoxCollider2D>();
        if (box != null)
            box.size = new Vector2(0.5f, 0.5f);
    }

    // A small caption left of each icon, in the game's font
    private static void SetCaption(Transform group, Component icon, string caption)
    {
        string name = "EBAU_Caption_" + caption;
        var existing = group.Find(name);
        TextMeshPro text;
        if (existing != null)
        {
            text = existing.GetComponent<TextMeshPro>();
        }
        else
        {
            var go = new GameObject(name);
            go.layer = icon.gameObject.layer;
            go.transform.SetParent(group, false);
            text = go.AddComponent<TextMeshPro>();
            var reference = group.GetComponentsInChildren<TextMeshPro>(true).FirstOrDefault(t => t != text);
            if (reference != null)
            {
                text.font = reference.font;
                text.fontSharedMaterial = reference.fontSharedMaterial;
            }
            text.alignment = TextAlignmentOptions.Right;
            text.enableWordWrapping = false;
            text.fontSize = 1.6f;
            text.color = Color.white;
            text.rectTransform.sizeDelta = new Vector2(1.4f, 0.3f);
        }
        if (text == null)
            return;
        var p = icon.transform.localPosition;
        text.transform.localPosition = new Vector3(p.x - 0.33f - 0.7f, p.y, p.z);
        text.text = caption;
    }

    // The game builds its credits list, then the entries it made are rewritten with ours:
    // each of our lines takes over one of the game's entries of the same layout, the rest are removed
    private static IEnumerator CoRewrite(CreditsController controller)
    {
        Transform? panel = null;
        for (int frame = 0; frame < 30; frame++)
        {
            yield return null;
            if (controller == null)
                yield break;
            panel = controller.creditMainPanel.transform;
            if (panel.childCount > 0)
                break;
        }
        if (panel == null || panel.childCount == 0)
            yield break;

        try
        {
            Rewrite(panel);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "Credits");
        }
    }

    // Which layout an entry the game made uses, from its name ("person(Clone)" and so on)
    private static string Layout(Transform entry)
    {
        // Every entry is a "CreditPanelPrefab": a picture has no text, a person has a name and a role, a title one text
        int texts = entry.GetComponentsInChildren<TMP_Text>(true).Length;
        if (texts == 0) return "image";
        return texts >= 2 ? "person" : "title";
    }

    private static void Rewrite(Transform panel)
    {
        var pools = new Dictionary<string, Queue<Transform>>();
        for (int i = 0; i < panel.childCount; i++)
        {
            var entry = panel.GetChild(i);
            string layout = Layout(entry);
            if (!pools.TryGetValue(layout, out var queue))
                pools[layout] = queue = new Queue<Transform>();
            queue.Enqueue(entry);
        }

        var used = new List<Transform>();
        foreach (var (format, a, b) in Entries)
        {
            if (!pools.TryGetValue(format, out var queue) || queue.Count == 0)
                continue;
            var entry = queue.Dequeue();

            if (format == "image")
            {
                SwapLogo(entry.gameObject);
            }
            else
            {
                var texts = entry.GetComponentsInChildren<TMP_Text>(true);
                if (texts.Length > 0) texts[0].text = a;
                if (texts.Length > 1) texts[1].text = string.IsNullOrEmpty(b) ? "" : " - " + b;
                for (int i = 2; i < texts.Length; i++) texts[i].text = "";
            }

            entry.SetSiblingIndex(used.Count);
            used.Add(entry);
        }

        // Everything else the game made goes
        foreach (var queue in pools.Values)
            foreach (var entry in queue)
                UnityEngine.Object.Destroy(entry.gameObject);

        BAUPlugin.Logger.Log($"Credits: showing {used.Count} EBAU entries", "Credits");
    }
    private static Sprite? _logo;

    private static bool SwapLogo(GameObject root)
    {
        if (_logo == null)
            _logo = Utils.LoadSprite("BetterAmongUs.Resources.Images.BetterAmongUs-Icon.png", 100f);
        if (_logo == null)
            return true;

        bool swapped = false;
        foreach (var image in root.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (image.sprite == null || image.sprite == _logo)
                continue;
            string name = image.sprite.name.ToLowerInvariant();
            if (name.Contains("logo") || name.Contains("innersloth"))
            {
                BAUPlugin.Logger.Log($"Credits: EBAU logo in place of '{image.sprite.name}'", "Credits");
                image.sprite = _logo;
                image.preserveAspect = true;
                swapped = true;
            }
        }
        foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.sprite == null || renderer.sprite == _logo)
                continue;
            string name = renderer.sprite.name.ToLowerInvariant();
            if (name.Contains("logo") && !name.Contains("discord") && !name.Contains("facebook") && !name.Contains("twitter"))
            {
                BAUPlugin.Logger.Log($"Credits: EBAU logo in place of '{renderer.sprite.name}'", "Credits");
                renderer.sprite = _logo;
                swapped = true;
            }
        }
        return swapped;
    }
}