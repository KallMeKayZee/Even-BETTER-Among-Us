#nullable disable
using System;
using HarmonyLib;
using InnerNet;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "SetEndpoint")]
internal static class FixedServerPatch
{
	[HarmonyPrefix]
	public static void Prefix(ref string addr, ref ushort port, ref bool dtls)
	{
		try
		{
			FixedServer.Apply(ref addr, ref port);
			bool flag = dtls;
			switch ((FarmConfig.ServerDtls != null) ? FarmConfig.ServerDtls.Value : 0)
			{
			case 1:
				dtls = true;
				break;
			case 2:
				dtls = false;
				break;
			}
			FarmConfig.Logger.LogInfo((object)((dtls == flag) ? $"Connecting to {addr}:{port}, DTLS {(dtls ? "on" : "off")}." : $"Connecting to {addr}:{port}, DTLS forced {(dtls ? "on" : "off")} (the game asked for {(flag ? "on" : "off")})."));
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Fixed server: " + ex.Message));
		}
	}
}
