using AmongUs.Data.Player;
using Assets.InnerNet;
using BetterAmongUs.Enums;
using BetterAmongUs.Utilities;
using BetterAmongUs.Modules;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System.Globalization;
using UnityEngine;

namespace BetterAmongUs.Patches.Client;

[HarmonyPatch]
internal static class AnnouncementPanelPatch
{
    [HarmonyPatch(typeof(PlayerAnnouncementData), nameof(PlayerAnnouncementData.SetAnnouncements))]
    [HarmonyPrefix]
    private static void PlayerAnnouncementData_SetModAnnouncements_Prefix(PlayerAnnouncementData __instance, ref Il2CppReferenceArray<Announcement> aRange)
    {
        // Load and process mod news from github
        ModNews.ProcessModNewsFiles();

        // Sort mod news by date, newest first; on the same day the higher number (the later version) first
        ModNews.AllModNews.Sort((a1, a2) =>
        {
            int byDate = DateTime.Compare(DateTime.Parse(a2.Date), DateTime.Parse(a1.Date));
            return byDate != 0 ? byDate : a2.Number.CompareTo(a1.Number);
        });

        // Convert all mod news to Announcement objects
        var finalAllNews = ModNews.AllModNews.Select(n => n.ToAnnouncement()).ToList();

        // Add original game announcements that aren't mod news
        foreach (var news in aRange)
        {
            if (!ModNews.AllModNews.Any(x => x.Number == news.Number))
            {
                finalAllNews.Add(news);
            }
        }

        // Sort combined list by date (newest first) using proper date parsing; same day: the higher number first
        finalAllNews.Sort((a1, a2) =>
        {
            int byDate = DateTime.Compare(
                DateTime.Parse(a2.Date, null, DateTimeStyles.RoundtripKind),
                DateTime.Parse(a1.Date, null, DateTimeStyles.RoundtripKind));
            return byDate != 0 ? byDate : a2.Number.CompareTo(a1.Number);
        });

        // Convert List<Announcement> back to Il2CppReferenceArray<Announcement> for game compatibility
        aRange = new Il2CppReferenceArray<Announcement>(finalAllNews.Count);
        for (int i = 0; i < finalAllNews.Count; i++)
        {
            aRange[i] = finalAllNews[i];
        }
    }

    [HarmonyPatch(typeof(AnnouncementPanel), nameof(AnnouncementPanel.SetUp))]
    [HarmonyPostfix]
    private static void AnnouncementPanel_SetUpPanel_Postfix(AnnouncementPanel __instance, Announcement announcement)
    {
        // The EBAU logo goes on Even BETTER Among Us news only; the original BetterAmongUs news shows none.
        // A list item can be set up again for another announcement, so an old logo is taken off first.
        var old = __instance.transform.Find("ModLabel");
        bool ebau = announcement.Number >= 100000
            && ModNews.AllModNews.Find(a => a.Number == announcement.Number) is { NewsType: NewsTypes.EBAU };
        if (!ebau)
        {
            if (old != null)
                UnityEngine.Object.Destroy(old.gameObject);
            return;
        }
        if (old != null)
            return;

        var obj = new GameObject("ModLabel");
        obj.transform.SetParent(__instance.transform);
        // Top-left corner of the list item, beside the date
        obj.transform.localPosition = new Vector3(-0.8f, 0.13f, 0.5f);
        obj.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);

        var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = Utils.LoadSprite("BetterAmongUs.Resources.Images.BetterAmongUs-Icon.png", 1225f);
        // Stay inside the list's scroll area
        renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    }
}