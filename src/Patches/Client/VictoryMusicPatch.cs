using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Data.Config;
using HarmonyLib;
using System.Collections;
using UnityEngine;

namespace BetterAmongUs.Patches.Client;

/// <summary>
/// The victory and defeat music on the end screen is moved from the Music volume to the SFX volume,
/// and can be turned off with "Play Victory Music" in Better Options.
/// </summary>
[HarmonyPatch]
internal static class VictoryMusicPatch
{
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.Start))]
    [HarmonyPostfix]
    private static void EndGameManager_Start_Postfix(EndGameManager __instance)
    {
        __instance.StartCoroutine(CoWatch(__instance));
    }

    // The music can start a moment after the screen opens, so it is looked for for a while
    private static IEnumerator CoWatch(EndGameManager manager)
    {
        var handled = new HashSet<int>();

        for (float waited = 0f; waited < 15f; waited += 0.1f)
        {
            if (manager == null)
                yield break;

            try
            {
                Apply(manager, handled);
            }
            catch (Exception ex)
            {
                BAUPlugin.Logger.Error(ex, "VictoryMusic");
                yield break;
            }

            yield return new WaitForSeconds(0.1f);
        }
    }

    private static void Apply(EndGameManager manager, HashSet<int> handled)
    {
        var sound = SoundManager.instance;
        if (sound == null)
            return;

        foreach (var source in UnityEngine.Object.FindObjectsOfType<AudioSource>())
        {
            if (source == null || source.clip == null || !IsStinger(manager, source.clip))
                continue;

            if (!BAUConfigs.PlayVictoryMusic.Value)
            {
                if (source.isPlaying)
                    source.Stop();
                continue;
            }

            if (!handled.Add(source.GetInstanceID()))
                continue;

            // Play it through the SFX channel at full volume, so the SFX slider controls it
            source.outputAudioMixerGroup = sound.sfxMixer;
            source.volume = 1f;
        }
    }

    private static bool IsStinger(EndGameManager manager, AudioClip clip)
    {
        return (manager.CrewStinger != null && clip == manager.CrewStinger)
            || (manager.ImpostorStinger != null && clip == manager.ImpostorStinger)
            || (manager.DisconnectStinger != null && clip == manager.DisconnectStinger);
    }
}
