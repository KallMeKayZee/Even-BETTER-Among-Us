#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(HudManager), "Update")]
internal static class TickPatch
{
	private static bool _wasInRound;

	internal static float Beat;

	[HarmonyPrefix]
	[HarmonyPriority(800)]
	public static void Prefix()
	{
		try
		{
			bool num = (Object)(object)ShipStatus.Instance != (Object)null;
			if (num && !_wasInRound)
			{
				Counters.NewRound();
				Shield.NewRound();
				Solo.NewRound();
				Capacity.NewGame();
				Round.NewRound();
				CrewTasks.NewRound();
				Roles.NewRound();
				Bots.NewRound();
				Background.NewRound();
				Bypass.NewRound();
				Next.NewRound();
				LobbyRounds.RoundStarted();
				Lock.NewRound();
				Gatekeeper.NewRound();
				Deaths.NewRound();
				Farm.ClearMurderLog();
				Farm.NewRound();
				Hud.NewRound();
				Look.NewRound();
				ProtectPatch.Reset();
				RemoveProtectionPatch.Reset();
				MurderPatch.Reset();
				ImpostorCountPatch.Reset();
				ImpostorPropertyPatch.Reset();
				KillRangePatch.Reset();
				AngelReachPatch.Reset();
				Farm.ResetAngelAudit();
				FarmConfig.Logger.LogInfo((object)"Round started - round counters reset.");
			}
			if (!num && _wasInRound)
			{
				Look.Forget();
			}
			_wasInRound = num;
			if (Lock.Inert)
			{
				Lock.Announce();
				LevelRestore.Tick();
				Xp.Read();
				Beans.Read();
				Regions.Refresh();
				Link.ApplyCommands();
				Launcher.Hotkey();
				Link.Publish(Snapshot.Build());
				Beat = Time.realtimeSinceStartup;
				return;
			}
			Window.Tick();
			Background.Tick();
			Bypass.Tick();
			LevelRestore.Tick();
			Xp.Read();
			Beans.Read();
			Regions.Refresh();
			Pace.Tick();
			Round.Tick();
			CrewTasks.Tick();
			Hud.Tick();
			Deaths.Tick();
			Routine.Tick();
			Rpc.Tick();
			Solo.Loop();
			Link.ApplyCommands();
			Launcher.Hotkey();
			Farm.CheckTimers();
			Roles.Tick();
			Roles.TidyLobby();
			Bots.Tick();
			Bots.Keep();
			Bots.ReportWait();
			Farm.Tick();
			Link.Publish(Snapshot.Build());
			Beat = Time.realtimeSinceStartup;
		}
		catch (Exception ex)
		{
			Farm.Idle("link error: " + ex.Message);
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(13, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Tick failed: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}
}
