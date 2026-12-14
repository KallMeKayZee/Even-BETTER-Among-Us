#nullable disable
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace BetterAmongUs.Farm;

[HarmonyPatch]
internal static class SoloQuietEffectPatch
{
	public static IEnumerable<MethodBase> TargetMethods()
	{
		return (from m in AccessTools.GetDeclaredMethods(typeof(SoundManager))
			where m.Name == "PlaySound" && m.ReturnType == typeof(AudioSource)
			select m).Cast<MethodBase>();
	}

	[HarmonyPostfix]
	public static void Postfix(AudioSource __result)
	{
		try
		{
			if ((Object)(object)__result == (Object)null)
			{
				return;
			}
			if (FarmConfig.MuteJoinSound.Value && !Lock.Inert)
			{
				LobbyBehaviour instance = LobbyBehaviour.Instance;
				AudioClip clip = __result.clip;
				if ((Object)(object)instance != (Object)null && (Object)(object)clip != (Object)null && (Object)(object)instance.SpawnSound != (Object)null && ((Il2CppObjectBase)clip).Pointer == ((Il2CppObjectBase)instance.SpawnSound).Pointer)
				{
					__result.volume = 0f;
					__result.Stop();
					return;
				}
			}
			if (!Sounds.Ours && Sounds.Muted(__result.clip))
			{
				__result.volume = 0f;
			}
			else if (Look.MuteIntro && !Sounds.Ours)
			{
				__result.volume = 0f;
				__result.Stop();
			}
			else if (SoloHideEffectPatch.Playing && FarmConfig.SoloQuietEffect.Value)
			{
				__result.volume = 0f;
				__result.Stop();
			}
		}
		catch
		{
		}
	}
}
