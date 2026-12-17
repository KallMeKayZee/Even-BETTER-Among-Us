using BetterAmongUs.Data;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Utilities;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Modules.AntiCheat;

/// <summary>
/// The players banned from the lobby you host, so they can be listed (/banlist) and let back in (/unban).
/// Among Us servers have no way to lift a ban, so while you host, a ban is sent to the server as a kick and
/// EBAU keeps the player out itself: if a banned player joins this lobby again they are removed at once.
/// The list belongs to the lobby and starts empty in the next one. A ban that also went on the permanent
/// ban list (the "Use ban player list" setting) is taken off that list by /unban too.
/// </summary>
internal static class LobbyBans
{
    internal sealed class Entry
    {
        internal string Name = "";
        internal string FriendCode = "";
        internal string HashPuid = "";
        internal DateTime At;

        internal string Label => FriendCode.Length > 0 ? $"{Name} ({FriendCode})" : Name;
    }

    private static readonly List<Entry> _list = [];
    private static int _gameId;

    internal static IReadOnlyList<Entry> All => _list;

    /// <summary>Records a ban the host is making (the server is then only asked to kick).</summary>
    internal static void Add(NetworkedPlayerInfo data)
    {
        if (data == null)
            return;
        Track();
        string code = data.FriendCode ?? "";
        string hash = data.GetHashPuid();
        if (_list.Any(e => Same(e, code, hash)))
            return;
        string name = Utils.RemoveHtmlText(data.ExtendedData()?.RealName ?? data.PlayerName ?? "");
        if (name.Length == 0)
            name = data.PlayerName ?? "?";
        _list.Add(new Entry { Name = name, FriendCode = code, HashPuid = hash, At = DateTime.Now });
        BAUPlugin.Logger.Log($"Banned from this lobby: {name} ({code}).", "LobbyBans");
    }

    internal static bool IsBanned(NetworkedPlayerInfo? data)
    {
        if (data == null || _list.Count == 0)
            return false;
        Track();
        string code = data.FriendCode ?? "";
        string hash = data.GetHashPuid();
        return _list.Any(e => Same(e, code, hash));
    }

    private static bool Same(Entry e, string code, string hash) =>
        (code.Length > 0 && e.FriendCode.Equals(code, StringComparison.OrdinalIgnoreCase))
        || (hash.Length > 0 && e.HashPuid == hash);

    internal static Entry? Match(string identifier)
    {
        Track();
        identifier = identifier.Trim();
        if (identifier.Length == 0)
            return null;
        if (int.TryParse(identifier.TrimStart('#'), out int number) && number >= 1 && number <= _list.Count)
            return _list[number - 1];
        string underscored = identifier.Replace(' ', '_');
        return _list.FirstOrDefault(e => e.FriendCode.Equals(identifier, StringComparison.OrdinalIgnoreCase))
            ?? _list.FirstOrDefault(e => e.Name.Replace(' ', '_').Equals(underscored, StringComparison.OrdinalIgnoreCase))
            ?? _list.FirstOrDefault(e => e.Name.Replace(' ', '_').StartsWith(underscored, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Lets a player back in: off this lobby's list and off the permanent ban list.</summary>
    internal static bool Unban(Entry entry, out bool offPermanentList)
    {
        offPermanentList = RemoveFromBanPlayerList(entry.FriendCode, entry.HashPuid);
        return _list.Remove(entry);
    }

    /// <summary>Takes a friend code or account id off Better_Data\SaveInfo\BanPlayerList.txt.</summary>
    internal static bool RemoveFromBanPlayerList(string friendCode, string hashPuid)
    {
        try
        {
            string path = BetterDataManager.Files.banPlayerListFilePath;
            if (!File.Exists(path))
                return false;
            string hashed = hashPuid.Length > 0 ? hashPuid.GetHashStr() : "";
            var lines = File.ReadAllLines(path);
            var kept = lines.Where(line =>
            {
                string l = line.Trim();
                if (l.Length == 0 || l.StartsWith("//"))
                    return true;
                var parts = l.Split(',').Select(s => s.Trim());
                return !parts.Any(part => part.Length > 0 &&
                    ((friendCode.Length > 0 && part.Equals(friendCode, StringComparison.OrdinalIgnoreCase))
                    || (hashPuid.Length > 0 && (part == hashPuid || part == hashed))));
            }).ToArray();
            if (kept.Length == lines.Length)
                return false;
            File.WriteAllLines(path, kept);
            return true;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error("Could not update the ban player list: " + ex.Message);
            return false;
        }
    }

    // The list is for one lobby: a different lobby starts with an empty one
    private static void Track()
    {
        try
        {
            var client = AmongUsClient.Instance;
            if (client == null || !((InnerNetClient)client).AmConnected)
                return;
            int id = ((InnerNetClient)client).GameId;
            if (id == 0 || id == _gameId)
                return;
            if (_gameId != 0 && _list.Count > 0)
                BAUPlugin.Logger.Log($"New lobby: the {_list.Count} ban(s) of the last lobby no longer apply.", "LobbyBans");
            _gameId = id;
            _list.Clear();
        }
        catch
        {
            // Not connected
        }
    }

    private static float _nextTick;

    internal static void Tick()
    {
        if (Time.realtimeSinceStartup < _nextTick)
            return;
        _nextTick = Time.realtimeSinceStartup + 1f;
        Track();
    }
}
