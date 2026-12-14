#nullable disable
using System;
using System.Collections;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP.Utils;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Next
{
	internal static int Advanced;

	private const float NavigationGrace = 2f;

	private static EndGameManager _showing;

	private static EndGameManager _started;

	internal static IEnumerator Advance(EndGameManager manager, bool force = false)
	{
		bool fast = Fast.On(1);
		float num = (fast ? 0f : Mathf.Max(0f, (float)FarmConfig.AutoNextDelayMs.Value / 1000f));
		if (num > 0f)
		{
			yield return (object)new WaitForSeconds(num);
		}
		else
		{
			yield return null;
		}
		if ((Object)(object)manager == (Object)null)
		{
			yield break;
		}
		if ((!force && !FarmConfig.AutoNext.Value) || Lock.Locked)
		{
			FarmConfig.Logger.LogInfo((object)(Lock.Locked ? "Auto-next: stood down during the end-screen wait - this is not your lobby." : "Auto-next: stood down during the end-screen wait - the switch was turned off."));
			yield break;
		}
		EndGameNavigation navigation = manager.Navigation;
		float waited = 0f;
		while ((Object)(object)navigation == (Object)null && waited < 2f)
		{
			yield return (object)new WaitForSeconds(0.1f);
			if ((Object)(object)manager == (Object)null)
			{
				yield break;
			}
			navigation = manager.Navigation;
			waited += 0.1f;
		}
		if ((Object)(object)navigation == (Object)null)
		{
			FarmConfig.Logger.LogWarning((object)("Auto-next: the end screen still had no navigation after " + Json.Num(2f) + "s - pressing nothing. If the end-screen wait is set very low, raise it."));
			yield break;
		}
		bool flag = default(bool);
		try
		{
			GameObject continueButton = navigation.ContinueButton;
			if ((Object)(object)continueButton != (Object)null && continueButton.active)
			{
				PassiveButton component = continueButton.GetComponent<PassiveButton>();
				if ((Object)(object)component != (Object)null)
				{
					((PassiveUiElement)component).ReceiveClickDown();
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(37, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Auto-next: could not press continue: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
		yield return (object)new WaitForSeconds(fast ? 0.05f : 0.35f);
		if ((Object)(object)manager == (Object)null || (!force && !FarmConfig.AutoNext.Value) || Lock.Locked)
		{
			yield break;
		}
		try
		{
			navigation.NextGame();
			Advanced++;
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(45, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Auto-next: back to the lobby (");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Advanced);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" this session).");
			}
			logger2.LogInfo(val2);
		}
		catch (Exception ex2)
		{
			ManualLogSource logger3 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(42, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Auto-next: could not return to the lobby: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex2.Message);
			}
			logger3.LogWarning(val);
		}
	}

	internal static void Showing(EndGameManager manager)
	{
		_showing = manager;
	}

	internal static void NewRound()
	{
		_showing = null;
		_started = null;
	}

	internal static void Resume()
	{
		try
		{
			if (!FarmConfig.AutoNext.Value)
			{
				return;
			}
			EndGameManager val = _showing;
			if ((Object)(object)val == (Object)null)
			{
				try
				{
					val = Object.FindObjectOfType<EndGameManager>();
				}
				catch
				{
					val = null;
				}
				if ((Object)(object)val == (Object)null)
				{
					FarmConfig.Logger.LogInfo((object)"Auto-next switched on - no end screen is showing, so the next one will be clicked through as it appears.");
					return;
				}
				FarmConfig.Logger.LogInfo((object)"Auto-next switched on - the end screen was not on record but is in the scene; using it.");
				_showing = val;
			}
			if (_started == val)
			{
				FarmConfig.Logger.LogInfo((object)"Auto-next switched on - this end screen has already been clicked through.");
				return;
			}
			FarmConfig.Logger.LogInfo((object)"Auto-next switched on with a finished round already on the end screen - clicking through now rather than waiting for the next round.");
			Begin(val);
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(57, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Auto-next: could not pick up the screen already showing: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val2);
		}
	}

	internal static void Once()
	{
		try
		{
			EndGameManager showing = _showing;
			if ((Object)(object)showing == (Object)null)
			{
				FarmConfig.Logger.LogInfo((object)"Next once: no end screen is showing.");
			}
			else if (_started != showing && !Window.Missing && !Lock.Locked)
			{
				_started = showing;
				MonoBehaviourExtensions.StartCoroutine((MonoBehaviour)(object)showing, Advance(showing, force: true));
				FarmConfig.Logger.LogInfo((object)"Next once: clicking through the end screen.");
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(28, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Next once: could not start: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}

	internal static void Begin(EndGameManager manager)
	{
		try
		{
			if (FarmConfig.AutoNext.Value && !Lock.Inert && !((Object)(object)manager == (Object)null) && _started != manager)
			{
				if (Window.Missing)
				{
					FarmConfig.Logger.LogInfo((object)"Auto-next: not clicking through - the Auto Farm menu is closed.");
					return;
				}
				if (Lock.Locked)
				{
					FarmConfig.Logger.LogInfo((object)"Auto-next: not clicking through - this is not your lobby.");
					return;
				}
				_started = manager;
				MonoBehaviourExtensions.StartCoroutine((MonoBehaviour)(object)manager, Advance(manager));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(28, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Auto-next: could not start: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}
}
