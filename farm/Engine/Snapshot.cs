#nullable disable
using System;
using System.IO;
using System.Text;
using BepInEx;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Snapshot
{
	private static string _store;

	private static string _lastPlayers = "[]";

	private static string _lastRole = "-";

	private static int _lastPing;

	private static float _lastShieldDuration;

	private static bool _lastAnyAngel;

	private static int _lastAlive = -1;

	private static bool _lastLocked;

	private static string _lastFarmTarget = "";

	private static string _lastInstance = "";

	private static bool _lastAmHost;

	private static bool _lastPublic;

	private static string _lastCode = "";

	internal unsafe static string Keys(KeyCode primary, KeyCode alternate)
	{
		string text = Spaced(((object)(*(KeyCode*)(&primary))/*cast due to .constrained prefix*/).ToString());
		if ((int)alternate != 0 && alternate != primary)
		{
			text = text + " / " + Spaced(((object)(*(KeyCode*)(&alternate))/*cast due to .constrained prefix*/).ToString());
		}
		return text;
	}

	private static string Spaced(string name)
	{
		StringBuilder stringBuilder = new StringBuilder(name.Length + 2);
		for (int i = 0; i < name.Length; i++)
		{
			if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(name[i]);
		}
		return stringBuilder.ToString();
	}

	private static int Ping()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			return (!((Object)(object)instance == (Object)null)) ? ((InnerNetClient)instance).Ping : 0;
		}
		catch
		{
			return 0;
		}
	}

	internal static bool ChatOpen()
	{
		try
		{
			if (!DestroyableSingleton<HudManager>.InstanceExists)
			{
				return false;
			}
			HudManager instance = DestroyableSingleton<HudManager>.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return false;
			}
			ChatController chat = instance.Chat;
			return (Object)(object)chat != (Object)null && chat.IsOpenOrOpening;
		}
		catch
		{
			return false;
		}
	}

	private static string Where()
	{
		if (_store == null)
		{
			try
			{
				string text = Paths.GameRootPath ?? "";
				_store = ((text.IndexOf("Epic", StringComparison.OrdinalIgnoreCase) >= 0) ? "Epic" : ((text.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0) ? "Steam" : Path.GetFileName(text.TrimEnd('\\'))));
			}
			catch
			{
				_store = "game";
			}
		}
		return _store;
	}

	internal static string NameOf(PlayerControl player)
	{
		if ((Object)(object)player == (Object)null)
		{
			return "";
		}
		NetworkedPlayerInfo data = player.Data;
		if ((Object)(object)data != (Object)null && !string.IsNullOrEmpty(data.PlayerName))
		{
			return data.PlayerName;
		}
		return "#" + player.PlayerId;
	}

	internal static string Build(bool live = true)
	{
		StringBuilder stringBuilder = new StringBuilder(512);
		stringBuilder.Append("{\"type\":\"state\"");
		bool flag = live && (Object)(object)ShipStatus.Instance != (Object)null && (Object)(object)PlayerControl.LocalPlayer != (Object)null;
		string value = (live ? Farm.RoleName : _lastRole);
		int num = (live ? Ping() : _lastPing);
		float num2 = (live ? Shield.Duration() : _lastShieldDuration);
		bool flag2 = (live ? Round.AnyAngel() : _lastAnyAngel);
		int num3 = (live ? Round.Alive() : _lastAlive);
		bool flag3 = live && ChatOpen();
		bool flag4 = (live ? Lock.Locked : _lastLocked);
		if (live)
		{
			_lastRole = Farm.RoleName;
			_lastPing = num;
			_lastShieldDuration = num2;
			_lastAnyAngel = flag2;
			_lastAlive = num3;
			_lastLocked = flag4;
		}
		stringBuilder.Append(",\"inRound\":").Append(flag ? "true" : "false");
		stringBuilder.Append(",\"armed\":").Append(Farm.Armed ? "true" : "false");
		stringBuilder.Append(",\"autoKill\":").Append(Farm.AutoKill ? "true" : "false");
		stringBuilder.Append(",\"autoProtect\":").Append(Farm.AutoProtect ? "true" : "false");
		stringBuilder.Append(",\"killGuard\":").Append(Farm.KillGuard ? "true" : "false");
		stringBuilder.Append(",\"role\":");
		Json.Str(stringBuilder, value);
		stringBuilder.Append(",\"alive\":").Append(Farm.Alive ? "true" : "false");
		stringBuilder.Append(",\"killCooldown\":").Append(Json.Num(Farm.KillCooldown));
		stringBuilder.Append(",\"angelCooldown\":").Append(Json.Num(Farm.AngelCooldown));
		stringBuilder.Append(",\"targetId\":").Append(Farm.TargetId);
		stringBuilder.Append(",\"targetName\":");
		Json.Str(stringBuilder, Farm.TargetName);
		stringBuilder.Append(",\"targetProtected\":").Append(Farm.TargetProtected ? "true" : "false");
		stringBuilder.Append(",\"shieldLeft\":").Append(Json.Num(Farm.ShieldLeft));
		stringBuilder.Append(",\"shieldKnown\":").Append(Farm.ShieldKnown ? "true" : "false");
		stringBuilder.Append(",\"shieldDuration\":").Append(Json.Num(num2));
		stringBuilder.Append(",\"minShieldAgeMs\":").Append(FarmConfig.MinShieldAgeMs.Value);
		stringBuilder.Append(",\"killGapMs\":").Append(FarmConfig.KillGapMs.Value);
		stringBuilder.Append(",\"shieldDelay\":").Append(Json.Num(Shield.MinAge()));
		stringBuilder.Append(",\"crackRate\":").Append(Json.Num((Round.Elapsed > 1f) ? ((float)Counters.RoundCracks / Round.Elapsed) : 0f));
		stringBuilder.Append(",\"protectRate\":").Append(Json.Num((Round.Elapsed > 1f) ? ((float)Counters.RoundProtects / Round.Elapsed) : 0f));
		stringBuilder.Append(",\"crackRateLive\":").Append(Json.Num(Pace.CrackRate));
		stringBuilder.Append(",\"protectRateLive\":").Append(Json.Num(Pace.ProtectRate));
		stringBuilder.Append(",\"bestCrackRate\":").Append(Json.Num(Pace.BestCrackRate));
		stringBuilder.Append(",\"bestProtectRate\":").Append(Json.Num(Pace.BestProtectRate));
		stringBuilder.Append(",\"xpPerCrackRecent\":").Append(Json.Num(Xp.RecentPerCrack));
		stringBuilder.Append(",\"xpRoundEstimate\":").Append(Json.Num(Pace.RoundXp));
		stringBuilder.Append(",\"xpRateEstimate\":").Append(Json.Num(Pace.XpRate));
		stringBuilder.Append(",\"roundElapsed\":").Append(Json.Num(Round.Elapsed));
		if (live)
		{
			PlayerControl val = Bots.Acting();
			if ((Object)(object)val != (Object)null)
			{
				bool known;
				float value2 = Shield.Remaining(val.PlayerId, out known);
				stringBuilder.Append(",\"farmTargetName\":");
				Json.Str(stringBuilder, NameOf(val));
				stringBuilder.Append(",\"farmTargetProtected\":").Append(Shield.IsProtected(val) ? "true" : "false");
				stringBuilder.Append(",\"farmTargetShieldLeft\":").Append(Json.Num(value2));
				stringBuilder.Append(",\"farmTargetShieldKnown\":").Append(known ? "true" : "false");
				stringBuilder.Append(",\"farmTargetAge\":").Append(Json.Num(Shield.AgeOf(val.PlayerId)));
				_lastFarmTarget = NameOf(val);
			}
			else
			{
				stringBuilder.Append(",\"farmTargetName\":");
				Json.Str(stringBuilder, Farm.TargetName ?? "");
				stringBuilder.Append(",\"farmTargetProtected\":").Append(Farm.TargetProtected ? "true" : "false");
				stringBuilder.Append(",\"farmTargetShieldLeft\":").Append(Json.Num(Farm.ShieldLeft));
				stringBuilder.Append(",\"farmTargetShieldKnown\":").Append(Farm.ShieldKnown ? "true" : "false");
				stringBuilder.Append(",\"farmTargetAge\":").Append(Json.Num(-1f));
				_lastFarmTarget = Farm.TargetName ?? "";
			}
		}
		else
		{
			stringBuilder.Append(",\"farmTargetName\":");
			Json.Str(stringBuilder, _lastFarmTarget);
			stringBuilder.Append(",\"farmTargetProtected\":false");
			stringBuilder.Append(",\"farmTargetShieldLeft\":0");
			stringBuilder.Append(",\"farmTargetShieldKnown\":false");
			stringBuilder.Append(",\"farmTargetAge\":-1");
		}
		PlayerControl val2 = (live ? PlayerControl.LocalPlayer : null);
		string text = (((Object)(object)val2 != (Object)null && (Object)(object)val2.Data != (Object)null) ? val2.Data.PlayerName : null);
		_lastInstance = (string.IsNullOrEmpty(text) ? Where() : (Where() + " · " + text));
		if (live)
		{
			try
			{
				AmongUsClient instance = AmongUsClient.Instance;
				_lastAmHost = (Object)(object)instance != (Object)null && ((InnerNetClient)instance).AmHost;
				_lastPublic = Lock.Public;
				_lastCode = (((Object)(object)instance != (Object)null && ((InnerNetClient)instance).GameId != 0) ? (GameCode.IntToGameName(((InnerNetClient)instance).GameId) ?? "") : "");
			}
			catch
			{
			}
		}
		stringBuilder.Append(",\"amHost\":").Append(_lastAmHost ? "true" : "false");
		stringBuilder.Append(",\"lobbyCode\":");
		Json.Str(stringBuilder, _lastCode);
		stringBuilder.Append(",\"instance\":");
		Json.Str(stringBuilder, _lastInstance);
		stringBuilder.Append(",\"ping\":").Append(num);
		stringBuilder.Append(",\"level\":").Append(Xp.Level);
		stringBuilder.Append(",\"glitched\":").Append((Regions.Glitch || Xp.Glitched) ? "true" : "false");
		stringBuilder.Append(",\"realLevel\":").Append(Xp.RealLevel);
		stringBuilder.Append(",\"carriedLevels\":").Append(Xp.Carried);
		stringBuilder.Append(",\"glitchFloor\":").Append(FarmConfig.GlitchLevelFloor?.Value ?? 101);
		stringBuilder.Append(",\"lobbyGlitched\":").Append(Xp.Glitched ? "true" : "false");
		stringBuilder.Append(",\"glitchBase\":").Append(Xp.GlitchBase);
		stringBuilder.Append(",\"pocket\":").Append(Xp.Pocket);
		stringBuilder.Append(",\"xp\":").Append(Xp.CurrentXp);
		stringBuilder.Append(",\"xpForNext\":").Append(Xp.XpForNextLevel);
		stringBuilder.Append(",\"lastGrant\":").Append(Xp.LastGrant);
		stringBuilder.Append(",\"lastGrantCracks\":").Append(Xp.LastGrantCracks);
		stringBuilder.Append(",\"xpPerCrack\":").Append(Json.Num(Xp.PerCrack));
		stringBuilder.Append(",\"xpPerMinute\":").Append(Json.Num(Xp.PerMinute));
		stringBuilder.Append(",\"sessionXp\":").Append(Xp.SessionXp);
		stringBuilder.Append(",\"sessionGrants\":").Append(Xp.SessionGrants);
		stringBuilder.Append(",\"lastDrop\":");
		Json.Str(stringBuilder, Drops.Last ?? "");
		stringBuilder.Append(",\"focused\":").Append(Background.Focused ? "true" : "false");
		stringBuilder.Append(",\"rate\":").Append(Background.Rate);
		stringBuilder.Append(",\"backgroundRate\":").Append(Background.BackgroundRate);
		stringBuilder.Append(",\"chatOpen\":").Append(flag3 ? "true" : "false");
		stringBuilder.Append(",\"killSeconds\":").Append(FarmConfig.AutoKillSeconds.Value);
		stringBuilder.Append(",\"protectSeconds\":").Append(FarmConfig.AutoProtectSeconds.Value);
		stringBuilder.Append(",\"killSpent\":").Append(Farm.KillSpent ? "true" : "false");
		stringBuilder.Append(",\"protectSpent\":").Append(Farm.ProtectSpent ? "true" : "false");
		stringBuilder.Append(",\"killLeft\":").Append(Json.Num(Farm.KillLeft));
		stringBuilder.Append(",\"protectLeft\":").Append(Json.Num(Farm.ProtectLeft));
		stringBuilder.Append(",\"beans\":").Append(Beans.Balance);
		stringBuilder.Append(",\"beansLastGrant\":").Append(Beans.LastGrant);
		stringBuilder.Append(",\"beansPerRound\":").Append(Json.Num(Beans.PerRound));
		stringBuilder.Append(",\"beansPerMinute\":").Append(Json.Num(Beans.PerMinute));
		stringBuilder.Append(",\"sessionBeans\":").Append(Beans.SessionBeans);
		stringBuilder.Append(",\"autoNext\":").Append(FarmConfig.AutoNext.Value ? "true" : "false");
		stringBuilder.Append(",\"autoNextCount\":").Append(Next.Advanced);
		stringBuilder.Append(",\"ultraRange\":").Append(Ultra.On ? "true" : "false");
		stringBuilder.Append(",\"killRange\":").Append(Json.Num(FarmConfig.KillRange.Value));
		stringBuilder.Append(",\"autoKickMode\":").Append(FarmConfig.AutoKickMode.Value);
		stringBuilder.Append(",\"autoKickAllow\":");
		Json.Str(stringBuilder, FarmConfig.AutoKickAllow.Value ?? "");
		stringBuilder.Append(",\"disableVoteKick\":").Append(FarmConfig.DisableVoteKick.Value ? "true" : "false");
		stringBuilder.Append(",\"voteKicksBlocked\":").Append(VoteKickPatch.Blocked);
		stringBuilder.Append(",\"kickedCount\":").Append(Gatekeeper.Removed);
		stringBuilder.Append(",\"lastKicked\":");
		Json.Str(stringBuilder, Gatekeeper.Last ?? "");
		stringBuilder.Append(",\"tripped\":").Append(Watchdog.Tripped ? "true" : "false");
		stringBuilder.Append(",\"trippedAt\":");
		Json.Str(stringBuilder, Watchdog.At ?? "");
		stringBuilder.Append(",\"trippedReason\":");
		Json.Str(stringBuilder, Watchdog.Reason ?? "");
		stringBuilder.Append(",\"trippedBeans\":").Append(Watchdog.BeansAt);
		stringBuilder.Append(",\"trippedSessionBeans\":").Append(Watchdog.SessionBeansAt);
		stringBuilder.Append(",\"locked\":").Append(flag4 ? "true" : "false");
		stringBuilder.Append(",\"anyAngel\":").Append(flag2 ? "true" : "false");
		stringBuilder.Append(",\"autoStart\":").Append(Drain.AutoStart ? "true" : "false");
		stringBuilder.Append(",\"drainStatus\":");
		Json.Str(stringBuilder, Drain.Status ?? "");
		stringBuilder.Append(",\"gamesStarted\":").Append(Drain.Started);
		stringBuilder.Append(",\"countdownSeconds\":").Append(FarmConfig.CountdownSeconds.Value);
		stringBuilder.Append(",\"countdownsCut\":").Append(Drain.Cut);
		stringBuilder.Append(",\"skipCutscene\":").Append(Anim.Skip ? "true" : "false");
		stringBuilder.Append(",\"cutscenesSkipped\":").Append(Anim.Cut);
		stringBuilder.Append(",\"nextDelayMs\":").Append(FarmConfig.AutoNextDelayMs.Value);
		stringBuilder.Append(",\"startDelayMs\":").Append(FarmConfig.AutoStartDelayMs.Value);
		stringBuilder.Append(",\"keepAlive\":").Append(Round.KeepAlive ? "true" : "false");
		stringBuilder.Append(",\"endAtAlive\":").Append(FarmConfig.EndAtAlive.Value);
		stringBuilder.Append(",\"endOnTurnEnd\":").Append(FarmConfig.EndOnTurnEnd.Value ? "true" : "false");
		stringBuilder.Append(",\"anyTurnRunning\":").Append(Farm.AnyTurnRunning ? "true" : "false");
		stringBuilder.Append(",\"aliveNow\":").Append(num3);
		stringBuilder.Append(",\"roundSeconds\":").Append(FarmConfig.RoundSeconds.Value);
		stringBuilder.Append(",\"roundLeft\":").Append(Json.Num(Round.Left));
		stringBuilder.Append(",\"roundReleased\":").Append(Round.Released ? "true" : "false");
		stringBuilder.Append(",\"endsSuppressed\":").Append(Round.Suppressed);
		stringBuilder.Append(",\"forceRoles\":").Append(Roles.Force ? "true" : "false");
		stringBuilder.Append(",\"phase\":");
		Json.Str(stringBuilder, Routine.Phase ?? "");
		stringBuilder.Append(",\"routineActive\":").Append(Routine.Active ? "true" : "false");
		stringBuilder.Append(",\"routineName\":");
		Json.Str(stringBuilder, Routine.Name ?? "");
		stringBuilder.Append(",\"routineStatus\":");
		Json.Str(stringBuilder, Routine.Status ?? "");
		stringBuilder.Append(",\"routineStep\":").Append(Routine.Step);
		stringBuilder.Append(",\"routineSteps\":").Append(Routine.Steps);
		stringBuilder.Append(",\"routineMark\":");
		Json.Str(stringBuilder, Routine.Mark ?? "");
		stringBuilder.Append(",\"routineRuns\":").Append(Routine.Runs);
		stringBuilder.Append(",\"routineAsk\":");
		Json.Str(stringBuilder, Routine.Ask ?? "");
		stringBuilder.Append(",\"routineLoops\":").Append(Routine.Loops);
		stringBuilder.Append(",\"soloFarming\":").Append(Solo.Farming ? "true" : "false");
		stringBuilder.Append(",\"soloCracks\":").Append(Solo.Cracks);
		stringBuilder.Append(",\"soloStatus\":");
		Json.Str(stringBuilder, Solo.Status ?? "");
		stringBuilder.Append(",\"soloGapMs\":").Append(FarmConfig.SoloGapMs.Value);
		stringBuilder.Append(",\"soloBurst\":").Append(FarmConfig.SoloBurst.Value);
		stringBuilder.Append(",\"doTasks\":").Append(FarmConfig.DoTasks.Value ? "true" : "false");
		stringBuilder.Append(",\"tasksStatus\":");
		Json.Str(stringBuilder, CrewTasks.Status ?? "");
		stringBuilder.Append(",\"soloPack\":").Append(FarmConfig.SoloPack.Value ? "true" : "false");
		stringBuilder.Append(",\"soloPackNote\":");
		Json.Str(stringBuilder, Solo.Pack.Note ?? "");
		stringBuilder.Append(",\"kickServer\":");
		Json.Str(stringBuilder, Solo.KickServer ?? "");
		stringBuilder.Append(",\"kickServers\":").Append(Solo.KickServers);
		stringBuilder.Append(",\"cycleSeconds\":").Append(Json.Num(Cycle.Seconds));
		stringBuilder.Append(",\"cycleLaps\":").Append(Cycle.Laps_);
		stringBuilder.Append(",\"sessionLevels\":").Append(Xp.SessionLevels);
		stringBuilder.Append(",\"laps\":");
		Laps.Write(stringBuilder);
		stringBuilder.Append(",\"look\":");
		Json.Str(stringBuilder, Look.Report());
		stringBuilder.Append(",\"mods\":");
		Json.Str(stringBuilder, "");
		stringBuilder.Append(",\"publicLobby\":").Append(_lastPublic ? "true" : "false");
		stringBuilder.Append(",\"soloAdaptive\":").Append(Adaptive.On ? "true" : "false");
		stringBuilder.Append(",\"soloTarget\":").Append(FarmConfig.SoloTargetRate.Value);
		stringBuilder.Append(",\"safeMode\":").Append(Solo.Safe ? "true" : "false");
		stringBuilder.Append(",\"build\":\"").Append("1.5_pre2_f1").Append('"');
		stringBuilder.Append(",\"modded\":").Append(FarmConfig.ModdedHandshake.Value ? "true" : "false");
		stringBuilder.Append(",\"playstation\":").Append(FarmConfig.PlaystationMode.Value ? "true" : "false");
		stringBuilder.Append(",\"wedged\":");
		Json.Str(stringBuilder, Wedged.Reason ?? "");
		stringBuilder.Append(",\"bankOutside\":").Append(Bank.Outside);
		stringBuilder.Append(",\"bankFreeLevels\":").Append(Bank.FreeLevels);
		stringBuilder.Append(",\"bankPaidLevels\":").Append(Bank.PaidLevels);
		stringBuilder.Append(",\"bankSpent\":").Append(Bank.EverSpent);
		stringBuilder.Append(",\"bankPeak\":").Append(Bank.Peak);
		stringBuilder.Append(",\"bankVerdict\":");
		Json.Str(stringBuilder, Bank.Verdict());
		stringBuilder.Append(",\"forceDtls\":").Append((FarmConfig.ServerDtls.Value == 1) ? "true" : "false");
		stringBuilder.Append(",\"menuFpsCap\":").Append(FarmConfig.MenuFpsCap.Value ? "true" : "false");
		stringBuilder.Append(",\"menuFps\":").Append(FarmConfig.MenuFps.Value);
		stringBuilder.Append(",\"customServer\":\"").Append(FarmConfig.CustomServer.Value ?? "").Append('"');
		stringBuilder.Append(",\"shownLevel\":").Append(FarmConfig.ShownLevel.Value);
		stringBuilder.Append(",\"autoSpoof\":").Append(FarmConfig.AutoSpoofLevel.Value);
		stringBuilder.Append(",\"muteJoin\":").Append(FarmConfig.MuteJoinSound.Value ? "true" : "false");
		stringBuilder.Append(",\"muteRole\":").Append(FarmConfig.MuteRoleSound.Value ? "true" : "false");
		stringBuilder.Append(",\"muteStart\":").Append(FarmConfig.MuteStartSound.Value ? "true" : "false");
		stringBuilder.Append(",\"muteEnd\":").Append(FarmConfig.MuteEndSound.Value ? "true" : "false");
		stringBuilder.Append(",\"muteAll\":").Append(FarmConfig.MuteAllSound.Value ? "true" : "false");
		stringBuilder.Append(",\"noLeavePenalty\":").Append(FarmConfig.NoLeavePenalty.Value ? "true" : "false");
		stringBuilder.Append(",\"leavePenaltyByOther\":").Append(LeavePenaltyPatch.OtherHasIt ? "true" : "false");
		stringBuilder.Append(",\"soloQuiet\":").Append(FarmConfig.SoloQuietEffect.Value ? "true" : "false");
		stringBuilder.Append(",\"soloHide\":").Append(FarmConfig.SoloHideEffect.Value ? "true" : "false");
		stringBuilder.Append(",\"bots\":").Append(live ? Bots.Count : 0);
		stringBuilder.Append(",\"botsStatus\":");
		Json.Str(stringBuilder, Bots.Status ?? "none");
		stringBuilder.Append(",\"wardrobe\":");
		Json.Str(stringBuilder, live ? Wardrobe.Catalogue() : "");
		stringBuilder.Append(",\"region\":");
		Json.Str(stringBuilder, Regions.CachedCurrent);
		stringBuilder.Append(",\"rolesStatus\":");
		Json.Str(stringBuilder, Roles.Status ?? "");
		stringBuilder.Append(",\"hold\":");
		Json.Str(stringBuilder, Farm.Hold ?? "");
		stringBuilder.Append(",\"killKeys\":");
		Json.Str(stringBuilder, Keys(FarmConfig.KillKey.Value, FarmConfig.KillKeyAlt.Value));
		stringBuilder.Append(",\"abilityKeys\":");
		Json.Str(stringBuilder, Keys(FarmConfig.AbilityKey.Value, FarmConfig.AbilityKeyAlt.Value));
		stringBuilder.Append(",\"bypassKey\":");
		Json.Str(stringBuilder, ((int)FarmConfig.BypassKey.Value == 0) ? "" : Keys(FarmConfig.BypassKey.Value, (KeyCode)0));
		stringBuilder.Append(",\"roundProtects\":").Append(Counters.RoundProtects);
		stringBuilder.Append(",\"roundCracks\":").Append(Counters.RoundCracks);
		stringBuilder.Append(",\"roundKills\":").Append(Counters.RoundKills);
		stringBuilder.Append(",\"roundBlocked\":").Append(Counters.RoundBlocked);
		stringBuilder.Append(",\"roundRemovals\":").Append(Counters.RoundRemovals);
		stringBuilder.Append(",\"sessionRemovals\":").Append(Counters.SessionRemovals);
		stringBuilder.Append(",\"sessionProtects\":").Append(Counters.SessionProtects);
		stringBuilder.Append(",\"sessionCracks\":").Append(Counters.SessionCracks);
		stringBuilder.Append(",\"sessionKills\":").Append(Counters.SessionKills);
		stringBuilder.Append(",\"sessionBlocked\":").Append(Counters.SessionBlocked);
		if (!live)
		{
			stringBuilder.Append(",\"players\":").Append(_lastPlayers).Append('}');
			return stringBuilder.ToString();
		}
		StringBuilder stringBuilder2 = new StringBuilder(256);
		stringBuilder2.Append('[');
		GameData instance2 = GameData.Instance;
		int num4 = (((Object)(object)PlayerControl.LocalPlayer == (Object)null) ? (-1) : PlayerControl.LocalPlayer.PlayerId);
		bool flag5 = true;
		bool[] array = new bool[256];
		if ((Object)(object)instance2 != (Object)null && instance2.AllPlayers != null)
		{
			for (int i = 0; i < instance2.AllPlayers.Count; i++)
			{
				NetworkedPlayerInfo val3 = instance2.AllPlayers[i];
				if (!((Object)(object)val3 == (Object)null) && !val3.Disconnected && !array[val3.PlayerId])
				{
					array[val3.PlayerId] = true;
					PlayerControl val4 = val3.Object;
					if (!flag5)
					{
						stringBuilder2.Append(',');
					}
					flag5 = false;
					stringBuilder2.Append("{\"id\":").Append(val3.PlayerId);
					stringBuilder2.Append(",\"name\":");
					Json.Str(stringBuilder2, val3.PlayerName ?? "");
					stringBuilder2.Append(",\"friendCode\":");
					Json.Str(stringBuilder2, val3.FriendCode ?? "");
					stringBuilder2.Append(",\"color\":").Append((val3.DefaultOutfit == null) ? (-1) : val3.DefaultOutfit.ColorId);
					stringBuilder2.Append(",\"dead\":").Append(val3.IsDead ? "true" : "false");
					stringBuilder2.Append(",\"me\":").Append((val3.PlayerId == num4) ? "true" : "false");
					stringBuilder2.Append(",\"protected\":").Append(Shield.IsProtected(val4) ? "true" : "false");
					stringBuilder2.Append(",\"protectedBy\":").Append(((Object)(object)val4 == (Object)null) ? (-1) : val4.protectedByGuardianId);
					stringBuilder2.Append(",\"forced\":").Append(Roles.IsChosen(val3.PlayerId) ? "true" : "false");
					stringBuilder2.Append(",\"angel\":").Append(Roles.IsAngel(val3.PlayerId) ? "true" : "false");
					stringBuilder2.Append(",\"unkillable\":").Append(((Object)(object)val4 != (Object)null && NeverKill.Is(val4)) ? "true" : "false");
					stringBuilder2.Append(",\"bot\":").Append(((Object)(object)val4 != (Object)null && val4.isDummy) ? "true" : "false");
					stringBuilder2.Append(",\"job\":").Append((int)Bots.JobOf(val3.PlayerId));
					stringBuilder2.Append(",\"outfit\":");
					Json.Str(stringBuilder2, Bots.OutfitOf(val3.PlayerId));
					stringBuilder2.Append(",\"target\":").Append((Bots.TargetId == val3.PlayerId) ? "true" : "false");
					stringBuilder2.Append(",\"skin\":");
					Json.Str(stringBuilder2, Bots.SkinNameOf(val3.PlayerId));
					stringBuilder2.Append('}');
				}
			}
		}
		stringBuilder2.Append(']');
		string text2 = stringBuilder2.ToString();
		if (!flag5)
		{
			_lastPlayers = text2;
		}
		stringBuilder.Append(",\"players\":").Append(text2).Append('}');
		return stringBuilder.ToString();
	}
}
