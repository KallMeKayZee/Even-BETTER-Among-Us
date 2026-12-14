#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(VoteBanSystem), "AddVote")]
internal static class VoteKickPatch
{
	internal static int Blocked;

	[HarmonyPrefix]
	public static bool Prefix(int srcClient, int clientId)
	{
		bool flag = default(bool);
		try
		{
			if (!FarmConfig.DisableVoteKick.Value || Lock.Inert)
			{
				return true;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				return true;
			}
			Blocked++;
			ClientData client = ((InnerNetClient)instance).GetClient(srcClient);
			ClientData client2 = ((InnerNetClient)instance).GetClient(clientId);
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(60, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Vote kick IGNORED: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>((client == null) ? ("client " + srcClient) : client.PlayerName);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" voted to kick ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>((client2 == null) ? ("client " + clientId) : client2.PlayerName);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Vote kicks are disabled.");
			}
			logger.LogWarning(val);
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(38, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Vote kick check failed, vote ignored: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val);
			return !FarmConfig.DisableVoteKick.Value;
		}
	}
}
