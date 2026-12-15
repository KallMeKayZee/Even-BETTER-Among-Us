using BetterAmongUs.Data;
using BetterAmongUs.Structs;
using BetterAmongUs.Utilities;
using UnityEngine;

namespace BetterAmongUs.Modules.AntiCheat;

/// <summary>
/// Keeps the anti-cheat away from the player using this copy of the game. The Auto Farm sends a lot of
/// messages fast, and while it leaves and re-hosts a lobby the old player object can still be counting
/// them after the game no longer calls it the local player, which used to get the user flagged for
/// "RPC Spam" and saved to the cheater list. The user is recognised by the player object, by owning it,
/// and by the account's friend code and PUID, so none of that can happen to them; any entry about the
/// user that is already saved is removed.
/// </summary>
internal static class SelfGuard
{
    private static string _friendCode = "";
    private static string _hashPuid = "";
    private static float _next;
    private static bool _cleaned;

    private static void ReadAccount()
    {
        try
        {
            if (!EOSManager.InstanceExists)
                return;
            var eos = EOSManager.Instance;
            string code = eos.FriendCode ?? "";
            if (code.Length > 0)
                _friendCode = code;
            string puid = eos.ProductUserId ?? "";
            if (puid.Length > 0)
                _hashPuid = Utils.GetHashStr(puid);
        }
        catch
        {
            // Not signed in yet
        }
    }

    /// <summary>True when the player is the user of this game (never to be flagged, labelled or kicked).</summary>
    internal static bool IsSelf(PlayerControl? player)
    {
        if (player == null)
            return false;
        try
        {
            if (player.IsLocalPlayer() || player.AmOwner)
                return true;
        }
        catch
        {
            // Destroyed object
        }
        return IsSelf(player.Data);
    }

    /// <summary>True when the player data belongs to the user's own account.</summary>
    internal static bool IsSelf(NetworkedPlayerInfo? data)
    {
        if (data == null)
            return false;
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local != null && local.Data == data)
                return true;
            if (_friendCode.Length == 0 || _hashPuid.Length == 0)
                ReadAccount();
            if (_friendCode.Length > 0 && string.Equals(data.FriendCode, _friendCode, StringComparison.OrdinalIgnoreCase))
                return true;
            if (_hashPuid.Length > 0 && data.GetHashPuid() == _hashPuid)
                return true;
        }
        catch
        {
            // Destroyed object
        }
        return false;
    }

    /// <summary>True when a saved cheater entry is about the user's own account.</summary>
    internal static bool IsSelf(UserInfo info)
    {
        if (_friendCode.Length > 0 && string.Equals(info.FriendCode, _friendCode, StringComparison.OrdinalIgnoreCase))
            return true;
        return _hashPuid.Length > 0 && info.HashPuid == _hashPuid;
    }

    /// <summary>Every few seconds until it has run once: removes saved cheater entries about the user.</summary>
    internal static void Tick()
    {
        if (_cleaned || Time.realtimeSinceStartup < _next)
            return;
        _next = Time.realtimeSinceStartup + 3f;
        ReadAccount();
        if (_friendCode.Length == 0 && _hashPuid.Length == 0)
            return;
        _cleaned = true;
        try
        {
            var file = BetterDataManager.Files.BetterDataFile;
            int removed = file.CheatData.RemoveWhere(IsSelf) + file.SickoData.RemoveWhere(IsSelf) + file.AUMData.RemoveWhere(IsSelf)
                + file.KNData.RemoveWhere(IsSelf) + file.MMCData.RemoveWhere(IsSelf);
            if (removed > 0)
            {
                file.Save();
                BAUPlugin.Logger.Log($"Removed {removed} anti-cheat entr{(removed == 1 ? "y" : "ies")} about your own account from the saved cheater list.", "AntiCheat");
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "AntiCheat");
        }
    }
}
