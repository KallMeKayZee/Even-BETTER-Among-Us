#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Hud
{
	private static bool _tidied;

	private static float _leftRoundAt = -1f;

	private static bool _wasInRound;

	private const float Window = 4f;

	internal static void Nudge()
	{
		if (!((Object)(object)ShipStatus.Instance != (Object)null))
		{
			_leftRoundAt = Time.time;
			_tidied = false;
		}
	}

	internal static void NewRound()
	{
		_tidied = false;
	}

	internal static void Tick()
	{
		bool flag = default(bool);
		try
		{
			if (!FarmConfig.TidyLobbyHud.Value)
			{
				return;
			}
			if ((Object)(object)ShipStatus.Instance != (Object)null)
			{
				_tidied = false;
				_wasInRound = true;
				return;
			}
			if (_wasInRound)
			{
				_wasInRound = false;
				_leftRoundAt = Time.time;
			}
			if (_leftRoundAt < 0f || Time.time - _leftRoundAt > 4f || (Object)(object)LobbyBehaviour.Instance == (Object)null || !DestroyableSingleton<HudManager>.InstanceExists)
			{
				return;
			}
			HudManager instance = DestroyableSingleton<HudManager>.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return;
			}
			int num = 0;
			num += Hide((ActionButton)(object)instance.SabotageButton);
			num += Hide((ActionButton)(object)instance.ReportButton);
			num += Hide((ActionButton)(object)instance.ImpostorVentButton);
			num += Hide((ActionButton)(object)instance.AbilityButton);
			num += Hide((ActionButton)(object)instance.SecondaryAbilityButton);
			num += Hide((ActionButton)(object)instance.KillButton);
			num += Hide((ActionButton)(object)instance.PetButton);
			try
			{
				TaskPanelBehaviour taskPanel = instance.TaskPanel;
				if ((Object)(object)taskPanel != (Object)null && ((Component)taskPanel).gameObject.activeSelf)
				{
					((Component)taskPanel).gameObject.SetActive(false);
					num++;
				}
			}
			catch
			{
			}
			if (num > 0 && !_tidied)
			{
				_tidied = true;
				ManualLogSource logger = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(55, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Tidied ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" in-game button(s) left showing outside a round.");
				}
				logger.LogInfo(val);
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(30, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not tidy the lobby HUD: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val2);
		}
	}

	private static int Hide(ActionButton button)
	{
		try
		{
			if ((Object)(object)button == (Object)null)
			{
				return 0;
			}
			bool num = (Object)(object)((Component)button).gameObject != (Object)null && ((Component)button).gameObject.active;
			button.ToggleVisible(false);
			return num ? 1 : 0;
		}
		catch
		{
			return 0;
		}
	}
}
