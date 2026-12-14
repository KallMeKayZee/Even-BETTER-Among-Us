#nullable disable
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(StringOption), "UpdateValue")]
internal static class UltraLabel
{
	internal static void Refresh(StringOption option)
	{
		try
		{
			if (!((Object)(object)option == (Object)null) && (int)((OptionBehaviour)option).Title == 141 && Ultra.On && option.Value >= 2 && (Object)(object)option.ValueText != (Object)null)
			{
				((TMP_Text)option.ValueText).text = "Ultra";
			}
		}
		catch
		{
		}
	}

	[HarmonyPostfix]
	public static void Postfix(StringOption __instance)
	{
		Refresh(__instance);
	}
}
