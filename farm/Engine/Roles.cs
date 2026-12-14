#nullable disable
using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Hazel;
using Il2CppSystem.Collections.Generic;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Roles
{
	internal static volatile bool Force;

	private static volatile byte[] _angels = new byte[0];

	private static volatile string[] _angelNames = new string[0];

	private static volatile byte[] _impostors = new byte[0];

	private static string _slotsSaid = "";

	private static volatile string[] _impostorNames = new string[0];

	internal static string Status = "off";

	private static float _nextCheck = -1f;

	private static int _corrections;

	private static bool _gaveUp;

	private static int _resendsLeft;

	private static bool _tidied;

	internal static byte[] Chosen => Picked();

	internal static bool IsAngel(byte playerId)
	{
		byte[] angels = _angels;
		for (int i = 0; i < angels.Length; i++)
		{
			if (angels[i] == playerId)
			{
				return true;
			}
		}
		return false;
	}

	internal static void SelectAngels(string list)
	{
		_angels = ParseIds(list);
		_angelNames = NamesOf(_angels, _angelNames);
		FarmConfig.ForcedAngels.Value = AngelText();
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(43, 2, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Guardian Angels set to [");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(AngelText());
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("] (");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(string.Join(", ", _angelNames));
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(") by the client.");
		}
		logger.LogInfo(val);
	}

	internal static string AngelText()
	{
		return string.Join(",", _angels);
	}

	internal static void LoadAngels(string saved)
	{
		_angels = ParseIds(saved);
	}

	private static byte[] ParseIds(string list)
	{
		System.Collections.Generic.List<byte> list2 = new System.Collections.Generic.List<byte>();
		if (!string.IsNullOrWhiteSpace(list))
		{
			string[] array = list.Split(',');
			for (int i = 0; i < array.Length; i++)
			{
				if (byte.TryParse(array[i].Trim(), out var result) && !list2.Contains(result))
				{
					list2.Add(result);
				}
			}
		}
		return list2.ToArray();
	}

	private static string[] NamesOf(byte[] ids, string[] fallback)
	{
		try
		{
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null)
			{
				return fallback;
			}
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl val = allPlayerControls[i];
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null) && Array.IndexOf(ids, val.PlayerId) >= 0)
				{
					string playerName = val.Data.PlayerName;
					if (!string.IsNullOrWhiteSpace(playerName) && !list.Contains(playerName))
					{
						list.Add(playerName);
					}
				}
			}
			return (list.Count > 0 || ids.Length == 0) ? list.ToArray() : fallback;
		}
		catch
		{
			return fallback;
		}
	}

	private static void ResolveAngels()
	{
		try
		{
			string[] angelNames = _angelNames;
			if (angelNames == null || angelNames.Length == 0)
			{
				return;
			}
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null || allPlayerControls.Count == 0)
			{
				return;
			}
			System.Collections.Generic.List<byte> list = new System.Collections.Generic.List<byte>();
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl val = allPlayerControls[i];
				if ((Object)(object)val == (Object)null || (Object)(object)val.Data == (Object)null || val.Data.Disconnected)
				{
					continue;
				}
				string[] array = angelNames;
				foreach (string b in array)
				{
					if (string.Equals(val.Data.PlayerName, b, StringComparison.OrdinalIgnoreCase) && !list.Contains(val.PlayerId))
					{
						list.Add(val.PlayerId);
					}
				}
			}
			if (list.Count != 0)
			{
				string text = AngelText();
				_angels = list.ToArray();
				if (AngelText() != text)
				{
					FarmConfig.Logger.LogInfo((object)("Angel picks re-matched to this lobby's player ids: [" + AngelText() + "] - " + string.Join(", ", angelNames)));
				}
				FarmConfig.ForcedAngels.Value = AngelText();
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not re-match the angel picks: " + ex.Message));
		}
	}

	private static byte[] Picked()
	{
		byte[] impostors = _impostors;
		if (impostors.Length != 0)
		{
			return impostors;
		}
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer != (Object)null)
			{
				return new byte[1] { localPlayer.PlayerId };
			}
		}
		catch
		{
		}
		return impostors;
	}

	internal static bool IsChosen(byte playerId)
	{
		byte[] array = Picked();
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == playerId)
			{
				return true;
			}
		}
		return false;
	}

	internal static void Add(byte playerId)
	{
		if (!IsChosen(playerId))
		{
			byte[] impostors = _impostors;
			byte[] array = new byte[impostors.Length + 1];
			Array.Copy(impostors, array, impostors.Length);
			array[impostors.Length] = playerId;
			_impostors = array;
			FarmConfig.ForcedImpostors.Value = Text();
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(47, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Player ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<byte>(playerId);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" added to the forced impostors - now [");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Text());
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("].");
			}
			logger.LogInfo(val);
		}
	}

	internal static void Select(string list)
	{
		System.Collections.Generic.List<byte> list2 = new System.Collections.Generic.List<byte>();
		if (!string.IsNullOrWhiteSpace(list))
		{
			string[] array = list.Split(',');
			for (int i = 0; i < array.Length; i++)
			{
				if (byte.TryParse(array[i].Trim(), out var result) && !list2.Contains(result))
				{
					list2.Add(result);
				}
			}
		}
		_impostors = list2.ToArray();
		Remember();
		FarmConfig.ForcedImpostors.Value = Text();
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(41, 1, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Forced impostors set to [");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Text());
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("] by the client.");
		}
		logger.LogInfo(val);
	}

	internal static string Text()
	{
		byte[] impostors = _impostors;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < impostors.Length; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append(impostors[i]);
		}
		return stringBuilder.ToString();
	}

	private static RoleTypes PickImpostorRole()
	{
		bool flag = default(bool);
		try
		{
			GameOptionsManager instance = GameOptionsManager.Instance;
			IRoleOptionsCollection val = ((instance == null || instance.currentGameOptions == null) ? null : instance.currentGameOptions.RoleOptions);
			if (val == null)
			{
				return (RoleTypes)1;
			}
			foreach (RoleTypes value in Enum.GetValues(typeof(RoleTypes)))
			{
				if ((int)value == 1 || !RoleManager.IsImpostorRole(value) || RoleManager.IsGhostRole(value))
				{
					continue;
				}
				int numPerGame = val.GetNumPerGame(value);
				int chancePerGame = val.GetChancePerGame(value);
				if (numPerGame > 0 && chancePerGame > 0 && UnityEngine.Random.Range(0, 100) < chancePerGame)
				{
					ManualLogSource logger = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(55, 3, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Impostor role from the lobby settings: ");
						((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<RoleTypes>(value);
						((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(" (");
						((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(numPerGame);
						((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(" per game, ");
						((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(chancePerGame);
						((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("%).");
					}
					logger.LogInfo(val3);
					return value;
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val4 = new BepInExWarningLogInterpolatedStringHandler(34, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val4).AppendLiteral("Could not read the role settings: ");
				((BepInExLogInterpolatedStringHandler)val4).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val4);
		}
		return (RoleTypes)1;
	}

	internal unsafe static bool AssignAll()
	{
		try
		{
			if (Picked().Length == 0)
			{
				Status = "nobody chosen - the game's own roles stand";
				FarmConfig.Logger.LogWarning((object)"Force roles is on but nobody is chosen - letting the game assign.");
				return false;
			}
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null || allPlayerControls.Count == 0)
			{
				return false;
			}
			int num = 0;
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl val = allPlayerControls[i];
				if ((Object)(object)val == (Object)null || (Object)(object)val.Data == (Object)null || val.Data.Disconnected)
				{
					continue;
				}
				RoleTypes val2 = (RoleTypes)(IsChosen(val.PlayerId) ? ((int)PickImpostorRole()) : 0);
				val.RpcSetRole(val2, false);
				if (RoleManager.IsImpostorRole(val2))
				{
					num++;
					if (stringBuilder.Length > 0)
					{
						stringBuilder.Append(", ");
					}
					stringBuilder.Append(Snapshot.NameOf(val)).Append(" (").Append(val2)
						.Append(')');
				}
				FarmConfig.Logger.LogInfo((object)("Assigned " + Snapshot.NameOf(val) + " -> " + ((object)(*(RoleTypes*)(&val2))/*cast due to .constrained prefix*/).ToString() + " (client " + ((InnerNetObject)val).OwnerId + ")"));
			}
			string status;
			switch (num)
			{
			case 0:
				FarmConfig.Logger.LogWarning((object)"No impostor came out of the assignment - handing back to the game.");
				return false;
			default:
				status = num + " impostors: " + stringBuilder;
				break;
			case 1:
				status = "impostor: " + stringBuilder;
				break;
			}
			Status = status;
			FarmConfig.Logger.LogInfo((object)("Roles assigned by the Auto Farm instead of the game. " + Status));
			if (_angels.Length == 0 && FarmConfig.GuardNeedsAngel.Value && !Solo.Farming)
			{
				FarmConfig.Logger.LogWarning((object)("No Guardian Angel was forced - the angel list is empty, so nothing will make one this round and there will be no shields to crack" + (FarmConfig.NeverLandWhileFarming.Value ? ". With NeverLandWhileFarming on, the guard will also block every kill while the farm is armed, including the stand-down kill that would have made an angel - so the farm cannot start itself." : " until the round's one stand-down kill makes one.") + " Set an angel on the PLAYERS tab."));
			}
			return true;
		}
		catch (Exception ex)
		{
			Status = "failed: " + ex.Message;
			FarmConfig.Logger.LogWarning((object)("Could not assign roles, letting the game do it: " + ex.Message));
			return false;
		}
	}

	internal static int Apply(bool always = false)
	{
		byte[] array = Picked();
		if (array.Length == 0 && _angels.Length == 0)
		{
			Status = "nobody chosen - the game's own roles stand";
			FarmConfig.Logger.LogWarning((object)"Force roles is on but nobody is chosen - left the game's assignment alone.");
			return 0;
		}
		if (array.Length != 0)
		{
			SyncImpostorCount(array.Length);
		}
		Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
		if (allPlayerControls == null)
		{
			return 0;
		}
		RoleManager instance = DestroyableSingleton<RoleManager>.Instance;
		int num = 0;
		int num2 = 0;
		StringBuilder stringBuilder = new StringBuilder();
		bool flag5 = default(bool);
		for (int i = 0; i < allPlayerControls.Count; i++)
		{
			PlayerControl val = allPlayerControls[i];
			if ((Object)(object)val == (Object)null || (Object)(object)val.Data == (Object)null || val.Data.Disconnected)
			{
				continue;
			}
			bool flag = IsChosen(val.PlayerId);
			RoleBehaviour role = val.Data.Role;
			RoleTypes val2 = (RoleTypes)((!((Object)(object)role == (Object)null)) ? ((int)role.Role) : 0);
			bool flag2 = RoleManager.IsImpostorRole(val2);
			if (flag)
			{
				num2++;
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(", ");
				}
				stringBuilder.Append(Snapshot.NameOf(val)).Append(" (").Append(val2)
					.Append(')');
			}
			bool flag3 = (Object)(object)PlayerControl.LocalPlayer == (Object)null || val.PlayerId != PlayerControl.LocalPlayer.PlayerId;
			bool flag4 = flag && flag3 && _resendsLeft > 0;
			if (!flag && IsAngel(val.PlayerId))
			{
				if (!flag3 && (int)val2 != 4)
				{
					ManualLogSource logger = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(49, 1, out flag5);
					if (flag5)
					{
						((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Making you the Guardian Angel: ");
						((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<RoleTypes>(val2);
						((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(" -> GuardianAngel.");
					}
					logger.LogInfo(val3);
					if ((Object)(object)instance != (Object)null)
					{
						instance.SetRole(val, (RoleTypes)4);
					}
					num++;
				}
			}
			else if (always || flag4 || !((Object)(object)role != (Object)null) || flag != flag2)
			{
				RoleTypes val4 = (RoleTypes)(flag ? ((!flag2) ? ((int)PickImpostorRole()) : ((int)val2)) : 0);
				FarmConfig.Logger.LogInfo((object)((flag4 && flag == flag2) ? ($"Re-sending {val4} to {Snapshot.NameOf(val)} - the host already reads them as {val2}, " + "but only their own client can actually apply it.") : $"Forcing {Snapshot.NameOf(val)}: {val2} -> {val4}"));
				AmongUsClient instance2 = AmongUsClient.Instance;
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(62, 7, out flag5);
				if (flag5)
				{
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("SetRole -> ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Snapshot.NameOf(val));
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(": want ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<RoleTypes>(val4);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("ownerId ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(((InnerNetObject)val).OwnerId);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(", netId ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<uint>(((InnerNetObject)val).NetId);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("amHost ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<bool>((Object)(object)instance2 != (Object)null && ((InnerNetClient)instance2).AmHost);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(", mode ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(((Object)(object)instance2 == (Object)null) ? "?" : ((object)((InnerNetClient)instance2).NetworkMode/*cast due to .constrained prefix*/).ToString());
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(", ");
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("clients ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(((Object)(object)instance2 == (Object)null || ((InnerNetClient)instance2).allClients == null) ? (-1) : ((InnerNetClient)instance2).allClients.Count);
				}
				logger2.LogInfo(val3);
				val.RpcSetRole(val4, true);
				SendDirect(val, val4);
				if ((Object)(object)instance != (Object)null)
				{
					instance.SetRole(val, val4);
				}
				RoleTypes val5 = (RoleTypes)((!((Object)(object)val.Data == (Object)null) && !((Object)(object)val.Data.Role == (Object)null)) ? ((int)val.Data.Role.Role) : 0);
				ManualLogSource logger3 = FarmConfig.Logger;
				val3 = new BepInExInfoLogInterpolatedStringHandler(22, 2, out flag5);
				if (flag5)
				{
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("   host now reads ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Snapshot.NameOf(val));
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(" as ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<RoleTypes>(val5);
				}
				logger3.LogInfo(val3);
				Hud.Nudge();
				num++;
			}
		}
		Status = ((num2 == 1) ? ("impostor: " + stringBuilder) : (num2 + " impostors: " + stringBuilder));
		return num;
	}

	private static void SyncImpostorCount(int wanted)
	{
		try
		{
			if (wanted < 1)
			{
				return;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				return;
			}
			GameOptionsManager instance2 = GameOptionsManager.Instance;
			IGameOptions val = ((instance2 == null) ? null : instance2.currentGameOptions);
			if (val == null)
			{
				return;
			}
			int num = val.GetInt((Int32OptionNames)1);
			int num2 = -1;
			try
			{
				GameManager instance3 = GameManager.Instance;
				if ((Object)(object)instance3 != (Object)null && instance3.LogicOptions != null)
				{
					num2 = instance3.LogicOptions.GetAdjustedNumImpostors(PlayerControl.AllPlayerControls.Count);
				}
			}
			catch
			{
			}
			string text = num + "|" + num2 + "|" + PlayerControl.AllPlayerControls.Count + "|" + wanted;
			if (text != _slotsSaid)
			{
				_slotsSaid = text;
				FarmConfig.Logger.LogInfo((object)("Impostor slots: setting says " + num + ", the game adjusts that to " + num2 + " for " + PlayerControl.AllPlayerControls.Count + " players, and " + wanted + " is wanted."));
			}
			if (num < wanted)
			{
				val.SetInt((Int32OptionNames)1, wanted);
				GameManager instance4 = GameManager.Instance;
				if ((Object)(object)instance4 != (Object)null && instance4.LogicOptions != null)
				{
					instance4.LogicOptions.SyncOptions();
				}
				FarmConfig.Logger.LogInfo((object)($"Lobby impostor count raised {num} -> {wanted} and synced to all clients. " + "The host patch alone only ever convinced the host."));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(35, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not sync the impostor count: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val2);
		}
	}

	private static void SendDirect(PlayerControl player, RoleTypes role)
	{
		bool flag = default(bool);
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if (!((Object)(object)instance == (Object)null) && ((InnerNetClient)instance).AmHost && !((Object)(object)player == (Object)null))
			{
				MessageWriter val = ((InnerNetClient)instance).StartRpcImmediately(((InnerNetObject)player).NetId, (byte)44, (SendOption)1, ((InnerNetObject)player).OwnerId);
				val.Write((ushort)(int)role);
				val.Write(true);
				((InnerNetClient)instance).FinishRpcImmediately(val);
				ManualLogSource logger = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(33, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("   direct SetRole sent to client ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(((InnerNetObject)player).OwnerId);
				}
				logger.LogInfo(val2);
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(26, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("   direct SetRole failed: ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val3);
		}
	}

	internal static void NewRound()
	{
		Resolve();
		ResolveAngels();
		if (!Force)
		{
			Status = "off";
		}
		_nextCheck = Time.time + (float)FarmConfig.RoleApplyDelayMs.Value / 1000f;
		_corrections = 0;
		_gaveUp = false;
		_resendsLeft = 8;
	}

	internal static void Tick()
	{
		if (!Force || _gaveUp || Window.Missing || _nextCheck < 0f || Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + (float)FarmConfig.RoleEnforceMs.Value / 1000f;
		AmongUsClient instance = AmongUsClient.Instance;
		if ((Object)(object)instance != (Object)null && !((InnerNetClient)instance).AmHost)
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer != (Object)null && IsAngel(localPlayer.PlayerId))
			{
				BeTheAngel();
			}
		}
		else
		{
			if ((Object)(object)instance == (Object)null)
			{
				return;
			}
			int num = Apply();
			if (_resendsLeft > 0)
			{
				_resendsLeft--;
			}
			else if (num != 0)
			{
				_corrections += num;
				LogRoles();
				if (_corrections >= FarmConfig.RoleEnforceTries.Value)
				{
					_gaveUp = true;
					Status = "gave up after " + _corrections + " corrections";
					FarmConfig.Logger.LogWarning((object)($"Force roles: stopped after {_corrections} corrections - something in the game keeps reassigning roles. " + "The last 'Roles in force' line above says what it settled on."));
				}
			}
		}
	}

	private static void LogRoles()
	{
		bool flag = default(bool);
		try
		{
			GameData instance = GameData.Instance;
			if ((Object)(object)instance == (Object)null || instance.AllPlayers == null)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < instance.AllPlayers.Count; i++)
			{
				NetworkedPlayerInfo val = instance.AllPlayers[i];
				if (!((Object)(object)val == (Object)null) && !val.Disconnected)
				{
					if (stringBuilder.Length > 0)
					{
						stringBuilder.Append(", ");
					}
					stringBuilder.Append(val.PlayerName).Append('=').Append(val.RoleType);
				}
			}
			ManualLogSource logger = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(39, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Roles in force: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<StringBuilder>(stringBuilder);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" (after ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(_corrections);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" correction(s))");
			}
			logger.LogInfo(val2);
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(31, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Could not read back the roles: ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val3);
		}
	}

	private static void BeTheAngel()
	{
		try
		{
			if ((Object)(object)ShipStatus.Instance == (Object)null)
			{
				return;
			}
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.Data == (Object)null)
			{
				return;
			}
			RoleBehaviour role = localPlayer.Data.Role;
			if (!((Object)(object)role != (Object)null) || (int)role.Role != 4)
			{
				RoleManager instance = DestroyableSingleton<RoleManager>.Instance;
				if (!((Object)(object)instance == (Object)null))
				{
					FarmConfig.Logger.LogInfo((object)("Making myself the Guardian Angel: " + (((Object)(object)role == (Object)null) ? "?" : ((object)role.Role/*cast due to .constrained prefix*/).ToString()) + " -> GuardianAngel. Not the host, so this is set here and nowhere else."));
					instance.SetRole(localPlayer, (RoleTypes)4);
					Status = "self angel";
				}
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not make myself the angel: " + ex.Message));
		}
	}

	private static void Remember()
	{
		try
		{
			byte[] impostors = _impostors;
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null)
			{
				return;
			}
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl val = allPlayerControls[i];
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null) && IsChosen(val.PlayerId))
				{
					string playerName = val.Data.PlayerName;
					if (!string.IsNullOrWhiteSpace(playerName) && !list.Contains(playerName))
					{
						list.Add(playerName);
					}
				}
			}
			if (list.Count > 0 || impostors.Length == 0)
			{
				_impostorNames = list.ToArray();
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not note who was chosen: " + ex.Message));
		}
	}

	internal static void Resolve()
	{
		try
		{
			string[] impostorNames = _impostorNames;
			if (impostorNames == null || impostorNames.Length == 0)
			{
				return;
			}
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null || allPlayerControls.Count == 0)
			{
				return;
			}
			System.Collections.Generic.List<byte> list = new System.Collections.Generic.List<byte>();
			System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
			for (int i = 0; i < impostorNames.Length; i++)
			{
				bool flag = false;
				for (int j = 0; j < allPlayerControls.Count; j++)
				{
					PlayerControl val = allPlayerControls[j];
					if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null) && !val.Data.Disconnected && string.Equals(val.Data.PlayerName, impostorNames[i], StringComparison.OrdinalIgnoreCase))
					{
						if (!list.Contains(val.PlayerId))
						{
							list.Add(val.PlayerId);
						}
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list2.Add(impostorNames[i]);
				}
			}
			if (list.Count != 0)
			{
				string text = Text();
				_impostors = list.ToArray();
				if (Text() != text)
				{
					FarmConfig.Logger.LogInfo((object)("Impostor picks re-matched to this lobby's player ids: [" + Text() + "] - " + string.Join(", ", _impostorNames) + ((list2.Count > 0) ? (" (not here: " + string.Join(", ", list2) + ")") : "")));
				}
				FarmConfig.ForcedImpostors.Value = Text();
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not re-match the impostor picks: " + ex.Message));
		}
	}

	internal static void Load(string saved)
	{
		System.Collections.Generic.List<byte> list = new System.Collections.Generic.List<byte>();
		if (!string.IsNullOrWhiteSpace(saved))
		{
			string[] array = saved.Split(',');
			for (int i = 0; i < array.Length; i++)
			{
				if (byte.TryParse(array[i].Trim(), out var result) && !list.Contains(result))
				{
					list.Add(result);
				}
			}
		}
		_impostors = list.ToArray();
	}

	internal unsafe static void TidyLobby()
	{
		try
		{
			if ((Object)(object)ShipStatus.Instance != (Object)null)
			{
				_tidied = false;
			}
			else
			{
				if ((Object)(object)LobbyBehaviour.Instance == (Object)null || _tidied)
				{
					return;
				}
				PlayerControl localPlayer = PlayerControl.LocalPlayer;
				if ((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.Data == (Object)null)
				{
					return;
				}
				RoleBehaviour role = localPlayer.Data.Role;
				if ((Object)(object)role == (Object)null)
				{
					return;
				}
				if ((int)role.Role == 0)
				{
					_tidied = true;
					return;
				}
				RoleManager instance = DestroyableSingleton<RoleManager>.Instance;
				if (!((Object)(object)instance == (Object)null))
				{
					RoleTypes role2 = role.Role;
					instance.SetRole(localPlayer, (RoleTypes)0);
					_tidied = true;
					FarmConfig.Logger.LogInfo((object)("Tidied a leftover " + ((object)(*(RoleTypes*)(&role2))/*cast due to .constrained prefix*/).ToString() + " off you in the lobby - this machine only, nothing sent."));
				}
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not tidy the leftover role: " + ex.Message));
		}
	}
}
