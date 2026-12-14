#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(InnerNetClient), "HandleDisconnect")]
internal static class DisconnectPatch
{
	private static string _lastText = "";

	private static float _lastAt = -99f;

	[HarmonyPostfix]
	public static void Postfix(DisconnectReasons reason, string stringReason)
	{
		Note(reason, stringReason);
	}

	internal unsafe static void Note(DisconnectReasons reason, string stringReason)
	{
		try
		{
			string text = ((object)(*(DisconnectReasons*)(&reason))/*cast due to .constrained prefix*/).ToString() + "|" + stringReason;
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (!(text == _lastText) || !(realtimeSinceStartup - _lastAt < 2f))
			{
				_lastText = text;
				_lastAt = realtimeSinceStartup;
				Drops.Record(((object)(*(DisconnectReasons*)(&reason))/*cast due to .constrained prefix*/).ToString(), stringReason);
				Wedged.Dropped(((object)(*(DisconnectReasons*)(&reason))/*cast due to .constrained prefix*/).ToString() + " - " + stringReason);
				Bots.Forget();
				Xp.LeftServer();
				Watchdog.Trip(((object)(*(DisconnectReasons*)(&reason))/*cast due to .constrained prefix*/).ToString() + (string.IsNullOrWhiteSpace(stringReason) ? "" : (" - " + stringReason)));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(31, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not record a disconnect: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}
}
