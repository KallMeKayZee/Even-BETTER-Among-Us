using AmongUs.Data;
using BetterAmongUs.Modules.Support;

namespace BetterAmongUs.Data.Json;

/// <summary>
/// Represents outfit data including hat, pet, skin, visor, and nameplate information.
/// </summary>
[Serializable]
internal sealed class OutfitData
{
    /// <summary>
    /// The ID of the hat.
    /// </summary>
    public string HatId = HatData.EmptyId;

    /// <summary>
    /// The ID of the pet.
    /// </summary>
    public string PetId = PetData.EmptyId;

    /// <summary>
    /// The ID of the skin.
    /// </summary>
    public string SkinId = SkinData.EmptyId;

    /// <summary>
    /// The ID of the visor.
    /// </summary>
    public string VisorId = VisorData.EmptyId;

    /// <summary>
    /// The ID of the nameplate.
    /// </summary>
    public string NamePlateId = NamePlateData.EmptyId;

    /// <summary>
    /// Gets the outfit data for the currently selected preset.
    /// </summary>
    /// <returns>The outfit data for the current preset.</returns>
    internal static OutfitData GetCurrentOutfitData() =>
        BetterDataManager.Files.BetterDataFile.OutfitData.ElementAt(BetterDataManager.Files.BetterDataFile.SelectedOutfitPreset);

    /// <summary>
    /// Gets the outfit data for a specific preset index.
    /// </summary>
    /// <param name="index">The index of the preset to retrieve.</param>
    /// <returns>The outfit data for the specified preset.</returns>
    internal static OutfitData GetOutfitDataAt(int index) =>
        BetterDataManager.Files.BetterDataFile.OutfitData.ElementAt(index);

    /// <summary>
    /// True when nothing is worn in this preset (no hat, pet, skin, visor or nameplate).
    /// </summary>
    internal bool IsBlank =>
        (string.IsNullOrEmpty(HatId) || HatId == HatData.EmptyId) &&
        (string.IsNullOrEmpty(PetId) || PetId == PetData.EmptyId) &&
        (string.IsNullOrEmpty(SkinId) || SkinId == SkinData.EmptyId) &&
        (string.IsNullOrEmpty(VisorId) || VisorId == VisorData.EmptyId) &&
        (string.IsNullOrEmpty(NamePlateId) || NamePlateId == NamePlateData.EmptyId);

    /// <summary>
    /// Adds a new preset containing the outfit currently being worn and selects it. There is no limit on how many
    /// presets can be made.
    /// </summary>
    /// <returns>The index of the new preset.</returns>
    internal static int AddCurrentOutfitAsPreset()
    {
        var file = BetterDataManager.Files.BetterDataFile;
        var data = new OutfitData();
        data.UpdateFromCustomizationData();
        file.OutfitData.Add(data);
        file.SelectedOutfitPreset = file.OutfitData.Count - 1;
        file.Save();
        return file.SelectedOutfitPreset;
    }

    /// <summary>
    /// Removes the preset at the given index. The default preset (index 0) can't be removed.
    /// </summary>
    /// <param name="index">The preset index to remove.</param>
    /// <param name="removedSelected">True if the removed preset was the selected one.</param>
    /// <returns>True if a preset was removed.</returns>
    internal static bool RemovePresetAt(int index, out bool removedSelected)
    {
        removedSelected = false;
        var file = BetterDataManager.Files.BetterDataFile;
        if (index <= 0 || index >= file.OutfitData.Count)
            return false;

        removedSelected = file.SelectedOutfitPreset == index;
        file.OutfitData.RemoveAt(index);

        if (removedSelected)
            file.SelectedOutfitPreset = 0;
        else if (file.SelectedOutfitPreset > index)
            file.SelectedOutfitPreset--;

        file.Save();
        return true;
    }

    private static bool ignoreChange;
    private static bool _initPending;

    /// <summary>
    /// Finishes <see cref="Initialize"/> once the game has loaded the player data (checked every frame).
    /// </summary>
    internal static void InitializeWhenLoaded()
    {
        if (_initPending && DataManager.IsPlayerLoaded)
            Initialize();
    }

    /// <summary>
    /// Initializes the outfit data system and sets up change listeners.
    /// </summary>
    internal static void Initialize()
    {
        // Wait until the game has loaded the player data itself. On the Microsoft Store version that data is the
        // Xbox save, which is only there once the game has signed in; reading it before then makes the game start a
        // new, empty profile (age check again, all news unread) instead of loading the real one.
        if (!DataManager.IsPlayerLoaded)
        {
            _initPending = true;
            return;
        }
        _initPending = false;

        FindCurrentPreset();

        var Save = () =>
        {
            if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_OutfitPresets))
                return;

            if (ignoreChange)
                return;

            GetCurrentOutfitData().UpdateFromCustomizationData();
            BetterDataManager.Files.BetterDataFile.Save();
        };

        // Use the game's own add_ methods, never +=. Here += compiles to a plain field write that the game's
        // garbage collector doesn't notice, so the listener can be freed and the next hat change crashes the game.
        DataManager.Player.Customization.add_OnHatChanged(Save);
        DataManager.Player.Customization.add_OnPetChanged(Save);
        DataManager.Player.Customization.add_OnSkinChanged(Save);
        DataManager.Player.Customization.add_OnVisorChanged(Save);
        DataManager.Player.Customization.add_OnNamePlateChanged(Save);
        Save.Invoke();
    }

    /// <summary>
    /// Finds the preset that matches the current player customization and sets it as selected.
    /// </summary>
    internal static void FindCurrentPreset()
    {
        var allOutfitData = BetterDataManager.Files.BetterDataFile.OutfitData;
        for (int i = 0; i < allOutfitData.Count; i++)
        {
            var data = allOutfitData.ElementAt(i);
            if (data.HatId == DataManager.Player.Customization.Hat &&
                data.PetId == DataManager.Player.Customization.Pet &&
                data.SkinId == DataManager.Player.Customization.Skin &&
                data.VisorId == DataManager.Player.Customization.Visor &&
                data.NamePlateId == DataManager.Player.Customization.NamePlate)
            {
                BetterDataManager.Files.BetterDataFile.SelectedOutfitPreset = i;
                return;
            }
        }

        BetterDataManager.Files.BetterDataFile.SelectedOutfitPreset = 0;
    }

    /// <summary>
    /// Validates the outfit data by ensuring all IDs correspond to unlocked items.
    /// </summary>
    private void ValidateOutfit()
    {
        if (!HatManager.Instance.GetUnlockedHats().Any(item => item.ProductId == HatId))
            HatId = HatData.EmptyId;
        if (!HatManager.Instance.GetUnlockedPets().Any(item => item.ProductId == PetId))
            PetId = PetData.EmptyId;
        if (!HatManager.Instance.GetUnlockedSkins().Any(item => item.ProductId == SkinId))
            SkinId = SkinData.EmptyId;
        if (!HatManager.Instance.GetUnlockedVisors().Any(item => item.ProductId == VisorId))
            VisorId = VisorData.EmptyId;
        if (!HatManager.Instance.GetUnlockedNamePlates().Any(item => item.ProductId == NamePlateId))
            NamePlateId = NamePlateData.EmptyId;
    }

    /// <summary>
    /// Applies the outfit data to the player's customization, invoking a callback after loading.
    /// </summary>
    /// <param name="callback">The callback to invoke after loading the outfit.</param>
    internal void ApplyToCustomizationData(Action callback)
    {
        ValidateOutfit();

        ignoreChange = true;
        DataManager.Player.Customization.Hat = HatId;
        DataManager.Player.Customization.Pet = PetId;
        DataManager.Player.Customization.Skin = SkinId;
        DataManager.Player.Customization.Visor = VisorId;
        DataManager.Player.Customization.NamePlate = NamePlateId;
        ignoreChange = false;

        callback.Invoke();
        BetterDataManager.Files.BetterDataFile.Save();
    }

    /// <summary>
    /// Updates the outfit data from the player's current customization.
    /// </summary>
    internal void UpdateFromCustomizationData()
    {
        HatId = DataManager.Player.Customization.Hat;
        PetId = DataManager.Player.Customization.Pet;
        SkinId = DataManager.Player.Customization.Skin;
        VisorId = DataManager.Player.Customization.Visor;
        NamePlateId = DataManager.Player.Customization.NamePlate;
    }

    /// <summary>
    /// Converts to network player outfit.
    /// </summary>
    /// <returns></returns>
    internal NetworkedPlayerInfo.PlayerOutfit ToPlayerOutfit()
    {
        return new NetworkedPlayerInfo.PlayerOutfit
        {
            HatId = HatId,
            PetId = PetId,
            SkinId = SkinId,
            VisorId = VisorId,
            NamePlateId = NamePlateId,
            ColorId = DataManager.Player.Customization.Color
        };
    }
}