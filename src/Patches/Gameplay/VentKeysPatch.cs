using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay;

/// <summary>
/// While in a vent (impostor or engineer), W, A, S and D move to the connected vent in that direction,
/// the same as clicking its arrow.
/// </summary>
[HarmonyPatch]
internal static class VentKeysPatch
{
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    private static void HudManager_Update_Postfix()
    {
        try
        {
            var player = PlayerControl.LocalPlayer;
            if (player == null || !player.inVent)
                return;

            Vector2 wanted;
            if (Input.GetKeyDown(KeyCode.W)) wanted = Vector2.up;
            else if (Input.GetKeyDown(KeyCode.S)) wanted = Vector2.down;
            else if (Input.GetKeyDown(KeyCode.A)) wanted = Vector2.left;
            else if (Input.GetKeyDown(KeyCode.D)) wanted = Vector2.right;
            else return;

            var vent = Vent.currentVent;
            if (vent == null)
                return;

            // The connected vent whose direction is closest to the key pressed
            Vector2 here = vent.transform.position;
            int best = -1;
            float bestScore = 0.35f;
            var options = new[] { vent.Left, vent.Right, vent.Center };
            for (int i = 0; i < options.Length; i++)
            {
                var other = options[i];
                if (other == null)
                    continue;
                Vector2 direction = ((Vector2)other.transform.position - here).normalized;
                float score = Vector2.Dot(direction, wanted);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            switch (best)
            {
                case 0: vent.ClickLeft(); break;
                case 1: vent.ClickRight(); break;
                case 2: vent.ClickCenter(); break;
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "VentKeys");
        }
    }
}
