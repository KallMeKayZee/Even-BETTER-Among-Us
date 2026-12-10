using BetterAmongUs.Data;
using System.Globalization;
using System.Text;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// The Auto Farm's own records in Better_Data\AutoFarm, kept across game restarts (BepInEx starts its log
/// afresh every launch): farm-log.txt with every farm log line, and matches.csv with one row per match.
/// </summary>
internal static class FarmRecord
{
    private const long MaxLogBytes = 8L * 1024 * 1024;

    private static string? _folder;
    private static bool _broken;

    internal static string Folder
    {
        get
        {
            if (_folder == null)
            {
                _folder = Path.Combine(BetterDataManager.Folders.fileFolderPath, "AutoFarm");
                Directory.CreateDirectory(_folder);
            }
            return _folder;
        }
    }

    internal static void Line(string message)
    {
        if (_broken)
            return;

        try
        {
            string path = Path.Combine(Folder, "farm-log.txt");
            var info = new FileInfo(path);
            if (info.Exists && info.Length > MaxLogBytes)
            {
                string old = Path.Combine(Folder, "farm-log.old.txt");
                File.Delete(old);
                File.Move(path, old);
            }

            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}", Encoding.UTF8);
        }
        catch
        {
            _broken = true;
        }
    }

    internal sealed class Match
    {
        internal int Number;
        internal string Lobby = "";
        internal string Server = "";
        internal string Platform = "";
        internal int Kills;
        internal float Seconds;
        internal string GrantedXp = "";
        internal string OldXp = "";
        internal string Required = "";
        internal string OldLevel = "";
        internal string NewLevel = "";
        internal string LevelledUp = "";
        internal int NextKills;
        internal string Note = "";
    }

    internal static void Write(Match m)
    {
        if (_broken)
            return;

        try
        {
            string path = Path.Combine(Folder, "matches.csv");
            bool header = !File.Exists(path);
            var sb = new StringBuilder();
            if (header)
                sb.AppendLine("date,time,match,lobby,server,platform,kills,seconds,granted_xp,old_xp,xp_required,old_level,new_level,levelled_up,next_kills,note");

            var c = CultureInfo.InvariantCulture;
            sb.Append(DateTime.Now.ToString("yyyy-MM-dd", c)).Append(',')
              .Append(DateTime.Now.ToString("HH:mm:ss", c)).Append(',')
              .Append(m.Number.ToString(c)).Append(',')
              .Append(Clean(m.Lobby)).Append(',')
              .Append(Clean(m.Server)).Append(',')
              .Append(Clean(m.Platform)).Append(',')
              .Append(m.Kills.ToString(c)).Append(',')
              .Append(m.Seconds.ToString("0", c)).Append(',')
              .Append(m.GrantedXp).Append(',')
              .Append(m.OldXp).Append(',')
              .Append(m.Required).Append(',')
              .Append(m.OldLevel).Append(',')
              .Append(m.NewLevel).Append(',')
              .Append(m.LevelledUp).Append(',')
              .Append(m.NextKills.ToString(c)).Append(',')
              .Append(Clean(m.Note))
              .AppendLine();

            File.AppendAllText(path, sb.ToString(), Encoding.UTF8);
        }
        catch
        {
            _broken = true;
        }
    }

    private static string Clean(string s) => (s ?? "").Replace(',', ';').Replace('\n', ' ').Replace('\r', ' ');
}
