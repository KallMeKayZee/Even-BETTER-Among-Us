using System.Globalization;
using BetterAmongUs.Farm.Client;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// The phases of a routine (Find lobby, Test, Farm, Drain, Retry): which one each block belongs to, which one is
/// running now, and the plain-words line, colour and state (ready, running, waiting, stopped) shown for it.
/// </summary>
internal static class Stages
{
    internal static readonly string[] Names = { "Find lobby", "Test", "Farm", "Drain", "Retry" };

    private static Routine? _ownersFor;
    private static int _ownersSteps = -1;
    private static List<int> _owners = new();
    private static int[] _ownerStages = Array.Empty<int>();
    private static float _ownersAt;
    private static DateTime _since = DateTime.MinValue;
    private static int _sinceRun = -1;

    private static bool IsMove(string kind) => kind is "leave" or "region" or "create" or "server" or "altjoin";

    private static bool IsLobbyStep(string kind) => IsMove(kind) || kind is "waitgl" or "testround";

    // A farm preset that a drain follows belongs to the drain
    private static bool DrainsAhead(Routine r, int at)
    {
        for (int i = at + 1; i < r.Steps.Count; i++)
        {
            string kind = r.Steps[i].Kind;
            if (kind is "drained" or "drainrounds")
                return true;
            if (kind is "preset" or "repeat" || IsLobbyStep(kind))
                return false;
        }
        return false;
    }

    /// <summary>The phase of each block of a routine.</summary>
    internal static int[] OfSteps(Routine r)
    {
        var stages = new int[r.Steps.Count];
        int now = 0;
        for (int i = 0; i < r.Steps.Count; i++)
        {
            string kind = r.Steps[i].Kind;
            switch (kind)
            {
                case "testround":
                case "faketest":
                    now = 1;
                    break;
                case "preset":
                    now = DrainsAhead(r, i) ? 3 : 2;
                    break;
                case "drained":
                case "drainrounds":
                    now = 3;
                    break;
                case "repeat":
                    now = 4;
                    break;
                default:
                    if (IsLobbyStep(kind) || kind is "until" or "checkgl" or "server")
                        now = 0;
                    break;
            }
            stages[i] = now;
        }
        return stages;
    }

    /// <summary>The phases a routine goes through, in order.</summary>
    internal static List<int> In(Routine r)
    {
        var seen = new bool[Names.Length];
        foreach (int st in OfSteps(r))
            seen[Math.Clamp(st, 0, Names.Length - 1)] = r.Steps.Count > 0;
        var list = new List<int>();
        for (int i = 0; i < seen.Length; i++)
        {
            if (seen[i])
                list.Add(i);
        }
        return list;
    }

    internal static bool Running(Routine? r) => r != null && FarmClient.RoutineRunning && FarmClient.T("routineName") == r.Name;

    /// <summary>The phase running now, or -1.</summary>
    internal static int Now(Routine? r)
    {
        if (r == null || !Running(r))
            return -1;
        if (_ownersFor != r || _ownersSteps != r.Steps.Count || Time.unscaledTime > _ownersAt + 1f)
        {
            _owners = FarmClient.StepOwners(r);
            _ownerStages = OfSteps(r);
            _ownersFor = r;
            _ownersSteps = r.Steps.Count;
            _ownersAt = Time.unscaledTime;
        }
        int line = Math.Clamp(FarmClient.I("routineStep") - 1, 0, Math.Max(0, _owners.Count - 1));
        if (_owners.Count == 0)
            return 0;
        int block = _owners[line];
        return block >= 0 && block < _ownerStages.Length ? _ownerStages[block] : 0;
    }

    private static string Status => FarmClient.T("routineStatus");

    internal static bool BrokenStatus(string raw)
    {
        string t = (raw ?? "").ToLowerInvariant();
        return t.StartsWith("gave up") || t.StartsWith("could not") || t.Contains("failed") || t.StartsWith("stuck") || t.Contains("hacking") || t.StartsWith("not the host");
    }

    private static bool WaitingStatus(string raw)
    {
        string t = (raw ?? "").ToLowerInvariant();
        return t.StartsWith("nothing glitched") || t.StartsWith("waiting for a glitch") || t.StartsWith("waiting for augl") || t.Contains("before asking again") || t.StartsWith("paused");
    }

    internal static bool Broken(Routine? r)
    {
        if (r == null || FarmClient.T("routineName") != r.Name)
            return false;
        string st = Status;
        return st.Length > 0 && st != "idle" && BrokenStatus(st);
    }

    internal static bool Waiting(Routine? r) => Running(r) && WaitingStatus(Status);

    internal static Color Ink(Routine? r)
    {
        if (Broken(r))
            return K.Broken;
        int now = Now(r);
        return now >= 0 ? K.Stage[now] : K.Muted;
    }

    internal static string Headline(Routine? r)
    {
        if (!Running(r))
            return Broken(r) ? "Stopped" : "Ready";
        return Waiting(r) ? "Waiting for a glitch lobby" : Friendly(Status, Now(r));
    }

    internal static string Hint(Routine? r)
    {
        if (Running(r) && Waiting(r))
            return "No glitch lobbies are out right now; farming starts on its own the moment one appears.";
        if (Running(r))
            return Status.Length > 0 ? char.ToUpperInvariant(Status[0]) + Status.Substring(1) : "";
        if (Broken(r))
            return "Stopped: " + Status + ". Press Run to start again.";
        return "Press Run to start farming.";
    }

    internal static string Since(Routine? r)
    {
        if (!Running(r))
        {
            _since = DateTime.MinValue;
            _sinceRun = -1;
            return "Not running";
        }
        int run = FarmClient.I("routineRuns");
        if (_since == DateTime.MinValue || _sinceRun != run)
        {
            _since = DateTime.UtcNow;
            _sinceRun = run;
        }
        var span = DateTime.UtcNow - _since;
        string lasted = span.TotalMinutes < 1 ? (int)span.TotalSeconds + " s" : span.TotalHours < 1 ? (int)span.TotalMinutes + " min" : (int)span.TotalHours + " h " + span.Minutes + " min";
        int levels = FarmClient.I("sessionLevels");
        return "Running for " + lasted + (levels > 0 ? $" · {levels:N0} {(levels == 1 ? "level" : "levels")} this session" : "");
    }

    /// <summary>The engine's status line in plain words.</summary>
    internal static string Friendly(string raw, int stage)
    {
        string text = (raw ?? "").Trim();
        string t = text.ToLowerInvariant();
        if (t.StartsWith("waiting for a glitch lobby in "))
            return "Waiting for a glitch lobby in " + text.Substring(30);
        if (t.StartsWith("waiting for a glitch lobby") || t.StartsWith("nothing glitched yet"))
        {
            int i = text.IndexOf('(');
            return "Waiting for a glitch lobby" + (i > 0 ? " " + text.Substring(i) : "");
        }
        if (t.StartsWith("farming,"))
            return "Farming, " + text.Substring(8).Trim().Replace("s left", " s left");
        if (t.StartsWith("waiting for augl"))
            return "Waiting for the server list";
        if (t.StartsWith("a glitched server is up") || t.StartsWith("a glitch lobby is out"))
            return "Glitch lobby found";
        if (t.Contains("before asking again"))
            return "The server refused the lobby. " + text.Substring(Math.Max(0, text.IndexOf("Waiting", StringComparison.OrdinalIgnoreCase)));
        if (t.StartsWith("create dropped") || t.StartsWith("no lobby after"))
            return "Server refused the lobby, retrying";
        if (t.Contains("not glitched"))
            return "Not glitched, creating another";
        if (t.StartsWith("paused"))
            return "Paused, window closed";
        if (t.StartsWith("dropped"))
            return "Lost the lobby, restarting cycle";
        if (t.Contains("un-glitched"))
            return "Spoof failed, retrying";
        if (t.StartsWith("cycle "))
            return "Cycle finished, starting the next";
        if (t.StartsWith("leaving") || t.StartsWith("already at the menu") || t.StartsWith("waiting for the menu"))
            return "Leaving the lobby";
        if (t.StartsWith("region") || t.StartsWith("server:") || t.StartsWith("creating") || t.StartsWith("in a lobby"))
            return "Creating the lobby";
        if (t.StartsWith("lobby ") && t.Contains(" is right"))
            return "Level reset successful";
        if (t.StartsWith("lobby ") || t.StartsWith("measuring"))
            return "Checking the lobby";
        if (t.StartsWith("test round"))
            return "Level reset to 1 test";
        if (t.StartsWith("the level reset"))
            return "The level reset";
        if (t.StartsWith("waiting ") && !t.StartsWith("waiting for"))
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        if (t.StartsWith("pressing begin") || t.Contains("round to start") || t.Contains("lobby screen") || t.Contains("back in the lobby"))
            return "Starting the round";
        if (t.StartsWith("the pocket has drained") || t.StartsWith("reached level"))
            return "Drain finished";
        return stage switch
        {
            0 => "Finding a lobby",
            1 => "Level reset to 1 test",
            2 => "Farming",
            3 => "Draining",
            _ => "Starting the next cycle",
        };
    }
}

/// <summary>
/// Times a drain: how long each level takes to come in (the median of the last few), so the turn bar can count down
/// the minutes left and fill up as the levels arrive.
/// </summary>
internal static class DrainClock
{
    private static readonly List<double> _gaps = new();
    private static int _lastLevel = -1;
    private static DateTime _lastAt;
    private static int _startLevels;
    private static int _aimedAt = -1;
    private static DateTime _endsAt;
    private static string _settings = "";
    private static float _ticked = -1f;
    private static bool _showing;

    internal static float Progress { get; private set; }
    internal static string Eta { get; private set; } = "";
    internal static string Tip { get; private set; } = "";

    internal static bool Showing()
    {
        Tick();
        return _showing;
    }

    internal static void Tick()
    {
        if (Mathf.Approximately(_ticked, Time.unscaledTime))
            return;
        _ticked = Time.unscaledTime;

        string settings = FarmClient.I("roundSeconds") + "|" + FarmClient.I("countdownSeconds") + "|" + FarmClient.I("nextDelayMs") + "|" + FarmClient.I("startDelayMs");
        if (settings != _settings)
        {
            _settings = settings;
            _gaps.Clear();
            _aimedAt = -1;
        }

        bool reading = FarmClient.LobbyReading();
        int level = FarmClient.I("level");
        var now = DateTime.UtcNow;
        if (!reading)
        {
            _lastLevel = -1;
            _startLevels = 0;
        }
        else if (_lastLevel < 0 || level < _lastLevel)
        {
            _lastLevel = level;
            _lastAt = now;
        }
        else if (level != _lastLevel)
        {
            double each = (now - _lastAt).TotalSeconds / Math.Max(1, level - _lastLevel);
            _lastLevel = level;
            _lastAt = now;
            // A drain level is a whole round: 30 seconds of play plus the start and the end screen
            if (each >= 0.05 && each <= 300.0)
            {
                _gaps.Add(each);
                while (_gaps.Count > 12)
                    _gaps.RemoveAt(0);
            }
        }

        bool unsure = false;
        int left = 0;
        if (reading)
            left = FarmClient.ToDrain(out unsure);
        _showing = reading && left > 0;
        if (!_showing)
        {
            _aimedAt = -1;
            Progress = 0f;
            Eta = "";
            Tip = "";
            return;
        }
        if (_startLevels < left)
            _startLevels = left;
        double per = PerLevel();
        if (left != _aimedAt)
        {
            _aimedAt = left;
            _endsAt = now.AddSeconds(left * per);
        }
        double seconds = Math.Max(0.0, (_endsAt - now).TotalSeconds);
        string at = DateTime.Now.AddSeconds(seconds).ToString("h:mm tt", CultureInfo.InvariantCulture);
        Eta = Mins(seconds) + (unsure ? "+" : "") + (seconds > 0.5 ? "  ~" + at : "");
        Progress = LevelProgress();
        Tip = $"Draining ends in about {Mins(seconds)}{(unsure ? "+" : "")}, around {at}. {left}{(unsure ? "+" : "")} {(left == 1 ? "level" : "levels")} left, one a round.  " +
            (_gaps.Count == 0 ? $"Estimated at {per:0}s a round until this drain has been timed." : $"Measured over {_gaps.Count} {(_gaps.Count == 1 ? "round" : "rounds")}: {per:0.0}s each.");
    }

    /// <summary>
    /// How far a glitch lobby's drain has come: the levels gained in this lobby out of those plus the levels still to
    /// come. 80 to go at the start reads empty, 75 to go reads 5 of 80, 1 to go reads all but full.
    /// </summary>
    internal static float LevelProgress()
    {
        if (!FarmClient.LobbyReading())
            return 0f;
        int left = FarmClient.ToDrain(out _);
        int gained = Math.Max(0, FarmClient.I("level") - 1);
        int total = gained + left;
        return total > 0 ? Mathf.Clamp01(gained / (float)total) : 1f;
    }

    private static double PerLevel()
    {
        if (_gaps.Count == 0)
        {
            // One level a round: the round, its countdown, the idle wait, the end screen and about 4.5 s of loading
            double round = FarmClient.I("roundSeconds");
            if (round <= 0)
                round = 30;
            return round + FarmClient.I("countdownSeconds") + (FarmClient.I("startDelayMs") + FarmClient.I("nextDelayMs")) / 1000.0 + 4.5;
        }
        var sorted = _gaps.OrderBy(g => g).ToList();
        return sorted[sorted.Count / 2];
    }

    private static string Mins(double seconds)
    {
        if (seconds <= 0.5)
            return "any moment";
        int s = (int)Math.Round(seconds);
        if (s >= 3600)
            return s / 3600 + "h " + (s % 3600 / 60).ToString("00") + "m";
        return s / 60 + "m " + (s % 60).ToString("00") + "s";
    }
}
