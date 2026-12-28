using BetterAmongUs.Data.Config;
using BetterAmongUs.Managers;
using BetterAmongUs.Patches.Gameplay.UI.Settings;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Utilities;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BetterAmongUs.Modules.AntiCheat;

/// <summary>
/// The anti-cheat never kicks or bans by itself. When it would, it asks the host in the chat first:
/// /y kicks or bans the player (whichever "When cheating" is set to), /n leaves them in the lobby.
/// After a no, the player is asked about again only when they trigger the anti-cheat again (at most
/// once every 30 seconds); just being on the cheater list does not ask again.
/// Players on the whitelist are never asked about.
/// </summary>
internal static class AntiCheatPrompt
{
    private const float AskAgainAfter = 30f;

    private sealed class Pending
    {
        internal PlayerControl Player = null!;
        internal int ClientId;
        internal string Name = "";
        internal string FriendCode = "";
        internal string HashPuid = "";
        internal bool Ban;
        internal string KickMessage = "";
        internal string Reason = "";
        internal string Key = "";
        // False for the host's own rules (ban lists, chat filter, minimum level): kicked the normal way, not as an anti-cheat ban
        internal bool AntiCheat = true;
    }

    private static readonly List<Pending> _queue = [];
    // Players the host said no about: key -> time of the no
    private static readonly Dictionary<string, float> _declined = [];

    /// <summary>True while a kick the host confirmed is being carried out.</summary>
    internal static bool Confirming { get; private set; }

    internal static bool HasPending => _queue.Count > 0;

    private static string KeyOf(NetworkedPlayerInfo data)
    {
        string code = data.FriendCode ?? "";
        return code.Length > 0 ? "fc:" + code.ToLowerInvariant() : "id:" + data.GetHashPuid();
    }

    /// <summary>
    /// Called instead of an anti-cheat kick or ban. Returns true when the prompt took over (the caller does
    /// nothing more), false only while a confirmed kick is being carried out.
    /// </summary>
    internal static bool Intercept(PlayerControl player, bool ban, bool forceBan, string kickMessage, bool bypassDataCheck)
    {
        if (Confirming)
            return false;
        try
        {
            if (player == null || player.Data == null || !GameState.IsHost || player.isDummy)
                return true;
            if (SelfGuard.IsSelf(player) || player.IsHost() || AntiCheatWhitelist.Contains(player))
                return true;
            if (!player.DataIsCollected() && !bypassDataCheck)
                return true;

            // "When cheating: Notify" never removes anyone
            int whenCheating = BetterGameSettings.WhenCheating?.GetStringIndex() ?? 2;
            if (whenCheating == 0 && !forceBan)
                return true;
            bool shouldBan = forceBan || (ban && whenCheating == 2);

            Request(player, shouldBan, kickMessage);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error("Anti-Cheat prompt: " + ex);
        }
        return true;
    }

    /// <summary>
    /// Asks the host before a kick or ban from one of the host's own Better Settings rules (ban lists, banned chat
    /// patterns, minimum level). Nothing happens until the host answers /y. Whitelisted players are never asked about.
    /// </summary>
    internal static void Ask(PlayerControl? player, bool ban, string kickMessage, string reason)
    {
        try
        {
            if (player == null || player.Data == null || !GameState.IsHost || player.isDummy)
                return;
            if (SelfGuard.IsSelf(player) || player.IsHost() || AntiCheatWhitelist.Contains(player))
                return;
            Request(player, ban, kickMessage, reason, antiCheat: false);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error("Anti-Cheat prompt: " + ex);
        }
    }

    /// <summary>A player already on the cheater list triggered the anti-cheat again: after a no, they may be asked about again.</summary>
    internal static void Retrigger(PlayerControl player)
    {
        if (player == null || player.Data == null)
            return;
        string key = KeyOf(player.Data);
        if (_declined.TryGetValue(key, out float at) && Time.realtimeSinceStartup - at >= AskAgainAfter)
            _declined.Remove(key);
    }

    private static void Request(PlayerControl player, bool ban, string kickMessage, string reason = "", bool antiCheat = true)
    {
        var data = player.Data;
        string key = KeyOf(data);
        if (_queue.Any(p => p.Key == key))
            return;
        if (_declined.ContainsKey(key))
            return;

        var pending = new Pending
        {
            Player = player,
            ClientId = player.GetClientId(),
            Name = Utils.RemoveHtmlText(player.ExtendedData()?.RealName ?? data.PlayerName ?? "?"),
            FriendCode = data.FriendCode ?? "",
            HashPuid = data.GetHashPuid(),
            Ban = ban,
            KickMessage = kickMessage,
            Reason = reason.Length > 0 ? reason : ReasonFrom(kickMessage),
            Key = key,
            AntiCheat = antiCheat,
        };
        _queue.Add(pending);
        BAUPlugin.Logger.Log($"Anti-Cheat: asking the host about {pending.Name} ({pending.Reason}).", "AntiCheat");
        if (_queue.Count == 1)
            Show(pending);
        else
            Utils.AddChatPrivate($"<#4f92ff><b>Anti-Cheat</b></color>: <#0097b5>{pending.Name}</color> was detected too ({pending.Reason}). Answer the question above first ({_queue.Count} waiting).");
    }

    private static string ReasonFrom(string kickMessage)
    {
        string text = Utils.RemoveHtmlText(kickMessage ?? "");
        var m = Regex.Match(text, @"Reason:\s*(.+)$", RegexOptions.Singleline);
        if (m.Success)
            text = m.Groups[1].Value;
        text = text.Replace("{0}", "").Trim().TrimEnd('!', '.').Trim();
        return text.Length > 0 ? text : "anti-cheat detection";
    }

    private static string Arg(Pending p) => p.FriendCode.Length > 0 ? p.FriendCode : p.Name.Replace(' ', '_');

    private static void Show(Pending p)
    {
        string action = p.Ban ? "ban" : "kick";
        string what = p.AntiCheat ? "was detected" : "matches your Better Settings";
        Utils.AddChatPrivate(
            $"<#4f92ff><b>Anti-Cheat</b></color>: <#0097b5>{p.Name}</color>{(p.FriendCode.Length > 0 ? $" <#a6a6a6>({p.FriendCode})</color>" : "")} {what}: <#fc0000>{p.Reason}</color>\n" +
            $"{char.ToUpper(action[0]) + action[1..]} them? Type <b>/y</b> to {action} or <b>/n</b> to let them stay.\n" +
            $"<#a6a6a6>/whitelist add {Arg(p)} stops the Anti-Cheat from ever asking about them.</color>");
        BetterNotificationManager.Notify($"<#4f92ff>Anti-Cheat</color>: {p.Name} was detected. Answer /y or /n in the chat.", 6f);
    }

    /// <summary>The host's answer to the question that is showing.</summary>
    internal static void Answer(bool yes)
    {
        Prune();
        if (_queue.Count == 0)
        {
            Utils.AddChatPrivate("<#4f92ff><b>Anti-Cheat</b></color>: there is nothing to answer right now.");
            return;
        }

        var p = _queue[0];
        _queue.RemoveAt(0);

        if (yes)
        {
            var player = Find(p);
            if (player == null)
            {
                Utils.AddChatPrivate($"<#4f92ff><b>Anti-Cheat</b></color>: {p.Name} already left.");
            }
            else
            {
                Confirming = true;
                try
                {
                    if (p.AntiCheat)
                        player.Kick(p.Ban, p.KickMessage, true, true, p.Ban);
                    else
                        player.Kick(p.Ban, p.KickMessage, false, true, p.Ban);
                }
                finally
                {
                    Confirming = false;
                }
                Utils.AddChatPrivate($"<#4f92ff><b>Anti-Cheat</b></color>: {(p.Ban ? "banned" : "kicked")} {p.Name}." +
                    (p.Ban ? " <#a6a6a6>/banlist shows the players banned from this lobby, /unban lets them back in.</color>" : ""));
            }
        }
        else
        {
            _declined[p.Key] = Time.realtimeSinceStartup;
            Utils.AddChatPrivate($"<#4f92ff><b>Anti-Cheat</b></color>: {p.Name} can stay. If they trigger the Anti-Cheat again you will be asked again." +
                $" <#a6a6a6>(/whitelist add {Arg(p)} to never be asked about them)</color>");
        }

        Prune();
        if (_queue.Count > 0)
            Show(_queue[0]);
    }

    /// <summary>Forgets a player who was just whitelisted.</summary>
    internal static void Drop(string friendCode, string hashPuid)
    {
        bool wasShowing = _queue.Count > 0 && Matches(_queue[0], friendCode, hashPuid);
        _queue.RemoveAll(p => Matches(p, friendCode, hashPuid));
        foreach (var key in _declined.Keys.ToArray())
        {
            if ((friendCode.Length > 0 && key == "fc:" + friendCode.ToLowerInvariant()) || (hashPuid.Length > 0 && key == "id:" + hashPuid))
                _declined.Remove(key);
        }
        if (wasShowing && _queue.Count > 0)
            Show(_queue[0]);
    }

    private static bool Matches(Pending p, string friendCode, string hashPuid) =>
        (friendCode.Length > 0 && p.FriendCode.Equals(friendCode, StringComparison.OrdinalIgnoreCase))
        || (hashPuid.Length > 0 && p.HashPuid == hashPuid);

    private static PlayerControl? Find(Pending p)
    {
        foreach (var pc in BAUPlugin.AllPlayerControls)
        {
            try
            {
                if (pc == null || pc.Data == null)
                    continue;
                if (pc.GetClientId() == p.ClientId || Matches(p, pc.Data.FriendCode ?? "", pc.Data.GetHashPuid()))
                    return pc;
            }
            catch
            {
                // Destroyed object
            }
        }
        return null;
    }

    // Players who left are not asked about
    private static void Prune()
    {
        if (_queue.Count == 0)
            return;
        bool showingGone = Find(_queue[0]) == null;
        _queue.RemoveAll(p => Find(p) == null);
        if (showingGone && _queue.Count > 0)
            Show(_queue[0]);
    }

    private static float _nextTick;

    internal static void Tick()
    {
        if (_queue.Count == 0 && _declined.Count == 0)
            return;
        if (Time.realtimeSinceStartup < _nextTick)
            return;
        _nextTick = Time.realtimeSinceStartup + 1f;

        // Out of the lobby (or no longer the host): nothing is waiting any more
        if (!GameState.IsInGame || !GameState.IsHost)
        {
            _queue.Clear();
            _declined.Clear();
            return;
        }
        Prune();
    }
}
