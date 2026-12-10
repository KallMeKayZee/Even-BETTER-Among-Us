using BetterAmongUs.Attributes;
using BetterAmongUs.Managers.AutoFarm;
using UnityEngine;

namespace BetterAmongUs.MonoScripts;

/// <summary>
/// Drives the Auto Farm once per frame and keeps its menu and Stop button up to date.
/// Lives on its own object that survives scene changes, because the farm crosses the menu, lobby and game scenes.
/// </summary>
[RegisterInIl2Cpp]
internal sealed class AutoFarmRunner : MonoBehaviour
{
    private void Update()
    {
        BetterAmongUs.Modules.HitchLog.Tick();
        AutoFarm.Tick();
        AutoFarmMenu.Update();
    }

    private void LateUpdate()
    {
        BetterAmongUs.Modules.HitchLog.LateTick();
    }

    // A normal quit (not a crash): the farm should not resume on the next start
    private void OnApplicationQuit()
    {
        AutoFarm.OnQuit();
    }
}
