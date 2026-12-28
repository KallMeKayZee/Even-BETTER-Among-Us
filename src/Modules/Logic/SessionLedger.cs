namespace BetterAmongUs.Modules.Logic;

/// <summary>
/// Stats of everyone who played in this lobby since you joined it (/leaderboard). Players are kept by a stable key
/// (friend code, or account id when there is none), so a player who leaves and comes back keeps their stats.
/// Plain .NET only, so it can be unit tested.
/// </summary>
internal sealed class SessionLedger
{
    internal sealed class Player
    {
        internal string Key = "";
        internal string Name = "";
        internal int ColorId = -1;
        internal int Games;
        internal int Wins;
        internal int Losses;
        internal int TimesImpostor;
        internal int TimesCrewmate;
        internal int Kills;
        internal int TasksCompleted;
        internal int MeetingsCalled;
        internal int BodiesReported;
        internal int TimesKilled;
        internal int TimesEjected;
        internal int Survived;

        internal int WinRate => Games == 0 ? 0 : (int)Math.Round(Wins * 100.0 / Games);
    }

    /// <summary>One player's result in a finished game.</summary>
    internal sealed class Result
    {
        internal string Key = "";
        internal string Name = "";
        internal int ColorId = -1;
        internal bool Impostor;
        internal bool Won;
        internal int TasksCompleted;
        internal bool Survived;
        internal bool Left;
    }

    private readonly Dictionary<string, Player> _players = [];
    private readonly HashSet<int> _recordedGames = [];

    internal int GamesRecorded => _recordedGames.Count;

    internal IReadOnlyCollection<Player> All => _players.Values;

    internal void Reset()
    {
        _players.Clear();
        _recordedGames.Clear();
    }

    internal Player Touch(string key, string name, int colorId)
    {
        if (!_players.TryGetValue(key, out var player))
        {
            player = new Player { Key = key };
            _players[key] = player;
        }
        if (!string.IsNullOrWhiteSpace(name))
            player.Name = name;
        if (colorId >= 0)
            player.ColorId = colorId;
        return player;
    }

    internal bool TryGet(string key, out Player player) => _players.TryGetValue(key, out player!);

    internal void AddKill(string killerKey, string killerName, int killerColor, string victimKey, string victimName, int victimColor)
    {
        Touch(killerKey, killerName, killerColor).Kills++;
        Touch(victimKey, victimName, victimColor).TimesKilled++;
    }

    internal void AddMeeting(string key, string name, int colorId, bool bodyReport)
    {
        var player = Touch(key, name, colorId);
        if (bodyReport)
            player.BodiesReported++;
        else
            player.MeetingsCalled++;
    }

    internal void AddEjection(string key, string name, int colorId) => Touch(key, name, colorId).TimesEjected++;

    /// <summary>
    /// Adds the results of a finished game. A game is only counted once, however often this is called for it.
    /// Players who left before the end get no win or loss for it.
    /// </summary>
    internal bool RecordGame(int gameId, IEnumerable<Result> results)
    {
        if (!_recordedGames.Add(gameId))
            return false;

        foreach (var r in results)
        {
            if (string.IsNullOrEmpty(r.Key))
                continue;
            var player = Touch(r.Key, r.Name, r.ColorId);
            if (r.Left)
                continue;
            player.Games++;
            if (r.Won) player.Wins++; else player.Losses++;
            if (r.Impostor) player.TimesImpostor++; else player.TimesCrewmate++;
            player.TasksCompleted += Math.Max(0, r.TasksCompleted);
            if (r.Survived) player.Survived++;
        }
        return true;
    }

    /// <summary>Players in the order of the leaderboard: most wins, then best win rate, then most kills, then most tasks.</summary>
    internal List<Player> Ranked(IEnumerable<string>? onlyKeys = null)
    {
        IEnumerable<Player> list = _players.Values;
        if (onlyKeys != null)
        {
            var keys = new HashSet<string>(onlyKeys);
            list = list.Where(p => keys.Contains(p.Key));
        }
        return list
            .OrderByDescending(p => p.Wins)
            .ThenByDescending(p => p.WinRate)
            .ThenByDescending(p => p.Kills)
            .ThenByDescending(p => p.TasksCompleted)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>One line per player for the chat, without rich text.</summary>
    internal static string PlainLine(int rank, Player p, string colorName)
    {
        string color = string.IsNullOrEmpty(colorName) ? "" : $" ({colorName})";
        return $"#{rank} {p.Name}{color}: {p.Wins}W {p.Losses}L, {p.Kills} kills, {p.TasksCompleted} tasks, " +
               $"imp {p.TimesImpostor}, crew {p.TimesCrewmate}, mtg {p.MeetingsCalled}, rep {p.BodiesReported}";
    }
}
