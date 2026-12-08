using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Enums;
using BetterAmongUs.Managers;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Utilities;
using Hazel;
using System.Collections;
using UnityEngine;

namespace BetterAmongUs.Network;

/// <summary>
/// Handles custom RPC (Remote Procedure Call) messages for BetterAmongUs.
/// </summary>
internal static class RPC
{
    /// <summary>
    /// The base rpc call used for custom RPC messages.
    /// </summary>
    internal const RpcCalls CUSTOM_RPC_CALL = RpcCalls.CancelPet;


    /// <summary>
    /// Sends a custom RPC message packed within a vanilla SetNamePlateStr RPC call.
    /// This method is used to maintain compatibility with vanilla Among Us servers
    /// while allowing custom RPC communication.
    /// </summary>
    /// <param name="customRPC">The custom RPC type to send.</param>
    /// <param name="action">A delegate that writes the custom RPC payload to the message writer.</param>
    /// <param name="targetClientId">The specific client ID to target, or -1 to broadcast to all clients.</param>
    internal static void SendCustomRpcPacked(CustomRPC customRPC, Action<MessageWriter> action, int targetClientId = -1)
    {
        AmongUsClient.Instance.SendRpcImmediately(PlayerControl.LocalPlayer.MyPhysics.NetId, CUSTOM_RPC_CALL, SendOption.Reliable, writer =>
        {
            writer.Write(BAUPlugin.Constants.BAU_CUSTOM_RPC_FLAG); // Flag to check if its a rpc packed into SetNamePlateStr
            writer.Write((byte)customRPC);
            action(writer);
        }, targetClientId);
    }

    /// <summary>
    /// Handles incoming custom RPC messages by extracting and processing them
    /// from the packed SetNamePlateStr RPC call.
    /// </summary>
    /// <param name="player">The player who sent the RPC message.</param>
    /// <param name="oldReader">The message reader containing the RPC data.</param>
    internal static bool HandleCustomRPCPacked(PlayerControl player, MessageReader oldReader)
    {
        if (player == null || player.IsLocalPlayer())
            return false;

        MessageReader reader = MessageReader.Get(oldReader);

        if (!IsPackedCustomRpc(reader))
        {
            reader.Recycle();
            return false;
        }

        if (!IsReadyForCustomRpc(player))
        {
            // The player isn't fully set up on this client yet (their data or extension is still arriving,
            // which is common right after joining a lobby). Hold on to the message and try again shortly,
            // otherwise a Better Among Us user's handshake is lost and they never get their tag.
            AmongUsClient.Instance.StartCoroutine(CoHandleCustomRpcLater(player, reader));
            return true;
        }

        DispatchPackedCustomRpc(player, reader);
        reader.Recycle();
        return true;
    }

    private const int MaxDeferredAttempts = 40;
    private const float DeferredAttemptDelay = 0.5f;

    private static bool IsReadyForCustomRpc(PlayerControl player)
    {
        if (player == null || player.Data == null)
            return false;

        return player.ExtendedData() != null;
    }

    private static IEnumerator CoHandleCustomRpcLater(PlayerControl player, MessageReader reader)
    {
        try
        {
            for (int attempt = 0; attempt < MaxDeferredAttempts; attempt++)
            {
                yield return new WaitForSeconds(DeferredAttemptDelay);

                if (player == null)
                    yield break;

                if (IsReadyForCustomRpc(player))
                {
                    DispatchPackedCustomRpc(player, reader);
                    yield break;
                }
            }

            BAUPlugin.Logger.Log("Dropped a custom RPC, the player never finished loading", "RPC", logConsole: false);
        }
        finally
        {
            reader.Recycle();
        }
    }

    private static void DispatchPackedCustomRpc(PlayerControl player, MessageReader reader)
    {
        try
        {
            var extended = player.ExtendedData();
            if (extended == null)
                return;

            CustomRPC customRPC = (CustomRPC)reader.ReadByte();
            switch (customRPC)
            {
                case CustomRPC.SendSecretToPlayer:
                    {
                        BAUPlugin.Logger.Log($"Handshake received from {extended.RealName}", "RPC", logConsole: false);
                        extended.HandshakeHandler?.HandleSecretFromSender(reader);
                    }
                    break;
                case CustomRPC.CheckSecretHashFromPlayer:
                    {
                        BAUPlugin.Logger.Log($"Handshake answer received from {extended.RealName}", "RPC", logConsole: false);
                        extended.HandshakeHandler?.HandleSecretHashFromPlayer(reader);
                    }
                    break;
                case CustomRPC.LobbyTimerSync:
                    {
                        // Only Even BETTER Among Us sends this
                        extended.IsBetterUser = true;
                        extended.IsEvenBetterUser = true;
                        LobbyTimerManager.HandleSync(player, reader);
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "RPC");
        }
    }

    /// <summary>
    /// Processes custom RPC messages received from other players.
    /// </summary>
    /// <param name="player">The player who sent the RPC.</param>
    /// <param name="callId">The ID of the RPC call.</param>
    /// <param name="oldReader">The message reader containing the RPC data.</param>
    /// <remarks>
    /// Handles both defined custom RPCs and protects against unknown RPCs in modded lobbies.
    /// </remarks>
    internal static void HandleCustomRPCLegacy(PlayerControl player, byte callId, MessageReader oldReader)
    {
        if (player == null || player.IsLocalPlayer() || player.Data == null || Enum.IsDefined(typeof(RpcCalls), callId))
            return;

        if (Enum.IsDefined(typeof(CustomRPC), (int)unchecked(callId)))
        {
            MessageReader reader = MessageReader.Get(oldReader);

            try
            {
                // Older Better Among Us versions send the handshake as a plain RPC instead of a packed one
                var extended = player.Data != null ? player.ExtendedData() : null;
                if (extended != null)
                {
                    switch (callId)
                    {
                        case (byte)CustomRPC.SendSecretToPlayer:
                            {
                                BAUPlugin.Logger.Log($"Handshake received from {extended.RealName} (legacy)", "RPC", logConsole: false);
                                extended.HandshakeHandler?.HandleSecretFromSender(reader);
                            }
                            break;
                        case (byte)CustomRPC.CheckSecretHashFromPlayer:
                            {
                                BAUPlugin.Logger.Log($"Handshake answer received from {extended.RealName} (legacy)", "RPC", logConsole: false);
                                extended.HandshakeHandler?.HandleSecretHashFromPlayer(reader);
                            }
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                BAUPlugin.Logger.Error(ex, "RPC");
            }
            finally
            {
                reader.Recycle();
            }
        }
    }

    /// <summary>
    /// Determines whether a MessageReader contains a packed custom RPC message.
    /// </summary>
    /// <param name="reader">The MessageReader to check for custom RPC content.</param>
    /// <returns>
    /// <c>true</c> if the reader contains a custom RPC flag and custom RPC data;
    /// otherwise, <c>false</c>.
    /// </returns>
    internal static bool IsPackedCustomRpc(MessageReader reader)
    {
        if (reader.BytesRemaining > 0)
        {
            try
            {
                if (reader.ReadString() == BAUPlugin.Constants.BAU_CUSTOM_RPC_FLAG)
                {
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        return false;
    }
}