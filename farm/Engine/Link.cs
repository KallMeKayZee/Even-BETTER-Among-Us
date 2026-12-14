#nullable disable
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime;
using Il2CppSystem.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Link
{
	private static readonly ConcurrentQueue<string> Commands = new ConcurrentQueue<string>();

	private static volatile string _latest;

	private static long _latestAt;

	internal static volatile bool Connected = true;

	internal static void Publish(string line)
	{
		_latest = line;
		System.Threading.Interlocked.Exchange(ref _latestAt, Environment.TickCount64);
	}

	internal static void ApplyCommands()
	{
		string result;
		bool flag = default(bool);
		while (Commands.TryDequeue(out result))
		{
			try
			{
				Apply(result);
			}
			catch (Exception ex)
			{
				ManualLogSource logger = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(13, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Bad command: ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
				}
				logger.LogWarning(val);
			}
		}
	}

	internal static void ApplyNow(string command)
	{
		try
		{
			Apply(command);
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(24, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Bad routine command '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(command);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}

	private static void Apply(string command)
	{
		if (string.IsNullOrWhiteSpace(command))
		{
			return;
		}
		int num = command.IndexOf(' ');
		string text = ((num < 0) ? command : command.Substring(0, num)).Trim().ToLowerInvariant();
		string text2 = ((num < 0) ? "" : command.Substring(num + 1).Trim());
		bool flag = text2 == "1" || text2.Equals("true", StringComparison.OrdinalIgnoreCase);
		bool flag2 = default(bool);
		switch (text)
		{
		case "routine":
			Routine.Run(text2);
			break;
		case "routineupdate":
			Routine.Update(text2);
			break;
		case "routinestop":
			Routine.Stop();
			break;
		case "soloangel":
			Solo.TakeAngel();
			break;
		case "sololoop":
			Solo.Set(flag);
			break;
		case "drainspeed":
		{
			if (int.TryParse(text2, out var result39))
			{
				FarmConfig.DrainSpeed.Value = Math.Max(0, Math.Min(3, result39));
				ManualLogSource logger16 = FarmConfig.Logger;
				logger16.LogInfo(FarmConfig.DrainSpeed.Value switch
				{
					0 => "Fast drain off - the ordinary drain.", 
					1 => "Fast drain 1 - no waits in the lobby or on the end screen.", 
					2 => "Fast drain 2 - no waits, and no end screen.", 
					_ => "Fast drain 3 - no waits, no end screen and no round. Experimental.", 
				});
			}
			break;
		}
		case "drainstop":
		{
			if (int.TryParse(text2, out var result36))
			{
				FarmConfig.DrainStopLevel.Value = Math.Max(0, Math.Min(299, result36));
				FarmConfig.Logger.LogInfo((object)((FarmConfig.DrainStopLevel.Value == 0) ? "Drain runs to the end of the pocket." : $"Drain stops at lobby level {FarmConfig.DrainStopLevel.Value}."));
			}
			break;
		}
		case "fastgap":
		{
			if (int.TryParse(text2, out var result22))
			{
				FarmConfig.FastGapMs.Value = Math.Max(0, Math.Min(5000, result22));
				ManualLogSource logger7 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(56, 1, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Fast drain gap set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.FastGapMs.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ms in the lobby before each start.");
				}
				logger7.LogInfo(val2);
			}
			break;
		}
		case "soloadaptive":
			FarmConfig.SoloAdaptive.Value = flag;
			Adaptive.Reset();
			FarmConfig.Logger.LogInfo((object)(flag ? $"Adaptive rate ON, target {Adaptive.Target} cracks a second." : "Adaptive rate off. The crack interval and packet size apply again."));
			break;
		case "solotarget":
		{
			if (int.TryParse(text2, out var result24))
			{
				FarmConfig.SoloTargetRate.Value = Math.Max(1, Math.Min(1000000, result24));
				ManualLogSource logger9 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(53, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Adaptive target set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.SoloTargetRate.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" cracks a second (in force: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Adaptive.Target);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(").");
				}
				logger9.LogInfo(val2);
			}
			break;
		}
		case "menufpscap":
			FarmConfig.MenuFpsCap.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? $"Main menu frame cap ON: {Background.MenuFps} a second at the menu, off the moment it is left." : "Main menu frame cap off."));
			break;
		case "menufps":
		{
			if (int.TryParse(text2, out var result))
			{
				FarmConfig.MenuFps.Value = Math.Max(10, Math.Min(9999, result));
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(50, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Main menu frame cap set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.MenuFps.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" a second (in force: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Background.MenuFps);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(").");
				}
				logger2.LogInfo(val2);
			}
			break;
		}
		case "solopack":
			FarmConfig.SoloPack.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Solo pack ON - a pass of swings goes out as one packet (needs more than one swing a pass)." : "Solo pack off - every swing is its own packet."));
			break;
		case "devmode":
			flag = !flag;
			goto case "safemode";
		case "safemode":
			FarmConfig.SafeMode.Value = flag;
			if (flag)
			{
				ManualLogSource logger13 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(45, 3, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Safe mode ON - gap ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Solo.MinGapMs);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("-");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(200);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ms, up to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Solo.MaxBurst);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" swings a pass.");
				}
				logger13.LogInfo(val2);
			}
			else
			{
				FarmConfig.Logger.LogWarning((object)"Safe mode OFF - no limits on the swing gap or swings a pass.");
			}
			break;
		case "shownlevel":
		{
			int.TryParse(text2, out var result13);
			FarmConfig.ShownLevel.Value = Math.Max(0, Math.Min(100, result13));
			FarmConfig.Logger.LogInfo((object)((FarmConfig.ShownLevel.Value == 0) ? "Shown level off - other players see your real level." : $"Shown level set to {FarmConfig.ShownLevel.Value}."));
			break;
		}
		case "autospoof":
		{
			int.TryParse(text2, out var result40);
			FarmConfig.AutoSpoofLevel.Value = Math.Max(0, Math.Min(100, result40));
			FarmConfig.Logger.LogInfo((object)((FarmConfig.AutoSpoofLevel.Value == 0) ? "Automatic spoof off." : $"Automatic spoof on: level {FarmConfig.AutoSpoofLevel.Value} under a routine, until the lobby's first round."));
			break;
		}
		case "customserver":
			FixedServer.SetCustom(text2);
			break;
		case "serverdtls":
		{
			int.TryParse(text2, out var result25);
			FarmConfig.ServerDtls.Value = Math.Max(0, Math.Min(2, result25));
			FarmConfig.Logger.LogInfo((object)("DTLS: " + ((FarmConfig.ServerDtls.Value == 1) ? "always on" : ((FarmConfig.ServerDtls.Value == 2) ? "always off" : "as the game decides")) + ", from the next connection."));
			break;
		}
		case "modded":
			FarmConfig.ModdedHandshake.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Modded lobby (+25) ON - used from the next connection." : "Modded lobby (+25) off - used from the next connection."));
			break;
		case "dumpvotethumb":
			Dump.VoteThumb();
			break;
		case "dumpcrewmate":
			Dump.Crewmate();
			break;
		case "playstation":
			FarmConfig.PlaystationMode.Value = flag;
			if (!flag)
			{
				Playstation.Forget();
			}
			FarmConfig.Logger.LogInfo((object)(flag ? "Playstation mode ON: the game runs as a PlayStation. The lobby is told from the next connection." : "Playstation mode off: back to this PC's own platform, told from the next connection."));
			break;
		case "mutejoin":
			FarmConfig.MuteJoinSound.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Join sound muted." : "Join sound back on."));
			break;
		case "noleavepenalty":
			FarmConfig.NoLeavePenalty.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Leave penalty off." : "Leave penalty back to the game's own."));
			break;
		case "muterole":
			FarmConfig.MuteRoleSound.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Role sounds muted." : "Role sounds back on."));
			break;
		case "mutestart":
			FarmConfig.MuteStartSound.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Start countdown sound muted." : "Start countdown sound back on."));
			break;
		case "muteend":
			FarmConfig.MuteEndSound.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "End screen sound muted." : "End screen sound back on."));
			break;
		case "muteall":
			FarmConfig.MuteAllSound.Value = flag;
			Sounds.ApplyAll();
			FarmConfig.Logger.LogInfo((object)(flag ? "All game sound muted." : "Game sound back on."));
			break;
		case "crackoff":
			FarmConfig.SoloHideEffect.Value = flag;
			FarmConfig.SoloQuietEffect.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Crack hidden and muted." : "Crack shown and heard again."));
			break;
		case "soloquiet":
			FarmConfig.SoloQuietEffect.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Shield-break sound silenced." : "Shield-break sound back on."));
			break;
		case "solohide":
			FarmConfig.SoloHideEffect.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Shield-break animation skipped." : "Shield-break animation back on."));
			break;
		case "sologap":
		{
			if (int.TryParse(text2, out var result42))
			{
				FarmConfig.SoloGapMs.Value = Math.Max(Solo.MinGapMs, Math.Min(200, result42));
				int num3 = Math.Max(1, FarmConfig.SoloGapMs.Value);
				int num4 = Math.Max(1, FarmConfig.SoloBurst.Value);
				FarmConfig.Logger.LogInfo((object)($"Solo swing gap set to {FarmConfig.SoloGapMs.Value}ms: {num4 * 1000 / num3} cracks a second at {num4} a pass" + (Solo.Farming ? ", in force from the next pass of the round running now." : ".")));
			}
			break;
		}
		case "soloburst":
		{
			if (int.TryParse(text2, out var result37))
			{
				FarmConfig.SoloBurst.Value = Math.Max(1, Math.Min(Solo.MaxBurst, result37));
				int num2 = FarmConfig.SoloBurst.Value * 1000 / Math.Max(1, FarmConfig.SoloGapMs.Value);
				ManualLogSource logger15 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(92, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Solo burst set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.SoloBurst.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" swing(s) a pass - ");
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("up to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(num2);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" murders a second on the wire at the current gap.");
				}
				logger15.LogInfo(val2);
			}
			break;
		}
		case "map":
		{
			if (int.TryParse(text2, out var result34))
			{
				Maps.Set(result34);
			}
			break;
		}
		case "look":
			Look.Set(text2);
			break;
		case "soloforce":
			Solo.ForceShield();
			break;
		case "solomurder":
			Solo.OneMurder();
			break;
		case "solorevive":
			Solo.Revive();
			break;
		case "soloshield":
			Solo.SelfShield();
			break;
		case "sololook":
			Solo.Look();
			break;
		case "rpcwatch":
			Rpc.Set(flag);
			break;
		case "xptest":
		{
			if (int.TryParse(text2, out var result27))
			{
				Xp.WriteXp(result27);
			}
			else
			{
				FarmConfig.Logger.LogWarning((object)"xptest needs a number, e.g. 'xptest 5000'.");
			}
			break;
		}
		case "glservers":
			FixedServer.SetListed(text2);
			break;
		case "glitched":
			Routine.SetGlitched(text2);
			break;
		case "drain":
			Routine.SetDrain(text2);
			break;
		case "nextonce":
			Next.Once();
			break;
		case "arm":
			if (flag && Lock.Locked)
			{
				FarmConfig.Logger.LogWarning((object)"Refused to arm: this is not your lobby. The Auto Farm does not run in games you do not host.");
				break;
			}
			if (flag)
			{
				Watchdog.Clear();
			}
			Farm.Armed = flag;
			if (flag)
			{
				Farm.ReleaseTurns();
				Farm.StartTimers();
			}
			else
			{
				Farm.ClearTimers();
			}
			FarmConfig.Logger.LogInfo((object)(flag ? "ARMED by the client." : "DISARMED by the client."));
			break;
		case "autokill":
			Farm.AutoKill = flag;
			FarmConfig.AutoKill.Value = flag;
			Farm.ForgetTurn(kill: true);
			Farm.StartKill();
			break;
		case "autoprotect":
			Farm.AutoProtect = flag;
			FarmConfig.AutoProtect.Value = flag;
			Farm.ForgetTurn(kill: false);
			Farm.StartProtect();
			break;
		case "killseconds":
		{
			if (int.TryParse(text2, out var result8))
			{
				int value = FarmConfig.AutoKillSeconds.Value;
				FarmConfig.AutoKillSeconds.Value = Math.Max(0, Math.Min(3600, result8));
				Farm.RetimeKill(value);
				ManualLogSource logger5 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(31, 1, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Auto-kill turn length set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.AutoKillSeconds.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("s.");
				}
				logger5.LogInfo(val2);
			}
			break;
		}
		case "protectseconds":
		{
			if (int.TryParse(text2, out var result2))
			{
				FarmConfig.AutoProtectSeconds.Value = Math.Max(0, Math.Min(3600, result2));
				Farm.StartProtect();
				ManualLogSource logger3 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(34, 1, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Auto-protect turn length set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.AutoProtectSeconds.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("s.");
				}
				logger3.LogInfo(val2);
			}
			break;
		}
		case "endatalive":
		{
			if (int.TryParse(text2, out var result43))
			{
				FarmConfig.EndAtAlive.Value = Math.Max(0, Math.Min(15, result43));
				FarmConfig.Logger.LogInfo((object)((FarmConfig.EndAtAlive.Value == 0) ? "End-at-alive off - the round ends on the clock instead." : $"Round will end once {FarmConfig.EndAtAlive.Value} player(s) are left alive."));
			}
			break;
		}
		case "endonturn":
			FarmConfig.EndOnTurnEnd.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? ("Round will end when the farming turn is over" + (Farm.AnyTurnRunning ? "." : " - but neither half has a turn length set, so nothing is timing and nothing will end.")) : "End-on-turn off - the round ends on the clock or the alive limit instead."));
			break;
		case "roundseconds":
		{
			if (int.TryParse(text2, out var result35))
			{
				FarmConfig.RoundSeconds.Value = Math.Max(0, Math.Min(3600, result35));
				FarmConfig.Logger.LogInfo((object)((FarmConfig.RoundSeconds.Value == 0) ? "Round length: no limit - the round is held open until you turn keep-alive off." : $"Round length set to {FarmConfig.RoundSeconds.Value}s, then it ends and pays."));
			}
			break;
		}
		case "botjob":
		{
			string[] array4 = (text2 ?? "").Split(' ');
			if (array4.Length >= 2 && int.TryParse(array4[0], out var result30) && int.TryParse(array4[1], out var result31))
			{
				Bots.SetJob(result30, result31);
			}
			break;
		}
		case "bottarget":
		{
			if (int.TryParse(text2, out var result28))
			{
				Bots.TargetId = result28;
			}
			else
			{
				Bots.TargetId = -1;
			}
			FarmConfig.Logger.LogInfo((object)("Bots will act on " + ((Bots.TargetId < 0) ? "whoever is not a worker" : ("player " + Bots.TargetId)) + "."));
			break;
		}
		case "addbot":
			Bots.Add(text2, -1);
			break;
		case "botpreset":
		{
			string[] array3 = (text2 ?? "").Split(new char[1] { ' ' }, 8);
			if (array3.Length >= 8 && int.TryParse(array3[0], out var result15) && int.TryParse(array3[1], out var result16) && int.TryParse(array3[2], out var result17) && int.TryParse(array3[3], out var result18) && int.TryParse(array3[4], out var result19) && int.TryParse(array3[5], out var result20) && int.TryParse(array3[6], out var result21))
			{
				Bots.AddDressed(array3[7], result15, result16, result17, result18, result19, result20, (Bots.Wants)result21);
			}
			else
			{
				FarmConfig.Logger.LogWarning((object)("Bot preset ignored - could not read '" + text2 + "'."));
			}
			break;
		}
		case "removebot":
		{
			if (int.TryParse(text2, out var result14))
			{
				Bots.Remove(result14);
			}
			break;
		}
		case "botdress":
		{
			string[] array2 = (text2 ?? "").Split(' ');
			if (array2.Length >= 3 && int.TryParse(array2[0], out var result10) && int.TryParse(array2[1], out var result11) && int.TryParse(array2[2], out var result12))
			{
				Bots.Dress(result10, result11, result12);
			}
			break;
		}
		case "botskinat":
		{
			string[] array = (text2 ?? "").Split(' ');
			if (array.Length >= 2 && int.TryParse(array[0], out var result6) && int.TryParse(array[1], out var result7))
			{
				Bots.SetSkin(result6, result7);
			}
			break;
		}
		case "botskin":
		{
			if (int.TryParse(text2, out var result4))
			{
				Bots.CycleSkin(result4, 1);
			}
			break;
		}
		case "botcolour":
		{
			if (int.TryParse(text2, out var result5))
			{
				Bots.CycleColour(result5, 1);
			}
			break;
		}
		case "clearbots":
			Bots.Clear();
			break;
		case "angels":
			Roles.SelectAngels(text2);
			break;
		case "forceroles":
			Roles.Force = flag;
			FarmConfig.ForceRoles.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Force roles ON." : "Force roles off - the game picks."));
			break;
		case "impostors":
			Roles.Select(text2);
			break;
		case "keepalive":
			Round.KeepAlive = flag;
			FarmConfig.KeepAlive.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Keep-alive ON - the round will not end until this goes off." : "Keep-alive off - the round can end normally again."));
			break;
		case "autostart":
			Drain.AutoStart = flag;
			FarmConfig.AutoStart.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Auto-start ON - the lobby will restart itself." : "Auto-start off."));
			if (flag && Watchdog.Tripped)
			{
				FarmConfig.Logger.LogInfo((object)"Auto-start switched on - clearing the kill switch that was holding it.");
				Watchdog.Clear();
			}
			break;
		case "startcountdown":
		{
			if (int.TryParse(text2, out var result41))
			{
				Drain.SetNext(result41);
			}
			break;
		}
		case "countdown":
		{
			if (int.TryParse(text2, out var result38))
			{
				FarmConfig.CountdownSeconds.Value = Math.Max(0, Math.Min(10, result38));
				FarmConfig.Logger.LogInfo((object)((FarmConfig.CountdownSeconds.Value == 0) ? "Countdown left as the game's own five seconds." : $"Countdown cut to {FarmConfig.CountdownSeconds.Value}s in any lobby you host."));
			}
			break;
		}
		case "skipcutscene":
			Anim.Skip = flag;
			FarmConfig.SkipCutscene.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Animation cancel ON - the team reveal and the role screen are skipped." : "Animation cancel off - the round opens with the full cutscene again."));
			break;
		case "startdelay":
		{
			if (int.TryParse(text2, out var result33))
			{
				FarmConfig.AutoStartDelayMs.Value = Math.Max(0, Math.Min(10000, result33));
				ManualLogSource logger14 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(78, 1, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Idle wait set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.AutoStartDelayMs.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ms - how long the lobby sits before auto-start presses BEGIN.");
				}
				logger14.LogInfo(val2);
			}
			break;
		}
		case "nextdelay":
		{
			if (int.TryParse(text2, out var result32))
			{
				FarmConfig.AutoNextDelayMs.Value = Math.Max(0, Math.Min(10000, result32));
				FarmConfig.Logger.LogInfo((object)($"End-screen wait set to {FarmConfig.AutoNextDelayMs.Value}ms before auto-next clicks through. " + "XP and beans are granted by the server as the round ends, so leaving early does not lose them - but the progression screen is where this client hears the amounts first hand."));
			}
			break;
		}
		case "killguard":
			Farm.KillGuard = flag;
			if (!flag)
			{
				FarmConfig.Logger.LogWarning((object)"Kill guard switched OFF - unshielded kills can now go through.");
			}
			break;
		case "bypasskey":
		{
			if (Enum.TryParse<KeyCode>(text2, ignoreCase: true, out KeyCode result29))
			{
				FarmConfig.BypassKey.Value = result29;
				ManualLogSource logger11 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(33, 1, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Bypass key set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<KeyCode>(result29);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" by the client.");
				}
				logger11.LogInfo(val2);
				break;
			}
			ManualLogSource logger12 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(43, 2, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("'");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text2);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' is not a key name - bypass key left as ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<KeyCode>(FarmConfig.BypassKey.Value);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger12.LogWarning(val);
			break;
		}
		case "neverkill":
			FarmConfig.NeverKillName.Value = (text2 ?? "").Trim();
			FarmConfig.Logger.LogInfo((object)(string.IsNullOrWhiteSpace(FarmConfig.NeverKillName.Value) ? "Nobody is marked unkillable - the guard treats every player the same." : (FarmConfig.NeverKillName.Value + " is now UNKILLABLE: only a shield this client watched go up can let a kill at them through. The stand-down, the comms gate and the bypass key are shut for them.")));
			break;
		case "minshieldage":
		{
			if (int.TryParse(text2, out var result26))
			{
				FarmConfig.MinShieldAgeMs.Value = Math.Max(0, Math.Min(2000, result26));
				ManualLogSource logger10 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(76, 3, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Shield delay floor set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.MinShieldAgeMs.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ms ");
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("(+");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>((int)(Shield.MinAge() * 1000f - (float)FarmConfig.MinShieldAgeMs.Value));
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ms ping = ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>((int)(Shield.MinAge() * 1000f));
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ms before a shield may be cracked).");
				}
				logger10.LogInfo(val2);
			}
			break;
		}
		case "killgap":
		{
			if (int.TryParse(text2, out var result23))
			{
				FarmConfig.KillGapMs.Value = Math.Max(0, Math.Min(2000, result23));
				ManualLogSource logger8 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(53, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Kill rate limit set to ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(FarmConfig.KillGapMs.Value);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ms between kills ");
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("(");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>((FarmConfig.KillGapMs.Value > 0) ? (1000f / (float)FarmConfig.KillGapMs.Value).ToString("0.0") : "unlimited");
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" kills/sec).");
				}
				logger8.LogInfo(val2);
			}
			break;
		}
		case "ultrarange":
			Ultra.On = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Kill distance: Ultra ON." : "Kill distance: Ultra off - the lobby's own setting applies."));
			break;
		case "autokickmode":
		{
			if (int.TryParse(text2, out var result9))
			{
				FarmConfig.AutoKickMode.Value = Math.Max(0, Math.Min(2, result9));
				string text3 = ((FarmConfig.AutoKickMode.Value == 0) ? "OFF" : ((FarmConfig.AutoKickMode.Value == 1) ? "KICK" : "BAN"));
				ManualLogSource logger6 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(32, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Gatekeeper set to ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text3);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Allowed: [");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(FarmConfig.AutoKickAllow.Value);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("].");
				}
				logger6.LogWarning(val);
			}
			break;
		}
		case "disablevotekick":
			FarmConfig.DisableVoteKick.Value = flag;
			FarmConfig.Logger.LogWarning((object)(flag ? "Vote kicks DISABLED - votes in a lobby you host are ignored, so nobody can be voted out." : "Vote kicks enabled again - the lobby's own vote kick works as normal."));
			break;
		case "autokickallow":
		{
			FarmConfig.AutoKickAllow.Value = (text2 ?? "").Trim();
			ManualLogSource logger4 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(26, 1, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Gatekeeper allow list: [");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(FarmConfig.AutoKickAllow.Value);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("].");
			}
			logger4.LogInfo(val2);
			break;
		}
		case "killrange":
		{
			if (float.TryParse(text2, NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
			{
				FarmConfig.KillRange.Value = Math.Max(0f, Math.Min(100f, result3));
				FarmConfig.Logger.LogInfo((object)((FarmConfig.KillRange.Value <= 0f) ? "Kill range override off - the lobby's own Kill Distance applies." : $"Kill range set to {FarmConfig.KillRange.Value:0.##} units (the lobby's Long is about 2.5)."));
			}
			break;
		}
		case "autonext":
			FarmConfig.AutoNext.Value = flag;
			FarmConfig.Logger.LogInfo((object)(flag ? "Auto-next ON - the end-of-game screens will be clicked through." : "Auto-next off - a finished round waits on the end screen."));
			if (flag)
			{
				Next.Resume();
			}
			break;
		case "endround":
			Round.ReleaseOnce();
			break;
		case "resetsession":
			Counters.ResetSession();
			Bank.Reset();
			Pace.ResetSession();
			Anim.NewSession();
			Drain.ResetCuts();
			FarmConfig.Logger.LogInfo((object)"Session counters reset by the client.");
			break;
		default:
		{
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(33, 1, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Unknown command from the client: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
			}
			logger.LogWarning(val);
			break;
		}
		case "ping":
			break;
		}
	}

	private static bool Fresh()
	{
		if (_latest != null)
		{
			return Environment.TickCount64 - System.Threading.Interlocked.Read(ref _latestAt) < 2000;
		}
		return false;
	}

	private static string Offline()
	{
		return Snapshot.Build(live: false);
	}

	internal static void Send(string command)
	{
		if (!string.IsNullOrWhiteSpace(command))
		{
			Commands.Enqueue(command);
		}
	}

	internal static string Latest => _latest ?? "";
}
