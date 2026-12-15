using BetterAmongUs.Data;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

namespace BetterAmongUs.Modules.AntiCheat;

/// <summary>
/// The community cheater list at ncau.net (No Cheaters Among Us), for /scan.
/// The list the site shows is downloaded and kept in Better_Data\ncau-cheaters.json, at most once every 6 hours
/// and only when /scan needs it. A player found on it is looked up again on the site so /scan shows their current
/// entry. Only what /scan shows is kept: the friend codes, the names the player is known by, the cheats, when they
/// were last seen cheating and whether NCAU marks them as stopped. Entries the site itself hides are not used.
/// </summary>
internal static class NcauList
{
    internal const string Site = "https://ncau.net";
    private const string Api = Site + "/api/v1";
    private const int PageSize = 8;
    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(6);
    private static readonly Regex CodeRx = new(@"[A-Za-z]+#\d{4}", RegexOptions.Compiled);

    internal sealed class Entry
    {
        public string Id { get; set; } = "";
        public List<string> Codes { get; set; } = [];
        public string Names { get; set; } = "";
        public string Cheats { get; set; } = "";
        public long LastCheated { get; set; }
        public bool Reformed { get; set; }
        public bool Alt { get; set; }
        public bool Kid { get; set; }

        internal string Link => $"{Site}/cheater/{Id}";

        internal string LastSeen()
        {
            if (LastCheated <= 0)
                return "unknown";
            var at = DateTimeOffset.FromUnixTimeSeconds(LastCheated).LocalDateTime;
            int days = (int)Math.Floor((DateTime.Now - at).TotalDays);
            string ago = days <= 0 ? "today" : days == 1 ? "yesterday" : days < 60 ? $"{days} days ago" : days < 730 ? $"{days / 30} months ago" : $"{days / 365} years ago";
            return $"{at.ToString("d MMM yyyy", CultureInfo.InvariantCulture)} ({ago})";
        }
    }

    private sealed class CacheFile
    {
        public long FetchedAt { get; set; }
        public List<Entry> Entries { get; set; } = [];
    }

    private static readonly HttpClient Http = MakeClient();
    private static readonly ConcurrentQueue<Action> _mainThread = new();
    private static readonly object _lock = new();
    private static List<Entry>? _entries;
    private static DateTime _fetchedAt = DateTime.MinValue;
    private static bool _cacheRead;

    private static string CachePath => Path.Combine(BetterDataManager.Folders.fileFolderPath, "ncau-cheaters.json");

    private static HttpClient MakeClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"EvenBetterAmongUs/{EvenBetter.VERSION_NUMBER}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return client;
    }

    /// <summary>Every frame on the main thread: hands finished checks back to the game.</summary>
    internal static void Tick()
    {
        while (_mainThread.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                BAUPlugin.Logger.Error(ex);
            }
        }
    }

    /// <summary>True when the next check has to download the list first (none saved, or older than 6 hours).</summary>
    internal static bool NeedsDownload()
    {
        lock (_lock)
        {
            ReadCache();
            return _entries == null || DateTime.UtcNow - _fetchedAt > MaxAge;
        }
    }

    /// <summary>
    /// Looks the friend codes up. Runs in the background and calls <paramref name="done"/> on the main thread with
    /// the entry for every code found (by friend code) and a line saying how fresh the list is.
    /// </summary>
    internal static void Check(IReadOnlyCollection<string> codes, Action<Dictionary<string, Entry>, string> done)
    {
        var wanted = codes.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).ToList();
        new Thread(() =>
        {
            var hits = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            string note;
            try
            {
                string? failure = null;
                List<Entry>? list;
                DateTime fetchedAt;
                lock (_lock)
                {
                    ReadCache();
                    if (_entries == null || DateTime.UtcNow - _fetchedAt > MaxAge)
                        Download(out failure);
                    list = _entries;
                    fetchedAt = _fetchedAt;
                }

                if (list == null)
                {
                    note = $"The NCAU cheater list could not be downloaded ({failure ?? "no answer"}).";
                }
                else
                {
                    foreach (string code in wanted)
                    {
                        var entry = list.FirstOrDefault(e => e.Codes.Any(c => c.Equals(code, StringComparison.OrdinalIgnoreCase)));
                        if (entry != null)
                            hits[code] = Current(entry);
                    }
                    string age = Age(DateTime.UtcNow - fetchedAt);
                    note = failure == null
                        ? $"NCAU list: {list.Count} cheaters, updated {age}."
                        : $"NCAU list from {age} (ncau.net could not be reached: {failure}).";
                }
            }
            catch (Exception ex)
            {
                note = "The NCAU check failed: " + ex.Message;
            }
            _mainThread.Enqueue(() => done(hits, note));
        })
        { IsBackground = true, Name = "EBAU NCAU check" }.Start();
    }

    // The player's entry as the site shows it now; the saved one if the site can not be reached
    private static Entry Current(Entry saved)
    {
        try
        {
            using var doc = JsonDocument.Parse(Get($"{Api}/cheater/{Uri.EscapeDataString(saved.Id)}"));
            if (doc.RootElement.TryGetProperty("cheater", out var c) && c.ValueKind == JsonValueKind.Object)
            {
                var fresh = Parse(c);
                if (fresh != null)
                {
                    if (fresh.Codes.Count == 0)
                        fresh.Codes = saved.Codes;
                    return fresh;
                }
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Warning($"NCAU: could not refresh {saved.Id}: {ex.Message}");
        }
        return saved;
    }

    private static void Download(out string? failure)
    {
        failure = null;
        try
        {
            var all = new Dictionary<string, Entry>();
            int total = -1;
            for (int page = 1; page <= 200; page++)
            {
                using var doc = JsonDocument.Parse(Get($"{Api}/cheaters?page={page}"));
                var root = doc.RootElement;
                if (root.TryGetProperty("success", out var ok) && ok.ValueKind == JsonValueKind.False)
                    throw new Exception("the site refused the request");
                if (root.TryGetProperty("total", out var t) && t.TryGetInt32(out int tv))
                    total = tv;
                if (!root.TryGetProperty("cheaters", out var arr) || arr.ValueKind != JsonValueKind.Array || arr.GetArrayLength() == 0)
                    break;
                int added = 0;
                foreach (var item in arr.EnumerateArray())
                {
                    var e = Parse(item);
                    if (e != null && all.TryAdd(e.Id, e))
                        added++;
                }
                // The site shows "total" cheaters, 8 a page; anything past that is hidden by the site and not used
                if (added == 0 || (total >= 0 && page >= (total + PageSize - 1) / PageSize))
                    break;
                Thread.Sleep(250);
            }
            if (all.Count == 0)
                throw new Exception("the list came back empty");

            _entries = all.Values.Where(e => e.Codes.Count > 0).ToList();
            _fetchedAt = DateTime.UtcNow;
            var file = new CacheFile { FetchedAt = new DateTimeOffset(_fetchedAt).ToUnixTimeSeconds(), Entries = _entries };
            Directory.CreateDirectory(Path.GetDirectoryName(CachePath)!);
            File.WriteAllText(CachePath, JsonSerializer.Serialize(file));
            BAUPlugin.Logger.Log($"NCAU: downloaded the cheater list, {_entries.Count} cheaters with a friend code.");
        }
        catch (Exception ex)
        {
            failure = ex.InnerException?.Message ?? ex.Message;
            BAUPlugin.Logger.Warning("NCAU: the cheater list could not be downloaded: " + failure);
        }
    }

    private static void ReadCache()
    {
        if (_cacheRead)
            return;
        _cacheRead = true;
        try
        {
            if (!File.Exists(CachePath))
                return;
            var file = JsonSerializer.Deserialize<CacheFile>(File.ReadAllText(CachePath));
            if (file != null && file.Entries != null && file.Entries.Count > 0)
            {
                _entries = file.Entries;
                _fetchedAt = DateTimeOffset.FromUnixTimeSeconds(file.FetchedAt).UtcDateTime;
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Warning("NCAU: the saved list could not be read: " + ex.Message);
        }
    }

    private static string Get(string url)
    {
        using var response = Http.GetAsync(url).GetAwaiter().GetResult();
        if (!response.IsSuccessStatusCode)
            throw new Exception($"HTTP {(int)response.StatusCode}");
        return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
    }

    private static Entry? Parse(JsonElement c)
    {
        string id = Str(c, "pub_uid");
        if (id.Length == 0)
            return null;

        bool kid = Num(c, "is_kid") == 1;
        string known = Str(c, "known_as");
        // The site hides parts of an entry (masks); those parts are filled with random letters, so leave them out
        if (c.TryGetProperty("masks", out var masks) && masks.ValueKind == JsonValueKind.Array)
        {
            var cuts = new List<(int Start, int End)>();
            foreach (var m in masks.EnumerateArray())
            {
                if (Str(m, "type") == "alias")
                    cuts.Add(((int)Num(m, "start"), (int)Num(m, "end")));
            }
            foreach (var (start, end) in cuts.OrderByDescending(x => x.Start))
            {
                if (start >= 0 && end > start && end <= known.Length)
                    known = known.Remove(start, end - start);
            }
        }
        string names = string.Join(", ", known.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0 && n != "."));

        return new Entry
        {
            Id = id,
            Codes = CodeRx.Matches(Str(c, "among_account")).Select(m => m.Value.ToLowerInvariant()).Distinct().ToList(),
            Names = kid ? "" : names,
            Cheats = Str(c, "cheats_used"),
            LastCheated = Num(c, "lc_timestamp"),
            Reformed = Num(c, "reformed") == 1,
            Alt = Str(c, "alt_of_pub_uid").Length > 0,
            Kid = kid,
        };
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static long Num(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v))
            return 0;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out long n))
            return n;
        if (v.ValueKind == JsonValueKind.String && long.TryParse(v.GetString(), out n))
            return n;
        if (v.ValueKind == JsonValueKind.True)
            return 1;
        return 0;
    }

    private static string Age(TimeSpan span) =>
        span.TotalMinutes < 1 ? "just now" : span.TotalHours < 1 ? $"{(int)span.TotalMinutes} min ago" : span.TotalDays < 1 ? $"{(int)span.TotalHours} h ago" : $"{(int)span.TotalDays} days ago";
}
