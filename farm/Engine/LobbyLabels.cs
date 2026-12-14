#nullable disable
using Il2CppSystem.Collections.Generic;
using InnerNet;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterAmongUs.Farm;

internal static class LobbyLabels
{
	private const string LabelName = "InfoText_T_TMP";

	private static readonly Vector3 Lift = new Vector3(0f, 0.2f, 0f);

	private static float _next;

	private static bool _shown;

	internal static void Tick()
	{
		try
		{
			if (Time.unscaledTime < _next)
			{
				return;
			}
			_next = Time.unscaledTime + 0.15f;
			if (LeavePenaltyPatch.OtherHasIt)
			{
				return;
			}
			List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			if (allPlayerControls == null)
			{
				return;
			}
			bool flag = (Object)(object)LobbyBehaviour.Instance != (Object)null && (Object)(object)ShipStatus.Instance == (Object)null;
			if (!flag && !_shown)
			{
				return;
			}
			_shown = flag;
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				try
				{
					PlayerControl val = allPlayerControls[i];
					if (!((Object)(object)val == (Object)null) && !((Object)(object)val.Data == (Object)null) && !((Object)(object)val.cosmetics == (Object)null))
					{
						TextMeshPro nameText = val.cosmetics.nameText;
						if (!((Object)(object)nameText == (Object)null))
						{
							Show(nameText, flag ? Line(val) : "");
						}
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private static string Line(PlayerControl player)
	{
		uint value = player.Data.PlayerLevel + 1;
		string text = Platform(player);
		if (text.Length == 0)
		{
			return $"<color=#ffd829>Lv {value}</color>";
		}
		return $"<color=#9e9e9e>{text}</color> - <color=#ffd829>Lv {value}</color>";
	}

	private static string Platform(PlayerControl player)
	{
		try
		{
			ClientData val = (((Object)(object)AmongUsClient.Instance == (Object)null) ? null : ((InnerNetClient)AmongUsClient.Instance).GetClientFromCharacter(player));
			if (val == null || val.PlatformData == null)
			{
				return "";
			}
			Platforms platform = val.PlatformData.Platform;
			return ((int)platform - 1) switch
			{
				1 => "Steam", 
				0 => "Epic", 
				3 => "Microsoft Store", 
				2 => "Mac", 
				4 => "Itch.io", 
				8 => "Xbox", 
				9 => "PlayStation", 
				7 => "Switch", 
				6 => "Android", 
				5 => "iPhone", 
				_ => "", 
			};
		}
		catch
		{
			return "";
		}
	}

	private static void Show(TextMeshPro name, string text)
	{
		Transform parent = name.transform.parent;
		if ((Object)(object)parent == (Object)null)
		{
			return;
		}
		Transform val = parent.Find("InfoText_T_TMP");
		TextMeshPro val2 = (((Object)(object)val == (Object)null) ? null : ((Component)val).GetComponent<TextMeshPro>());
		if ((Object)(object)val2 == (Object)null)
		{
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			val2 = Object.Instantiate<TextMeshPro>(name, parent);
			((Object)val2).name = "InfoText_T_TMP";
			for (int num = val2.transform.childCount - 1; num >= 0; num--)
			{
				Object.Destroy((Object)(object)((Component)val2.transform.GetChild(num)).gameObject);
			}
			val2.transform.localPosition = name.transform.localPosition;
			Transform transform = val2.transform;
			transform.position += Lift;
			((TMP_Text)val2).enableAutoSizing = false;
			((TMP_Text)val2).fontSize = 1.3f;
			((TMP_Text)val2).text = "";
		}
		if (((TMP_Text)val2).text != text)
		{
			((TMP_Text)val2).text = text;
		}
		Color white = Color.white;
		white.a = ((Graphic)name).color.a;
		if (((Graphic)val2).color != white)
		{
			((Graphic)val2).color = white;
		}
		if (((Behaviour)val2).enabled != ((Behaviour)name).enabled)
		{
			((Behaviour)val2).enabled = ((Behaviour)name).enabled;
		}
	}
}
