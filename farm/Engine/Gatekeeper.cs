#nullable disable
using System;
using System.Collections.Generic;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppSystem.Collections.Generic;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Gatekeeper
{
	internal const int Off = 0;

	internal const int Kick = 1;

	internal const int Ban = 2;

	private static readonly System.Collections.Generic.HashSet<int> Handled = new System.Collections.Generic.HashSet<int>();

	internal static int Removed;

	internal static string Last = "";

	private static bool _saidAugl;

	internal static void NewRound()
	{
		Handled.Clear();
	}

	internal static string[] Allowed()
	{
		string text = FarmConfig.AutoKickAllow.Value ?? "";
		if (string.IsNullOrWhiteSpace(text))
		{
			return new string[0];
		}
		string[] array = text.Split(',');
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text2 = array2[i].Trim();
			if (text2.Length > 0)
			{
				list.Add(text2);
			}
		}
		return list.ToArray();
	}

	private static bool IsAllowed(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return true;
		}
		string[] array = Allowed();
		for (int i = 0; i < array.Length; i++)
		{
			if (string.Equals(array[i], name, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	internal static void Tick()
	{
		bool flag2 = default(bool);
		try
		{
			int value = FarmConfig.AutoKickMode.Value;
			if ((value != 1 && value != 2) || Lock.Locked)
			{
				return;
			}
			if (Regions.Glitch && !FarmConfig.KickOnAuglRegion.Value)
			{
				if (!_saidAugl)
				{
					_saidAugl = true;
					FarmConfig.Logger.LogInfo((object)"Gatekeeper is standing down: this is the AUGL region, where kicking an unknown player can remove AUGL's own checker and invalidate the glitch. Set KickOnAuglRegion to kick here anyway.");
				}
				return;
			}
			_saidAugl = false;
			if (Allowed().Length == 0)
			{
				return;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				return;
			}
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null)
			{
				return;
			}
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl val = allPlayerControls[i];
				if ((Object)(object)val == (Object)null || (Object)(object)val.Data == (Object)null || val.Data.Disconnected || ((Object)(object)localPlayer != (Object)null && val.PlayerId == localPlayer.PlayerId))
				{
					continue;
				}
				string text = Snapshot.NameOf(val);
				if (IsAllowed(text))
				{
					continue;
				}
				int ownerId = ((InnerNetObject)val).OwnerId;
				if (!Handled.Contains(ownerId))
				{
					Handled.Add(ownerId);
					bool flag = value == 2;
					((InnerNetClient)instance).KickPlayer(ownerId, flag);
					Removed++;
					Last = text + (flag ? " (banned)" : " (kicked)");
					ManualLogSource logger = FarmConfig.Logger;
					BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(41, 3, out flag2);
					if (flag2)
					{
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Gatekeeper: ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(flag ? "BANNED" : "KICKED");
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(text);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" - not on the allow list [");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(string.Join(", ", Allowed()));
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("].");
					}
					logger.LogWarning(val2);
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(19, 1, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Gatekeeper failed: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val2);
		}
	}
}
