#nullable disable
using System;
using System.Collections.Generic;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Bots
{
	private sealed class Wanted
	{
		internal string Name;

		internal int Colour;

		internal Job Job;
	}

	[Flags]
	internal enum Wants
	{
		None = 0,
		Target = 1,
		Impostor = 2
	}

	internal enum Job
	{
		Idle,
		Angel,
		Killer
	}

	private static readonly System.Collections.Generic.List<PlayerControl> Spawned = new System.Collections.Generic.List<PlayerControl>();

	internal static string Status = "none";

	internal const int Max = 14;

	private static string[] _skins;

	private static readonly System.Collections.Generic.Dictionary<byte, int> Wearing = new System.Collections.Generic.Dictionary<byte, int>();

	private static readonly System.Collections.Generic.List<Wanted> Roster = new System.Collections.Generic.List<Wanted>();

	private static float _nextRestore;

	private static readonly System.Collections.Generic.Dictionary<byte, string> Named = new System.Collections.Generic.Dictionary<byte, string>();

	private static float _nextReadyReport;

	private static readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<byte, float>> InfoDue = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<byte, float>>();

	private static string _lastCensus = "";

	private static readonly System.Collections.Generic.Dictionary<byte, Job> Jobs = new System.Collections.Generic.Dictionary<byte, Job>();

	private static float _nextShield;

	private static float _nextKill;

	private static int _targetId = -1;

	private static string _targetName = "";

	internal static int Count
	{
		get
		{
			Prune();
			return Spawned.Count;
		}
	}

	internal static string[] Skins
	{
		get
		{
			if (_skins != null)
			{
				return _skins;
			}
			try
			{
				HatManager instance = DestroyableSingleton<HatManager>.Instance;
				Il2CppReferenceArray<SkinData> val = (((Object)(object)instance == (Object)null) ? null : instance.allSkins);
				if (val == null || ((Il2CppArrayBase<SkinData>)(object)val).Length == 0)
				{
					string[] obj = new string[1] { "" };
					_skins = obj;
					return obj;
				}
				System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
				for (int i = 0; i < ((Il2CppArrayBase<SkinData>)(object)val).Length; i++)
				{
					SkinData val2 = ((Il2CppArrayBase<SkinData>)(object)val)[i];
					if (!((Object)(object)val2 == (Object)null) && !string.IsNullOrEmpty(((CosmeticData)val2).ProdId))
					{
						list.Add(((CosmeticData)val2).ProdId);
					}
				}
				return _skins = ((list.Count != 0) ? list.ToArray() : new string[1] { "" });
			}
			catch (Exception ex)
			{
				FarmConfig.Logger.LogWarning((object)("Could not read the skin list: " + ex.Message));
				string[] obj2 = new string[1] { "" };
				_skins = obj2;
				return obj2;
			}
		}
	}

	internal static int TargetId
	{
		get
		{
			return _targetId;
		}
		set
		{
			_targetId = value;
			_targetName = "";
			if (value >= 0)
			{
				PlayerControl val = Anyone(value);
				if ((Object)(object)val != (Object)null && (Object)(object)val.Data != (Object)null)
				{
					_targetName = val.Data.PlayerName;
				}
			}
		}
	}

	internal static int SkinOf(byte playerId)
	{
		if (!Wearing.TryGetValue(playerId, out var value))
		{
			return 0;
		}
		return value;
	}

	internal static string SkinNameOf(byte playerId)
	{
		string[] skins = Skins;
		int num = SkinOf(playerId);
		if (num < 0 || num >= skins.Length)
		{
			return "none";
		}
		string text = skins[num];
		if (!string.IsNullOrEmpty(text))
		{
			return Pretty(text);
		}
		return "none";
	}

	private static string Pretty(string id)
	{
		int num = id.LastIndexOf('_');
		string text = ((num >= 0 && num < id.Length - 1) ? id.Substring(num + 1) : id);
		if (text.Length <= 12)
		{
			return text;
		}
		return text.Substring(0, 12);
	}

	internal static string SetSkin(int playerId, int index)
	{
		PlayerControl val = Find(playerId);
		if ((Object)(object)val == (Object)null)
		{
			return Status = "no such bot";
		}
		string[] skins = Skins;
		if (index < 0 || index >= skins.Length)
		{
			return Status = "no such skin";
		}
		Wearing[val.PlayerId] = index;
		try
		{
			val.RpcSetSkin(skins[index]);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not set a bot skin: " + ex.Message));
		}
		return Status = "skin: " + SkinNameOf(val.PlayerId);
	}

	internal static string SkinNames()
	{
		string[] skins = Skins;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < skins.Length; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append('\u001f');
			}
			stringBuilder.Append(string.IsNullOrEmpty(skins[i]) ? "none" : Pretty(skins[i]));
		}
		return stringBuilder.ToString();
	}

	internal static string CycleSkin(int playerId, int by)
	{
		PlayerControl val = Find(playerId);
		if ((Object)(object)val == (Object)null)
		{
			return Status = "no such bot";
		}
		string[] skins = Skins;
		int num = ((SkinOf(val.PlayerId) + by) % skins.Length + skins.Length) % skins.Length;
		Wearing[val.PlayerId] = num;
		try
		{
			val.RpcSetSkin(skins[num]);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not set a bot skin: " + ex.Message));
		}
		return Status = "skin: " + SkinNameOf(val.PlayerId);
	}

	private static void Clothe(PlayerControl bot)
	{
		if ((Object)(object)bot == (Object)null)
		{
			return;
		}
		for (int i = 0; i < 4; i++)
		{
			Wardrobe.Kind kind = (Wardrobe.Kind)i;
			Wardrobe.Wear(bot, kind, (Wardrobe.All(kind).Length > 1) ? 1 : 0);
		}
		try
		{
			HatManager instance = DestroyableSingleton<HatManager>.Instance;
			Il2CppReferenceArray<NamePlateData> val = (((Object)(object)instance == (Object)null) ? null : instance.allNamePlates);
			if (val != null && ((Il2CppArrayBase<NamePlateData>)(object)val).Length > 0 && (Object)(object)((Il2CppArrayBase<NamePlateData>)(object)val)[0] != (Object)null)
			{
				bot.RpcSetNamePlate(((CosmeticData)((Il2CppArrayBase<NamePlateData>)(object)val)[0]).ProdId);
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not set a bot nameplate: " + ex.Message));
		}
	}

	internal static string Dress(int playerId, int kind, int index)
	{
		PlayerControl val = Find(playerId);
		if ((Object)(object)val == (Object)null)
		{
			return Status = "no such bot";
		}
		if (kind < 0 || kind >= 4)
		{
			return Status = "no such cosmetic";
		}
		if (!Wardrobe.Wear(val, (Wardrobe.Kind)kind, index))
		{
			return Status = "could not put that on";
		}
		return Status = "dressed";
	}

	internal static string OutfitOf(byte playerId)
	{
		return Wardrobe.NameOf(playerId, Wardrobe.Kind.Hat) + "," + Wardrobe.NameOf(playerId, Wardrobe.Kind.Skin) + "," + Wardrobe.NameOf(playerId, Wardrobe.Kind.Visor) + "," + Wardrobe.NameOf(playerId, Wardrobe.Kind.Pet);
	}

	internal static string CycleColour(int playerId, int by)
	{
		PlayerControl val = Find(playerId);
		if ((Object)(object)val == (Object)null || (Object)(object)val.Data == (Object)null)
		{
			return Status = "no such bot";
		}
		int num = ((((val.Data.DefaultOutfit != null) ? val.Data.DefaultOutfit.ColorId : 0) + by) % 18 + 18) % 18;
		try
		{
			val.RpcSetColor((byte)num);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not set a bot colour: " + ex.Message));
		}
		return Status = "colour changed";
	}

	internal static bool Owns(PlayerControl who)
	{
		if ((Object)(object)who == (Object)null)
		{
			return false;
		}
		for (int i = 0; i < Spawned.Count; i++)
		{
			PlayerControl val = Spawned[i];
			if ((Object)(object)val != (Object)null && val.PlayerId == who.PlayerId)
			{
				return true;
			}
		}
		return false;
	}

	private static PlayerControl Find(int playerId)
	{
		Prune();
		for (int i = 0; i < Spawned.Count; i++)
		{
			if ((Object)(object)Spawned[i] != (Object)null && Spawned[i].PlayerId == playerId)
			{
				return Spawned[i];
			}
		}
		return null;
	}

	private static int Rows(GameData data, byte playerId)
	{
		Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo> val = (((Object)(object)data == (Object)null) ? null : data.AllPlayers);
		if (val == null)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < val.Count; i++)
		{
			if ((Object)(object)val[i] != (Object)null && val[i].PlayerId == playerId)
			{
				num++;
			}
		}
		return num;
	}

	private static void Drop(PlayerControl bot)
	{
		if ((Object)(object)bot == (Object)null)
		{
			return;
		}
		byte playerId = bot.PlayerId;
		try
		{
			GameData instance = GameData.Instance;
			if ((Object)(object)instance != (Object)null)
			{
				for (int i = 0; i < 4; i++)
				{
					if (Rows(instance, playerId) <= 0)
					{
						break;
					}
					instance.RemovePlayer(playerId);
				}
				int num = Rows(instance, playerId);
				if (num > 0)
				{
					FarmConfig.Logger.LogWarning((object)("Bot " + playerId + " still has " + num + " row(s) in GameData after removal."));
				}
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not take bot " + playerId + " out of GameData: " + ex.Message));
		}
		try
		{
			AmongUsClient instance2 = AmongUsClient.Instance;
			if ((Object)(object)instance2 != (Object)null)
			{
				((InnerNetClient)instance2).Despawn((InnerNetObject)(object)bot);
			}
		}
		catch (Exception ex2)
		{
			FarmConfig.Logger.LogWarning((object)("Could not despawn bot " + playerId + ": " + ex2.Message));
		}
		try
		{
			if ((Object)(object)((Component)bot).gameObject != (Object)null)
			{
				Object.Destroy((Object)(object)((Component)bot).gameObject);
			}
		}
		catch
		{
		}
		Jobs.Remove(playerId);
		Named.Remove(playerId);
		Wearing.Remove(playerId);
		Wardrobe.Drop(playerId);
	}

	internal static string Remove(int playerId)
	{
		PlayerControl val = Find(playerId);
		if ((Object)(object)val == (Object)null)
		{
			return Status = "no such bot";
		}
		if ((Object)(object)val.Data != (Object)null)
		{
			Unnote(val.Data.PlayerName);
		}
		Spawned.Remove(val);
		Drop(val);
		FarmConfig.Logger.LogInfo((object)("Bot " + playerId + " removed."));
		return Status = ((Count == 0) ? "none" : (Count + ((Count == 1) ? " bot" : " bots")));
	}

	private static string NextName()
	{
		for (int i = 1; i <= 14; i++)
		{
			string text = "Bot" + i;
			bool flag = false;
			for (int j = 0; j < Spawned.Count; j++)
			{
				if (flag)
				{
					break;
				}
				PlayerControl val = Spawned[j];
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null))
				{
					flag = val.Data.PlayerName == text;
				}
			}
			if (!flag)
			{
				return text;
			}
		}
		return "Bot";
	}

	private static int Room()
	{
		try
		{
			GameData instance = GameData.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return 0;
			}
			GameManager instance2 = GameManager.Instance;
			int num = (((Object)(object)instance2 == (Object)null || instance2.LogicOptions == null) ? 15 : instance2.LogicOptions.MaxPlayers);
			if (num <= 0 || num > 15)
			{
				num = 15;
			}
			return num - instance.PlayerCount;
		}
		catch
		{
			return 0;
		}
	}

	private static bool Standing(string name)
	{
		for (int i = 0; i < Spawned.Count; i++)
		{
			PlayerControl val = Spawned[i];
			if (!((Object)(object)val == (Object)null))
			{
				if (Named.TryGetValue(val.PlayerId, out var value) && value == name)
				{
					return true;
				}
				if ((Object)(object)val.Data != (Object)null && val.Data.PlayerName == name)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static void ReportWait()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost || !((InnerNetClient)instance).IsGameStarted || (Object)(object)ShipStatus.Instance != (Object)null)
			{
				return;
			}
			float time = Time.time;
			if (time < _nextReadyReport)
			{
				return;
			}
			_nextReadyReport = time + 1f;
			int num = (((Object)(object)GameData.Instance == (Object)null) ? (-1) : GameData.Instance.PlayerCount);
			StringBuilder stringBuilder = new StringBuilder();
			int num2 = 0;
			int num3 = 0;
			Il2CppSystem.Collections.Generic.List<ClientData> allClients = ((InnerNetClient)instance).allClients;
			if (allClients != null)
			{
				for (int i = 0; i < allClients.Count; i++)
				{
					ClientData val = allClients[i];
					if (val != null)
					{
						num3++;
						if (val.IsReady)
						{
							num2++;
						}
						if (stringBuilder.Length > 0)
						{
							stringBuilder.Append(", ");
						}
						stringBuilder.Append(val.PlayerName ?? "?").Append(val.IsReady ? " ready" : " NOT ready");
					}
				}
			}
			FarmConfig.Logger.LogInfo((object)("Starting: " + num2 + "/" + num3 + " clients ready, " + num + " players in GameData (" + Count + " of them bots). " + stringBuilder));
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not report the start wait: " + ex.Message));
		}
	}

	private static void Watch()
	{
		if (InfoDue.Count == 0)
		{
			return;
		}
		float time = Time.time;
		for (int num = InfoDue.Count - 1; num >= 0; num--)
		{
			if (!(time < InfoDue[num].Value))
			{
				byte key = InfoDue[num].Key;
				InfoDue.RemoveAt(num);
				try
				{
					GameData instance = GameData.Instance;
					NetworkedPlayerInfo val = (((Object)(object)instance == (Object)null) ? null : instance.GetPlayerById(key));
					if ((Object)(object)val == (Object)null)
					{
						FarmConfig.Logger.LogWarning((object)("Bot " + key + ": no player info in GameData at all."));
					}
					else
					{
						int num2 = 0;
						Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo> allPlayers = instance.AllPlayers;
						if (allPlayers != null)
						{
							for (int i = 0; i < allPlayers.Count; i++)
							{
								if ((Object)(object)allPlayers[i] != (Object)null && allPlayers[i].PlayerId == key)
								{
									num2++;
								}
							}
						}
						FarmConfig.Logger.LogInfo((object)("Bot " + key + " two seconds on: info netId " + ((InnerNetObject)val).NetId + ((((InnerNetObject)val).NetId == 0) ? " - NEVER SPAWNED, so no other client can have been told about it." : " - spawned, so other clients were told.") + " Filed " + num2 + " time(s) in GameData, name '" + val.PlayerName + "'."));
					}
				}
				catch (Exception ex)
				{
					FarmConfig.Logger.LogWarning((object)("Could not check bot " + key + "'s info: " + ex.Message));
				}
			}
		}
	}

	private static bool Alone()
	{
		AmongUsClient instance = AmongUsClient.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return true;
		}
		Il2CppSystem.Collections.Generic.List<ClientData> allClients = ((InnerNetClient)instance).allClients;
		if (allClients == null)
		{
			return true;
		}
		int num = 0;
		for (int i = 0; i < allClients.Count; i++)
		{
			ClientData val = allClients[i];
			if (val != null && val.Id != ((InnerNetClient)instance).ClientId)
			{
				num++;
			}
		}
		return num == 0;
	}

	internal static void Company()
	{
		if ((Spawned.Count != 0 || Roster.Count != 0) && !Alone())
		{
			FarmConfig.Logger.LogWarning((object)"Somebody joined the lobby, so the bots have been taken out. A bot only exists on this machine - the server will not let its player info be spawned - so a guest sharing a lobby with one is kicked within a few seconds. Add them again once you are on your own.");
			Clear();
		}
	}

	internal static void Census()
	{
		try
		{
			if (!FarmConfig.LogSpawns.Value)
			{
				return;
			}
			GameData instance = GameData.Instance;
			if ((Object)(object)instance == (Object)null || instance.AllPlayers == null)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < instance.AllPlayers.Count; i++)
			{
				NetworkedPlayerInfo val = instance.AllPlayers[i];
				if (!((Object)(object)val == (Object)null))
				{
					PlayerControl val2 = val.Object;
					stringBuilder.Append("\n  ").Append(val.PlayerName ?? "?").Append(" (id ")
						.Append(val.PlayerId)
						.Append(")")
						.Append("  info: netId ")
						.Append(((InnerNetObject)val).NetId)
						.Append(", owner ")
						.Append(((InnerNetObject)val).OwnerId)
						.Append("  body: ");
					if ((Object)(object)val2 == (Object)null)
					{
						stringBuilder.Append("none");
					}
					else
					{
						stringBuilder.Append("netId ").Append(((InnerNetObject)val2).NetId).Append(", owner ")
							.Append(((InnerNetObject)val2).OwnerId)
							.Append(val2.isDummy ? ", dummy" : "");
					}
				}
			}
			string text = stringBuilder.ToString();
			if (!(text == _lastCensus))
			{
				_lastCensus = text;
				FarmConfig.Logger.LogInfo((object)("LOBBY CENSUS:" + text));
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not take a census: " + ex.Message));
		}
	}

	internal static void Keep()
	{
		Watch();
		Census();
		Company();
		try
		{
			if (Roster.Count == 0)
			{
				return;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost || (Object)(object)ShipStatus.Instance != (Object)null || (Object)(object)LobbyBehaviour.Instance == (Object)null || (Object)(object)GameData.Instance == (Object)null)
			{
				return;
			}
			Prune();
			float time = Time.time;
			if (time < _nextRestore)
			{
				return;
			}
			for (int i = 0; i < Roster.Count; i++)
			{
				Wanted wanted = Roster[i];
				if (Standing(wanted.Name))
				{
					continue;
				}
				_nextRestore = time + 1f;
				int count = Spawned.Count;
				Add(wanted.Name, wanted.Colour, remember: false);
				if (Spawned.Count == count)
				{
					FarmConfig.Logger.LogWarning((object)("Could not put " + wanted.Name + " back after the round (" + Status + "), so it is off the list rather than tried again every second."));
					Roster.RemoveAt(i);
					break;
				}
				PlayerControl val = Spawned[Spawned.Count - 1];
				if (!((Object)(object)val == (Object)null))
				{
					SetJob(val.PlayerId, (int)wanted.Job);
					if (_targetName.Length > 0 && _targetName == wanted.Name)
					{
						_targetId = val.PlayerId;
					}
					FarmConfig.Logger.LogInfo((object)("Put " + wanted.Name + " back after the round, as " + wanted.Job.ToString() + "."));
				}
				break;
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not restore the bots: " + ex.Message));
		}
	}

	private static void Note(string name, int colour)
	{
		for (int i = 0; i < Roster.Count; i++)
		{
			if (Roster[i].Name == name)
			{
				Roster[i].Colour = colour;
				return;
			}
		}
		Roster.Add(new Wanted
		{
			Name = name,
			Colour = colour,
			Job = Job.Idle
		});
	}

	private static void Unnote(string name)
	{
		for (int num = Roster.Count - 1; num >= 0; num--)
		{
			if (Roster[num].Name == name)
			{
				Roster.RemoveAt(num);
			}
		}
	}

	private static void Prune()
	{
		for (int num = Spawned.Count - 1; num >= 0; num--)
		{
			if ((Object)(object)Spawned[num] == (Object)null)
			{
				Spawned.RemoveAt(num);
			}
		}
	}

	internal static string Add(string name, int colour, bool remember = true)
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				return Status = "host only";
			}
			if (Room() <= 0)
			{
				return Status = "lobby is full - raise Max Players or remove somebody";
			}
			if (!Alone())
			{
				return Status = "not while somebody else is here - a bot would kick them";
			}
			GameData instance2 = GameData.Instance;
			if ((Object)(object)instance2 == (Object)null)
			{
				return Status = "not in a lobby";
			}
			PlayerControl playerPrefab = instance.PlayerPrefab;
			if ((Object)(object)playerPrefab == (Object)null)
			{
				return Status = "no player prefab yet";
			}
			PlayerControl val = Object.Instantiate<PlayerControl>(playerPrefab);
			val.PlayerId = (byte)instance2.GetAvailableId();
			val.isDummy = true;
			val.notRealPlayer = FarmConfig.BotsAreNotReal.Value;
			NetworkedPlayerInfo val2 = instance2.AddDummy(val);
			if ((Object)(object)val2 != (Object)null)
			{
				instance2.AddPlayerInfo(val2);
				Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo> allPlayers = instance2.AllPlayers;
				if (allPlayers != null)
				{
					bool flag = false;
					for (int num = allPlayers.Count - 1; num >= 0; num--)
					{
						NetworkedPlayerInfo val3 = allPlayers[num];
						if (!((Object)(object)val3 == (Object)null) && val3.PlayerId == val.PlayerId)
						{
							if (!flag)
							{
								flag = true;
							}
							else
							{
								allPlayers.RemoveAt(num);
							}
						}
					}
				}
			}
			((InnerNetClient)instance).Spawn((InnerNetObject)(object)val, -2, (SpawnFlags)0);
			if ((Object)(object)val.NetTransform != (Object)null)
			{
				((Behaviour)val.NetTransform).enabled = true;
			}
			if ((Object)(object)val2 != (Object)null && ((InnerNetObject)val2).NetId == 0 && FarmConfig.SpawnBotInfo.Value)
			{
				((InnerNetClient)instance).Spawn((InnerNetObject)(object)val2, -4, (SpawnFlags)0);
				FarmConfig.Logger.LogInfo((object)("Bot " + val.PlayerId + " info spawned with owner -4: netId " + ((InnerNetObject)val2).NetId + "."));
			}
			string text = (string.IsNullOrWhiteSpace(name) ? NextName() : name.Trim());
			if (text.Length > 12)
			{
				text = text.Substring(0, 12);
			}
			val.RpcSetName(text);
			Named[val.PlayerId] = text;
			InfoDue.Add(new System.Collections.Generic.KeyValuePair<byte, float>(val.PlayerId, Time.time + 2f));
			int num2 = ((colour < 0) ? FreeColour() : colour);
			val.RpcSetColor((byte)num2);
			Clothe(val);
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)localPlayer != (Object)null)
			{
				((Component)val).transform.position = ((Component)localPlayer).transform.position + new Vector3(0.6f, 0f, 0f);
			}
			Spawned.Add(val);
			if (remember)
			{
				Note(text, num2);
			}
			FarmConfig.Logger.LogInfo((object)("Bot spawned: " + text + " (id " + val.PlayerId + ", netId " + ((InnerNetObject)val).NetId + ")."));
			return Status = Spawned.Count + ((Spawned.Count == 1) ? " bot" : " bots") + " in the lobby";
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not spawn a bot: " + ex.Message));
			return Status = "failed: " + ex.Message;
		}
	}

	internal static string AddDressed(string name, int colour, int job, int hat, int skin, int visor, int pet, Wants wants = Wants.None)
	{
		int count = Spawned.Count;
		string result = Add(name, colour);
		if (Spawned.Count <= count)
		{
			return result;
		}
		PlayerControl val = Spawned[Spawned.Count - 1];
		if ((Object)(object)val == (Object)null)
		{
			return result;
		}
		SetJob(val.PlayerId, job);
		Wear(val, Wardrobe.Kind.Hat, hat);
		Wear(val, Wardrobe.Kind.Skin, skin);
		Wear(val, Wardrobe.Kind.Visor, visor);
		Wear(val, Wardrobe.Kind.Pet, pet);
		string text = "";
		if ((wants & Wants.Target) != Wants.None)
		{
			TargetId = val.PlayerId;
			text += ", and the farm now works on them";
		}
		if ((wants & Wants.Impostor) != Wants.None)
		{
			Roles.Add(val.PlayerId);
			if (!Roles.Force)
			{
				Roles.Force = true;
				FarmConfig.ForceRoles.Value = true;
				text += ", and role forcing switched on so that means something";
			}
			else
			{
				text += ", as an impostor";
			}
		}
		FarmConfig.Logger.LogInfo((object)("Bot preset put in: " + (((Object)(object)val.Data == (Object)null) ? name : val.Data.PlayerName) + " as " + ((Job)Math.Max(0, Math.Min(2, job))/*cast due to .constrained prefix*/).ToString() + text + "."));
		return Status;
	}

	private static void Wear(PlayerControl bot, Wardrobe.Kind kind, int index)
	{
		if (index < 0)
		{
			return;
		}
		try
		{
			Wardrobe.Wear(bot, kind, index);
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not dress a bot: " + ex.Message));
		}
	}

	private static int FreeColour()
	{
		try
		{
			bool[] array = new bool[18];
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls != null)
			{
				for (int i = 0; i < allPlayerControls.Count; i++)
				{
					PlayerControl val = allPlayerControls[i];
					if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null))
					{
						int num = ((val.Data.DefaultOutfit == null) ? (-1) : val.Data.DefaultOutfit.ColorId);
						if (num >= 0 && num < array.Length)
						{
							array[num] = true;
						}
					}
				}
			}
			for (int j = 0; j < array.Length; j++)
			{
				if (!array[j])
				{
					return j;
				}
			}
		}
		catch
		{
		}
		return 0;
	}

	internal static string Clear()
	{
		int num = 0;
		for (int num2 = Spawned.Count - 1; num2 >= 0; num2--)
		{
			PlayerControl val = Spawned[num2];
			Spawned.RemoveAt(num2);
			if (!((Object)(object)val == (Object)null))
			{
				Drop(val);
				num++;
			}
		}
		Roster.Clear();
		Named.Clear();
		FarmConfig.Logger.LogInfo((object)("Bots cleared: " + num + " removed."));
		return Status = ((num == 0) ? "none" : ("cleared " + num));
	}

	private static PlayerControl Anyone(int playerId)
	{
		try
		{
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null)
			{
				return null;
			}
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				if ((Object)(object)allPlayerControls[i] != (Object)null && allPlayerControls[i].PlayerId == playerId)
				{
					return allPlayerControls[i];
				}
			}
		}
		catch
		{
		}
		return null;
	}

	internal static void ReTarget()
	{
		if (string.IsNullOrWhiteSpace(_targetName))
		{
			return;
		}
		try
		{
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null)
			{
				return;
			}
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl val = allPlayerControls[i];
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null) && !val.Data.Disconnected && string.Equals(val.Data.PlayerName, _targetName, StringComparison.OrdinalIgnoreCase))
				{
					if (_targetId != val.PlayerId)
					{
						FarmConfig.Logger.LogInfo((object)("Farm target re-matched to this lobby: " + _targetName + " is player " + val.PlayerId + " now (was " + _targetId + ")."));
						_targetId = val.PlayerId;
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not re-match the farm target: " + ex.Message));
		}
	}

	internal static Job JobOf(byte playerId)
	{
		if (!Jobs.TryGetValue(playerId, out var value))
		{
			return Job.Idle;
		}
		return value;
	}

	internal static string SetJob(int playerId, int job)
	{
		if (playerId < 0 || playerId > 255)
		{
			return Status;
		}
		Jobs[(byte)playerId] = (Job)Math.Max(0, Math.Min(2, job));
		PlayerControl val = Find(playerId);
		if ((Object)(object)val != (Object)null && (Object)(object)val.Data != (Object)null)
		{
			for (int i = 0; i < Roster.Count; i++)
			{
				if (Roster[i].Name == val.Data.PlayerName)
				{
					Roster[i].Job = Jobs[(byte)playerId];
				}
			}
		}
		FarmConfig.Logger.LogInfo((object)("Bot " + playerId + " job set to " + Jobs[(byte)playerId].ToString() + "."));
		return Status = "job set";
	}

	internal static void Tick()
	{
		try
		{
			if (Spawned.Count == 0)
			{
				return;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost || (Object)(object)ShipStatus.Instance == (Object)null || Window.Missing || !Farm.Armed)
			{
				return;
			}
			float time = Time.time;
			PlayerControl val = Target();
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			for (int i = 0; i < Spawned.Count; i++)
			{
				PlayerControl val2 = Spawned[i];
				if ((Object)(object)val2 == (Object)null || (Object)(object)val2.Data == (Object)null)
				{
					continue;
				}
				Job job = JobOf(val2.PlayerId);
				if (job == Job.Idle || (job == Job.Killer && val2.Data.IsDead))
				{
					continue;
				}
				Follow(val2, val);
				float remaining;
				bool known;
				if (job == Job.Angel)
				{
					if (!(time < _nextShield) && !Shield.IsProtected(val))
					{
						val2.RpcProtectPlayer(val, (val2.Data.DefaultOutfit != null) ? val2.Data.DefaultOutfit.ColorId : 0);
						_nextShield = time + Math.Max(0.02f, (float)FarmConfig.BotAngelGapMs.Value / 1000f);
					}
				}
				else if (!(time < _nextKill) && Shield.IsProtected(val) && Shield.SafeToCrack(val.PlayerId, out remaining, out known))
				{
					val2.CheckMurder(val);
					_nextKill = time + Math.Max(0.02f, (float)FarmConfig.KillGapMs.Value / 1000f);
				}
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Bot tick failed: " + ex.Message));
		}
	}

	internal static PlayerControl Acting()
	{
		return Target();
	}

	private static PlayerControl Target()
	{
		Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
		if (allPlayerControls == null)
		{
			return null;
		}
		PlayerControl val = null;
		for (int i = 0; i < allPlayerControls.Count; i++)
		{
			PlayerControl val2 = allPlayerControls[i];
			if (!((Object)(object)val2 == (Object)null) && !((Object)(object)val2.Data == (Object)null) && !val2.Data.Disconnected && !val2.Data.IsDead)
			{
				if (TargetId >= 0 && val2.PlayerId == TargetId)
				{
					return val2;
				}
				if ((Object)(object)val == (Object)null && JobOf(val2.PlayerId) == Job.Idle)
				{
					val = val2;
				}
			}
		}
		if (TargetId < 0)
		{
			return val;
		}
		return null;
	}

	private static void Follow(PlayerControl bot, PlayerControl target)
	{
		try
		{
			Vector3 position = ((Component)bot).transform.position;
			Vector3 position2 = ((Component)target).transform.position;
			Vector3 val = position - position2;
			if (!(val.sqrMagnitude < 1.2f))
			{
				bot.NetTransform.SnapTo(new Vector2(position2.x + 0.45f, position2.y));
			}
		}
		catch
		{
		}
	}

	internal static void Forget()
	{
		if (Spawned.Count > 0)
		{
			FarmConfig.Logger.LogInfo((object)("Left the lobby - forgetting " + Spawned.Count + " bot(s)."));
		}
		Spawned.Clear();
		Roster.Clear();
		Named.Clear();
		Jobs.Clear();
		Wearing.Clear();
		TargetId = -1;
		Status = "none";
	}

	internal static void NewRound()
	{
		Prune();
		ReTarget();
		_nextKill = 0f;
		_nextShield = 0f;
		Status = ((Spawned.Count == 0) ? "none" : (Spawned.Count + ((Spawned.Count == 1) ? " bot" : " bots") + " in the lobby"));
	}
}
