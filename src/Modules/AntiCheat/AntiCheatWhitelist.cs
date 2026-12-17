using BetterAmongUs.Data;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Utilities;
using System.Text.Json;

namespace BetterAmongUs.Modules.AntiCheat;

/// <summary>
/// Players the anti-cheat leaves alone, kept across games and days in Better_Data\SaveInfo\AntiCheatWhitelist.json.
/// A whitelisted player is never checked, flagged, labelled, or asked about, whatever they do. A player is
/// recognised by friend code or by account id (hashed PUID); the name is only kept to show the list.
/// </summary>
internal static class AntiCheatWhitelist
{
    internal sealed class Entry
    {
        public string Name { get; set; } = "";
        public string FriendCode { get; set; } = "";
        public string HashPuid { get; set; } = "";

        internal string Label => FriendCode.Length > 0 ? $"{Name} ({FriendCode})" : Name;
    }

    private static List<Entry>? _list;

    private static string FilePath => Path.Combine(BetterDataManager.Folders.saveInfoFolderPath, "AntiCheatWhitelist.json");

    internal static IReadOnlyList<Entry> All
    {
        get
        {
            Load();
            return _list!;
        }
    }

    private static void Load()
    {
        if (_list != null)
            return;
        try
        {
            if (File.Exists(FilePath))
                _list = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(FilePath));
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error("Anti-Cheat whitelist could not be read: " + ex.Message);
        }
        if (_list == null)
            _list = [];
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(BetterDataManager.Folders.saveInfoFolderPath);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(_list, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error("Anti-Cheat whitelist could not be saved: " + ex.Message);
        }
    }

    internal static bool Contains(PlayerControl? player) => player != null && Contains(player.Data);

    internal static bool Contains(NetworkedPlayerInfo? data)
    {
        if (data == null)
            return false;
        Load();
        if (_list!.Count == 0)
            return false;
        string code = data.FriendCode ?? "";
        if (code.Length > 0 && _list.Any(e => e.FriendCode.Equals(code, StringComparison.OrdinalIgnoreCase)))
            return true;
        string hash = HashOf(data);
        return hash.Length > 0 && _list.Any(e => e.HashPuid == hash);
    }

    // Asked for every message a player sends, so the account id hash is worked out once per account
    private static readonly Dictionary<string, string> _hashes = [];

    private static string HashOf(NetworkedPlayerInfo data)
    {
        string puid = data.Puid ?? "";
        if (puid.Length == 0)
            return "";
        if (!_hashes.TryGetValue(puid, out var hash))
        {
            hash = Utils.GetHashStr(puid);
            if (_hashes.Count > 500)
                _hashes.Clear();
            _hashes[puid] = hash;
        }
        return hash;
    }

    /// <summary>Adds a player in this lobby. False if they were on the list already.</summary>
    internal static bool Add(PlayerControl player, out Entry entry)
    {
        Load();
        var data = player.Data;
        string name = Utils.RemoveHtmlText(player.ExtendedData()?.RealName ?? data.PlayerName ?? "");
        if (name.Length == 0)
            name = data.PlayerName ?? "";
        entry = new Entry { Name = name, FriendCode = data.FriendCode ?? "", HashPuid = data.GetHashPuid() };
        if (Contains(data))
        {
            // Keep the name up to date
            var existing = Find(entry);
            if (existing != null)
            {
                existing.Name = name;
                if (existing.FriendCode.Length == 0) existing.FriendCode = entry.FriendCode;
                if (existing.HashPuid.Length == 0) existing.HashPuid = entry.HashPuid;
                Save();
                entry = existing;
            }
            return false;
        }
        _list!.Add(entry);
        Save();
        Forget(entry);
        return true;
    }

    /// <summary>Adds a player who is not in this lobby by friend code. False if it was on the list already.</summary>
    internal static bool AddFriendCode(string friendCode, out Entry entry)
    {
        Load();
        entry = _list!.FirstOrDefault(e => e.FriendCode.Equals(friendCode, StringComparison.OrdinalIgnoreCase))!;
        if (entry != null)
            return false;
        entry = new Entry { Name = friendCode.Split('#')[0], FriendCode = friendCode };
        _list.Add(entry);
        Save();
        Forget(entry);
        return true;
    }

    /// <summary>Removes a player by list number, name or friend code.</summary>
    internal static Entry? Remove(string identifier)
    {
        Load();
        Entry? entry = Match(identifier);
        if (entry != null)
        {
            _list!.Remove(entry);
            Save();
        }
        return entry;
    }

    internal static Entry? Match(string identifier)
    {
        Load();
        identifier = identifier.Trim();
        if (identifier.Length == 0)
            return null;
        if (int.TryParse(identifier.TrimStart('#'), out int number) && number >= 1 && number <= _list!.Count)
            return _list[number - 1];
        string underscored = identifier.Replace(' ', '_');
        return _list!.FirstOrDefault(e => e.FriendCode.Equals(identifier, StringComparison.OrdinalIgnoreCase))
            ?? _list.FirstOrDefault(e => e.Name.Replace(' ', '_').Equals(underscored, StringComparison.OrdinalIgnoreCase))
            ?? _list.FirstOrDefault(e => e.HashPuid == identifier);
    }

    private static Entry? Find(Entry like) =>
        _list!.FirstOrDefault(e => (like.FriendCode.Length > 0 && e.FriendCode.Equals(like.FriendCode, StringComparison.OrdinalIgnoreCase))
            || (like.HashPuid.Length > 0 && e.HashPuid == like.HashPuid));

    // A whitelisted player is no longer on the local cheater lists, and nothing is waiting to be asked about them
    private static void Forget(Entry entry)
    {
        try
        {
            bool removed = false;
            if (entry.FriendCode.Length > 0)
                removed |= BetterDataManager.RemovePlayer(entry.FriendCode);
            if (entry.HashPuid.Length > 0)
                removed |= BetterDataManager.RemovePlayer(entry.HashPuid);
            if (removed)
                BetterDataManager.Files.BetterDataFile.Save();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error("Anti-Cheat whitelist: could not clear the cheater lists: " + ex.Message);
        }
        AntiCheatPrompt.Drop(entry.FriendCode, entry.HashPuid);
    }
}
