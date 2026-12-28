using BetterAmongUs.Generated;
using BetterAmongUs.Structs;
using BetterAmongUs.Utilities;
using System.Text.Json.Serialization;

namespace BetterAmongUs.Data.Json;

/// <summary>
/// Represents the main data file for BetterAmongUs, containing outfit presets and cheat detection data.
/// </summary>
internal sealed class BetterDataFile : AbstractJsonFile
{
    /// <summary>
    /// Gets the file path for the BetterAmongUs data file.
    /// </summary>
    internal override string FilePath => BetterDataManager.Files.dataFilePath;

    /// <summary>
    /// Loads the data file and performs post-load processing.
    /// </summary>
    /// <returns>True if loading was successful, false otherwise.</returns>
    protected override bool Load()
    {
        var success = base.Load();
        if (success)
        {
            // Outfit presets can now be added/removed, so make sure the list is never empty
            // and the selected index always points at an existing preset
            if (OutfitData == null)
                OutfitData = [];
            // The first entry is the Among Us preset (the outfit you wear without a preset); it always exists
            if (OutfitData.Count == 0)
                OutfitData.Add(new OutfitData());

            bool trimmed = false;
            if (!OutfitPresetsTrimmed)
            {
                // Older versions always kept six presets, most of them empty. From now on only presets that were
                // actually made are listed, so the empty ones are removed once (nothing a player made is lost)
                int before = OutfitData.Count;
                SelectedOutfitPreset = BetterAmongUs.Modules.Logic.SmallRules.RemoveBlankPresets(OutfitData, preset => preset == null || preset.IsBlank, SelectedOutfitPreset);
                OutfitData.RemoveAll(preset => preset == null);
                if (OutfitData.Count == 0)
                    OutfitData.Add(new OutfitData());
                OutfitPresetsTrimmed = true;
                trimmed = true;
                BAUPlugin.Logger.Log($"Outfit presets: removed {before - OutfitData.Count} empty presets, {OutfitData.Count - 1} left", "OutfitData");
            }
            SelectedOutfitPreset = Math.Clamp(SelectedOutfitPreset, 0, OutfitData.Count - 1);
            AllCheatData = [.. CheatData, .. SickoData, .. AUMData, .. KNData, .. MMCData];
            if (trimmed)
                Save();
        }
        return success;
    }

    /// <summary>
    /// Saves the data file, updating the combined cheat data before saving.
    /// </summary>
    /// <returns>True if saving was successful, false otherwise.</returns>
    internal override bool Save()
    {
        AllCheatData = [.. CheatData, .. SickoData, .. AUMData, .. KNData, .. MMCData];
        return base.Save();
    }

    /// <summary>
    /// Attempts to get cheat information for the specified player.
    /// </summary>
    /// <param name="data">The player information to check.</param>
    /// <param name="info">When this method returns, contains the title and hex color if cheat info is found; otherwise, empty strings.</param>
    /// <returns>True if cheat information was found for the player; otherwise, false.</returns>
    internal bool TryGetCheatInfo(NetworkedPlayerInfo data, out (string title, string hexColor) info)
    {
        info = ("", "");

        // Never about the user of this game, or a player on the whitelist
        if (BetterAmongUs.Modules.AntiCheat.SelfGuard.IsSelf(data) || BetterAmongUs.Modules.AntiCheat.AntiCheatWhitelist.Contains(data))
            return false;

        if (SickoData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_SickoUser.LocalizedString, Colors.SickoHexColor);
            return true;
        }
        else if (AUMData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_AUMUser.LocalizedString, Colors.AUMHexColor);
            return true;
        }
        else if (KNData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_KNUser.LocalizedString, Colors.KNHexColor);
            return true;
        }
        else if (MMCData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_MMCUser.LocalizedString, Colors.MMCHexColor);
            return true;
        }
        else if (CheatData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_FlaggedPlayer.LocalizedString, Colors.CheaterHexColor);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Checks if player data matches any known cheat entries.
    /// </summary>
    /// <param name="data">The player information to check.</param>
    /// <returns>True if the player matches a cheat entry, false otherwise.</returns>
    internal bool CheckPlayerData(NetworkedPlayerInfo data) =>
        CheckPlayerDataWithReason(data).check;

    /// <summary>
    /// Checks if player data matches any known cheat entries and provides a reason if found.
    /// </summary>
    /// <param name="data">The player information to check.</param>
    /// <returns>A tuple containing whether a match was found and the reason for the match.</returns>
    internal (bool check, string reason) CheckPlayerDataWithReason(NetworkedPlayerInfo data)
    {
        if (BetterAmongUs.Modules.AntiCheat.SelfGuard.IsSelf(data) || BetterAmongUs.Modules.AntiCheat.AntiCheatWhitelist.Contains(data))
            return (false, "");

        foreach (var info in AllCheatData)
        {
            var (check, reason) = info.CheckPlayerDataWithReason(data);
            if (check)
            {
                return (true, reason);
            }
        }

        return (false, "");
    }

    /// <summary>
    /// Gets or sets the combined collection of all cheat detection data.
    /// </summary>
    internal HashSet<UserInfo> AllCheatData { get; set; } = [];

    /// <summary>
    /// Gets or sets the index of the currently selected outfit preset.
    /// </summary>
    [JsonPropertyName("selectedOutfitPreset")]
    public int SelectedOutfitPreset { get; set; } = 0;

    /// <summary>
    /// Gets or sets the collection of outfit presets.
    /// </summary>
    [JsonPropertyName("outfitData")]
    public List<OutfitData> OutfitData { get; set; } = [new()];

    /// <summary>
    /// True once the empty presets older versions filled the list with have been removed (done once).
    /// </summary>
    [JsonPropertyName("outfitPresetsTrimmed")]
    public bool OutfitPresetsTrimmed { get; set; } = false;

    /// <summary>
    /// Gets or sets the collection of known cheat user data.
    /// </summary>
    [JsonPropertyName("cheatData")]
    public HashSet<UserInfo> CheatData { get; set; } = [];

    /// <summary>
    /// Gets or sets the collection of Sicko cheat user data.
    /// </summary>
    [JsonPropertyName("sickoData")]
    public HashSet<UserInfo> SickoData { get; set; } = [];

    /// <summary>
    /// Gets or sets the collection of AUM cheat user data.
    /// </summary>
    [JsonPropertyName("aumData")]
    public HashSet<UserInfo> AUMData { get; set; } = [];

    /// <summary>
    /// Gets or sets the collection of Kill Network cheat user data.
    /// </summary>
    [JsonPropertyName("knData")]
    public HashSet<UserInfo> KNData { get; set; } = [];

    /// <summary>
    /// Gets or sets the collection of Mod Menu Crew cheat user data.
    /// </summary>
    [JsonPropertyName("mmcData")]
    public HashSet<UserInfo> MMCData { get; set; } = [];
}