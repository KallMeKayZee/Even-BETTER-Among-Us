using BetterAmongUs.Generated;
using BetterAmongUs.Managers;
using BetterAmongUs.Managers.AutoFarm;
using BetterAmongUs.Utilities;
using HarmonyLib;

namespace BetterAmongUs.Patches.Client;

[HarmonyPatch]
internal static class VersionShowerPatch
{
    [HarmonyPatch(typeof(VersionShower), nameof(VersionShower.Start))]
    [HarmonyPostfix]
    private static void VersionShower_Start_Postfix(VersionShower __instance)
    {
        string mark = TranslationStrings.BAUMark.LocalizedString;
        string bau = TranslationStrings.BAU.LocalizedString;
        string name = $"{mark}{bau}{mark} {EvenBetter.VERSION_STRING}";
        string rest = $" <color=#ababab>~</color> {Utils.GetPlatformName(BAUPlugin.PlatformData.Platform)} v{BAUPlugin.AmongUsVersion} ({BAUPlugin.AppVersion})";

        // "By Seanneverleft [Discord logo]" right after the version, in the same text so it has the same size; clicking it opens the Discord server
        string credit = $"<color={CreditBadge.MenuColor}>By {CreditBadge.Author}</color>";
        if (CreditBadge.Attach(__instance.text))
            credit += " " + CreditBadge.IconTag;

        __instance.text.enableWordWrapping = false;
        // The name shimmers through shades of green (animated by the menu runner)
        MenuVersionFx.Attach(__instance.text, name, rest, credit);
        FarmBridge.EnsureRunner();
    }
}
