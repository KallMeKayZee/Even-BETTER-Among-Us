#pragma warning disable CS0162

using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BetterAmongUs.Attributes;
using BetterAmongUs.Data;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Data.Json;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.OptionItems;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.Network;
using BetterAmongUs.Patches.Client;
using BetterAmongUs.Patches.Gameplay.UI.Settings;
using BetterAmongUs.Utilities;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BetterAmongUs;

[BepInPlugin(ModInfo.PLUGIN_GUID, EvenBetter.PLUGIN_NAME, EvenBetter.VERSION_NUMBER)]
[BepInProcess(ModInfo.AmongUs.PROCESS_NAME)]
internal partial class BAUPlugin : BasePlugin
{
    /// <summary>
    /// Gets the BAUPlugin instance.
    /// </summary>
    internal static BAUPlugin? Instance { get; private set; }

    /// <summary>
    /// Gets the Harmony instance used for patching.
    /// </summary>
    internal static Harmony Harmony { get; } = new Harmony(ModInfo.PLUGIN_GUID);

    /// <summary>
    /// Gets the application version string.
    /// </summary>
    internal static string AppVersion => Application.version;

    /// <summary>
    /// Gets the Among Us version string from reference data.
    /// </summary>
    internal static string AmongUsVersion => ReferenceDataManager.Instance.Refdata.userFacingVersion;

    /// <summary>
    /// Gets platform-specific data.
    /// </summary>
    internal static PlatformSpecificData PlatformData => global::Constants.GetPlatformData();

    /// <summary>
    /// Gets the list of all PlayerControl instances.
    /// </summary>
    internal static List<PlayerControl> AllPlayerControls = [];

    /// <summary>
    /// Gets the list of all alive PlayerControl instances.
    /// </summary>
    internal static List<PlayerControl> AllAlivePlayerControls => [.. AllPlayerControls.Where(pc => pc.IsAlive())];

    /// <summary>
    /// Gets all DeadBody objects in the scene.
    /// </summary>
    internal static DeadBody[] AllDeadBodys => [.. UnityEngine.Object.FindObjectsOfType<DeadBody>()];

    /// <summary>
    /// Gets all Vent objects in the scene.
    /// </summary>
    internal static Vent[] AllVents => UnityEngine.Object.FindObjectsOfType<Vent>();

    /// <summary>
    /// Gets the BAU logger instance.
    /// </summary>
    internal static BAULogger Logger { get; private set; } = null!;

    /// <summary>
    /// Gets the BepInEx logger instance.
    /// </summary>
    private static ManualLogSource? _manualLogSource;

    public override void Load()
    {
        Instance = this;
        CrashLog.Init();

        try
        {
            foreach (var listener in BepInEx.Logging.Logger.Listeners)
            {
                if (listener.GetType().Name.ToLower().Contains("Unity"))
                {
                    BepInEx.Logging.Logger.Listeners.Remove(listener);
                    break;
                }
            }

            if (!ModInfo.Starlight)
            {
                SetupConsole();
            }

            RegisterInIl2Cpp.Initialize();
            IL2CPPChainloader.Instance.Finished += OnChainloaderFinished;
        }
        catch (Exception ex)
        {
            Logger.Error(ex);
        }
    }

    /// <summary>
    /// Runs when the BepInEx Chainloader has finished.
    /// </summary>
    private void OnChainloaderFinished()
    {
        if (BAUModdedSupportEvents.OnBAULoadEvent.InvokeAll(this).Any(b => b == false))
            return;

        BAUModdedSupportFlags.Initialize();
        GithubAPI.Connect();
        BAUConfigs.LoadConfigs();
        BetterDataManager.Initialize();
        AudioOverrideManager.Initialize();
        Translator.Initialize();
        Harmony.PatchAll();
        BetterAmongUs.Managers.AutoFarm.FarmBridge.Init();
        HitchLog.Initialize(Harmony);
        GameSettingsPatch.SetupSettings(true);
        BAUModdedSupportEvents.OnBAUOptionsLoadedEvent.InvokeAll([.. OptionItem.AllOptions.Cast<object>()]);
        AutoRegisterAttribute.Initialize();
        OutfitData.Initialize();
        SceneManager.add_sceneLoaded((Action<Scene, LoadSceneMode>)OnSceneLoaded);

        Logger.Log($"{EvenBetter.PLUGIN_NAME} successfully loaded!");

        string SupportedVersions = string.Join(" ", ModInfo.SupportedAmongUsVersions);
        Logger.Log($"{EvenBetter.PLUGIN_NAME} {EvenBetter.VERSION_STRING}-{ModInfo.BuildDate} - [{AppVersion} --> {SupportedVersions}] {Utils.GetPlatformName(PlatformData.Platform)}");
    }

    /// <summary>
    /// Unloads the mod to switch to vanilla.
    /// </summary>
    internal void UnloadBAU()
    {
        ConsoleManager.DetachConsole();
        BetterNotificationManager.Detach();
        ClientPatch.Unpatch();
        Harmony.UnpatchAll();
        ModManager.Instance.ModStamp.gameObject.SetActive(false);
        SceneChanger.ChangeScene("MainMenu");
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode _)
    {
        if (AmongUsClient.Instance != null)
        {
            if (scene.name == AmongUsClient.Instance.MainMenuScene)
            {
                BAUModdedSupportFlags.ClearTempFlags();
            }
        }
    }

    /// <summary>
    /// Sets up the console window for logging.
    /// </summary>
    private static void SetupConsole()
    {
        Encryptor.Initialize();
        ConsoleManager.CreateConsole();
        ConsoleManager.ConfigPreventClose.Value = true;
        if (ConsoleManager.ConfigConsoleEnabled.Value) ConsoleManager.DetachConsole();
        ConsoleManager.ConfigConsoleEnabled.Value = false;
        ConsoleManager.SetConsoleTitle($"Among Us - {EvenBetter.SHORT_NAME} Console");
        _manualLogSource = BepInEx.Logging.Logger.CreateLogSource(EvenBetter.PLUGIN_NAME);
        Logger = new BAULogger(_manualLogSource);
        var customLogListener = new CustomLogListener(Logger);
        BepInEx.Logging.Logger.Listeners.Add(customLogListener);
        ConsoleManager.SetConsoleColor(ConsoleColor.Green);
        ConsoleManager.ConsoleStream.WriteLine(EvenBetter.CONSOLE_BANNER);
    }
}