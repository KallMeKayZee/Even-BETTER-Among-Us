using AmongUs.GameOptions;
using BetterAmongUs.Data;
using BetterAmongUs.Modules;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System.Text;
using System.Text.Json;

namespace BetterAmongUs.Managers;

/// <summary>
/// One custom preset slot on the Game Presets tab. The game settings and the role settings are saved
/// separately, so a slot can hold either or both. Both are stored as the game's own option bytes (base64),
/// which the game can read back and migrate itself, also after a game update.
/// </summary>
internal sealed class SettingsPresetSlot
{
    public string Name { get; set; } = "";
    public string? GameSettings { get; set; }
    public string? RoleSettings { get; set; }
    public DateTime? GameSavedAt { get; set; }
    public DateTime? RolesSavedAt { get; set; }

    internal bool HasGame => !string.IsNullOrEmpty(GameSettings);
    internal bool HasRoles => !string.IsNullOrEmpty(RoleSettings);
    internal bool IsEmpty => !HasGame && !HasRoles;
}

internal sealed class SettingsPresetFileData
{
    public int Version { get; set; } = 1;
    public List<SettingsPresetSlot> Slots { get; set; } = new();
}

/// <summary>
/// Saves, applies, renames and resets the custom game/role settings presets, and keeps them in
/// Better_Data\Settings\SettingsPresets.json.
/// </summary>
internal static class SettingsPresetStore
{
    internal const int SlotCount = 3;
    internal const int MaxNameLength = 16;
    private const string Tag = "Presets";

    private static SettingsPresetFileData? _data;

    private static string FilePath => Path.Combine(BetterDataManager.Folders.settingsFolderPath, "SettingsPresets.json");

    internal static string DefaultName(int index) => $"Preset {index + 1}";

    private static void Log(string message) => BAUPlugin.Logger.Log(message, Tag, logConsole: false);

    internal static SettingsPresetSlot Get(int index)
    {
        var data = Load();
        return data.Slots[Math.Clamp(index, 0, SlotCount - 1)];
    }

    #region File

    private static SettingsPresetFileData Load()
    {
        if (_data != null)
            return _data;

        SettingsPresetFileData? data = null;
        try
        {
            if (File.Exists(FilePath))
                data = JsonSerializer.Deserialize<SettingsPresetFileData>(File.ReadAllText(FilePath, Encoding.UTF8));
        }
        catch (Exception ex)
        {
            // Keep the broken file so nothing is lost, and start from empty slots
            Log($"Could not read {FilePath}: {ex.Message}. It is kept as SettingsPresets.json.broken.");
            try { File.Copy(FilePath, FilePath + ".broken", true); } catch { }
        }

        if (data == null)
            data = new SettingsPresetFileData();
        if (data.Slots == null)
            data.Slots = new();
        while (data.Slots.Count < SlotCount)
            data.Slots.Add(new SettingsPresetSlot());

        for (int i = 0; i < data.Slots.Count; i++)
        {
            if (data.Slots[i] == null)
                data.Slots[i] = new SettingsPresetSlot();
            if (string.IsNullOrWhiteSpace(data.Slots[i].Name))
                data.Slots[i].Name = DefaultName(i);
        }

        _data = data;
        return data;
    }

    private static bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            string json = JsonSerializer.Serialize(Load(), new JsonSerializerOptions { WriteIndented = true });

            // Write a temporary file first, so a crash halfway never leaves a half written presets file
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            if (File.Exists(FilePath))
                File.Replace(temp, FilePath, null);
            else
                File.Move(temp, FilePath);
            return true;
        }
        catch (Exception ex)
        {
            Log($"Could not save the presets: {ex.Message}");
            return false;
        }
    }

    #endregion

    #region Names

    /// <summary>
    /// Cleans a typed name: keeps letters, digits, spaces and a few symbols, trims it and caps the length.
    /// Returns null when nothing usable is left.
    /// </summary>
    internal static string? CleanName(string? typed)
    {
        if (typed == null)
            return null;

        var sb = new StringBuilder();
        foreach (char c in typed)
        {
            if (IsAllowedNameChar(c))
                sb.Append(c);
        }

        string name = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        if (name.Length > MaxNameLength)
            name = name.Substring(0, MaxNameLength).TrimEnd();

        return name.Length == 0 ? null : name;
    }

    // No angle brackets or other characters the game's text renderer treats as markup
    internal static bool IsAllowedNameChar(char c)
    {
        return char.IsLetterOrDigit(c) || c == ' ' || "-_'.!?&#+()".IndexOf(c) >= 0;
    }

    internal static bool Rename(int index, string? typed, out string message)
    {
        string? name = CleanName(typed);
        if (name == null)
        {
            message = "A preset name can't be empty";
            return false;
        }

        var slot = Get(index);
        string old = slot.Name;
        slot.Name = name;
        if (!Save())
        {
            slot.Name = old;
            message = "Could not save the new name";
            return false;
        }

        Log($"Slot {index + 1} renamed from '{old}' to '{name}'.");
        message = $"Renamed to {name}";
        return true;
    }

    #endregion

    #region Save / reset / apply

    private static bool CanEditSettings(out string message)
    {
        if (!GameState.IsHost)
        {
            message = "Only the host can change the game settings";
            return false;
        }

        if (!GameState.IsNormalGame)
        {
            message = "Presets work in Classic games only";
            return false;
        }

        if (GameOptionsManager.Instance == null || GameOptionsManager.Instance.CurrentGameOptions == null)
        {
            message = "The game settings are not loaded";
            return false;
        }

        message = "";
        return true;
    }

    private static string CurrentAsBase64()
    {
        var manager = GameOptionsManager.Instance;
        Il2CppStructArray<byte> bytes = manager.gameOptionsFactory.ToBytes(manager.CurrentGameOptions, false);
        var managed = new byte[bytes.Length];
        for (int i = 0; i < managed.Length; i++)
            managed[i] = bytes[i];
        return Convert.ToBase64String(managed);
    }

    private static NormalGameOptionsV12? FromBase64(string base64)
    {
        byte[] managed = Convert.FromBase64String(base64);
        var bytes = new Il2CppStructArray<byte>(managed.Length);
        for (int i = 0; i < managed.Length; i++)
            bytes[i] = managed[i];

        var options = GameOptionsManager.Instance.gameOptionsFactory.FromBytes(bytes);
        if (options == null)
            return null;
        return options.TryCast<NormalGameOptionsV12>();
    }

    /// <summary>
    /// Stores the current game settings (gameRoles == false) or role settings (gameRoles == true) in a slot.
    /// </summary>
    internal static bool SaveCurrent(int index, bool roles, out string message)
    {
        if (!CanEditSettings(out message))
            return false;

        var slot = Get(index);
        string? oldValue = roles ? slot.RoleSettings : slot.GameSettings;
        DateTime? oldTime = roles ? slot.RolesSavedAt : slot.GameSavedAt;

        try
        {
            string data = CurrentAsBase64();
            if (roles)
            {
                slot.RoleSettings = data;
                slot.RolesSavedAt = DateTime.Now;
            }
            else
            {
                slot.GameSettings = data;
                slot.GameSavedAt = DateTime.Now;
            }
        }
        catch (Exception ex)
        {
            Log($"Could not read the current settings: {ex.Message}");
            message = "Could not read the current settings";
            return false;
        }

        if (!Save())
        {
            if (roles) { slot.RoleSettings = oldValue; slot.RolesSavedAt = oldTime; }
            else { slot.GameSettings = oldValue; slot.GameSavedAt = oldTime; }
            message = "Could not save the preset file";
            return false;
        }

        string what = roles ? "Role settings" : "Game settings";
        Log($"{what} saved to slot {index + 1} ('{slot.Name}').");
        message = $"{what} saved to {slot.Name}";
        return true;
    }

    /// <summary>
    /// Puts a slot back to how it started: its default name and nothing saved in it.
    /// </summary>
    internal static bool Reset(int index, out string message)
    {
        if (!GameState.IsHost)
        {
            message = "Only the host can change presets";
            return false;
        }

        var data = Load();
        var old = data.Slots[index];
        data.Slots[index] = new SettingsPresetSlot { Name = DefaultName(index) };

        if (!Save())
        {
            data.Slots[index] = old;
            message = "Could not save the preset file";
            return false;
        }

        Log($"Slot {index + 1} ('{old.Name}') was reset.");
        message = $"{old.Name} was reset";
        return true;
    }

    /// <summary>
    /// Applies what a slot holds to the lobby: its game settings, its role settings, or both.
    /// Lobby capacity, chat language and game mode always stay as they are.
    /// </summary>
    internal static bool Apply(int index, out string message)
    {
        if (!CanEditSettings(out message))
            return false;

        var slot = Get(index);
        if (slot.IsEmpty)
        {
            message = $"{slot.Name} is empty. Right-click it to save the current settings.";
            return false;
        }

        try
        {
            var manager = GameOptionsManager.Instance;
            var current = manager.CurrentGameOptions.TryCast<NormalGameOptionsV12>();
            if (current == null)
            {
                message = "Presets work in Classic games only";
                return false;
            }

            // Start from a copy of the current settings, so anything the slot doesn't hold stays the same
            var result = FromBase64(CurrentAsBase64());
            if (result == null)
            {
                message = "Could not copy the current settings";
                return false;
            }

            if (slot.HasGame)
            {
                var saved = FromBase64(slot.GameSettings!);
                if (saved == null)
                {
                    message = "The saved game settings could not be read";
                    return false;
                }

                saved.roleOptions = result.roleOptions;
                result = saved;
            }

            if (slot.HasRoles)
            {
                var savedRoles = FromBase64(slot.RoleSettings!);
                if (savedRoles == null)
                {
                    message = "The saved role settings could not be read";
                    return false;
                }

                result.roleOptions = savedRoles.roleOptions;
            }

            // Things that belong to the lobby itself, not to a preset
            result.MaxPlayers = current.MaxPlayers;
            result.Keywords = current.Keywords;
            result.GameMode = current.GameMode;
            result.RulesPreset = RulesPresets.Custom;
            if (result.NumImpostors < 1)
                result.NumImpostors = 1;

            manager.GameHostOptions = result.Cast<IGameOptions>();
            manager.CurrentGameOptions = result.Cast<IGameOptions>();
            GameManager.Instance.LogicOptions.SetGameOptions(result.Cast<IGameOptions>());
            GameManager.Instance.LogicOptions.SyncOptions();
            manager.SaveNormalHostOptions();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
            message = "Could not apply the preset";
            return false;
        }

        string parts = slot.HasGame && slot.HasRoles ? "game and role settings" : slot.HasGame ? "game settings" : "role settings";
        Log($"Applied slot {index + 1} ('{slot.Name}'): {parts}.");
        message = $"{slot.Name} applied ({parts})";
        return true;
    }

    #endregion
}
