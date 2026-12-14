#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(RoleManager), "SelectRoles")]
internal static class ForceRolesPatch
{
	[HarmonyPrefix]
	public static bool Prefix()
	{
		if (Lock.Inert)
		{
			return true;
		}
		try
		{
			if (!Roles.Force)
			{
				return true;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				return true;
			}
			return !Roles.AssignAll();
		}
		catch (Exception ex)
		{
			Roles.Status = "failed: " + ex.Message;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(23, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not force roles: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
			return true;
		}
	}
}
