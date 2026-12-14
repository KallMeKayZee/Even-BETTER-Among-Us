#nullable disable
using System;
using System.Runtime.CompilerServices;
using AmongUs.GameOptions;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Solo
{
	internal static class Pack
	{
		private const int PerPacket = 80;

		private static MessageWriter _writer;

		private static int _inWriter;

		private static int _started;

		private static int _finished;

		private static int _swingStart = -1;

		private static Il2CppStructArray<byte> _copy;

		private static bool _saidCopies;

		private static int _saidSize = -1;

		private static bool _on;

		private static bool _broken;

		private static bool _said;

		internal static string Note = "";

		internal static bool Unavailable => _broken;

		internal static void Begin(bool on)
		{
			_on = on && !_broken;
			_started = (_finished = 0);
			_swingStart = -1;
		}

		internal static bool Take(InnerNetClient client, uint netId, byte callId, int targetClientId, ref MessageWriter result)
		{
			if (!_on || callId != 12 || targetClientId >= 0)
			{
				return false;
			}
			if (_started > _finished)
			{
				_writer = null;
				_on = false;
				Broken("the game's send was only half intercepted, so swings went out one a packet");
				return false;
			}
			if (_writer != null && _inWriter >= 80)
			{
				Flush(client);
			}
			if (_writer == null)
			{
				_writer = MessageWriter.Get((SendOption)1);
				_writer.StartMessage((byte)5);
				_writer.Write(client.GameId);
				_inWriter = 0;
			}
			if (_swingStart < 0)
			{
				_swingStart = _writer.Position;
			}
			_writer.StartMessage((byte)2);
			_writer.WritePacked(netId);
			_writer.Write(callId);
			_inWriter++;
			_started++;
			result = _writer;
			return true;
		}

		internal static bool Close(MessageWriter writer)
		{
			if (!_on || _writer == null || writer == null || ((Il2CppObjectBase)writer).Pointer != ((Il2CppObjectBase)_writer).Pointer)
			{
				return false;
			}
			writer.EndMessage();
			_finished++;
			return true;
		}

		internal static int Repeat(InnerNetClient client, int times)
		{
			if (!_on || _writer == null || times <= 0)
			{
				return 0;
			}
			if (_swingStart < 0 || _started == 0 || _started != _finished)
			{
				return 0;
			}
			int num = _writer.Position - _swingStart;
			if (num <= 0 || num > 256)
			{
				return 0;
			}
			if (_copy == null || ((Il2CppArrayBase<byte>)(object)_copy).Length != num)
			{
				_copy = new Il2CppStructArray<byte>((long)num);
			}
			Il2CppStructArray<byte> buffer = _writer.Buffer;
			for (int i = 0; i < num; i++)
			{
				((Il2CppArrayBase<byte>)(object)_copy)[i] = ((Il2CppArrayBase<byte>)(object)buffer)[_swingStart + i];
			}
			int started = _started;
			for (int j = 0; j < times; j++)
			{
				if (_inWriter + started > 80)
				{
					Flush(client);
					_writer = MessageWriter.Get((SendOption)1);
					_writer.StartMessage((byte)5);
					_writer.Write(client.GameId);
					_inWriter = 0;
				}
				_writer.Write(_copy, 0, num);
				_inWriter += started;
			}
			if (!_saidCopies)
			{
				_saidCopies = true;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(68, 3, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO pack: one swing played, ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(times);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" copied - ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" bytes each, ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(started);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" RPC(s) a swing.");
				}
				logger.LogInfo(val);
			}
			return times;
		}

		internal static void End(InnerNetClient client, int landed)
		{
			bool num = _on;
			_on = false;
			if (!num || _broken)
			{
				return;
			}
			if (_started == 0)
			{
				if (landed > 0)
				{
					Broken("the game's murder send was not intercepted, so every swing went out as its own packet");
				}
				return;
			}
			if (_finished < _started)
			{
				_writer = null;
				Broken("the game's send was only half intercepted, so swings went out one a packet");
				return;
			}
			Flush(client);
			if (!_said)
			{
				_said = true;
				Note = "packing";
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(61, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO pack: working - ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_started);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" murder(s) left in one packet this pass.");
				}
				logger.LogInfo(val);
			}
		}

		private static void Flush(InnerNetClient client)
		{
			if (_writer == null)
			{
				return;
			}
			MessageWriter writer = _writer;
			_writer = null;
			try
			{
				writer.EndMessage();
				if (_inWriter != _saidSize)
				{
					_saidSize = _inWriter;
					int ping = client.Ping;
					ManualLogSource logger = FarmConfig.Logger;
					bool flag = default(bool);
					BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(56, 3, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Solo pack: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_inWriter);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" swing(s) in one packet of ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(writer.Length);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" bytes (ping ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(ping);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" ms).");
					}
					logger.LogInfo(val);
				}
				client.SendOrDisconnect(writer);
			}
			finally
			{
				writer.Recycle();
			}
		}

		private static void Broken(string why)
		{
			_broken = true;
			Note = "not packing: " + why;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(52, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO pack: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(why);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Packing is off until the game restarts.");
			}
			logger.LogWarning(val);
		}
	}

	internal static string Status = "idle";

	internal const int SafeMinGapMs = 25;

	internal const int MaxGapMs = 200;

	internal const int SafeMaxBurst = 40;

	internal const int OpenMinGapMs = 0;

	internal const int OpenMaxBurst = 1000000;

	internal static int LastBurst;

	internal static float LastPassAt = -100f;

	private static float _firstPassAt = -1f;

	private static int _passes;

	private static bool _whoSaid;

	internal static string LastCode = "";

	internal static string KickServer = "";

	internal static int KickServers;

	private const int RefusedUnder = 2000;

	private const int RefusalsBeforeDropping = 3;

	private static string _streakServer = "";

	private static int _streak;

	internal static volatile bool Farming;

	internal static int Cracks;

	private static float _nextAt;

	private static int _refusals;

	private static int _codeId;

	internal static bool Safe
	{
		get
		{
			if (FarmConfig.SafeMode != null)
			{
				return FarmConfig.SafeMode.Value;
			}
			return true;
		}
	}

	internal static int MinGapMs
	{
		get
		{
			if (!Safe)
			{
				return 0;
			}
			return 25;
		}
	}

	internal static int MaxBurst
	{
		get
		{
			if (!Safe)
			{
				return 1000000;
			}
			return 40;
		}
	}

	internal static void TakeAngel()
	{
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null)
			{
				Say("no local player");
				return;
			}
			NetworkedPlayerInfo data = localPlayer.Data;
			string value = (((Object)(object)((data != null) ? data.Role : null) == (Object)null) ? "none" : ((object)data.Role.Role/*cast due to .constrained prefix*/).ToString());
			bool value2 = (Object)(object)data != (Object)null && data.IsDead;
			RoleManager instance = DestroyableSingleton<RoleManager>.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				Say("no RoleManager");
				return;
			}
			instance.SetRole(localPlayer, (RoleTypes)4);
			NetworkedPlayerInfo data2 = localPlayer.Data;
			string value3 = (((Object)(object)((data2 != null) ? data2.Role : null) == (Object)null) ? "none" : ((object)localPlayer.Data.Role.Role/*cast due to .constrained prefix*/).ToString());
			string value4 = (((Object)(object)localPlayer.Data == (Object)null) ? "?" : ((object)localPlayer.Data.RoleType/*cast due to .constrained prefix*/).ToString());
			Say($"role was {value} (dead={value2}) -> asked for GuardianAngel -> Data.Role.Role reads {value3}, Data.RoleType reads {value4}");
		}
		catch (Exception ex)
		{
			Say("role change threw: " + ex.Message);
		}
	}

	internal static void SelfShield()
	{
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null)
			{
				Say("no local player");
				return;
			}
			if ((Object)(object)ShipStatus.Instance == (Object)null)
			{
				Say("not in a round - refusing, a protect in the lobby is an instant kick");
				return;
			}
			NetworkedPlayerInfo data = localPlayer.Data;
			string value = (((Object)(object)((data != null) ? data.Role : null) == (Object)null) ? "none" : ((object)localPlayer.Data.Role.Role/*cast due to .constrained prefix*/).ToString());
			bool protectedByGuardianThisRound = localPlayer.protectedByGuardianThisRound;
			NetworkedPlayerInfo data2 = localPlayer.Data;
			int num = ((((data2 != null) ? data2.DefaultOutfit : null) != null) ? localPlayer.Data.DefaultOutfit.ColorId : 0);
			localPlayer.ProtectPlayer(localPlayer, num);
			bool protectedByGuardianThisRound2 = localPlayer.protectedByGuardianThisRound;
			int protectedByGuardianId = localPlayer.protectedByGuardianId;
			float value2 = Shield.Duration();
			Say($"role={value}, ProtectPlayer -> flag {protectedByGuardianThisRound} -> {protectedByGuardianThisRound2}, protectedByGuardianId={protectedByGuardianId}, duration={value2}s. " + ((protectedByGuardianThisRound2 && !protectedByGuardianThisRound) ? "FLAG IS UP - this is the thing the last attempt never got. The shield is real, not drawn." : "flag still false. ProtectPlayer is refusing too, so the gate is not only the role."));
		}
		catch (Exception ex)
		{
			Say("self-shield threw: " + ex.Message);
		}
	}

	internal static void Revive()
	{
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null)
			{
				Say("no local player");
				return;
			}
			NetworkedPlayerInfo data = localPlayer.Data;
			if ((Object)(object)data == (Object)null)
			{
				Say("no player info");
				return;
			}
			string value = (((Object)(object)data.Role == (Object)null) ? "none" : ((object)data.Role.Role/*cast due to .constrained prefix*/).ToString());
			bool isDead = data.IsDead;
			data.IsDead = false;
			bool isDead2 = localPlayer.Data.IsDead;
			Say($"role={value}, IsDead {isDead} -> {isDead2}. " + ((isDead && !isDead2) ? "alive again locally - ProtectPlayer now has a living target. The host still thinks you are dead." : (isDead2 ? "the flag would not go down; something is writing it back." : "was already alive, nothing to do.")));
		}
		catch (Exception ex)
		{
			Say("revive threw: " + ex.Message);
		}
	}

	internal static void ForceShield()
	{
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null)
			{
				Say("no local player");
				return;
			}
			if ((Object)(object)ShipStatus.Instance == (Object)null)
			{
				Say("not in a round - refusing");
				return;
			}
			NetworkedPlayerInfo data = localPlayer.Data;
			string value = (((Object)(object)((data != null) ? data.Role : null) == (Object)null) ? "none" : ((object)localPlayer.Data.Role.Role/*cast due to .constrained prefix*/).ToString());
			bool protectedByGuardianThisRound = localPlayer.protectedByGuardianThisRound;
			int protectedByGuardianId = localPlayer.protectedByGuardianId;
			localPlayer.protectedByGuardianThisRound = true;
			localPlayer.protectedByGuardianId = localPlayer.PlayerId;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(56, 6);
			defaultInterpolatedStringHandler.AppendLiteral("role=");
			defaultInterpolatedStringHandler.AppendFormatted(value);
			defaultInterpolatedStringHandler.AppendLiteral(", dead=");
			NetworkedPlayerInfo data2 = localPlayer.Data;
			defaultInterpolatedStringHandler.AppendFormatted((data2 != null) ? new bool?(data2.IsDead) : ((bool?)null));
			defaultInterpolatedStringHandler.AppendLiteral(", flag ");
			defaultInterpolatedStringHandler.AppendFormatted(protectedByGuardianThisRound);
			defaultInterpolatedStringHandler.AppendLiteral(" -> ");
			defaultInterpolatedStringHandler.AppendFormatted(localPlayer.protectedByGuardianThisRound);
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendLiteral("guardianId ");
			defaultInterpolatedStringHandler.AppendFormatted(protectedByGuardianId);
			defaultInterpolatedStringHandler.AppendLiteral(" -> ");
			defaultInterpolatedStringHandler.AppendFormatted(localPlayer.protectedByGuardianId);
			defaultInterpolatedStringHandler.AppendLiteral(". Both written. ");
			Say(defaultInterpolatedStringHandler.ToStringAndClear() + "Now press 4 - ONE murder - and read whether the host says crack or Succeeded.");
		}
		catch (Exception ex)
		{
			Say("force-shield threw: " + ex.Message);
		}
	}

	internal static void OneMurder()
	{
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null)
			{
				Say("no local player");
				return;
			}
			if ((Object)(object)ShipStatus.Instance == (Object)null)
			{
				Say("not in a round - refusing");
				return;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				Say("not the host - the murder decision would not be yours");
				return;
			}
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(68, 4);
			defaultInterpolatedStringHandler.AppendLiteral("about to call CheckMurder on myself. flag=");
			defaultInterpolatedStringHandler.AppendFormatted(localPlayer.protectedByGuardianThisRound);
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendLiteral("guardianId=");
			defaultInterpolatedStringHandler.AppendFormatted(localPlayer.protectedByGuardianId);
			defaultInterpolatedStringHandler.AppendLiteral(", dead=");
			NetworkedPlayerInfo data = localPlayer.Data;
			defaultInterpolatedStringHandler.AppendFormatted((data != null) ? new bool?(data.IsDead) : ((bool?)null));
			defaultInterpolatedStringHandler.AppendLiteral(", age=");
			defaultInterpolatedStringHandler.AppendFormatted(Shield.AgeOf(localPlayer.PlayerId));
			Say(defaultInterpolatedStringHandler.ToStringAndClear());
			localPlayer.CheckMurder(localPlayer);
			defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(36, 2);
			defaultInterpolatedStringHandler.AppendLiteral("CheckMurder returned. dead=");
			NetworkedPlayerInfo data2 = localPlayer.Data;
			defaultInterpolatedStringHandler.AppendFormatted((data2 != null) ? new bool?(data2.IsDead) : ((bool?)null));
			defaultInterpolatedStringHandler.AppendLiteral(", flag=");
			defaultInterpolatedStringHandler.AppendFormatted(localPlayer.protectedByGuardianThisRound);
			defaultInterpolatedStringHandler.AppendLiteral(". ");
			Say(defaultInterpolatedStringHandler.ToStringAndClear() + (((Object)(object)localPlayer.Data != (Object)null && localPlayer.Data.IsDead) ? "YOU DIED - the host resolved it as a real kill, same as last time." : "still alive - the shield absorbed it. Check the MURDER lines above for what the host decided."));
		}
		catch (Exception ex)
		{
			Say("one-murder threw: " + ex.Message);
		}
	}

	internal static void NewRound()
	{
		_firstPassAt = -1f;
		_passes = 0;
	}

	private static void SayWho(PlayerControl me)
	{
		if (_whoSaid)
		{
			return;
		}
		_whoSaid = true;
		try
		{
			object obj;
			if (me == null)
			{
				obj = null;
			}
			else
			{
				NetworkedPlayerInfo data = me.Data;
				obj = ((data != null) ? data.PlayerName : null);
			}
			if (obj == null)
			{
				obj = "?";
			}
			string text = (string)obj;
			string text2 = ((Xp.Level > 0) ? Xp.Level.ToString() : (((Object)(object)((me != null) ? me.Data : null) != (Object)null) ? (me.Data.PlayerLevel + 1).ToString() : "?"));
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(94, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO: farming as '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("', level ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text2);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Said once a session, so a log can be told from another account's.");
			}
			logger.LogInfo(val);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogInfo((object)("SOLO: could not read who is farming: " + ex.Message));
		}
	}

	internal static void Counted(int roundCracks)
	{
		if (_streak != 0 && roundCracks >= 2000 && !(Server(LastCode) != _streakServer))
		{
			_streak = 0;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(82, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(_streakServer);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" is running the farm again (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(roundCracks);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" cracks this round); its refusals are forgotten.");
			}
			logger.LogInfo(val);
		}
	}

	internal static void Kicked(string reason, int cracks)
	{
		try
		{
			if (cracks <= 0 || (reason ?? "").IndexOf("Hacking", StringComparison.OrdinalIgnoreCase) < 0 || Wedged.AboutAuth(reason) || Time.realtimeSinceStartup - LastPassAt > 2f)
			{
				return;
			}
			string text = Server(LastCode);
			float num = ((_firstPassAt < 0f) ? (-1f) : (Time.realtimeSinceStartup - _firstPassAt));
			string text2 = $"{cracks} cracks, {_passes} passes" + ((num < 0f) ? "" : $", {num:0.00}s swinging") + $", {LastBurst} a pass" + ((Capacity.Now > 0) ? $", {Capacity.Now} player lobby" : "") + ((num > 0.01f) ? $", {(float)cracks / num:0} a second landed" : "");
			bool flag = default(bool);
			if (cracks >= 2000)
			{
				_streak = 0;
				ManualLogSource logger = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(131, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO: kicked on ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" after ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text2);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". That is far enough in that the server does allow the farm, so the cause is elsewhere. Pass size untouched.");
				}
				logger.LogWarning(val);
			}
			else
			{
				if (text.Length == 0)
				{
					return;
				}
				_streak = ((!(text == _streakServer)) ? 1 : (_streak + 1));
				_streakServer = text;
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(124, 4, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO: kicked on server ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" after ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text2);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" (lobby ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(LastCode);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("). ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_streak);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" in a row there. Pass size untouched: a smaller pass has been measured not to help.");
				}
				logger2.LogWarning(val);
				if (_streak >= 3)
				{
					KickServer = text;
					KickServers++;
					ManualLogSource logger3 = FarmConfig.Logger;
					val = new BepInExWarningLogInterpolatedStringHandler(129, 2, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("SOLO: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" has refused the farm ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_streak);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" times running without a single round getting going. Stopping making lobbies on it.");
					}
					logger3.LogWarning(val);
				}
			}
		}
		catch
		{
		}
	}

	internal static string Server(string code)
	{
		string text = (code ?? "").Trim().ToUpperInvariant();
		if (text.Length < 4)
		{
			return "";
		}
		return text.Substring(text.Length - 4);
	}

	internal static void Loop()
	{
		if (!Farming)
		{
			if (Farm.Armed)
			{
				Hold("off: Crack Loop is not switched on");
			}
			return;
		}
		try
		{
			if (Lock.Locked)
			{
				Hold("held: public or not your lobby");
				return;
			}
			if (!Farm.Armed)
			{
				Hold("held: not armed");
				return;
			}
			if ((Object)(object)ShipStatus.Instance == (Object)null)
			{
				Hold("held: no round yet");
				return;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				Hold("held: not the host");
				return;
			}
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.Data == (Object)null)
			{
				Hold("held: no local player yet");
				return;
			}
			if (localPlayer.Data.IsDead)
			{
				Hold("held: dead, waiting for the next round");
				return;
			}
			RoleBehaviour role = localPlayer.Data.Role;
			RoleTypes? val = ((role != null) ? new RoleTypes?(role.Role) : ((RoleTypes?)null));
			if (val != (RoleTypes?)1 && val != (RoleTypes?)5 && val != (RoleTypes?)9 && val != (RoleTypes?)18)
			{
				Hold($"held: role is {val}, only an impostor may swing");
				return;
			}
			int num = Mathf.Clamp(FarmConfig.SoloBurst.Value, 1, MaxBurst);
			if (num > 1 && FarmConfig.SoloPack.Value && Pack.Unavailable)
			{
				num = 1;
			}
			int num2 = num;
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup < _nextAt)
			{
				return;
			}
			bool flag = FarmConfig.SoloPack.Value;
			int num3 = num2;
			float num4;
			if (Adaptive.On)
			{
				num4 = Adaptive.Gap;
				_nextAt = realtimeSinceStartup + num4;
				num3 = ((num2 > 1) ? num2 : MaxBurst);
				num = (Pack.Unavailable ? 1 : Adaptive.Take(realtimeSinceStartup, num3));
				flag = true;
			}
			else
			{
				float num5 = (float)Mathf.Clamp(FarmConfig.SoloGapMs.Value, MinGapMs, 200) / 1000f;
				if (Safe && num > 1)
				{
					num5 = Mathf.Max(num5, (float)num / 1450f);
				}
				num4 = num5;
				_nextAt = realtimeSinceStartup + num5;
			}
			if (Status.StartsWith("held", StringComparison.Ordinal))
			{
				int value = Mathf.RoundToInt(num4 * 1000f);
				int value2 = Mathf.RoundToInt((float)num3 / Mathf.Max(num4, 0.001f));
				Say(Adaptive.On ? $"swinging every {value}ms, adaptive mode picks each pass (up to {num3} a pass, {value2} a second)." : ((num > 1) ? $"swinging {num} at a time, every {value}ms ({value2} a second)." : $"swinging at {value}ms."));
			}
			LastBurst = num;
			LastPassAt = realtimeSinceStartup;
			_passes++;
			if (_firstPassAt < 0f)
			{
				_firstPassAt = realtimeSinceStartup;
				SayWho(localPlayer);
				Capacity.Note();
			}
			if (((InnerNetClient)instance).GameId != 0 && _codeId != ((InnerNetClient)instance).GameId)
			{
				_codeId = ((InnerNetClient)instance).GameId;
				LastCode = GameCode.IntToGameName(((InnerNetClient)instance).GameId) ?? "";
			}
			int roundCracks = Counters.RoundCracks;
			Pack.Begin(num > 1 && flag);
			try
			{
				for (int i = 0; i < num; i++)
				{
					localPlayer.protectedByGuardianThisRound = true;
					localPlayer.protectedByGuardianId = localPlayer.PlayerId;
					localPlayer.CheckMurder(localPlayer);
					if (i == 0 && num > 1 && Counters.RoundCracks - roundCracks == 1 && (Object)(object)localPlayer.Data != (Object)null && !localPlayer.Data.IsDead)
					{
						int num6 = Pack.Repeat((InnerNetClient)(object)instance, num - 1);
						if (num6 > 0)
						{
							for (int j = 0; j < num6; j++)
							{
								Counters.Crack();
							}
							break;
						}
					}
					if ((Object)(object)localPlayer.Data == (Object)null || localPlayer.Data.IsDead)
					{
						break;
					}
				}
			}
			finally
			{
				Pack.End((InnerNetClient)(object)instance, Counters.RoundCracks - roundCracks);
			}
			int num7 = Counters.RoundCracks - roundCracks;
			if (Adaptive.On)
			{
				Adaptive.Landed(num7, realtimeSinceStartup);
			}
			if (num7 > 0)
			{
				Cracks += num7;
				_refusals = 0;
				Counted(Counters.RoundCracks);
			}
			else if (++_refusals >= 40)
			{
				Stop("40 passes in a row landed nothing - stopping rather than spinning");
			}
		}
		catch (Exception ex)
		{
			Stop("threw: " + ex.Message);
		}
	}

	internal static void Set(bool on)
	{
		if (on)
		{
			Cracks = 0;
			_refusals = 0;
			_nextAt = 0f;
			Adaptive.Reset();
			Farming = true;
			if ((Object)(object)ShipStatus.Instance == (Object)null)
			{
				Capacity.AtLeast(15);
			}
			else
			{
				Capacity.Note();
			}
			Say($"solo loop ON at {FarmConfig.SoloGapMs.Value}ms between passes, {Mathf.Max(1, FarmConfig.SoloBurst.Value)} swing(s) a pass.");
		}
		else
		{
			Farming = false;
			Say($"solo loop off. {Cracks} crack(s) landed.");
		}
	}

	private static void Stop(string why)
	{
		Farming = false;
		Say($"solo loop stopped: {why}. {Cracks} crack(s) landed.");
	}

	private static void Hold(string why)
	{
		if (!(Status == why))
		{
			Status = why;
			FarmConfig.Logger.LogInfo((object)("SOLO: " + why));
		}
	}

	internal static void Look()
	{
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null)
			{
				Say("no local player");
				return;
			}
			NetworkedPlayerInfo data = localPlayer.Data;
			string value = (((Object)(object)((data != null) ? data.Role : null) == (Object)null) ? "none" : ((object)localPlayer.Data.Role.Role/*cast due to .constrained prefix*/).ToString());
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(55, 7);
			defaultInterpolatedStringHandler.AppendLiteral("role=");
			defaultInterpolatedStringHandler.AppendFormatted(value);
			defaultInterpolatedStringHandler.AppendLiteral(", dead=");
			NetworkedPlayerInfo data2 = localPlayer.Data;
			defaultInterpolatedStringHandler.AppendFormatted((data2 != null) ? new bool?(data2.IsDead) : ((bool?)null));
			defaultInterpolatedStringHandler.AppendLiteral(", flag=");
			defaultInterpolatedStringHandler.AppendFormatted(localPlayer.protectedByGuardianThisRound);
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendLiteral("guardianId=");
			defaultInterpolatedStringHandler.AppendFormatted(localPlayer.protectedByGuardianId);
			defaultInterpolatedStringHandler.AppendLiteral(", inRound=");
			defaultInterpolatedStringHandler.AppendFormatted((Object)(object)ShipStatus.Instance != (Object)null);
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendLiteral("host=");
			AmongUsClient instance = AmongUsClient.Instance;
			defaultInterpolatedStringHandler.AppendFormatted((instance != null) ? new bool?(((InnerNetClient)instance).AmHost) : ((bool?)null));
			defaultInterpolatedStringHandler.AppendLiteral(", age=");
			defaultInterpolatedStringHandler.AppendFormatted(Shield.AgeOf(localPlayer.PlayerId));
			Say(defaultInterpolatedStringHandler.ToStringAndClear());
		}
		catch (Exception ex)
		{
			Say("look threw: " + ex.Message);
		}
	}

	private static void Say(string what)
	{
		Status = what;
		FarmConfig.Logger.LogWarning((object)("SOLO: " + what));
	}
}
