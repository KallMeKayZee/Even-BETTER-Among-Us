using BetterAmongUs.Utilities;
using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Ghosts see who votes for whom the moment each vote is cast, instead of waiting for the results.
/// The voter's coloured icon appears on the player they voted for (or under Skipped Voting). Shown even when
/// votes are anonymous. Living players see nothing different.
/// </summary>
[HarmonyPatch]
internal static class GhostVotesPatch
{
    private static MeetingHud? _meeting;
    private static readonly HashSet<byte> _shownVoters = [];
    private static readonly Dictionary<byte, int> _countPerTarget = [];
    private static readonly List<GameObject> _icons = [];

    private static void Reset(MeetingHud? meeting)
    {
        _meeting = meeting;
        _shownVoters.Clear();
        _countPerTarget.Clear();
        _icons.Clear();
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    [HarmonyPostfix]
    private static void MeetingHud_Update_Postfix(MeetingHud __instance)
    {
        try
        {
            if (_meeting != __instance)
                Reset(__instance);

            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || !local.Data.IsDead)
                return;

            if (__instance.state is MeetingHud.MeetingStates.Results or MeetingHud.MeetingStates.Proceeding)
                return;

            // Ghosts have no Skip Vote button, so the Skipped Voting row stands in its place from the start of the
            // meeting: that is where skips are shown (now and in the results)
            if (__instance.SkippedVoting != null && !__instance.SkippedVoting.activeSelf)
                __instance.SkippedVoting.SetActive(true);

            foreach (var voter in __instance.playerStates)
            {
                if (voter == null || !voter.DidVote || _shownVoters.Contains(voter.PlayerId))
                    continue;

                byte target = voter.VotedForId;
                Transform? parent = null;

                if (target == PlayerVoteArea.SkippedVote)
                {
                    // The Skip Vote button is hidden for ghosts, so skips go where the results show them:
                    // the "Skipped Voting" row
                    if (__instance.SkippedVoting != null)
                        parent = __instance.SkippedVoting.transform;
                }
                else if (target != PlayerVoteArea.HasNotVoted && target != PlayerVoteArea.MissedVote && target != PlayerVoteArea.DeadVote)
                {
                    foreach (var area in __instance.playerStates)
                    {
                        if (area != null && area.PlayerId == target)
                        {
                            parent = area.transform;
                            break;
                        }
                    }
                }

                // The vote itself hasn't reached us yet
                if (parent == null)
                    continue;

                var voterInfo = GameData.Instance.GetPlayerById(voter.PlayerId);
                if (voterInfo == null)
                    continue;

                _countPerTarget.TryGetValue(target, out int index);
                _countPerTarget[target] = index + 1;
                _shownVoters.Add(voter.PlayerId);

                __instance.BloopAVoteIcon(voterInfo, index, parent);

                // The new icon is the last child; show the voter's colour even with anonymous votes
                var icon = parent.GetChild(parent.childCount - 1);
                if (icon != null)
                {
                    _icons.Add(icon.gameObject);
                    var renderer = icon.GetComponent<SpriteRenderer>();
                    if (renderer != null)
                        PlayerMaterial.SetColors(voterInfo.DefaultOutfit.ColorId, renderer);
                }
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "GhostVotes");
        }
    }

    private static void CleanSpreader(VoteSpreader? spreader)
    {
        if (spreader == null || spreader.Votes == null)
            return;
        for (int i = spreader.Votes.Count - 1; i >= 0; i--)
        {
            var vote = spreader.Votes[i];
            if (vote == null || _icons.Any(icon => icon != null && icon == vote.gameObject))
                spreader.Votes.RemoveAt(i);
        }
    }

    // The game puts every vote icon up itself for the results, so the live ones are removed first
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.PopulateResults))]
    [HarmonyPrefix]
    private static void MeetingHud_PopulateResults_Prefix(MeetingHud __instance)
    {
        try
        {
            foreach (var icon in _icons)
            {
                try
                {
                    if (icon == null)
                        continue;
                    // Each vote row lays its icons out with a VoteSpreader. A removed icon left in its list stops the
                    // row from laying out the result icons, so they all piled up in one spot: take it out first.
                    var renderer = icon.GetComponent<SpriteRenderer>();
                    var spreader = icon.transform.parent != null ? icon.transform.parent.GetComponent<VoteSpreader>() : null;
                    if (spreader != null && renderer != null && spreader.Votes != null)
                        spreader.Votes.Remove(renderer);
                    icon.transform.SetParent(null);
                    UnityEngine.Object.Destroy(icon);
                }
                catch (Exception ex)
                {
                    BAUPlugin.Logger.Error(ex, "GhostVotes");
                }
            }

            // Safety net: no row keeps an empty entry in its list
            foreach (var area in __instance.playerStates)
                if (area != null) CleanSpreader(area.GetComponent<VoteSpreader>());
            if (__instance.SkippedVoting != null)
                CleanSpreader(__instance.SkippedVoting.GetComponent<VoteSpreader>());
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "GhostVotes");
        }

        Reset(__instance);
        // Stop the live view from adding icons again during the results
        foreach (var voter in __instance.playerStates)
        {
            if (voter != null)
                _shownVoters.Add(voter.PlayerId);
        }
    }

    // The results always show the Skipped Voting row with the skips on it, for ghosts too. (It used to be hidden here,
    // which made the row and its skip votes disappear from a ghost's results.)
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.PopulateResults))]
    [HarmonyPostfix]
    private static void MeetingHud_PopulateResults_Postfix(MeetingHud __instance)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || !local.Data.IsDead)
                return;
            if (__instance.SkippedVoting != null && !__instance.SkippedVoting.activeSelf)
                __instance.SkippedVoting.SetActive(true);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "GhostVotes");
        }
    }
}
