using BetterAmongUs.Attributes;
using BetterAmongUs.Managers;
using UnityEngine;

namespace BetterAmongUs.MonoScripts;

/// <summary>
/// Drives the Find GL search once per frame and keeps its status box up to date.
/// Lives on its own object that survives scene changes, because the search crosses the menu, lobby and game scenes.
/// </summary>
[RegisterInIl2Cpp]
internal sealed class GlitchedLobbyFinderRunner : MonoBehaviour
{
    private void Update()
    {
        GlitchedLobbyFinder.Tick();
        GlitchedLobbyFinderOverlay.Update();
        BetterAmongUs.Patches.Gameplay.UI.FindGlButtonPatch.RefreshLabel();
    }
}
