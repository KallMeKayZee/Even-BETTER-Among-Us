namespace BetterAmongUs.Modules.Logic;

/// <summary>
/// What happened in one game, as recorded while it was played (/sendsummary). Only things the game told us are
/// stored; nothing is guessed. Plain .NET only, so it can be unit tested.
/// </summary>
internal sealed class GameRecord
{
    internal sealed class PlayerEntry
    {
        internal string Key = "";
        internal string Name = "";
        internal string ColorName = "";
        internal string RoleName = "";
        internal bool Impostor;
        internal bool Dead;
        internal bool Left;
        internal string KilledBy = "";
        internal int EjectedInMeeting;
        internal int TasksCompleted;
        internal int TasksTotal;
    }

    internal sealed class MeetingEntry
    {
        internal int Number;
        internal string Caller = "";
        /// <summary>The reported body, empty for an emergency meeting.</summary>
        internal string Body = "";
        internal string Ejected = "";
        internal bool Tie;
        internal bool Overruled;
        internal int Skips;
        internal bool Finished;
        /// <summary>Votes per player name, in the order they first got a vote.</summary>
        internal List<KeyValuePair<string, int>> Votes = [];
    }

    internal string MapName = "";
    internal TimeSpan Duration;
    internal string WinnerTeam = "";
    internal string WinReason = "";
    internal int TasksDone;
    internal int TasksTotal;
    internal readonly List<PlayerEntry> Players = [];
    internal readonly List<MeetingEntry> Meetings = [];

    internal PlayerEntry? Find(string key) => Players.FirstOrDefault(p => p.Key == key);

    private static string Names(IEnumerable<PlayerEntry> players)
    {
        var list = players.Select(p => p.Name).ToList();
        return list.Count == 0 ? "none" : string.Join(", ", list);
    }

    /// <summary>The summary as plain chat lines (no rich text), in order.</summary>
    internal List<string> ToChatLines()
    {
        var lines = new List<string>();
        string time = Duration.TotalSeconds >= 1 ? $", {(int)Duration.TotalMinutes}:{Duration.Seconds:00}" : "";
        lines.Add($"Last game summary ({(MapName.Length > 0 ? MapName : "unknown map")}{time})");
        lines.Add($"Winner: {WinnerTeam}{(WinReason.Length > 0 ? " - " + WinReason : "")}");
        lines.Add($"Impostors: {Names(Players.Where(p => p.Impostor))}");
        lines.Add($"Survivors: {Names(Players.Where(p => !p.Dead && !p.Left))}");

        var killed = Players.Where(p => p.Dead && p.EjectedInMeeting == 0 && !p.Left).ToList();
        if (killed.Count > 0)
            lines.Add("Killed: " + string.Join(", ", killed.Select(p => p.KilledBy.Length > 0 ? $"{p.Name} (by {p.KilledBy})" : p.Name)));

        var ejected = Players.Where(p => p.EjectedInMeeting > 0).OrderBy(p => p.EjectedInMeeting).ToList();
        if (ejected.Count > 0)
            lines.Add("Ejected: " + string.Join(", ", ejected.Select(p => $"{p.Name} (meeting {p.EjectedInMeeting}{(p.Impostor ? ", Impostor" : "")})")));

        var left = Players.Where(p => p.Left).ToList();
        if (left.Count > 0)
            lines.Add($"Left the game: {Names(left)}");

        if (TasksTotal > 0)
            lines.Add($"Tasks: {TasksDone}/{TasksTotal} done");

        if (Meetings.Count == 0)
            lines.Add("Meetings: none");
        foreach (var m in Meetings)
            lines.Add(MeetingLine(m));
        return lines;
    }

    internal static string MeetingLine(MeetingEntry m)
    {
        string start = m.Body.Length > 0 ? $"{m.Caller} reported {m.Body}" : $"{m.Caller} called a meeting";
        if (!m.Finished)
            return $"Meeting {m.Number}: {start}";

        string outcome = m.Ejected.Length > 0
            ? $"{m.Ejected} ejected{(m.Overruled ? " by the Judge" : "")}"
            : m.Tie ? "tie, no one ejected" : "no one ejected";

        var parts = m.Votes.Where(v => v.Value > 0).Select(v => $"{v.Key} {v.Value}").ToList();
        if (m.Skips > 0)
            parts.Add($"skip {m.Skips}");
        string votes = parts.Count > 0 ? $" (votes: {string.Join(", ", parts)})" : "";
        return $"Meeting {m.Number}: {start} - {outcome}{votes}";
    }
}
