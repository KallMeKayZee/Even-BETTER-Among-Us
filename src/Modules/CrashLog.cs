using BepInEx;
using BepInEx.Logging;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using UnityEngine.SceneManagement;

namespace BetterAmongUs.Modules;

/// <summary>
/// Two plain text files in the Among Us folder:
/// "crash log.txt" keeps every crash, freeze and error from every session, newest at the bottom;
/// "latest crash log.txt" is started fresh each time the game opens and holds only that session.
/// A session that never closed normally (the game crashed, froze and was killed, or the PC went down) is found
/// at the next start and written up with the last things it logged, the game's own log from then and any
/// crash report Unity left behind.
/// </summary>
internal static class CrashLog
{
    private const string AllName = "crash log.txt";
    private const string LatestName = "latest crash log.txt";
    private const string MarkerName = "ebau.session.txt";
    private const long MaxAllBytes = 4L * 1024 * 1024;
    private const int FreezeSeconds = 12;
    private const int MaxEntries = 300;

    private static readonly object _lock = new();
    private static readonly Queue<string> _recent = new();
    private static readonly Dictionary<string, int> _seen = new();
    private static string _allPath = "";
    private static string _latestPath = "";
    private static string _markerPath = "";
    private static DateTime _startedAt;
    private static bool _started;
    private static int _entries;

    // Written on the main thread, read by the watchdog
    private static long _beatTicks;
    private static volatile string _scene = "starting";
    private static volatile string _farm = "";
    private static float _detailAt;

    internal static void Init()
    {
        if (_started)
            return;
        _started = true;
        try
        {
            _startedAt = DateTime.Now;
            string root = Paths.GameRootPath;
            _allPath = Path.Combine(root, AllName);
            _latestPath = Path.Combine(root, LatestName);
            _markerPath = Path.Combine(Paths.ConfigPath, MarkerName);

            string? previous = File.Exists(_markerPath) ? SafeRead(_markerPath) : null;

            var head = new StringBuilder();
            head.AppendLine("EBAU latest crash log - this Among Us session only. A new one is started every time the game opens;");
            head.AppendLine("every session's crashes stay in \"crash log.txt\".");
            head.AppendLine();
            head.AppendLine($"Session started : {Stamp(_startedAt)}");
            head.AppendLine($"EBAU            : {EvenBetter.VERSION_STRING}");
            head.AppendLine($"Game            : {GameVersion()}");
            head.AppendLine($"Windows         : {Environment.OSVersion.VersionString}, {(Environment.Is64BitOperatingSystem ? "64" : "32")}-bit");
            head.AppendLine($"Game folder     : {root}");
            head.AppendLine(new string('-', 100));
            File.WriteAllText(_latestPath, head.ToString());

            if (previous != null)
                ReportUnclean(previous);

            WriteMarker();
            BepInEx.Logging.Logger.Listeners.Add(new Listener());
            AppDomain.CurrentDomain.ProcessExit += (_, _) => CleanExit();
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                Record("CRASH", "Unhandled exception" + (e.IsTerminating ? " (the game is closing)" : ""), e.ExceptionObject?.ToString() ?? "unknown");
            var watch = new Thread(Watch) { IsBackground = true, Name = "EBAU crash watch" };
            watch.Start();
        }
        catch (Exception ex)
        {
            try { BAUPlugin.Logger?.Error("Crash log could not start: " + ex.Message); } catch { }
        }
    }

    /// <summary>Every frame, from the main thread: the game is alive.</summary>
    internal static void Beat()
    {
        if (!_started)
            return;
        Interlocked.Exchange(ref _beatTicks, Stopwatch.GetTimestamp());
        float now = UnityEngine.Time.realtimeSinceStartup;
        if (now < _detailAt)
            return;
        _detailAt = now + 1f;
        try
        {
            _scene = SceneManager.GetActiveScene().name;
            _farm = FarmStatus();
        }
        catch
        {
        }
    }

    /// <summary>The game is closing normally.</summary>
    private static bool _closed;

    internal static void CleanExit()
    {
        if (!_started || _closed)
            return;
        _closed = true;
        try
        {
            lock (_lock)
            {
                File.AppendAllText(_latestPath, $"{Stamp(DateTime.Now)}  Session closed normally after {Since(_startedAt)}." +
                    (_entries == 0 ? " Nothing went wrong." : $" {_entries} entr{(_entries == 1 ? "y" : "ies")} above.") + Environment.NewLine);
                if (File.Exists(_markerPath))
                    File.Delete(_markerPath);
            }
        }
        catch
        {
        }
    }

    private static string FarmStatus()
    {
        try
        {
            if (!BetterAmongUs.Farm.Client.FarmClient.Has)
                return "auto farm not linked";
            string phase = BetterAmongUs.Farm.Client.FarmClient.T("phase");
            return BetterAmongUs.Farm.Client.FarmClient.RoutineRunning
                ? $"auto farm running '{BetterAmongUs.Farm.Client.FarmClient.S.LastRoutine}' ({phase})"
                : $"auto farm idle ({phase})";
        }
        catch
        {
            return "";
        }
    }

    // ---------- writing ----------

    private static void Record(string kind, string title, string detail)
    {
        try
        {
            lock (_lock)
            {
                if (_entries >= MaxEntries)
                    return;
                string key = kind + "|" + title + "|" + FirstLine(detail);
                _seen.TryGetValue(key, out int times);
                _seen[key] = ++times;
                if (times > 3)
                {
                    if (times == 4)
                        Append($"{Stamp(DateTime.Now)}  [{kind}] the same \"{Short(FirstLine(detail), 80)}\" keeps coming - further repeats this session are not written.{Environment.NewLine}");
                    return;
                }
                _entries++;
                var sb = new StringBuilder();
                sb.AppendLine($"{Stamp(DateTime.Now)}  [{kind}] {title}");
                sb.AppendLine($"    Session from {Stamp(_startedAt)}, {Since(_startedAt)} in. Screen: {_scene}. {(_farm.Length > 0 ? _farm + "." : "")}");
                sb.AppendLine($"    Memory: {MemoryLine()}");
                foreach (string line in (detail ?? "").Replace("\r", "").Split('\n'))
                {
                    if (line.Trim().Length > 0)
                        sb.AppendLine("    " + line.TrimEnd());
                }
                sb.AppendLine();
                Append(sb.ToString());
            }
        }
        catch
        {
        }
    }

    private static void Append(string text)
    {
        File.AppendAllText(_latestPath, text);
        File.AppendAllText(_allPath, text);
        try
        {
            var info = new FileInfo(_allPath);
            if (info.Length > MaxAllBytes)
            {
                // Keep the newest half
                string all = File.ReadAllText(_allPath);
                int cut = all.IndexOf("\n", all.Length / 2, StringComparison.Ordinal);
                File.WriteAllText(_allPath, "(older entries removed to keep this file small)" + Environment.NewLine + all[(cut + 1)..]);
            }
        }
        catch
        {
        }
    }

    // ---------- the session before this one ----------

    private static void ReportUnclean(string marker)
    {
        var sb = new StringBuilder();
        sb.AppendLine("The previous session did not close normally - Among Us crashed, froze and was closed, or the PC shut down.");
        sb.AppendLine();
        sb.AppendLine("    What it last reported:");
        foreach (string line in marker.Replace("\r", "").Split('\n'))
            sb.AppendLine("      " + line);

        DateTime since = DateTime.Now.AddDays(-2);
        foreach (string line in marker.Split('\n'))
        {
            if (line.StartsWith("Started", StringComparison.Ordinal) &&
                DateTime.TryParse(line[(line.IndexOf(':') + 1)..].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
                since = at;
        }

        try
        {
            string crashes = Path.Combine(Path.GetTempPath(), "Innersloth", "Among Us", "Crashes");
            if (Directory.Exists(crashes))
            {
                foreach (var dir in new DirectoryInfo(crashes).GetDirectories().Where(d => d.CreationTime >= since.AddMinutes(-1)).OrderBy(d => d.CreationTime))
                {
                    sb.AppendLine();
                    sb.AppendLine($"    Unity crash report: {dir.FullName}");
                    string error = Path.Combine(dir.FullName, "error.log");
                    if (File.Exists(error))
                    {
                        foreach (string line in Tail(error, 40))
                            sb.AppendLine("      " + line);
                    }
                }
            }
        }
        catch
        {
        }

        try
        {
            string prev = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "Innersloth", "Among Us", "Player-prev.log");
            if (File.Exists(prev) && File.GetLastWriteTime(prev) >= since)
            {
                sb.AppendLine();
                sb.AppendLine($"    The game's own log from then, last lines ({prev}):");
                foreach (string line in Tail(prev, 40))
                    sb.AppendLine("      " + line);
            }
        }
        catch
        {
        }

        Record("CRASH", "Previous session ended without closing", sb.ToString());
    }

    // ---------- marker and watchdog ----------

    private static void WriteMarker(string? freeze = null)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Started   : {_startedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"Last alive: {Stamp(DateTime.Now)}");
            sb.AppendLine($"Screen    : {_scene}");
            if (_farm.Length > 0)
                sb.AppendLine($"Auto farm : {_farm}");
            sb.AppendLine($"Memory    : {MemoryLine()}");
            if (freeze != null)
                sb.AppendLine($"Frozen    : {freeze}");
            string[] recent;
            lock (_recent)
                recent = _recent.ToArray();
            if (recent.Length > 0)
            {
                sb.AppendLine("Last log lines:");
                foreach (string line in recent)
                    sb.AppendLine("  " + line);
            }
            File.WriteAllText(_markerPath, sb.ToString());
        }
        catch
        {
        }
    }

    private static void Watch()
    {
        bool frozen = false;
        DateTime frozeAt = DateTime.MinValue;
        int tick = 0;
        while (true)
        {
            Thread.Sleep(1000);
            try
            {
                long beat = Interlocked.Read(ref _beatTicks);
                if (beat == 0)
                    continue;
                double quiet = (Stopwatch.GetTimestamp() - beat) / (double)Stopwatch.Frequency;
                if (!frozen && quiet >= FreezeSeconds)
                {
                    frozen = true;
                    frozeAt = DateTime.Now.AddSeconds(-quiet);
                    Record("FREEZE", $"The game stopped responding (no frame for {quiet:0} s)", "Last log lines before it:" + Environment.NewLine + string.Join(Environment.NewLine, Recent(15)));
                    WriteMarker($"since {Stamp(frozeAt)}");
                }
                else if (frozen && quiet < 2)
                {
                    frozen = false;
                    Record("FREEZE", $"The game came back after {(DateTime.Now - frozeAt).TotalSeconds:0} s", "");
                }
                if (++tick % 5 == 0)
                    WriteMarker(frozen ? $"since {Stamp(frozeAt)}" : null);
            }
            catch
            {
            }
        }
    }

    // ---------- helpers ----------

    private static IEnumerable<string> Recent(int count)
    {
        lock (_recent)
            return _recent.Skip(Math.Max(0, _recent.Count - count)).ToArray();
    }

    private static string GameVersion()
    {
        try { return UnityEngine.Application.version; } catch { return "unknown"; }
    }

    private static string MemoryLine()
    {
        try
        {
            using var p = Process.GetCurrentProcess();
            return $"{p.WorkingSet64 / (1024 * 1024):N0} MB in use, {GC.GetTotalMemory(false) / (1024 * 1024):N0} MB managed";
        }
        catch
        {
            return "unknown";
        }
    }

    private static string[] Tail(string path, int lines)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var all = reader.ReadToEnd().Replace("\r", "").Split('\n').Where(l => l.Trim().Length > 0).ToArray();
            return all.Skip(Math.Max(0, all.Length - lines)).ToArray();
        }
        catch
        {
            return [];
        }
    }

    private static string? SafeRead(string path)
    {
        try { return File.ReadAllText(path); } catch { return null; }
    }

    private static string FirstLine(string text)
    {
        if (text == null)
            return "";
        int n = text.IndexOf('\n');
        return (n < 0 ? text : text[..n]).Trim();
    }

    private static string Short(string text, int max) => text.Length <= max ? text : text[..max] + "...";

    private static string Stamp(DateTime at) => at.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string Since(DateTime at)
    {
        var span = DateTime.Now - at;
        return span.TotalHours >= 1 ? $"{(int)span.TotalHours}h {span.Minutes:00}m" : $"{span.Minutes}m {span.Seconds:00}s";
    }

    /// <summary>Hears everything the game and the mods log: errors go to the crash logs, all of it to the short memory.</summary>
    private sealed class Listener : ILogListener
    {
        public LogLevel LogLevelFilter => LogLevel.All;

        public void LogEvent(object sender, LogEventArgs eventArgs)
        {
            try
            {
                string text = eventArgs.Data?.ToString() ?? "";
                string source = eventArgs.Source?.SourceName ?? "";
                string line = $"{DateTime.Now:HH:mm:ss} [{eventArgs.Level}:{source}] {Short(FirstLine(text), 220)}";
                lock (_recent)
                {
                    _recent.Enqueue(line);
                    while (_recent.Count > 40)
                        _recent.Dequeue();
                }
                // The game itself logs a handful of harmless errors on every start (EOS, menus, inactive objects);
                // from Unity only exceptions are written, everything from EBAU and other mods is
                bool unity = source.IndexOf("unity", StringComparison.OrdinalIgnoreCase) >= 0;
                if ((eventArgs.Level & (LogLevel.Error | LogLevel.Fatal)) != 0 && (!unity || text.Contains("Exception")))
                    Record(eventArgs.Level == LogLevel.Fatal ? "FATAL" : "ERROR", $"from {source}", text);
            }
            catch
            {
            }
        }

        public void Dispose()
        {
        }
    }
}
