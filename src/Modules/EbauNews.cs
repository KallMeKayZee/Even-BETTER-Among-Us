using BetterAmongUs.Enums;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BetterAmongUs.Modules;

/// <summary>
/// Even BETTER Among Us in the game's announcements: one item for every released version, made from the changelog
/// that is built into the mod, so a new release brings its own news with it. Every version keeps the same
/// announcement number for good, which is how the game remembers what has been read: an item shows the game's
/// "new" mark until it is opened once, and never again after that.
/// Colours are written as &lt;#rrggbb&gt;: the announcement window's link code fails on any &lt;color=...&gt; tag.
/// </summary>
internal static class EbauNews
{
    private const string Resource = "BetterAmongUs.Resources.CHANGELOG.md";
    private const string Repo = "https://github.com/KallMeKayZee/Even-BETTER-Among-Us";

    /// <summary>EBAU's announcement numbers start here: 200000 + major * 10000 + minor * 100 + patch.</summary>
    internal const int FirstNumber = 200000;

    private static readonly Regex VersionRx = new(@"^## \[(\d+)\.(\d+)\.(\d+)\]\s*-\s*(\d{4}-\d{2}-\d{2})", RegexOptions.Compiled);
    private static readonly Regex CodeRx = new(@"`([^`]+)`", RegexOptions.Compiled);
    private static readonly Regex LinkRx = new(@"\[([^\]]+)\]\(([^)\s]+)\)", RegexOptions.Compiled);
    private static readonly Regex BoldRx = new(@"\*\*(.+?)\*\*", RegexOptions.Compiled);
    private static readonly Regex ItalicRx = new(@"(?<![\*\w])\*(?![\s\*])(.+?)(?<![\s\*])\*(?![\*\w])", RegexOptions.Compiled);

    private sealed record Item(int Number, string Version, string Date, string SubTitle, string Text);

    private static List<Item>? _items;

    internal static bool IsEbau(int number) => number >= FirstNumber && number < FirstNumber + 100000;

    /// <summary>Adds every version to the mod news (called each time the game sets its announcements).</summary>
    internal static void AddAll()
    {
        foreach (var item in Items())
        {
            _ = new ModNews(NewsTypes.EBAU, item.Number, $"Even BETTER Among Us v{item.Version}", item.SubTitle, $"EBAU v{item.Version}",
                new Dictionary<int, string> { [(int)SupportedLangs.English] = item.Text }, item.Date);
        }
    }

    private static List<Item> Items()
    {
        if (_items != null)
            return _items;
        _items = [];
        try
        {
            using var stream = BAUPlugin.ModInfo.Assembly.GetManifestResourceStream(Resource);
            if (stream == null)
            {
                BAUPlugin.Logger.Error("EBAU news: the changelog is not in the mod.");
                return _items;
            }
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var lines = reader.ReadToEnd().Replace("\r", "").Split('\n');

            Match? head = null;
            var body = new List<string>();
            foreach (var line in lines.Append("## [end]"))
            {
                if (line.StartsWith("## [", StringComparison.Ordinal))
                {
                    if (head != null)
                        _items.Add(Build(head, body));
                    var m = VersionRx.Match(line);
                    head = m.Success ? m : null;
                    body.Clear();
                    continue;
                }
                // The link list at the bottom of the changelog ("[1.18.7]: https://...")
                if (line.StartsWith("[", StringComparison.Ordinal) && line.Contains("]: http"))
                    continue;
                if (head != null)
                    body.Add(line);
            }
            BAUPlugin.Logger.Log($"EBAU news: {_items.Count} versions from the changelog.");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error("EBAU news: the changelog could not be read: " + ex.Message);
        }
        return _items;
    }

    private static Item Build(Match head, List<string> body)
    {
        int major = int.Parse(head.Groups[1].Value, CultureInfo.InvariantCulture);
        int minor = int.Parse(head.Groups[2].Value, CultureInfo.InvariantCulture);
        int patch = int.Parse(head.Groups[3].Value, CultureInfo.InvariantCulture);
        string version = $"{major}.{minor}.{patch}";
        string date = head.Groups[4].Value + "T12:00:00.0000000Z";

        // The headline under the title: the first change of the version
        string subTitle = "";
        foreach (string line in body)
        {
            var bold = BoldRx.Match(line);
            if (bold.Success)
            {
                subTitle = Plain(bold.Groups[1].Value).TrimEnd('.', ':', ' ');
                break;
            }
        }
        if (subTitle.Length > 70)
            subTitle = subTitle[..67].TrimEnd() + "...";

        var sb = new StringBuilder();
        bool blank = false;
        foreach (string raw in body)
        {
            string line = raw.TrimEnd();
            if (line.Trim().Length == 0)
            {
                blank = sb.Length > 0;
                continue;
            }
            if (blank)
            {
                sb.Append('\n');
                blank = false;
            }

            if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                sb.Append($"<size=115%><b><#1f7a4d>{Inline(line[4..])}</color></b></size>\n");
                continue;
            }

            int indent = line.Length - line.TrimStart().Length;
            string text = line.TrimStart();
            string level = indent >= 2 ? "2.6em" : "1.2em";
            string at = indent >= 2 ? "1.3em" : "0em";
            if (text.StartsWith("- ", StringComparison.Ordinal))
            {
                string mark = indent >= 2 ? "-" : "•";
                sb.Append($"<indent={at}>{mark}</indent><indent={level}>{Inline(text[2..])}</indent>\n");
            }
            else if (Regex.IsMatch(text, @"^\d+\.\s"))
            {
                int dot = text.IndexOf('.');
                sb.Append($"<indent={at}>{text[..(dot + 1)]}</indent><indent={level}>{Inline(text[(dot + 1)..].TrimStart())}</indent>\n");
            }
            else if (text.StartsWith("> ", StringComparison.Ordinal))
            {
                sb.Append($"<#5f6b66><i>{Inline(text[2..])}</i></color>\n");
            }
            else
            {
                sb.Append(Inline(text)).Append('\n');
            }
        }

        // Links use the game's own form, [address]text[], which it turns into a link that can be clicked
        // The game's link markup eats the "<" of a tag right after it, so the link goes last, outside the size tag
        sb.Append($"\n<size=85%><#5f6b66>Full release: </color></size>[{Repo}/releases/tag/v{version}]v{version} on GitHub[]");

        return new Item(FirstNumber + major * 10000 + minor * 100 + patch, version, date, subTitle, sb.ToString().Trim('\n'));
    }

    // Markdown inside a line to the game's rich text. Code is kept exactly as written.
    private static string Inline(string text)
    {
        var codes = new List<string>();
        text = CodeRx.Replace(text, m =>
        {
            codes.Add($"<#9a4f00><noparse>{m.Groups[1].Value.Replace("[http", "[ http").Replace("[]", "[ ]")}</noparse></color>");
            return "\u0001" + (codes.Count - 1) + "\u0002";
        });

        // Anything else that looks like a tag, or like the game's link brackets, is text
        text = text.Replace("<", "<noparse><</noparse>").Replace("[]", "[ ]");

        text = LinkRx.Replace(text, m =>
        {
            string name = m.Groups[1].Value;
            string url = m.Groups[2].Value;
            if (url.StartsWith("#", StringComparison.Ordinal))
                return name;
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                url = $"{Repo}/{(url.Contains('.') ? "blob" : "tree")}/main/{url.TrimStart('/')}";
            return $"[{url}]{name}[]";
        });
        text = BoldRx.Replace(text, "<b>$1</b>");
        text = ItalicRx.Replace(text, "<i>$1</i>");

        return Regex.Replace(text, "\u0001(\\d+)\u0002", m => codes[int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)]);
    }

    private static string Plain(string text) => CodeRx.Replace(text, "$1").Replace("**", "").Replace("*", "");
}
