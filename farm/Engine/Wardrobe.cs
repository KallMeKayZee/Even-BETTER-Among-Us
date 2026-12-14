#nullable disable
using System;
using System.Collections.Generic;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Wardrobe
{
	internal enum Kind
	{
		Hat,
		Skin,
		Visor,
		Pet
	}

	internal const int Kinds = 4;

	private static readonly string[][] Ids = new string[4][];

	private static readonly Dictionary<int, int> Worn = new Dictionary<int, int>();

	private static int Slot(byte playerId, Kind kind)
	{
		return (int)(playerId * 4 + kind);
	}

	internal static string[] All(Kind kind)
	{
		int num = (int)kind;
		if (Ids[num] != null)
		{
			return Ids[num];
		}
		List<string> list = new List<string> { "" };
		try
		{
			HatManager instance = DestroyableSingleton<HatManager>.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return Ids[num] = list.ToArray();
			}
			switch (kind)
			{
			case Kind.Hat:
				foreach (HatData item in (Il2CppArrayBase<HatData>)(object)instance.allHats)
				{
					if ((Object)(object)item != (Object)null && !string.IsNullOrEmpty(((CosmeticData)item).ProdId))
					{
						list.Add(((CosmeticData)item).ProdId);
					}
				}
				break;
			case Kind.Skin:
				foreach (SkinData item2 in (Il2CppArrayBase<SkinData>)(object)instance.allSkins)
				{
					if ((Object)(object)item2 != (Object)null && !string.IsNullOrEmpty(((CosmeticData)item2).ProdId))
					{
						list.Add(((CosmeticData)item2).ProdId);
					}
				}
				break;
			case Kind.Visor:
				foreach (VisorData item3 in (Il2CppArrayBase<VisorData>)(object)instance.allVisors)
				{
					if ((Object)(object)item3 != (Object)null && !string.IsNullOrEmpty(((CosmeticData)item3).ProdId))
					{
						list.Add(((CosmeticData)item3).ProdId);
					}
				}
				break;
			case Kind.Pet:
				foreach (PetData item4 in (Il2CppArrayBase<PetData>)(object)instance.allPets)
				{
					if ((Object)(object)item4 != (Object)null && !string.IsNullOrEmpty(((CosmeticData)item4).ProdId))
					{
						list.Add(((CosmeticData)item4).ProdId);
					}
				}
				break;
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not read the " + kind.ToString() + " list: " + ex.Message));
		}
		return Ids[num] = list.ToArray();
	}

	internal static int IndexOf(byte playerId, Kind kind)
	{
		if (!Worn.TryGetValue(Slot(playerId, kind), out var value))
		{
			return 0;
		}
		return value;
	}

	internal static string Pretty(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return "none";
		}
		int num = id.LastIndexOf('_');
		string text = ((num >= 0 && num < id.Length - 1) ? id.Substring(num + 1) : id);
		if (text.Length <= 18)
		{
			return text;
		}
		return text.Substring(0, 18);
	}

	internal static string NameOf(byte playerId, Kind kind)
	{
		string[] array = All(kind);
		int num = IndexOf(playerId, kind);
		if (num < 0 || num >= array.Length)
		{
			return "none";
		}
		return Pretty(array[num]);
	}

	internal static bool Wear(PlayerControl bot, Kind kind, int index)
	{
		if ((Object)(object)bot == (Object)null)
		{
			return false;
		}
		string[] array = All(kind);
		if (index < 0 || index >= array.Length)
		{
			return false;
		}
		string text = array[index];
		try
		{
			switch (kind)
			{
			case Kind.Hat:
				bot.RpcSetHat(text);
				break;
			case Kind.Skin:
				bot.RpcSetSkin(text);
				break;
			case Kind.Visor:
				bot.RpcSetVisor(text);
				break;
			case Kind.Pet:
				bot.RpcSetPet(text);
				break;
			}
			Worn[Slot(bot.PlayerId, kind)] = index;
			FarmConfig.Logger.LogInfo((object)("Bot " + bot.PlayerId + " " + kind.ToString() + " -> " + (string.IsNullOrEmpty(text) ? "none" : text)));
			return true;
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not set " + kind.ToString() + " on bot " + bot.PlayerId + ": " + ex.Message));
			return false;
		}
	}

	internal static void Drop(byte playerId)
	{
		for (int i = 0; i < 4; i++)
		{
			Worn.Remove(playerId * 4 + i);
		}
	}

	internal static void Clear()
	{
		Worn.Clear();
	}

	internal static string Catalogue()
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < 4; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append('\u001e');
			}
			string[] array = All((Kind)i);
			for (int j = 0; j < array.Length; j++)
			{
				if (j > 0)
				{
					stringBuilder.Append('\u001f');
				}
				stringBuilder.Append(Pretty(array[j]));
			}
		}
		return stringBuilder.ToString();
	}
}
