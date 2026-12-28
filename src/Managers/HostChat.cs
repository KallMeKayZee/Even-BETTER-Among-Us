using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Logic;
using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// Sends text to the lobby chat from your own account, as normal chat messages everyone can read
/// (/explain, /leaderboard send, /sendsummary). Long text is split into messages that fit the chat and sent one
/// at a time with the game's chat cooldown in between, in order. Messages only go out in the lobby or during a
/// meeting; anything still waiting is dropped when you leave the lobby.
/// </summary>
[HarmonyPatch]
internal static class HostChat
{
    /// <summary>Seconds between two messages. The game's own chat cooldown is 3 seconds.</summary>
    private const float Spacing = 3.5f;

    private static readonly Queue<string> _queue = new();
    private static float _nextAt;

    internal static int Waiting => _queue.Count;

    /// <summary>Seconds until everything waiting has been sent (roughly).</summary>
    internal static int SecondsLeft => (int)Math.Ceiling(_queue.Count * Spacing);

    /// <summary>The chat can be written to right now (lobby, or a meeting).</summary>
    internal static bool CanSendNow =>
        PlayerControl.LocalPlayer != null && HudManager.InstanceExists && !GameState.IsFreePlay && !GameState.IsLocalGame
        && (GameState.IsLobby || GameState.IsMeeting);

    /// <summary>Queues text to be sent. Returns how many chat messages it became.</summary>
    internal static int Send(IEnumerable<string> lines)
    {
        int count = 0;
        foreach (var line in lines)
        {
            foreach (var part in ChatText.Split(ChatText.StripTags(line)))
            {
                _queue.Enqueue(part);
                count++;
            }
        }
        return count;
    }

    internal static int Send(string text) => Send([text]);

    internal static void Clear() => _queue.Clear();

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    private static void HudManager_Update_Postfix()
    {
        if (_queue.Count == 0)
            return;

        try
        {
            // Left the lobby: nothing more is sent
            if (PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null)
            {
                _queue.Clear();
                return;
            }

            if (!CanSendNow || Time.realtimeSinceStartup < _nextAt)
                return;

            // Wait for the game's chat cooldown too (for example right after typing a message yourself)
            if (HudManager.Instance.Chat != null && HudManager.Instance.Chat.timeSinceLastMessage < 3.1f)
                return;

            string message = _queue.Dequeue();
            PlayerControl.LocalPlayer.RpcSendChat(message);
            _nextAt = Time.realtimeSinceStartup + Spacing;

            // Keep the game's own chat cooldown in step, so typing in between can't flood the chat
            if (HudManager.Instance.Chat != null)
                HudManager.Instance.Chat.timeSinceLastMessage = 0f;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "HostChat");
            _queue.Clear();
        }
    }
}
