using BetterAmongUs.Attributes;
using BetterAmongUs.Managers.AutoFarm;
using UnityEngine;

namespace BetterAmongUs.MonoScripts;

/// <summary>
/// Drives the Auto Farm's menu, farm bar and Spoof IP boxes (and the main menu's version line) once per frame. Lives on its own object that
/// survives scene changes, because the farm crosses the menu, lobby and game scenes.
/// </summary>
[RegisterInIl2Cpp]
internal sealed class AutoFarmRunner : MonoBehaviour
{
    private void Update()
    {
        BetterAmongUs.Modules.CrashLog.Beat();
        BetterAmongUs.Data.Json.OutfitData.InitializeWhenLoaded();
        BetterAmongUs.Modules.AntiCheat.AntiCheatPrompt.Tick();
        BetterAmongUs.Modules.AntiCheat.LobbyBans.Tick();
        BetterAmongUs.Modules.HitchLog.Tick();
        FarmBridge.Tick();
        SpoofIp.Tick();
        FarmMenu.Update();
        FarmHud.Update();
        BetterAmongUs.Managers.WardrobeSearch.Tick();
        BetterAmongUs.Managers.WardrobeSelfTest.Tick();
        BetterAmongUs.Managers.NewsSelfTest.Tick();
        BetterAmongUs.Managers.SettingsSelfTest.Tick();
        BetterAmongUs.Modules.AntiCheat.SelfGuard.Tick();
        BetterAmongUs.Modules.AntiCheat.NcauList.Tick();
        BetterAmongUs.Managers.MenuVersionFx.Tick();
    }

    private void LateUpdate()
    {
        BetterAmongUs.Modules.HitchLog.LateTick();
    }

    private void OnApplicationQuit()
    {
        BetterAmongUs.Modules.CrashLog.CleanExit();
        FarmBridge.OnQuit();
    }
}
