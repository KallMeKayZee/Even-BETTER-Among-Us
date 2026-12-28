using AmongUs.GameOptions;
using BetterAmongUs.Attributes;
using BetterAmongUs.Generated;
using BetterAmongUs.Interfaces;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.Patches.Gameplay.UI.Settings;
using BetterAmongUs.Utilities;
using HarmonyLib;
using Hazel;
using Il2CppInterop.Runtime.Attributes;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.MonoScripts.Extended;

/// <summary>
/// Extended player information with additional data and anti-cheat features.
/// </summary>
[RegisterInIl2Cpp]
internal sealed class ExtendedPlayerInfo : MonoBehaviour, IMonoExtension<NetworkedPlayerInfo>
{
    internal ExtendedPlayerInfo()
    {
        try
        {
            HandshakeHandler = new HandshakeHandler(this);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Log("Handshake disabled: " + ex.Message);
            HandshakeHandler = null;
        }
    }

    public NetworkedPlayerInfo? BaseMono { get; set; }

    public void OnExtensionAwake(NetworkedPlayerInfo networkedPlayerInfo)
    {
        if (HandshakeHandler != null)
        {
            HandshakeHandler.WaitSendSecretToPlayer();
        }
    }

    private float timeAccumulator = 0f;

    // Seconds after the player appeared at which we send our handshake again if they still aren't known as a Better user
    private const float FirstHandshakeRetry = 8f;
    private const float SecondHandshakeRetry = 25f;
    private float _timeSinceAwake;
    private int _handshakeRetryStage;

    internal void Update()
    {
        var time = Time.deltaTime;

        AntiCheatInfo.TimeSinceLastTask += time;

        if (_handshakeRetryStage < 2)
        {
            _timeSinceAwake += time;
            if (_timeSinceAwake >= (_handshakeRetryStage == 0 ? FirstHandshakeRetry : SecondHandshakeRetry))
            {
                _handshakeRetryStage++;
                if (HandshakeHandler != null)
                    HandshakeHandler.RetryIfNotIdentified();
            }
        }

        if (AntiCheatInfo.RPCSentPS > 0 && BetterAmongUs.Modules.AntiCheat.SelfGuard.IsSelf(BaseMono.Object))
        {
            // The user's own messages (the Auto Farm sends many) are never treated as spam
            AntiCheatInfo.RPCSentPS = 0;
        }

        if (AntiCheatInfo.RPCSentPS > 0)
        {
            if (BetterGameSettings.RpcRateLimiting.GetBool())
            {
                bool flag = BaseMono.IsCheater();

                if (AntiCheatInfo.RPCSentPS >= BetterGameSettings.RpcRateLimit.GetInt() && flag)
                {
                    // Flagged before and the host said no: spamming again may ask again
                    BetterAmongUs.Modules.AntiCheat.AntiCheatPrompt.Retrigger(BaseMono.Object);
                }

                if (AntiCheatInfo.RPCSentPS >= BetterGameSettings.RpcRateLimit.GetInt() && !flag)
                {
                    BetterNotificationManager.NotifyCheat(
                        BaseMono.Object,
                        TranslationStrings.AntiCheat_Reason_RPCSentPS.LocalizedString,
                        TranslationStrings.AntiCheat_UnauthorizedAction.LocalizedString
                    );

                    BAUPlugin.Logger.LogCheat($"{BaseMono.Object.ExtendedData().RealName} {AntiCheatInfo.RPCSentPS} Sent.");
                }
            }

            timeAccumulator += time;

            if (timeAccumulator >= 0.25f - 0.005 * AntiCheatInfo.RPCSentPS)
            {
                AntiCheatInfo.RPCSentPS -= 1;
                timeAccumulator = 0f;
            }
        }
    }

    public void OnDestroy()
    {
        IMonoExtension.TryRemoveExtension(this);
    }

    internal void Deserialize(MessageReader reader)
    {
        if (BaseMono.OwnerId != -2)
            return;

        if (reader.BytesRemaining > 0)
        {
            try
            {
                if (reader.ReadString() == BAUPlugin.Constants.BAU_MODDED_PROTOCOL_FLAG)
                {
                    int flagCount = reader.ReadPackedInt32();
                    for (int i = 0; i < flagCount; i++)
                    {
                        BAUModdedSupportFlags.AddTempFlag(reader.ReadInt32());
                    }
                }
            }
            catch { }
        }
    }

    /// <summary>
    /// Gets the handshake handler for this player.
    /// </summary>
    [HideFromIl2Cpp]
    internal HandshakeHandler? HandshakeHandler { get; }

    /// <summary>
    /// Gets the player's real name.
    /// </summary>
    internal string RealName => BaseMono?.PlayerName ?? "???";

    /// <summary>
    /// Gets or sets the last name set for this player.
    /// </summary>
    internal string NameSetAsLast { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether this player is a BetterAmongUs user.
    /// </summary>
    internal bool IsBetterUser { get; set; } = false;

    /// <summary>
    /// Gets or sets whether this player is a verified BetterAmongUs user.
    /// </summary>
    internal bool IsVerifiedBetterUser { get; set; } = false;

    /// <summary>
    /// Gets or sets whether this player uses Even BETTER Among Us (not just the original BetterAmongUs).
    /// </summary>
    internal bool IsEvenBetterUser { get; set; } = false;

    /// <summary>
    /// The Even BETTER Among Us version this player is running, read from the handshake marker.
    /// Empty if the player is not an Even BETTER Among Us user or their version is unknown.
    /// </summary>
    internal string EvenBetterVersion { get; set; } = string.Empty;

    /// <summary>
    /// Whether this player runs the same Even BETTER Among Us version as us. These players get the
    /// green checkmark; Even BETTER users on an older version show the label without a checkmark.
    /// </summary>
    internal bool IsCurrentEvenBetterUser => IsEvenBetterUser && EvenBetterVersion == EvenBetter.VERSION_NUMBER;

    /// <summary>
    /// Gets or sets whether disconnect message has been shown.
    /// </summary>
    internal bool HasShowDcMsg { get; set; } = false;

    /// <summary>
    /// Gets or sets the disconnect reason.
    /// </summary>
    internal DisconnectReasons DisconnectReason { get; set; } = DisconnectReasons.Unknown;

    /// <summary>
    /// Gets the extended role information.
    /// </summary>
    [HideFromIl2Cpp]
    internal ExtendedRoleInfo? RoleInfo { get; } = new();

    /// <summary>
    /// Gets the extended anti-cheat information.
    /// </summary>
    [HideFromIl2Cpp]
    internal ExtendedAntiCheatInfo? AntiCheatInfo { get; } = new();
}

/// <summary>
/// Contains anti-cheat monitoring information for a player.
/// </summary>
internal sealed class ExtendedAntiCheatInfo
{
    /// <summary>
    /// Gets or sets whether the player is banned by anti-cheat.
    /// </summary>
    internal bool BannedByAntiCheat { get; set; } = false;

    /// <summary>
    /// Gets or sets the list of AUM chat messages.
    /// </summary>
    internal List<string> AUMChats { get; set; } = [];

    /// <summary>
    /// Gets or sets the list of MCC chat messages.
    /// </summary>
    internal List<string> MCCChats { get; set; } = [];

    /// <summary>
    /// Gets or sets the RPCs sent per second.
    /// </summary>
    internal int RPCSentPS { get; set; } = 0;

    /// <summary>
    /// Gets or sets the number of times attempted to kill.
    /// </summary>
    internal int TimesAttemptedKilled { get; set; } = 0;

    /// <summary>
    /// Gets or sets the number of open sabotages.
    /// </summary>
    internal int OpenSabotageNum { get; set; } = 0;

    /// <summary>
    /// Gets whether the player is fixing panel sabotage.
    /// </summary>
    internal bool IsFixingPanelSabotage => OpenSabotageNum != 0;

    /// <summary>
    /// Gets or sets the time since last task.
    /// </summary>
    internal float TimeSinceLastTask { get; set; } = 5f;

    /// <summary>
    /// Gets or sets the last task ID.
    /// </summary>
    internal uint LastTaskId { get; set; } = 999;

    /// <summary>
    /// Gets or sets whether the player has set their name.
    /// </summary>
    internal bool HasSetName { get; set; }

    /// <summary>
    /// Gets or sets whether the player has set their level.
    /// </summary>
    internal bool HasSetLevel { get; set; }
}

/// <summary>
/// Contains extended role information for a player.
/// </summary>
internal sealed class ExtendedRoleInfo
{
    /// <summary>
    /// Gets or sets the number of kills.
    /// </summary>
    internal int Kills { get; set; } = 0;

    /// <summary>
    /// Gets or sets the player that was judged.
    /// </summary>
    internal PlayerId Judged { get; set; } = PlayerId.Invalid;

    /// <summary>
    /// Gets or sets whether noisemaker notification is enabled.
    /// </summary>
    internal bool HasNoisemakerNotify { get; set; } = false;

    /// <summary>
    /// Gets or sets the role the player had when they died (null while alive, or when it wasn't seen).
    /// </summary>
    internal RoleTypes? DeadDisplayRole { get; set; }
}

/// <summary>
/// Extension methods for accessing extended player data.
/// </summary>
internal static class PlayerControlDataExtension
{
    [HarmonyPatch(typeof(NetworkedPlayerInfo))]
    class NetworkedPlayerInfoPatch
    {
        [HarmonyPatch(nameof(NetworkedPlayerInfo.Deserialize))]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        internal static void Deserialize_Postfix(NetworkedPlayerInfo __instance, MessageReader reader)
        {
            __instance.ExtendedData()?.Deserialize(reader);
        }
    }

    /// <summary>
    /// Gets extended player data from a PlayerControl.
    /// </summary>
    /// <param name="player">The PlayerControl instance.</param>
    /// <returns>The ExtendedPlayerInfo, or null if not found.</returns>
    internal static ExtendedPlayerInfo? ExtendedData(this PlayerControl player)
    {
        return IMonoExtension.GetExtension<ExtendedPlayerInfo>(player.Data);
    }

    /// <summary>
    /// Gets extended player data from a NetworkedPlayerInfo.
    /// </summary>
    /// <param name="data">The NetworkedPlayerInfo instance.</param>
    /// <returns>The ExtendedPlayerInfo, or null if not found.</returns>
    internal static ExtendedPlayerInfo? ExtendedData(this NetworkedPlayerInfo data)
    {
        return IMonoExtension.GetExtension<ExtendedPlayerInfo>(data);
    }

    /// <summary>
    /// Gets extended player data from a ClientData.
    /// </summary>
    /// <param name="data">The ClientData instance.</param>
    /// <returns>The ExtendedPlayerInfo, or null if not found.</returns>
    internal static ExtendedPlayerInfo? ExtendedData(this ClientData data)
    {
        var player = Utils.PlayerFromClientId(data.Id);
        return IMonoExtension.GetExtension<ExtendedPlayerInfo>(player.Data);
    }
}