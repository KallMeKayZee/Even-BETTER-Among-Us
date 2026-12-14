#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(ModManager), "LateUpdate")]
internal static class MenuTickPatch
{
	private static bool _stalled;

	private static float _lookedAt;

	private static bool _hudPresent;

	[HarmonyPostfix]
	public static void Postfix()
	{
		try
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			Fast.Tick();
			GameLog.Tick();
			Adaptive.Tick();
			ShownLevel.Tick();
			Playstation.Tick();
			Dump.Tick();
			Dump.CrewTick();
			StartGuard.Tick();
			// Name labels come from EBAU itself (platform and level), so the engine draws none

			bool num = TickPatch.Beat > 0f;
			Launcher.Hotkey(num);
			if (num)
			{
				LevelRestore.Tick();
			}
			Routine.Tick();
			Link.ApplyCommands();
			if (!LookPaintPatch.Alive)
			{
				Look.Tick();
			}
			if (TickPatch.Beat > 0f)
			{
				if (realtimeSinceStartup - _lookedAt >= 1f)
				{
					_lookedAt = realtimeSinceStartup;
					_hudPresent = DestroyableSingleton<HudManager>.InstanceExists && (Object)(object)DestroyableSingleton<HudManager>.Instance != (Object)null;
				}
				if (_hudPresent)
				{
					if (!(realtimeSinceStartup - TickPatch.Beat < 2f))
					{
						if (!_stalled)
						{
							_stalled = true;
							FarmConfig.Logger.LogError((object)"The game's HUD loop is throwing, so the Auto Farm's tick is not running at all - nothing is counted, nothing is pressed, and the menu is showing the last frame it got. This is not the farm: something else patched HudManager.Update and is failing there every frame. Check the exceptions above this line for the name.");
						}
						Farm.Hold = "the game's HUD loop is throwing - another mod is failing every frame, so nothing here can run";
					}
					return;
				}
			}
			_stalled = false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(18, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Menu tick failed: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}
}
