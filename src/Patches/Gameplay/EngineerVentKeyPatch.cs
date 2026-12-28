using AmongUs.GameOptions;
using HarmonyLib;

namespace BetterAmongUs.Patches.Gameplay;

/// <summary>
/// Engineers can go in and out of vents with the same vent key Impostors use (V by default, or whatever it is set to
/// in the game's controls). The key presses the Engineer's own Vent button, so the vent cooldown, the time limit
/// inside vents and every other rule work exactly as when the button is clicked. Nothing changes for Impostors.
/// </summary>
[HarmonyPatch]
internal static class EngineerVentKeyPatch
{
    [HarmonyPatch(typeof(KeyboardJoystick), nameof(KeyboardJoystick.HandleHud))]
    [HarmonyPostfix]
    private static void KeyboardJoystick_HandleHud_Postfix()
    {
        try
        {
            if (Rewired.ReInput.players == null)
                return;
            var input = Rewired.ReInput.players.GetPlayer(0);
            if (input == null || !input.GetButtonDown(RewiredConsts.Action.UseVent))
                return;

            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.Role == null || local.Data.IsDead)
                return;
            if (local.Data.RoleType != RoleTypes.Engineer)
                return;
            if (!HudManager.InstanceExists || HudManager.Instance.Chat != null && HudManager.Instance.Chat.IsOpenOrOpening)
                return;

            var button = HudManager.Instance.AbilityButton;
            if (button == null || !button.isActiveAndEnabled)
                return;

            button.DoClick();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "EngineerVentKey");
        }
    }
}
