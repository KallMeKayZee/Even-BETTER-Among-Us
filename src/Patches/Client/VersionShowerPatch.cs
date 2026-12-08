using BetterAmongUs.Generated;
using BetterAmongUs.Managers;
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
        string versionLine = $"<color=#0dff00>{mark}{bau}{mark} {EvenBetter.VERSION_STRING}</color> <color=#ababab>~</color> {Utils.GetPlatformName(BAUPlugin.PlatformData.Platform)} v{BAUPlugin.AmongUsVersion} ({BAUPlugin.AppVersion})";

        // "By Seanneverleft [Discord logo]" right after the version, in the same text so it has the same size
        string credit = $" <color={CreditBadge.MenuColor}>By {CreditBadge.Author}</color>";
        if (CreditBadge.Attach(__instance.text))
            credit += " " + CreditBadge.IconTag;

        __instance.text.enableWordWrapping = false;
        __instance.text.text = versionLine + credit;
    }
}
