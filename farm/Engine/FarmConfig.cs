#nullable disable
using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class FarmConfig
{
	internal static ConfigFile Cfg;

	internal static ManualLogSource Logger;

	internal static bool Started;

	internal static ConfigEntry<bool> Enabled;

	internal static ConfigEntry<bool> ArmOnLaunch;

	internal static ConfigEntry<bool> AutoKill;

	internal static ConfigEntry<bool> AutoProtect;

	internal static ConfigEntry<bool> KillGuard;

	internal static ConfigEntry<KeyCode> KillKey;

	internal static ConfigEntry<KeyCode> KillKeyAlt;

	internal static ConfigEntry<KeyCode> AbilityKey;

	internal static ConfigEntry<KeyCode> AbilityKeyAlt;

	internal static ConfigEntry<KeyCode> BypassKey;

	internal static ConfigEntry<KeyCode> OpenWindowKey;

	internal static ConfigEntry<bool> ForceRoles;

	internal static ConfigEntry<string> ForcedImpostors;

	internal static ConfigEntry<string> ForcedAngels;

	internal static ConfigEntry<bool> KeepAlive;

	internal static ConfigEntry<bool> AutoStart;

	internal static ConfigEntry<int> AutoStartDelayMs;

	internal static ConfigEntry<int> CountdownSeconds;

	internal static ConfigEntry<int> DrainSpeed;

	internal static ConfigEntry<int> FastGapMs;

	internal static ConfigEntry<int> DrainStopLevel;

	internal static ConfigEntry<bool> LiftMinPlayers;

	internal static ConfigEntry<bool> SkipCutscene;

	internal static ConfigEntry<bool> GuardNeedsAngel;

	internal static ConfigEntry<int> RoleApplyDelayMs;

	internal static ConfigEntry<int> RoleEnforceMs;

	internal static ConfigEntry<int> RoleEnforceTries;

	internal static ConfigEntry<int> AutoKillSeconds;

	internal static ConfigEntry<int> AutoProtectSeconds;

	internal static ConfigEntry<int> ExpiryMarginMs;

	internal static ConfigEntry<int> MinShieldAgeMs;

	internal static ConfigEntry<int> KillGapMs;

	internal static ConfigEntry<int> BotAngelGapMs;

	internal static ConfigEntry<bool> BotsAreNotReal;

	internal static ConfigEntry<bool> LogSpawns;

	internal static ConfigEntry<bool> SpawnBotInfo;

	internal static ConfigEntry<bool> NeverLandWhileFarming;

	internal static ConfigEntry<bool> HostOnly;

	internal static ConfigEntry<bool> InertAsGuest;

	internal static ConfigEntry<int> PrivateAtMost;

	internal static ConfigEntry<float> KillRange;

	internal static ConfigEntry<bool> UltraKillRange;

	internal static ConfigEntry<int> AutoKickMode;

	internal static ConfigEntry<bool> KickOnAuglRegion;

	internal static ConfigEntry<string> AutoKickAllow;

	internal static ConfigEntry<bool> DisableVoteKick;

	internal static ConfigEntry<int> EndAtAlive;

	internal static ConfigEntry<bool> EndOnTurnEnd;

	internal static ConfigEntry<bool> RequireWindow;

	internal static ConfigEntry<int> WindowGraceMs;

	internal static ConfigEntry<bool> AutoNext;

	internal static ConfigEntry<int> AutoNextDelayMs;

	internal static ConfigEntry<bool> CommsBypass;

	internal static ConfigEntry<string> NeverKillName;

	internal static ConfigEntry<int> RoundSeconds;

	internal static ConfigEntry<bool> TidyLobbyHud;

	internal static ConfigEntry<bool> RunInBackground;

	internal static ConfigEntry<string> LookSettings;

	internal static ConfigEntry<int> BackgroundFrameRate;

	internal static ConfigEntry<bool> MenuFpsCap;

	internal static ConfigEntry<int> MenuFps;

	internal static ConfigEntry<int> MinGapMs;

	internal static ConfigEntry<int> SoloGapMs;

	internal static ConfigEntry<int> SoloBurst;

	internal static ConfigEntry<bool> SoloPack;

	internal static ConfigEntry<bool> NoLeavePenalty;

	internal static ConfigEntry<bool> ModdedHandshake;

	internal static ConfigEntry<bool> PlaystationMode;

	internal static ConfigEntry<int> ShownLevel;

	internal static ConfigEntry<int> AutoSpoofLevel;

	internal static ConfigEntry<bool> MuteJoinSound;

	internal static ConfigEntry<int> ServerDtls;

	internal static ConfigEntry<string> CustomServer;

	internal static ConfigEntry<float> AdaptiveKp;

	internal static ConfigEntry<float> AdaptiveKi;

	internal static ConfigEntry<float> AdaptiveKd;

	internal static ConfigEntry<bool> MuteRoleSound;

	internal static ConfigEntry<bool> MuteStartSound;

	internal static ConfigEntry<bool> MuteEndSound;

	internal static ConfigEntry<bool> MuteAllSound;

	internal static ConfigEntry<bool> SafeMode;

	internal static ConfigEntry<bool> SoloAdaptive;

	internal static ConfigEntry<int> SoloTargetRate;

	internal static ConfigEntry<int> AdaptiveFps;

	internal static ConfigEntry<bool> QuietGameLog;

	internal static ConfigEntry<bool> SoloQuietEffect;

	internal static ConfigEntry<bool> SoloHideEffect;

	internal static ConfigEntry<int> PushMs;

	internal static ConfigEntry<bool> LogDiagnostics;

	internal static ConfigEntry<int> Instance;

	internal static ConfigEntry<int> GlitchLevelFloor;

	internal static ConfigEntry<string> SkipPatches;

	internal static void Init(Harmony harmony)
	{
		Logger = BepInEx.Logging.Logger.CreateLogSource("EBAU Farm");
		Cfg = new ConfigFile(Path.Combine(Paths.ConfigPath, "ebau.farm.cfg"), true);
		Enabled = Cfg.Bind<bool>("General", "Enabled", true, "Master switch for the link.");
		ArmOnLaunch = Cfg.Bind<bool>("General", "ArmOnLaunch", false, "Whether the automation is armed as soon as the game starts.");
		AutoKill = Cfg.Bind<bool>("Impostor", "AutoKill", true, "As impostor, press kill by itself.");
		KillGuard = Cfg.Bind<bool>("Impostor", "KillGuard", true, "Refuse to send ANY kill for a player who is not shielded, including one you press by hand or with an autoclicker that is still running.");
		AutoProtect = Cfg.Bind<bool>("Guardian Angel", "AutoProtect", true, "As Guardian Angel, protect the target the moment the shield is gone and the cooldown allows.");
		KillKey = Cfg.Bind<KeyCode>("Keys", "KillKey", (KeyCode)113, "The game's primary kill key.");
		KillKeyAlt = Cfg.Bind<KeyCode>("Keys", "KillKeyAlt", (KeyCode)120, "The game's alternate kill key.");
		AbilityKey = Cfg.Bind<KeyCode>("Keys", "AbilityKey", (KeyCode)304, "The game's primary role-ability key.");
		AbilityKeyAlt = Cfg.Bind<KeyCode>("Keys", "AbilityKeyAlt", (KeyCode)308, "The game's alternate role-ability key.");
		BypassKey = Cfg.Bind<KeyCode>("Keys", "BypassKey", (KeyCode)0, "Hold this key and the kill guard lets the kill through, shield or no shield.");
		NeverKillName = Cfg.Bind<string>("Impostor", "NeverKillName", "", "The exact name of the crewmate being farmed.");
		CommsBypass = Cfg.Bind<bool>("Impostor", "CommsBypass", true, "Sabotage comms and the kill guard stands aside until it is fixed.");
		SkipPatches = Cfg.Bind<string>("Advanced", "SkipPatches", "", "Comma-separated Harmony patch class names to NOT apply, for narrowing down which one is misbehaving.");
		ForceRoles = Cfg.Bind<bool>("Round", "ForceRoles", false, "Choose who gets impostor instead of letting the game decide.");
		ForcedImpostors = Cfg.Bind<string>("Round", "ForcedImpostors", "", "The chosen impostors, as player ids: \"1,3\".");
		ForcedAngels = Cfg.Bind<string>("Round", "ForcedAngels", "", "The players made Guardian Angel every round, as player ids: \"2\".");
		KeepAlive = Cfg.Bind<bool>("Round", "KeepAlive", false, "Do not let the game end.");
		AutoStart = Cfg.Bind<bool>("Draining", "AutoStart", false, "Start the lobby again every time it falls idle, so matches can be run back to back.");
		AutoStartDelayMs = Cfg.Bind<int>("Draining", "AutoStartDelayMs", 2000, "How long the lobby must sit idle before it is started, in milliseconds.");
		CountdownSeconds = Cfg.Bind<int>("Draining", "CountdownSeconds", 0, "How long the lobby countdown runs once BEGIN is pressed, in seconds.");
		DrainSpeed = Cfg.Bind<int>("Draining", "DrainSpeed", 0, "Fast drain, 0 to 3.");
		DrainStopLevel = Cfg.Bind<int>("Draining", "DrainStopLevel", 100, "A routine's 'until drained' step also finishes when the glitch lobby's level reaches this, even with XP left in the pocket.");
		FastGapMs = Cfg.Bind<int>("Draining", "FastGapMs", 500, "Fast drain only: how long the lobby is left alone after a rejoin before the next round is started, in milliseconds.");
		LiftMinPlayers = Cfg.Bind<bool>("Draining", "LiftMinPlayers", true, "Let a lobby you host start with fewer than four players.");
		SkipCutscene = Cfg.Bind<bool>("Draining", "SkipCutscene", true, "Skip the Shhh card, the team reveal and the role screen at the start of a round.");
		AutoKillSeconds = Cfg.Bind<int>("Timers", "AutoKillSeconds", 0, "How long a turn of auto-kill lasts, in seconds.");
		AutoProtectSeconds = Cfg.Bind<int>("Timers", "AutoProtectSeconds", 0, "The same for auto-protect, on its own clock.");
		GuardNeedsAngel = Cfg.Bind<bool>("Impostor", "GuardNeedsAngel", true, "Let the kill guard stand aside until there is a Guardian Angel in the game.");
		RoleApplyDelayMs = Cfg.Bind<int>("Round", "RoleApplyDelayMs", 500, "How long after a round starts the chosen roles are applied again, in milliseconds.");
		RoleEnforceMs = Cfg.Bind<int>("Round", "RoleEnforceMs", 750, "How often the chosen roles are re-checked during a round, in milliseconds.");
		RoleEnforceTries = Cfg.Bind<int>("Round", "RoleEnforceTries", 10, "How many corrections to make before giving up for that round.");
		ExpiryMarginMs = Cfg.Bind<int>("Impostor", "ExpiryMarginMs", 500, "How much of a shield's life must remain before a kill is allowed at it, in milliseconds, ON TOP of the current ping.");
		UltraKillRange = Cfg.Bind<bool>("Impostor", "UltraKillRange", false, "Whether the Kill Distance row on the game's own settings screen is showing Ultra.");
		AutoKickMode = Cfg.Bind<int>("General", "AutoKickMode", 0, "What happens to anybody who joins and is not on the allow list: 0 off, 1 kick, 2 ban.");
		AutoKickAllow = Cfg.Bind<string>("General", "AutoKickAllow", "", "Comma-separated names that may stay in the lobby when AutoKickMode is on.");
		DisableVoteKick = Cfg.Bind<bool>("General", "DisableVoteKick", false, "Ignore vote kicks in a lobby you host.");
		KillRange = Cfg.Bind<float>("Impostor", "KillRange", 0f, "Override the kill reach, in world units. 0 leaves the lobby's own Kill Distance alone, which is what you want unless you have a reason - the game already offers Short, Medium and Long in the settings, and Long is roughly 2.5. Anything above that is this setting's doing. It applies ONLY in a lobby you host, for the same reason everything else here does: your machine is what validates the distance, so in somebody else's game it would be refused anyway, and in yours there is nobody to take it from.");
		EndAtAlive = Cfg.Bind<int>("Round", "EndAtAlive", 0, "End the round as soon as this many players are left alive, or 0 to leave it to the clock.");
		EndOnTurnEnd = Cfg.Bind<bool>("Round", "EndOnTurnEnd", false, "End the round as soon as the farming turn is over.");
		RequireWindow = Cfg.Bind<bool>("General", "RequireWindow", true, "Do nothing at all while the client window is closed.");
		WindowGraceMs = Cfg.Bind<int>("Advanced", "WindowGraceMs", 4000, "How long the window may be gone before the plugin stands down, in milliseconds.");
		AutoNext = Cfg.Bind<bool>("Draining", "AutoNext", true, "Click through the end-of-game screens by itself, so a finished round returns to the lobby without you.");
		AutoNextDelayMs = Cfg.Bind<int>("Draining", "AutoNextDelayMs", 2500, "How long to sit on the end-of-game screen before clicking through, in milliseconds.");
		Instance = Cfg.Bind<int>("General", "Instance", 0, "Which of the client window's numbered buttons drives this install: 1, 2, or 0 to let it take whichever slot is free.");
		HostOnly = Cfg.Bind<bool>("General", "HostOnly", true, "Refuse to do anything at all in a lobby you are not hosting.");
		InertAsGuest = Cfg.Bind<bool>("General", "InertAsGuest", false, "Stay completely out of any lobby you do not host: only the XP, beans and region readouts keep running.");
		NeverLandWhileFarming = Cfg.Bind<bool>("Impostor", "NeverLandWhileFarming", true, "While the farm is armed with auto-kill on, treat EVERY crewmate as unkillable, not just the ones on the never-kill list.");
		KickOnAuglRegion = Cfg.Bind<bool>("General", "KickOnAuglRegion", false, "Let the Gatekeeper kick and ban on the AUGL region too.");
		SpawnBotInfo = Cfg.Bind<bool>("Bots", "SpawnBotInfo", false, "Spawn a bot's NetworkedPlayerInfo onto the network so other clients are told it exists.");
		LogSpawns = Cfg.Bind<bool>("Bots", "LogSpawns", true, "Log the owner id and flags the game uses when it spawns a player body or a player info.");
		BotsAreNotReal = Cfg.Bind<bool>("Bots", "BotsAreNotReal", false, "Set PlayerControl.notRealPlayer on a bot.");
		BotAngelGapMs = Cfg.Bind<int>("Bots", "BotAngelGapMs", 20, "Shortest time between two shields from a bot angel, in milliseconds, shared across every angel bot rather than one clock each.");
		KillGapMs = Cfg.Bind<int>("Impostor", "KillGapMs", 120, "Shortest time between two kills leaving this client, in milliseconds.");
		MinShieldAgeMs = Cfg.Bind<int>("Impostor", "MinShieldAgeMs", 60, "How long a shield must have been up before a kill is allowed at it, in milliseconds, on top of HALF the current ping.");
		TidyLobbyHud = Cfg.Bind<bool>("General", "TidyLobbyHud", true, "Put the in-game buttons away when you land back in the lobby.");
		GlitchLevelFloor = Cfg.Bind<int>("Draining", "GlitchLevelFloor", 101, "Below this level, assume the lobby is glitched and is reporting somebody else's standing rather than the account's.");
		RoundSeconds = Cfg.Bind<int>("Draining", "RoundSeconds", 60, "How long to farm before letting the round end, in seconds.");
		RunInBackground = Cfg.Bind<bool>("Background", "RunInBackground", true, "Keep the game's update loop running while Among Us is not the focused window.");
		BackgroundFrameRate = Cfg.Bind<int>("Background", "BackgroundFrameRate", 0, "Force a frame rate cap, or 0 to leave the game's own alone.");
		MenuFpsCap = Cfg.Bind<bool>("Background", "MenuFpsCap", false, "Cap the frame rate while the game is at the main menu. The cap comes off the moment the menu is left.");
		MenuFps = Cfg.Bind<int>("Background", "MenuFps", 60, "The frame rate the main menu is capped to: 10 to 720, up to 9999 with full developer mode.");
		PrivateAtMost = Cfg.Bind<int>("General", "PrivateAtMost", 3, "How many players a lobby may hold before it is treated as public, whatever its own flag says.");
		LookSettings = Cfg.Bind<string>("Look", "LookSettings", "", "The LOOK tab, as one line: element,on,speed,spread,saturation,value,hue for each of code, room and role, semicolon separated.");
		SoloGapMs = Cfg.Bind<int>("Solo", "SoloGapMs", 25, "Milliseconds between swings in the solo self-crack loop.");
		SoloBurst = Cfg.Bind<int>("Solo", "SoloBurst", 1, "How many swings go out per pass instead of one.");
		QuietGameLog = Cfg.Bind<bool>("Advanced", "QuietGameLog", true, "Drop the game's ordinary log lines while farming or draining.");
		SafeMode = Cfg.Bind<bool>("Solo", "SafeMode", true, "Hold the swing gap and swings per pass to the limits that have run full rounds.");
		MuteJoinSound = Cfg.Bind<bool>("Solo", "MuteJoinSound", false, "Silence the sound the lobby plays when a player joins.");
		NoLeavePenalty = Cfg.Bind<bool>("Solo", "NoLeavePenalty", true, "Never be locked out of joining for leaving lobbies early.");
		SoloAdaptive = Cfg.Bind<bool>("Solo", "SoloAdaptive", false, "Aim for a number of cracks a second and size each pass to reach it.");
		SoloTargetRate = Cfg.Bind<int>("Solo", "SoloTargetRate", 1400, "Cracks a second the adaptive rate aims for.");
		AdaptiveFps = Cfg.Bind<int>("Solo", "AdaptiveFps", 180, "Frame rate the game is held at while the adaptive rate runs.");
		SoloPack = Cfg.Bind<bool>("Solo", "SoloPack", false, "Send a whole pass of swings as ONE packet instead of one packet each.");
		ShownLevel = Cfg.Bind<int>("Network", "ShownLevel", 0, "The level announced to other players in a lobby you do not host, 1 to 100. 0 = your real level. The account's level is not changed.");
		AutoSpoofLevel = Cfg.Bind<int>("Network", "AutoSpoofLevel", 0, "Automatic spoof: the level announced under a routine while connecting and until the lobby's first round, 1 to 100. 0 = off.");
		ModdedHandshake = Cfg.Bind<bool>("Network", "ModdedHandshake", false, "Send the client version with the game's own modded marker (+25). Lobbies are then modded lobbies: plain clients cannot join them.");
		PlaystationMode = Cfg.Bind<bool>("Network", "PlaystationMode", false, "Say the client is a PlayStation. A spoof only: it changes what the lobby is told you play on, not how the game is controlled. The lobby is told from the next connection.");
		ServerDtls = Cfg.Bind<int>("Network", "ServerDtls", 0, "DTLS for the connection to a game server: 0 = as the game decides, 1 = always on, 2 = always off. The port is not changed; a server that listens for DTLS on another port needs that port given.");
		CustomServer = Cfg.Bind<string>("Network", "CustomServer", "", "A game server every connection is made to, as address:port. Empty = off. A routine's own server for a lobby is used in its place.");
		ConfigEntry<int> val = Cfg.Bind<int>("Solo", "SoloPassLimit", 0, "No longer used. The pass size is not lowered by a kick any more; a server that refuses the farm is dropped instead.");
		if (val.Value != 0)
		{
			Logger.LogWarning((object)($"Pass limit retired: it stood at {val.Value} a pass on this machine, learned from kicks that were the server's doing rather than the pass size. " + "Passes go back to the size that is set."));
			val.Value = 0;
		}
		AdaptiveKp = Cfg.Bind<float>("Solo", "AdaptiveKp", 0.3f, "Adaptive rate, P: how much of the present shortfall in landed cracks is added to the rate sent.");
		AdaptiveKi = Cfg.Bind<float>("Solo", "AdaptiveKi", 0.8f, "Adaptive rate, I: how fast a shortfall that stays is made up, per second.");
		AdaptiveKd = Cfg.Bind<float>("Solo", "AdaptiveKd", 0f, "Adaptive rate, D: reaction to how fast the shortfall is changing. 0 = off; the measurement is noisy.");
		MuteRoleSound = Cfg.Bind<bool>("Sound", "MuteRoleSound", false, "Silence the role reveal: the game's sting and role sound, and a custom one.");
		MuteStartSound = Cfg.Bind<bool>("Sound", "MuteStartSound", false, "Silence the lobby's start countdown.");
		MuteEndSound = Cfg.Bind<bool>("Sound", "MuteEndSound", false, "Silence the end screen.");
		MuteAllSound = Cfg.Bind<bool>("Sound", "MuteAllSound", false, "Silence the whole game.");
		Sounds.ApplyAll();
		SoloQuietEffect = Cfg.Bind<bool>("Solo", "SoloQuietEffect", false, "Silence the shield-break sound.");
		SoloHideEffect = Cfg.Bind<bool>("Solo", "SoloHideEffect", false, "Skip the shield-break animation entirely.");
		MinGapMs = Cfg.Bind<int>("Advanced", "MinGapMs", 120, "How long to wait for a protect to come back as a shield before assuming it was lost and sending another, in milliseconds.");
		PushMs = Cfg.Bind<int>("Advanced", "PushMs", 100, "How often the client window is sent the state, in milliseconds.");
		LogDiagnostics = Cfg.Bind<bool>("Advanced", "LogDiagnostics", false, "Log every shield and every crack.");
		Farm.AutoKill = AutoKill.Value;
		Farm.AutoProtect = AutoProtect.Value;
		Farm.KillGuard = KillGuard.Value;
		Drain.AutoStart = AutoStart.Value;
		Anim.Skip = SkipCutscene.Value;
		Round.KeepAlive = KeepAlive.Value;
		Roles.Force = ForceRoles.Value;
		Roles.Load(ForcedImpostors.Value);
		Roles.LoadAngels(ForcedAngels.Value);
		Farm.Armed = ArmOnLaunch.Value;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val2;
		if (!Enabled.Value)
		{
			ManualLogSource logger = Logger;
			val2 = new BepInExInfoLogInterpolatedStringHandler(59, 0, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("EBAU Auto Farm is switched off in its settings - doing nothing.");
			}
			logger.LogInfo(val2);
			return;
		}
		Harmony val3 = harmony;
		Patch(val3, typeof(TickPatch));
		Patch(val3, typeof(MenuTickPatch));
		Patch(val3, typeof(KillGuardPatch));
		Patch(val3, typeof(MurderPatch));
		Patch(val3, typeof(ProtectPatch));
		Patch(val3, typeof(RemoveProtectionPatch));
		Patch(val3, typeof(DisconnectPatch));
		Patch(val3, typeof(DisconnectInternalPatch));
		Patch(val3, typeof(RpcWatchPatch));
		Patch(val3, typeof(LookPaintPatch));
		Patch(val3, typeof(SoloHideEffectPatch));
		Patch(val3, typeof(SoloQuietEffectPatch));
		Patch(val3, typeof(SoloPackStartPatch));
		Patch(val3, typeof(SoloPackFinishPatch));
		Patch(val3, typeof(LeavePenaltyPatch));
		Patch(val3, typeof(FixedServerPatch));
		Patch(val3, typeof(ModdedVersionPatch));
		Patch(val3, typeof(ModdedFlagPatch));
		Patch(val3, typeof(PlaystationTypePatch));
		Patch(val3, typeof(PlaystationHelloPatch));
		Patch(val3, typeof(PlaystationSerializePatch));
		Patch(val3, typeof(ShownLevelPatch));
		Patch(val3, typeof(ShownLevelHelloPatch));
		Patch(val3, typeof(ShownLevelJoinPatch));
		Patch(val3, typeof(FastMessagePatch));
		PatchEndScreen(val3);
		Patch(val3, typeof(AutoNextPatch));
		Patch(val3, typeof(KillRangePatch));
		Patch(val3, typeof(AngelReachPatch));
		Patch(val3, typeof(UltraIncreasePatch));
		Patch(val3, typeof(UltraDecreasePatch));
		Patch(val3, typeof(UltraLabel));
		Patch(val3, typeof(UltraMenuPatch));
		Patch(val3, typeof(AutoStartPatch));
		Patch(val3, typeof(MinPlayersPatch));
		Patch(val3, typeof(CountdownPatch));
		Patch(val3, typeof(SkipTeamPatch));
		Patch(val3, typeof(SkipRolePatch));
		Patch(val3, typeof(SkipShhhPatch));
		Patch(val3, typeof(ImpostorCountPatch));
		Patch(val3, typeof(ForceRolesPatch));
		Patch(val3, typeof(KeepRoundAlivePatch));
		Patch(val3, typeof(KeepRoundAliveSabotagePatch));
		Patch(val3, typeof(HudStartGuardPatch));
		Patch(val3, typeof(HudUpdateGuardPatch));
		Patch(val3, typeof(TabCloseGuardPatch));
		Patch(val3, typeof(TabOpenGuardPatch));
		Patch(val3, typeof(OpenTabGroupGuardPatch));

		Look.Load();
		Started = true;
		Logger.LogInfo((object)("EBAU Auto Farm ready. " + (Farm.Armed ? "ARMED" : "disarmed") + "."));
	}

	private static void PatchEndScreen(Harmony harmony)
	{
		try
		{
			Type type = null;
			Type[] nestedTypes = typeof(AmongUsClient).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
			foreach (Type type2 in nestedTypes)
			{
				if (type2.Name.StartsWith("_CoEndGame_d__", StringComparison.Ordinal))
				{
					type = type2;
				}
			}
			MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "MoveNext", (Type[])null, (Type[])null));
			if (methodInfo == null)
			{
				Logger.LogWarning((object)"Fast drain: the end-screen coroutine was not found - step 2 will not skip the end screen.");
			}
			else
			{
				harmony.Patch((MethodBase)methodInfo, new HarmonyMethod(typeof(Fast), "EndScreen", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(43, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fast drain: could not hook the end screen: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}

	private static void Patch(Harmony harmony, Type type)
	{
		bool flag = default(bool);
		try
		{
			string text = SkipPatches?.Value;
			if (!string.IsNullOrWhiteSpace(text) && ("," + text.Replace(" ", "") + ",").IndexOf("," + type.Name + ",", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				ManualLogSource logger = Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(33, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SKIPPED ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(type.Name);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - listed in SkipPatches.");
				}
				logger.LogWarning(val);
				return;
			}
		}
		catch
		{
		}
		try
		{
			harmony.PatchAll(type);
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = Logger;
			BepInExErrorLogInterpolatedStringHandler val2 = new BepInExErrorLogInterpolatedStringHandler(73, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not apply ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(type.Name);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" — that feature is off, the rest of the plugin is fine.");
			}
			logger2.LogError(val2);
		}
	}

}
