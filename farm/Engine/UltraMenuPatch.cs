#nullable disable
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(GameSettingMenu), "Update")]
internal static class UltraMenuPatch
{
	private static float _next;

	[HarmonyPostfix]
	public static void Postfix()
	{
		try
		{
			if (!Ultra.On || Lock.Locked || Time.time < _next)
			{
				return;
			}
			_next = Time.time + 0.25f;
			Il2CppArrayBase<StringOption> val = Object.FindObjectsOfType<StringOption>();
			if (val != null)
			{
				for (int i = 0; i < val.Length; i++)
				{
					UltraLabel.Refresh(val[i]);
				}
			}
		}
		catch
		{
		}
	}
}
