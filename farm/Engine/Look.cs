#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AmongUs.GameOptions;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Look
{
	internal sealed class Band
	{
		internal bool On;

		internal float Speed = 0.35f;

		internal float Spread = 1f;

		internal readonly Color?[] Colours = new Color?[4];

		internal bool MineOnly = true;

		internal bool Auto;

		internal Color Base = new Color(0.35f, 0.6f, 1f);

		internal bool UseSkin;

		internal bool Cycle;

		internal string Sound = "";

		internal float Delay;

		internal int Count
		{
			get
			{
				int num = 0;
				for (int i = 0; i < 4; i++)
				{
					if (Colours[i].HasValue)
					{
						num++;
					}
				}
				return num;
			}
		}

		internal Color[] Ramp(Color? from = null)
		{
			if (Auto)
			{
				Color val = ((UseSkin && from.HasValue) ? from.Value : Base);
				float num = default(float);
				float num2 = default(float);
				float num3 = default(float);
				Color.RGBToHSV(val, out num, out num2, out num3);
				Color val2 = Color.HSVToRGB(num, Mathf.Clamp01(num2 * 0.72f), Mathf.Clamp01(num3 * 1.3f + 0.18f));
				Color val3 = Color.HSVToRGB(num, Mathf.Clamp01(num2 * 1.12f), Mathf.Clamp01(num3 * 0.55f));
				return (Color[])(object)new Color[3] { val2, val, val3 };
			}
			int count = Count;
			if (count == 0)
			{
				return (Color[])(object)new Color[1] { Color.white };
			}
			Color[] array = (Color[])(object)new Color[count];
			int num4 = 0;
			for (int i = 0; i < 4; i++)
			{
				if (Colours[i].HasValue)
				{
					array[num4++] = Colours[i].Value;
				}
			}
			return array;
		}

		internal Color At(float t, Color? from = null)
		{
			Color[] array = Ramp(from);
			int num = array.Length;
			switch (num)
			{
			case 0:
				return Color.white;
			case 1:
				return array[0];
			default:
			{
				t -= Mathf.Floor(t);
				float num2 = t * (float)num;
				int num3 = Mathf.FloorToInt(num2) % num;
				int num4 = (num3 + 1) % num;
				return Color.Lerp(array[num3], array[num4], num2 - Mathf.Floor(num2));
			}
			}
		}
	}

	internal const int Stops = 4;

	internal static readonly Band Code;

	internal static readonly Band Room;

	internal static readonly Band Role;

	internal static readonly Band Names;

	internal static readonly Band Impostor;

	internal static readonly Band Shapeshifter;

	internal static readonly Band Phantom;

	internal static readonly Band Viper;

	internal static readonly Band Crewmate;

	internal static readonly Band Engineer;

	internal static readonly Band Scientist;

	internal static readonly Band Angel;

	internal static readonly Band Noisemaker;

	internal static readonly Band Tracker;

	internal static readonly Band Detective;

	internal static readonly Band Judge;

	internal const int Skins = 18;

	internal static readonly Band[] Skin;

	private static readonly string[] Every;

	private static readonly System.Collections.Generic.HashSet<TMP_Text> Painted;

	private static readonly System.Collections.Generic.HashSet<TMP_Text> PaintedNow;

	private static bool _toldLabels;

	private static bool _announced;

	private static string _pending;

	private static float _playAt;

	internal static bool MuteIntro;

	private const string OwnLabel = "EBAU Role";

	private const float IntenseSpeed = 2.5f;

	private static bool _intense;

	private static float _intenseRead;

	private static readonly string[] ColourProperties;

	private static readonly System.Collections.Generic.HashSet<string> GlowsDescribed;

	private static readonly string[] SkinNames;

	internal static bool Intense
	{
		get
		{
			if (Time.realtimeSinceStartup - _intenseRead < 1f)
			{
				return _intense;
			}
			_intenseRead = Time.realtimeSinceStartup;
			try
			{
				ConfigFile val = null;
				int intense;
				if (val != null && ((System.Collections.Generic.IDictionary<ConfigDefinition, ConfigEntryBase>)val).TryGetValue(new ConfigDefinition("Gradients", "Intense"), out ConfigEntryBase value))
				{
					object boxedValue = value.BoxedValue;
					intense = ((boxedValue is bool && (bool)boxedValue) ? 1 : 0);
				}
				else
				{
					intense = 0;
				}
				_intense = (byte)intense != 0;
			}
			catch
			{
				_intense = false;
			}
			return _intense;
		}
	}

	internal static Band Of(string what)
	{
		switch ((what ?? "").ToLowerInvariant())
		{
		case "code":
			return Code;
		case "room":
			return Room;
		case "role":
			return Role;
		case "names":
			return Names;
		case "imp":
			return Impostor;
		case "ss":
			return Shapeshifter;
		case "phantom":
			return Phantom;
		case "viper":
			return Viper;
		case "crew":
			return Crewmate;
		case "engineer":
			return Engineer;
		case "scientist":
			return Scientist;
		case "angel":
			return Angel;
		case "noise":
			return Noisemaker;
		case "tracker":
			return Tracker;
		case "detective":
			return Detective;
		case "judge":
			return Judge;
		default:
		{
			string text = (what ?? "").ToLowerInvariant();
			if (text.StartsWith("skin", StringComparison.Ordinal) && int.TryParse(text.Substring(4), out var result) && result >= 0 && result < 18)
			{
				return Skin[result];
			}
			return null;
		}
		}
	}

	private static Band[] NewSkins()
	{
		Band[] array = new Band[18];
		for (int i = 0; i < 18; i++)
		{
			array[i] = new Band();
		}
		return array;
	}

	private static string[] BuildEvery()
	{
		string[] array = new string[34]
		{
			"code", "room", "role", "names", "imp", "ss", "phantom", "viper", "crew", "engineer",
			"scientist", "angel", "noise", "tracker", "detective", "judge", null, null, null, null,
			null, null, null, null, null, null, null, null, null, null,
			null, null, null, null
		};
		for (int i = 0; i < 18; i++)
		{
			array[16 + i] = "skin" + i;
		}
		return array;
	}

	static Look()
	{
		Code = new Band();
		Room = new Band();
		Role = new Band();
		Names = new Band();
		Impostor = new Band();
		Shapeshifter = new Band();
		Phantom = new Band();
		Viper = new Band();
		Crewmate = new Band();
		Engineer = new Band();
		Scientist = new Band();
		Angel = new Band();
		Noisemaker = new Band();
		Tracker = new Band();
		Detective = new Band();
		Judge = new Band();
		Skin = NewSkins();
		Every = BuildEvery();
		Painted = new System.Collections.Generic.HashSet<TMP_Text>();
		PaintedNow = new System.Collections.Generic.HashSet<TMP_Text>();
		_intenseRead = -10f;
		ColourProperties = new string[5] { "_Color", "_TintColor", "_BaseColor", "_MainColor", "_GlowColor" };
		GlowsDescribed = new System.Collections.Generic.HashSet<string>();
		SkinNames = new string[18]
		{
			"Red", "Blue", "Green", "Pink", "Orange", "Yellow", "Black", "White", "Purple", "Brown",
			"Cyan", "Lime", "Maroon", "Rose", "Banana", "Gray", "Tan", "Coral"
		};
		Code.Colours[0] = new Color(1f, 0.25f, 0.4f);
		Code.Colours[1] = new Color(0.35f, 0.6f, 1f);
		Room.Colours[0] = new Color(0.4f, 1f, 0.7f);
		Room.Colours[1] = new Color(0.3f, 0.5f, 1f);
		Role.Colours[0] = new Color(1f, 0.3f, 0.3f);
		Role.Colours[1] = new Color(1f, 0.8f, 0.2f);
		Names.Colours[0] = new Color(0.8f, 0.4f, 1f);
		Names.Colours[1] = new Color(0.3f, 0.9f, 1f);
		Impostor.Colours[0] = new Color(1f, 0.15f, 0.2f);
		Impostor.Colours[1] = new Color(0.7f, 0f, 0.1f);
		Shapeshifter.Colours[0] = new Color(1f, 0.55f, 0.1f);
		Shapeshifter.Colours[1] = new Color(1f, 0.85f, 0.3f);
		Phantom.Colours[0] = new Color(0.6f, 0.3f, 1f);
		Phantom.Colours[1] = new Color(0.25f, 0.1f, 0.6f);
		Viper.Colours[0] = new Color(0.3f, 1f, 0.4f);
		Viper.Colours[1] = new Color(0.05f, 0.5f, 0.2f);
	}

	internal static void Tick()
	{
		try
		{
			PaintedNow.Clear();
			if ((Object)(object)MeetingHud.Instance != (Object)null)
			{
				Forget();
				return;
			}
			if ((MuteIntro || _pending != null) && (Object)(object)Object.FindObjectOfType<IntroCutscene>() == (Object)null)
			{
				MuteIntro = false;
				_pending = null;
			}
			if (Code.On || Room.On)
			{
				Lobby();
			}
			if ((Object)(object)ShipStatus.Instance != (Object)null)
			{
				Roles();
			}
			if (AnyNameBand())
			{
				Players();
			}
			Restore();
		}
		catch
		{
		}
	}

	internal static void Forget()
	{
		Painted.Clear();
		PaintedNow.Clear();
	}

	private static void Restore()
	{
		if (Painted.Count == 0)
		{
			return;
		}
		foreach (TMP_Text item in Painted)
		{
			if ((Object)(object)item == (Object)null || PaintedNow.Contains(item))
			{
				continue;
			}
			try
			{
				TMP_TextInfo textInfo = item.textInfo;
				if (textInfo == null)
				{
					continue;
				}
				Color32 val = (Color32)(((Graphic)item).color);
				for (int i = 0; i < textInfo.characterCount; i++)
				{
					TMP_CharacterInfo val2 = ((Il2CppArrayBase<TMP_CharacterInfo>)(object)textInfo.characterInfo)[i];
					if (!val2.isVisible)
					{
						continue;
					}
					Il2CppStructArray<Color32> colors = ((Il2CppArrayBase<TMP_MeshInfo>)(object)textInfo.meshInfo)[val2.materialReferenceIndex].colors32;
					if (colors != null && val2.vertexIndex + 3 < ((Il2CppArrayBase<Color32>)(object)colors).Length)
					{
						for (int j = 0; j < 4; j++)
						{
							((Il2CppArrayBase<Color32>)(object)colors)[val2.vertexIndex + j] = val;
						}
					}
				}
				item.UpdateVertexData((TMP_VertexDataUpdateFlags)16);
			}
			catch
			{
			}
		}
		Painted.Clear();
		foreach (TMP_Text item2 in PaintedNow)
		{
			Painted.Add(item2);
		}
	}

	private static bool AnyNameBand()
	{
		if (Names.On || Role.On || Impostor.On || Shapeshifter.On || Phantom.On || Viper.On)
		{
			return true;
		}
		for (int i = 0; i < 18; i++)
		{
			if (Skin[i].On)
			{
				return true;
			}
		}
		return false;
	}

	private static void Lobby()
	{
		if (Code.On && (Object)(object)ShipStatus.Instance == (Object)null)
		{
			GameStartManager val = (DestroyableSingleton<GameStartManager>.InstanceExists ? DestroyableSingleton<GameStartManager>.Instance : null);
			if ((Object)(object)val != (Object)null)
			{
				Paint((TMP_Text)(object)val.GameRoomNameCode, Code);
			}
		}
		object obj;
		if (!DestroyableSingleton<HudManager>.InstanceExists)
		{
			obj = null;
		}
		else
		{
			HudManager instance = DestroyableSingleton<HudManager>.Instance;
			obj = ((instance != null) ? instance.roomTracker : null);
		}
		RoomTracker val2 = (RoomTracker)obj;
		if ((Object)(object)val2 != (Object)null && Room.On && (Object)(object)val2.text != (Object)null)
		{
			try
			{
				((Graphic)val2.text).color = Room.At(Room.Speed * Time.realtimeSinceStartup);
			}
			catch
			{
			}
		}
	}

	private static void Roles()
	{
		IntroCutscene val = Object.FindObjectOfType<IntroCutscene>();
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		Band band = (((Object)(object)localPlayer == (Object)null) ? null : BandFor(localPlayer));
		if (!_announced)
		{
			_announced = true;
			string text = band?.Sound;
			if (!string.IsNullOrEmpty(text))
			{
				_pending = text;
				_playAt = Time.realtimeSinceStartup + Mathf.Max(0f, band.Delay);
				MuteIntro = true;
			}
		}
		if (_pending != null && Time.realtimeSinceStartup >= _playAt)
		{
			string pending = _pending;
			_pending = null;
			Sounds.Play(pending);
		}
		if ((Object)(object)localPlayer != (Object)null && (Object)(object)val.TeamTitle != (Object)null && ((Component)val.TeamTitle).gameObject.activeInHierarchy)
		{
			Band band2 = ((!IsImpostor(localPlayer)) ? (Crewmate.On ? Crewmate : null) : (Impostor.On ? Impostor : (Role.On ? Role : null)));
			if (band2 != null)
			{
				Paint((TMP_Text)(object)val.TeamTitle, band2);
			}
		}
		Band band3 = ((band != null && band.On) ? band : Role);
		if (band3.On && (Object)(object)val.RoleText != (Object)null && !string.IsNullOrEmpty(((TMP_Text)val.RoleText).text) && ((Component)val.RoleText).gameObject.activeInHierarchy)
		{
			Paint((TMP_Text)(object)val.RoleText, band3);
			Flatten(val, band3.At(0f));
		}
	}

	private static void Players()
	{
		Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
		if (allPlayerControls == null)
		{
			return;
		}
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		bool flag = (Object)(object)localPlayer != (Object)null && IsImpostor(localPlayer);
		for (int i = 0; i < allPlayerControls.Count; i++)
		{
			PlayerControl val = allPlayerControls[i];
			if ((Object)(object)val == (Object)null || (Object)(object)val.cosmetics == (Object)null)
			{
				continue;
			}
			TextMeshPro nameText = val.cosmetics.nameText;
			if ((Object)(object)nameText == (Object)null)
			{
				continue;
			}
			TextMeshPro colorBlindText = val.cosmetics.colorBlindText;
			TMP_Text val2 = RoleLabel((TMP_Text)(object)nameText);
			if ((Object)(object)localPlayer != (Object)null && val.PlayerId == localPlayer.PlayerId)
			{
				ReportLabels(localPlayer, (TMP_Text)(object)nameText);
			}
			Color? val3 = SkinColour(val);
			Band band = Pick(val, localPlayer, flag);
			if (band != null)
			{
				Paint((TMP_Text)(object)nameText, band, val3);
				if ((Object)(object)val2 != (Object)null)
				{
					Paint(val2, band, val3);
				}
			}
			if ((Object)(object)ShipStatus.Instance != (Object)null && (((Object)(object)localPlayer != (Object)null && val.PlayerId == localPlayer.PlayerId) || (flag && IsImpostor(val))))
			{
				string text = RoleName(val);
				if ((Object)(object)val2 != (Object)null && (Object)(object)localPlayer != (Object)null && val.PlayerId != localPlayer.PlayerId && text.Length > 0 && val2.text != text)
				{
					val2.text = text;
				}
				PaintMatching(((Component)val).transform, (TMP_Text)(object)nameText, text, BandFor(val), val3);
			}
			Transform val4 = nameText.transform.Find("EBAU Role");
			if ((Object)(object)val4 != (Object)null)
			{
				Object.Destroy((Object)(object)((Component)val4).gameObject);
			}
			Band band2 = SkinFor(val);
			if ((Object)(object)colorBlindText != (Object)null && band2 != null && band2.On)
			{
				string text2 = Strip(((TMP_Text)colorBlindText).text);
				if (((TMP_Text)colorBlindText).text != text2)
				{
					((TMP_Text)colorBlindText).text = text2;
				}
				Paint((TMP_Text)(object)colorBlindText, band2, val3);
			}
			if (band2 != null && band2.On)
			{
				PaintOtherBlind((TMP_Text)(object)nameText, val, band2, val3);
			}
		}
	}

	private static Band Pick(PlayerControl player, PlayerControl me, bool mine)
	{
		bool flag = (Object)(object)me != (Object)null && player.PlayerId == me.PlayerId;
		if ((Object)(object)ShipStatus.Instance != (Object)null && IsImpostor(player) && (flag || mine))
		{
			Band band = BandFor(player);
			if (band != null && band.On)
			{
				return band;
			}
			if (Role.On)
			{
				return Role;
			}
		}
		Band band2 = SkinFor(player);
		if (band2 != null && band2.On)
		{
			return band2;
		}
		if (!Names.On)
		{
			return null;
		}
		if (Names.MineOnly && ((Object)(object)me == (Object)null || player.PlayerId != me.PlayerId))
		{
			return null;
		}
		return Names;
	}

	private static Band BandFor(PlayerControl player)
	{
		try
		{
			NetworkedPlayerInfo data = player.Data;
			RoleTypes? obj;
			if (data == null)
			{
				obj = null;
			}
			else
			{
				RoleBehaviour role = data.Role;
				obj = ((role != null) ? new RoleTypes?(role.Role) : ((RoleTypes?)null));
			}
			RoleTypes? val = obj;
			if (!val.HasValue)
			{
				return null;
			}
			RoleTypes value = val.Value;
			return (int)value switch
			{
				5 => Shapeshifter, 
				9 => Phantom, 
				18 => Viper, 
				1 => Impostor, 
				0 => Crewmate, 
				3 => Engineer, 
				2 => Scientist, 
				4 => Angel, 
				8 => Noisemaker, 
				10 => Tracker, 
				12 => Detective, 
				19 => Judge, 
				_ => null, 
			};
		}
		catch
		{
			return null;
		}
	}

	private static TMP_Text RoleLabel(TMP_Text name)
	{
		try
		{
			Transform parent = name.transform.parent;
			if ((Object)(object)parent == (Object)null)
			{
				return null;
			}
			Il2CppArrayBase<TMP_Text> componentsInChildren = ((Component)parent).GetComponentsInChildren<TMP_Text>(false);
			if (componentsInChildren == null)
			{
				return null;
			}
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				TMP_Text val = componentsInChildren[i];
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val == (Object)(object)name) && ((Object)val).name.IndexOf("InfoText_Info", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return val;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	internal static void NewRound()
	{
		_toldLabels = false;
		_announced = false;
		MuteIntro = false;
		_pending = null;
		Forget();
	}

	private static void ReportLabels(PlayerControl me, TMP_Text name)
	{
		if (_toldLabels || !FarmConfig.LogDiagnostics.Value || (Object)(object)me == (Object)null || (Object)(object)name == (Object)null)
		{
			return;
		}
		bool flag2 = default(bool);
		try
		{
			Transform parent = name.transform.parent;
			if ((Object)(object)parent == (Object)null)
			{
				return;
			}
			Il2CppArrayBase<TMP_Text> componentsInChildren = ((Component)parent).GetComponentsInChildren<TMP_Text>(true);
			if (componentsInChildren == null)
			{
				return;
			}
			bool flag = false;
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				if ((Object)(object)componentsInChildren[i] != (Object)null && (Object)(object)componentsInChildren[i] != (Object)(object)name && ((Object)componentsInChildren[i]).name.IndexOf("InfoText", StringComparison.OrdinalIgnoreCase) >= 0 && !string.IsNullOrEmpty(componentsInChildren[i].text))
				{
					flag = true;
				}
			}
			if (!flag)
			{
				return;
			}
			_toldLabels = true;
			ManualLogSource logger = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(36, 1, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("LOOK: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(componentsInChildren.Length);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" label(s) over your own head -");
			}
			logger.LogInfo(val);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				TMP_Text val2 = componentsInChildren[j];
				if (!((Object)(object)val2 == (Object)null))
				{
					string text = (val2.text ?? "").Replace("\n", " / ");
					if (text.Length > 60)
					{
						text = text.Substring(0, 60) + "...";
					}
					ManualLogSource logger2 = FarmConfig.Logger;
					val = new BepInExInfoLogInterpolatedStringHandler(28, 4, out flag2);
					if (flag2)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("  [");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(j);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("] object '");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(((Object)val2).name);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' under '");
						BepInExInfoLogInterpolatedStringHandler obj = val;
						Transform parent2 = val2.transform.parent;
						((BepInExLogInterpolatedStringHandler)obj).AppendFormatted<string>((parent2 != null) ? ((Object)parent2).name : null);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' = \"");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("\"");
					}
					logger2.LogInfo(val);
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger3 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(33, 1, out flag2);
			if (flag2)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("LOOK: could not list the labels: ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex.Message);
			}
			logger3.LogWarning(val3);
		}
	}

	private static TMP_Text RoleLineFor(TMP_Text name)
	{
		try
		{
			Transform val = name.transform.Find("EBAU Role");
			if ((Object)(object)val != (Object)null)
			{
				return ((Component)val).GetComponent<TMP_Text>();
			}
			TMP_Text val2 = Object.Instantiate<TMP_Text>(name, name.transform);
			((Object)val2).name = "EBAU Role";
			Il2CppArrayBase<Transform> componentsInChildren = ((Component)val2).GetComponentsInChildren<Transform>(true);
			if (componentsInChildren != null)
			{
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					if ((Object)(object)componentsInChildren[i] != (Object)null && (Object)(object)componentsInChildren[i] != (Object)(object)val2.transform)
					{
						Object.Destroy((Object)(object)((Component)componentsInChildren[i]).gameObject);
					}
				}
			}
			val2.transform.localPosition = new Vector3(0f, -0.32f, 0f);
			val2.transform.localScale = Vector3.one;
			val2.fontSize = name.fontSize * 0.62f;
			val2.fontStyle = (FontStyles)1;
			val2.alignment = (TextAlignmentOptions)514;
			val2.richText = false;
			return val2;
		}
		catch
		{
			return null;
		}
	}

	private static string RoleName(PlayerControl player)
	{
		try
		{
			NetworkedPlayerInfo data = player.Data;
			RoleTypes? obj;
			if (data == null)
			{
				obj = null;
			}
			else
			{
				RoleBehaviour role = data.Role;
				obj = ((role != null) ? new RoleTypes?(role.Role) : ((RoleTypes?)null));
			}
			RoleTypes? val = obj;
			if (!val.HasValue)
			{
				return "";
			}
			RoleTypes value = val.Value;
			return (int)value switch
			{
				1 => "Impostor", 
				5 => "Shapeshifter", 
				9 => "Phantom", 
				18 => "Viper", 
				0 => "Crewmate", 
				3 => "Engineer", 
				2 => "Scientist", 
				4 => "Guardian Angel", 
				8 => "Noisemaker", 
				10 => "Tracker", 
				12 => "Detective", 
				19 => "Judge", 
				_ => "", 
			};
		}
		catch
		{
			return "";
		}
	}

	private static string Strip(string text)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0)
		{
			return text;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		bool flag = false;
		foreach (char c in text)
		{
			switch (c)
			{
			case '<':
				flag = true;
				continue;
			case '>':
				flag = false;
				continue;
			}
			if (!flag)
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	internal static Color Pulse(Color c, float phase)
	{
		float num = 0.42f * Mathf.Sin(phase * (float)Math.PI * 2f);
		Color result = ((num >= 0f) ? Color.Lerp(c, Color.white, num) : Color.Lerp(c, Color.black, 0f - num));
		result.a = c.a;
		return result;
	}

	private static void Glow(Renderer renderer, Color colour, string what)
	{
		if ((Object)(object)renderer == (Object)null)
		{
			return;
		}
		Material sharedMaterial = renderer.sharedMaterial;
		if ((Object)(object)sharedMaterial == (Object)null)
		{
			return;
		}
		MaterialPropertyBlock val = new MaterialPropertyBlock();
		renderer.GetPropertyBlock(val);
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		string[] colourProperties = ColourProperties;
		foreach (string text in colourProperties)
		{
			if (sharedMaterial.HasProperty(text))
			{
				float a = sharedMaterial.GetColor(text).a;
				val.SetColor(text, new Color(colour.r, colour.g, colour.b, a));
				list.Add(text);
			}
		}
		renderer.SetPropertyBlock(val);
		if (GlowsDescribed.Add(what))
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(43, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Role screen ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(what);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": shader '");
				Shader shader = sharedMaterial.shader;
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>((shader != null) ? ((Object)shader).name : null);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("', coloured through ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>((list.Count > 0) ? string.Join(", ", list) : "NOTHING - no colour property found");
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
			}
			logger.LogInfo(val2);
		}
	}

	private static void Flatten(IntroCutscene intro, Color colour)
	{
		try
		{
			Glow((Renderer)(object)intro.BackgroundBar, colour, "bar");
			Glow((Renderer)(object)intro.Foreground, colour, "light");
		}
		catch
		{
		}
		try
		{
			if ((Object)(object)intro.RoleBlurbText != (Object)null)
			{
				((Graphic)intro.RoleBlurbText).color = colour;
			}
		}
		catch
		{
		}
		try
		{
			if ((Object)(object)intro.ImpostorText != (Object)null)
			{
				((Graphic)intro.ImpostorText).color = colour;
			}
		}
		catch
		{
		}
		try
		{
			if ((Object)(object)intro.YouAreText != (Object)null)
			{
				((Graphic)intro.YouAreText).color = colour;
			}
		}
		catch
		{
		}
	}

	private static bool Says(string text, string word)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		string text2 = text.Trim();
		if (text2.Length < word.Length)
		{
			return false;
		}
		if (string.Compare(text2, 0, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) != 0)
		{
			return false;
		}
		if (text2.Length == word.Length)
		{
			return true;
		}
		return !char.IsLetter(text2[word.Length]);
	}

	private static void PaintOtherBlind(TMP_Text name, PlayerControl player, Band band, Color? from)
	{
		try
		{
			NetworkedPlayerInfo data = player.Data;
			NetworkedPlayerInfo.PlayerOutfit val = ((data != null) ? data.DefaultOutfit : null);
			if (val != null)
			{
				int colorId = val.ColorId;
				if (colorId >= 0 && colorId < SkinNames.Length)
				{
					PaintMatching(((Component)player).transform, name, SkinNames[colorId], band, from);
				}
			}
		}
		catch
		{
		}
	}

	private static void PaintMatching(Transform root, TMP_Text name, string word, Band band, Color? from)
	{
		if (band == null || !band.On || (Object)(object)root == (Object)null || string.IsNullOrEmpty(word))
		{
			return;
		}
		try
		{
			Il2CppArrayBase<TMP_Text> componentsInChildren = ((Component)root).GetComponentsInChildren<TMP_Text>(false);
			if (componentsInChildren == null)
			{
				return;
			}
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				TMP_Text val = componentsInChildren[i];
				if ((Object)(object)val == (Object)null || (Object)(object)val == (Object)(object)name)
				{
					continue;
				}
				string text = Strip(val.text);
				if (Says(text, word))
				{
					if (val.text != text)
					{
						val.text = text;
					}
					Paint(val, band, from);
				}
			}
		}
		catch
		{
		}
	}

	private static Color? SkinColour(PlayerControl player)
	{
		try
		{
			NetworkedPlayerInfo data = player.Data;
			NetworkedPlayerInfo.PlayerOutfit val = ((data != null) ? data.DefaultOutfit : null);
			if (val == null)
			{
				return null;
			}
			int colorId = val.ColorId;
			if (colorId < 0 || colorId >= ((Il2CppArrayBase<Color32>)(object)Palette.PlayerColors).Length)
			{
				return null;
			}
			return (Color32)(((Il2CppArrayBase<Color32>)(object)Palette.PlayerColors)[colorId]);
		}
		catch
		{
			return null;
		}
	}

	private static Band SkinFor(PlayerControl player)
	{
		try
		{
			NetworkedPlayerInfo data = player.Data;
			NetworkedPlayerInfo.PlayerOutfit val = ((data != null) ? data.DefaultOutfit : null);
			if (val == null)
			{
				return null;
			}
			int colorId = val.ColorId;
			return (colorId >= 0 && colorId < 18) ? Skin[colorId] : null;
		}
		catch
		{
			return null;
		}
	}

	private static bool IsImpostor(PlayerControl player)
	{
		try
		{
			NetworkedPlayerInfo data = player.Data;
			RoleBehaviour val = ((data != null) ? data.Role : null);
			return (Object)(object)val != (Object)null && val.IsImpostor;
		}
		catch
		{
			return false;
		}
	}

	private static void Paint(TMP_Text text, Band band, Color? from = null)
	{
		if ((Object)(object)text == (Object)null || band == null || !band.On || (!band.Auto && band.Count == 0) || string.IsNullOrEmpty(text.text))
		{
			return;
		}
		text.enableVertexGradient = false;
		text.ForceMeshUpdate(false, false);
		TMP_TextInfo textInfo = text.textInfo;
		if (textInfo == null || textInfo.characterCount == 0)
		{
			return;
		}
		bool intense = Intense;
		float num = band.Speed * (intense ? 2.5f : 1f) * Time.realtimeSinceStartup;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		for (int i = 0; i < textInfo.characterCount; i++)
		{
			TMP_CharacterInfo val = ((Il2CppArrayBase<TMP_CharacterInfo>)(object)textInfo.characterInfo)[i];
			if (val.isVisible)
			{
				if (val.bottomLeft.x < num2)
				{
					num2 = val.bottomLeft.x;
				}
				if (val.topRight.x > num3)
				{
					num3 = val.topRight.x;
				}
			}
		}
		float num4 = num3 - num2;
		if (num4 <= 0f)
		{
			num4 = 1f;
		}
		for (int j = 0; j < textInfo.characterCount; j++)
		{
			TMP_CharacterInfo val2 = ((Il2CppArrayBase<TMP_CharacterInfo>)(object)textInfo.characterInfo)[j];
			if (!val2.isVisible)
			{
				continue;
			}
			TMP_MeshInfo val3 = ((Il2CppArrayBase<TMP_MeshInfo>)(object)textInfo.meshInfo)[val2.materialReferenceIndex];
			int vertexIndex = val2.vertexIndex;
			Il2CppStructArray<Color32> colors = val3.colors32;
			if (colors == null || vertexIndex + 3 >= ((Il2CppArrayBase<Color32>)(object)colors).Length)
			{
				continue;
			}
			Il2CppStructArray<Vector3> vertices = val3.vertices;
			for (int k = 0; k < 4; k++)
			{
				float num5 = 0f;
				if (!band.Cycle && vertices != null && vertexIndex + k < ((Il2CppArrayBase<Vector3>)(object)vertices).Length)
				{
					num5 = (((Il2CppArrayBase<Vector3>)(object)vertices)[vertexIndex + k].x - num2) / num4;
				}
				Color val4 = band.At(num5 * band.Spread + num, from);
				if (intense)
				{
					val4 = Pulse(val4, num5 * band.Spread + num * 1.5f);
				}
				((Il2CppArrayBase<Color32>)(object)colors)[vertexIndex + k] = (Color32)(val4);
			}
		}
		text.UpdateVertexData((TMP_VertexDataUpdateFlags)16);
		PaintedNow.Add(text);
	}

	internal static void Set(string arg)
	{
		string[] array = (arg ?? "").Split(' ');
		if (array.Length < 3)
		{
			return;
		}
		Band band = Of(array[0]);
		if (band == null)
		{
			return;
		}
		string text = array[1].ToLowerInvariant();
		switch (text)
		{
		case "sound":
			band.Sound = ((array[2] == "-") ? "" : array[2]);
			Save();
			return;
		case "base":
		{
			Color? val = Parse(array[2]);
			if (val.HasValue)
			{
				band.Base = val.Value;
			}
			Save();
			return;
		}
		case "colour":
		case "color":
		{
			if (array.Length >= 4 && int.TryParse(array[2], out var result) && result >= 0 && result < 4)
			{
				band.Colours[result] = Parse(array[3]);
				Save();
			}
			return;
		}
		}
		if (!float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || text == null)
		{
			return;
		}
		switch (text.Length)
		{
		default:
			return;
		case 5:
			switch (text[0])
			{
			default:
				return;
			case 's':
				if (!(text == "speed"))
				{
					return;
				}
				band.Speed = Mathf.Clamp(result2, -4f, 4f);
				break;
			case 'c':
				if (!(text == "cycle"))
				{
					return;
				}
				band.Cycle = result2 >= 0.5f;
				break;
			case 'd':
				if (!(text == "delay"))
				{
					return;
				}
				band.Delay = Mathf.Clamp(result2, 0f, 15f);
				break;
			}
			break;
		case 4:
			switch (text[0])
			{
			default:
				return;
			case 'm':
				if (!(text == "mine"))
				{
					return;
				}
				band.MineOnly = result2 >= 0.5f;
				break;
			case 'a':
				if (!(text == "auto"))
				{
					return;
				}
				band.Auto = result2 >= 0.5f;
				break;
			}
			break;
		case 2:
			if (!(text == "on"))
			{
				return;
			}
			band.On = result2 >= 0.5f;
			break;
		case 6:
			if (!(text == "spread"))
			{
				return;
			}
			band.Spread = Mathf.Clamp(result2, 0.05f, 4f);
			break;
		case 7:
			if (!(text == "useskin"))
			{
				return;
			}
			band.UseSkin = result2 >= 0.5f;
			break;
		case 3:
			return;
		}
		Save();
	}

	private static Color? Parse(string hex)
	{
		hex = (hex ?? "").TrimStart('#');
		if (hex.Length != 6)
		{
			return null;
		}
		try
		{
			float num = (float)Convert.ToInt32(hex.Substring(0, 2), 16) / 255f;
			float num2 = (float)Convert.ToInt32(hex.Substring(2, 2), 16) / 255f;
			float num3 = (float)Convert.ToInt32(hex.Substring(4, 2), 16) / 255f;
			return new Color(num, num2, num3);
		}
		catch
		{
			return null;
		}
	}

	private static string Hex(Color colour)
	{
		return Hex((Color?)colour);
	}

	private static string Hex(Color? colour)
	{
		if (!colour.HasValue)
		{
			return "-";
		}
		Color value = colour.Value;
		return $"{Mathf.RoundToInt(value.r * 255f):X2}{Mathf.RoundToInt(value.g * 255f):X2}{Mathf.RoundToInt(value.b * 255f):X2}";
	}

	internal static void Save()
	{
		FarmConfig.LookSettings.Value = Report();
	}

	internal static void Load()
	{
		string text = FarmConfig.LookSettings?.Value ?? "";
		if (text.Length == 0)
		{
			return;
		}
		string[] array = text.Split(';');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(',');
			if (array2.Length < 9)
			{
				continue;
			}
			Band band = Of(array2[0]);
			if (band == null)
			{
				continue;
			}
			band.On = array2[1] == "1";
			band.Speed = Num(array2[2], 0.35f);
			band.Spread = Num(array2[3], 1f);
			band.MineOnly = array2[4] == "1";
			if (array2.Length >= 11)
			{
				band.Auto = array2[9] == "1";
				Color? val = Parse(array2[10]);
				if (val.HasValue)
				{
					band.Base = val.Value;
				}
				if (array2.Length >= 12)
				{
					band.UseSkin = array2[11] == "1";
				}
				if (array2.Length >= 13)
				{
					band.Cycle = array2[12] == "1";
				}
				if (array2.Length >= 14)
				{
					band.Sound = ((array2[13] == "-") ? "" : array2[13]);
				}
				if (array2.Length >= 15)
				{
					band.Delay = Num(array2[14], 0f);
				}
			}
			for (int j = 0; j < 4; j++)
			{
				band.Colours[j] = Parse(array2[5 + j]);
			}
		}
	}

	private static string Write(string name, Band band)
	{
		return string.Join(",", name, band.On ? "1" : "0", Json.Num(band.Speed), Json.Num(band.Spread), band.MineOnly ? "1" : "0", Hex(band.Colours[0]), Hex(band.Colours[1]), Hex(band.Colours[2]), Hex(band.Colours[3]), band.Auto ? "1" : "0", Hex(band.Base), band.UseSkin ? "1" : "0", band.Cycle ? "1" : "0", string.IsNullOrEmpty(band.Sound) ? "-" : band.Sound, Json.Num(band.Delay));
	}

	internal static string Report()
	{
		string[] array = new string[Every.Length];
		for (int i = 0; i < Every.Length; i++)
		{
			array[i] = Write(Every[i], Of(Every[i]));
		}
		return string.Join(";", array);
	}

	private static float Num(string text, float fallback)
	{
		if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return fallback;
		}
		return result;
	}
}
