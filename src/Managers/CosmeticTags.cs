using System.Text;
using System.Text.RegularExpressions;

namespace BetterAmongUs.Managers;

/// <summary>
/// Search tags for every cosmetic (hats, skins, visors, pets, nameplates and cosmicubes).
/// An item is found by its name, its product ID, its kind, the bundle and the cosmicube it comes from,
/// its price, and the hand-written tags in Resources/Cosmetics/cosmetic-tags.tsv (what it is, where it is
/// from, what it looks like). Extra tags can be added in Better_Data/cosmetic-tags.tsv.
/// </summary>
internal static class CosmeticTags
{
    private const string ResourceSuffix = "cosmetic-tags.tsv";

    // product ID (lower case) -> every search word for the item
    private static readonly Dictionary<string, HashSet<string>> _words = new();
    // product ID (lower case) -> hand-written tags
    private static readonly Dictionary<string, List<string>> _curated = new();
    // a word in a name or ID -> more words it should also be found by
    private static readonly Dictionary<string, List<string>> _related = new();

    // a search word -> other words that mean the same (xmas -> christmas)
    private static readonly Dictionary<string, List<string>> _same = new();
    // product ID (lower case) -> all its words in one line, for phrases ("last airbender")
    private static readonly Dictionary<string, string> _line = new();
    private static readonly HashSet<string> Stop = new() { "the", "a", "an", "of", "and", "s", "my", "with", "for", "in", "on" };

    private static bool _built;
    private static bool _loaded;
    private static int _itemCount;
    private static DateTime _userFileTime = DateTime.MinValue;

    private static string UserFile => Path.Combine(BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath, "cosmetic-tags.tsv");
    private static string DumpFlag => Path.Combine(BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath, "dump-cosmetics");
    private static string DumpFile => Path.Combine(BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath, "cosmetics-dump.tsv");

    private static readonly Dictionary<string, string> KindWords = new()
    {
        ["hat"] = "hat hats headwear head",
        ["skin"] = "skin skins outfit outfits clothes clothing body costume",
        ["visor"] = "visor visors face eyes eyewear",
        ["pet"] = "pet pets companion buddy",
        ["nameplate"] = "nameplate nameplates plate name card banner background",
        ["cube"] = "cosmicube cosmicubes cube cubes pod",
    };

    /// <summary>
    /// True when the search text matches the item. Every word typed has to be found: at the start of one of
    /// the item's words, inside a longer word ("bender" in "airbender"), as a word that means the same
    /// (xmas = christmas), or with one letter wrong ("avtar"). A whole phrase typed ("last airbender") also matches.
    /// </summary>
    internal static bool Matches(string? productId, string[] terms, string phrase = "", bool typos = false)
    {
        if (terms.Length == 0)
            return true;
        if (string.IsNullOrEmpty(productId))
            return false;
        Ensure();
        string key = productId.ToLowerInvariant();
        if (!_words.TryGetValue(key, out var words))
            words = new HashSet<string>(Split(productId));
        _line.TryGetValue(key, out var line);
        if (line == null)
            line = "";
        // The whole phrase typed, or something that means the same ("last airbender" = avatar)
        if (phrase.Contains(' '))
        {
            if (phrase.Length > 3 && line.Contains(phrase))
                return true;
            if (_same.TryGetValue(phrase, out var alike) && alike.Any(a => Alt(words, line, a)))
                return true;
        }
        foreach (var term in terms)
        {
            if (Has(words, term))
                continue;
            if (_same.TryGetValue(term, out var same) && same.Any(a => Alt(words, line, a)))
                continue;
            if (typos && Close(words, term))
                continue;
            return false;
        }
        return true;
    }

    // An alternative word or phrase: phrases must appear whole, short words must match whole
    private static bool Alt(HashSet<string> words, string line, string alt)
    {
        if (alt.Contains(' '))
            return (" " + line.Replace(" | ", "  ") + " ").Contains(" " + alt + " ");
        if (alt.Length <= 3)
            return words.Contains(alt);
        return Has(words, alt);
    }

    private static bool Has(HashSet<string> words, string term)
    {
        if (words.Contains(term))
            return true;
        foreach (var w in words)
        {
            if (w.StartsWith(term, StringComparison.Ordinal))
                return true;
            // Inside a longer word: "bender" in "airbender", "corn" in "candycorn"
            if (term.Length >= 4 && w.Length > term.Length && w.Contains(term, StringComparison.Ordinal))
                return true;
        }
        // "hats" finds "hat", "bunnies" finds "bunny", "foxes" finds "fox"
        if (term.Length > 4 && term.EndsWith("ies"))
            return Has(words, term[..^3] + "y");
        if (term.Length > 4 && (term.EndsWith("ses") || term.EndsWith("xes") || term.EndsWith("zes") || term.EndsWith("ches") || term.EndsWith("shes")) && Has(words, term[..^2]))
            return true;
        if (term.Length > 3 && term.EndsWith('s'))
            return Has(words, term[..^1]);
        return false;
    }

    // One letter wrong, missing, extra or swapped, for words of 5 letters or more
    private static bool Close(HashSet<string> words, string term)
    {
        if (term.Length < 5)
            return false;
        foreach (var w in words)
        {
            if (Math.Abs(w.Length - term.Length) <= 1 && OneEdit(w, term))
                return true;
            // A typo in the start of a longer word: "airbnder" for "airbender..."
            if (w.Length > term.Length + 1 && OneEdit(w[..term.Length], term))
                return true;
        }
        return false;
    }

    private static bool OneEdit(string a, string b)
    {
        if (a == b)
            return true;
        int la = a.Length, lb = b.Length;
        if (Math.Abs(la - lb) > 1)
            return false;
        int i = 0;
        while (i < la && i < lb && a[i] == b[i])
            i++;
        if (la == lb)
        {
            // one changed letter, or two letters swapped
            if (a[(i + 1)..] == b[(i + 1)..])
                return true;
            return i + 1 < la && a[i] == b[i + 1] && a[i + 1] == b[i] && a[(i + 2)..] == b[(i + 2)..];
        }
        return la > lb ? a[(i + 1)..] == b[i..] : a[i..] == b[(i + 1)..];
    }

    /// <summary>The words typed in the search box, cleaned up.</summary>
    internal static string[] Terms(string query)
    {
        var all = Split(query).Distinct().ToList();
        var kept = all.Where(w => !Stop.Contains(w)).ToArray();
        return kept.Length > 0 ? kept : all.ToArray();
    }

    /// <summary>The search text as one lower-case line of words, for phrase matching.</summary>
    internal static string Phrase(string query) => string.Join(" ", Split(query));

    /// <summary>Lower-case words of letters and digits; camelCase and snake_case are split too.</summary>
    internal static IEnumerable<string> Split(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            yield break;
        text = Regex.Replace(text, "<[^>]+>", " ");                    // rich text tags
        text = Regex.Replace(text, "([a-z])([A-Z])", "$1 $2");         // camelCase
        text = Regex.Replace(text, "([A-Za-z])([0-9])", "$1 $2");       // pk05 -> pk 05
        text = Regex.Replace(text, "([0-9])([A-Za-z])", "$1 $2");       // D2Hunter -> D 2 Hunter
        text = text.Replace("'", "").Replace("’", "");
        foreach (Match m in Regex.Matches(text.ToLowerInvariant(), "[\\p{L}\\p{N}]+"))
        {
            if (m.Value.Length > 0)
                yield return m.Value;
        }
    }

    /// <summary>Forget the index, so it is built again (the user's tag file changed).</summary>
    internal static void Reset()
    {
        _built = false;
        _words.Clear();
        _line.Clear();
    }

    /// <summary>Builds the index once the game's cosmetics are loaded. Cheap to call every frame.</summary>
    internal static void Ensure()
    {
        CheckUserFile();
        if (_built)
            return;
        try
        {
            var hats = HatManager.Instance;
            if (hats == null || hats.allHats == null || hats.allHats.Length == 0)
                return;
            Build(hats);
            _built = true;
            SelfTest();
        }
        catch (Exception ex)
        {
            Logger_.Warn("Cosmetic search: could not index the cosmetics: " + ex.Message);
            _built = true;
        }
    }

    private static float _nextCheck;

    /// <summary>True when the item is in the index (its tile can be searched by its tags).</summary>
    internal static bool Known(string? productId) => !string.IsNullOrEmpty(productId) && _words.ContainsKey(productId.ToLowerInvariant());

    private static void CheckUserFile()
    {
        if (_loaded && UnityEngine.Time.realtimeSinceStartup < _nextCheck)
            return;
        _nextCheck = UnityEngine.Time.realtimeSinceStartup + 2f;
        if (!_loaded)
        {
            // The built-in tags, read once (and again whenever the user's own tag file changes)
            _loaded = true;
            LoadCurated();
            Reset();
        }
        try
        {
            var time = File.Exists(UserFile) ? File.GetLastWriteTimeUtc(UserFile) : DateTime.MinValue;
            if (time != _userFileTime)
            {
                _userFileTime = time;
                LoadCurated();
                Reset();
            }
        }
        catch
        {
            // Keep what is loaded
        }
    }

    private static void LoadCurated()
    {
        _curated.Clear();
        _related.Clear();
        _same.Clear();
        try
        {
            var assembly = typeof(CosmeticTags).Assembly;
            var name = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(ResourceSuffix, StringComparison.OrdinalIgnoreCase));
            if (name != null)
            {
                using var stream = assembly.GetManifestResourceStream(name);
                if (stream != null)
                {
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    ReadTsv(reader.ReadToEnd());
                }
            }
        }
        catch (Exception ex)
        {
            Logger_.Warn("Cosmetic search: could not read the built-in tags: " + ex.Message);
        }
        try
        {
            if (File.Exists(UserFile))
                ReadTsv(File.ReadAllText(UserFile, Encoding.UTF8));
        }
        catch (Exception ex)
        {
            Logger_.Warn("Cosmetic search: could not read Better_Data/cosmetic-tags.tsv: " + ex.Message);
        }
    }

    // Lines: "productId<TAB>tag, tag, ..." for one item, "@word<TAB>tag, tag" for every item whose name or ID has that word.
    private static void ReadTsv(string text)
    {
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            if (line.StartsWith('='))
            {
                // Words that mean the same when searching: "=xmas, christmas"
                var group = line[1..].Split(',', ';', '\t').Select(x => string.Join(" ", Split(x))).Where(x => x.Length > 0).Distinct().ToList();
                foreach (var g in group)
                {
                    if (!_same.TryGetValue(g, out var alike))
                        _same[g] = alike = new List<string>();
                    alike.AddRange(group.Where(x => x != g && !alike.Contains(x)));
                }
                continue;
            }
            int tab = line.IndexOf('\t');
            if (tab <= 0)
                continue;
            string key = line[..tab].Trim().ToLowerInvariant();
            var tags = line[(tab + 1)..].Split(',', ';').Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
            if (tags.Count == 0)
                continue;
            var target = key.StartsWith('@') ? _related : _curated;
            if (key.StartsWith('@'))
                key = key[1..];
            if (!target.TryGetValue(key, out var list))
                target[key] = list = new List<string>();
            list.AddRange(tags);
        }
    }

    private static void Build(HatManager hats)
    {
        _words.Clear();
        _itemCount = 0;
        var dump = File.Exists(DumpFlag) ? new StringBuilder("kind\tproductId\tname\tbundles\tcubes\tprice\n") : null;
        var from = new Dictionary<string, List<string>>();   // product ID -> bundle and cube names
        var price = new Dictionary<string, string>();

        // Where items come from: bundles
        try
        {
            foreach (var bundle in hats.allBundles)
            {
                if (bundle == null || bundle.cosmetics == null)
                    continue;
                string bundleName = Safe(() => bundle.GetItemName());
                foreach (var c in bundle.cosmetics)
                {
                    if (c != null && !string.IsNullOrEmpty(c.ProductId))
                        AddFrom(from, c.ProductId, "bundle " + bundleName);
                }
            }
        }
        catch
        {
            // No bundles
        }

        // Where items come from: cosmicubes. A cube is also found by what is inside it.
        var cubes = new List<(CosmicubeData cube, string name, List<string> inside)>();
        try
        {
            var cm = CosmicubeManager.Instance;
            if (cm != null && cm.allCubes != null)
            {
                foreach (var cube in cm.allCubes)
                {
                    if (cube == null)
                        continue;
                    string cubeName = Safe(() => cube.GetCosmicubeName());
                    var inside = new List<string>();
                    if (cube.allUnlockables != null)
                    {
                        foreach (var u in cube.allUnlockables)
                        {
                            if (u == null)
                                continue;
                            string id = Safe(() => u.GetProdId());
                            if (id.Length == 0)
                                continue;
                            AddFrom(from, id, $"cosmicube {cubeName} {u.quality}");
                            var item = u.unlockableCosmetic;
                            if (item != null)
                                inside.Add(Safe(() => item.GetItemName()) + " " + id);
                        }
                    }
                    cubes.Add((cube, cubeName, inside));
                }
            }
        }
        catch
        {
            // No cubes
        }

        void AddAll<T>(IEnumerable<T> items, string kind) where T : CosmeticData
        {
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.ProductId))
                    continue;
                string id = item.ProductId;
                string name = Safe(() => item.GetItemName());
                var p = new List<string>();
                if (item.Free)
                    p.Add("free");
                if (item.BeanCost > 0)
                    p.Add("beans");
                if (item.StarCost > 0)
                    p.Add("stars");
                if (!string.IsNullOrEmpty(item.BundleId))
                    AddFrom(from, id, "bundle " + item.BundleId);
                from.TryGetValue(id, out var origins);
                Index(id, kind, name, origins, p);
                dump?.Append(kind).Append('\t').Append(id).Append('\t').Append(name).Append('\t')
                    .Append(string.Join(" | ", origins?.Where(o => o.StartsWith("bundle")) ?? Enumerable.Empty<string>())).Append('\t')
                    .Append(string.Join(" | ", origins?.Where(o => o.StartsWith("cosmicube")) ?? Enumerable.Empty<string>())).Append('\t')
                    .Append(string.Join(" ", p)).Append('\n');
            }
        }

        AddAll(hats.allHats, "hat");
        AddAll(hats.allSkins, "skin");
        AddAll(hats.allVisors, "visor");
        AddAll(hats.allPets, "pet");
        AddAll(hats.allNamePlates, "nameplate");

        foreach (var (cube, name, inside) in cubes)
        {
            var p = new List<string>();
            if (cube.Free)
                p.Add("free");
            if (cube.beanCost > 0)
                p.Add("beans");
            if (cube.starCost > 0)
                p.Add("stars");
            foreach (var id in new[] { Safe(() => cube.ProdId), cube.productId, cube.podId }.Where(s => !string.IsNullOrEmpty(s)).Distinct())
            {
                Index(id, "cube", name, inside, p);
                dump?.Append("cube\t").Append(id).Append('\t').Append(name).Append("\t\t")
                    .Append(string.Join(" | ", inside)).Append('\t').Append(string.Join(" ", p)).Append('\n');
            }
        }

        if (dump != null)
        {
            try
            {
                File.WriteAllText(DumpFile, dump.ToString(), new UTF8Encoding(false));
            }
            catch
            {
                // Dump only
            }
        }
        Logger_.Log($"Cosmetic search: {_itemCount} items indexed, {_curated.Count} with hand-written tags, {_same.Count} search words with alternatives.");
    }

    private static void Index(string id, string kind, string name, IEnumerable<string>? origins, IEnumerable<string> extra)
    {
        string key = id.ToLowerInvariant();
        if (!_words.TryGetValue(key, out var words))
        {
            _words[key] = words = new HashSet<string>();
            _itemCount++;
        }

        var own = Split(name).Concat(Split(id)).ToList();
        foreach (var w in own)
            words.Add(w);
        foreach (var w in Split(KindWords[kind]))
            words.Add(w);
        foreach (var e in extra)
            words.Add(e);
        if (origins != null)
        {
            foreach (var o in origins)
            {
                foreach (var w in Split(o))
                    words.Add(w);
            }
        }
        _curated.TryGetValue(key, out var tags);
        if (tags != null)
        {
            foreach (var t in tags)
            {
                foreach (var w in Split(t))
                    words.Add(w);
            }
        }
        // Words in the name or ID bring their related words (santa -> christmas, holiday ...)
        foreach (var w in own.ToList())
        {
            if (_related.TryGetValue(w, out var more))
            {
                foreach (var m in more)
                {
                    foreach (var x in Split(m))
                        words.Add(x);
                }
            }
        }

        // Name and tags as lines of words, so "last airbender" or "pride flag" match as phrases
        var phrases = new List<string> { string.Join(" ", Split(name)) };
        if (tags != null)
            phrases.AddRange(tags.Select(x => string.Join(" ", Split(x))));
        if (origins != null)
            phrases.AddRange(origins.Select(x => string.Join(" ", Split(x))));
        _line[key] = (_line.TryGetValue(key, out var had) ? had + " | " : "") + string.Join(" | ", phrases);
    }

    private static string TestFlag => Path.Combine(BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath, "selftest-cosmetics");

    // Writes Better_Data/cosmetics-selftest.txt: for each search, how many hats/skins/... it finds and a few names
    private static void SelfTest()
    {
        if (!File.Exists(TestFlag))
            return;
        try
        {
            var names = new Dictionary<string, (string kind, string name)>();
            void Add<T>(IEnumerable<T> items, string kind) where T : CosmeticData
            {
                foreach (var i in items)
                {
                    if (i != null && !string.IsNullOrEmpty(i.ProductId))
                        names[i.ProductId] = (kind, Safe(() => i.GetItemName()));
                }
            }
            var hm = HatManager.Instance;
            Add(hm.allHats, "hat");
            Add(hm.allSkins, "skin");
            Add(hm.allVisors, "visor");
            Add(hm.allPets, "pet");
            Add(hm.allNamePlates, "nameplate");
            var sb = new StringBuilder();
            foreach (var raw in File.ReadAllLines(TestFlag).Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var terms = Terms(raw);
                var phrase = Phrase(raw);
                var hits = names.Where(n => Matches(n.Key, terms, phrase)).ToList();
                if (hits.Count == 0)
                    hits = names.Where(n => Matches(n.Key, terms, phrase, typos: true)).ToList();
                var byKind = string.Join(" ", hits.GroupBy(h => h.Value.kind).Select(g => $"{g.Key}={g.Count()}"));
                sb.Append(raw).Append('\t').Append(hits.Count).Append('\t').Append(byKind).Append('\t')
                  .Append(string.Join(" | ", hits.Take(8).Select(h => h.Value.name))).Append('\n');
            }
            File.WriteAllText(Path.Combine(BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath, "cosmetics-selftest.txt"), sb.ToString(), new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            Logger_.Warn("Cosmetic search self-test failed: " + ex.Message);
        }
    }

    private static void AddFrom(Dictionary<string, List<string>> from, string id, string origin)
    {
        if (!from.TryGetValue(id, out var list))
            from[id] = list = new List<string>();
        if (!list.Contains(origin))
            list.Add(origin);
    }

    private static string Safe(Func<string> get)
    {
        try
        {
            return get() ?? "";
        }
        catch
        {
            return "";
        }
    }

    private static class Logger_
    {
        internal static void Log(string text) => BAUPlugin.Logger.Log(text, "CosmeticSearch");
        internal static void Warn(string text) => BAUPlugin.Logger.Log(text, "CosmeticSearch");
    }
}
