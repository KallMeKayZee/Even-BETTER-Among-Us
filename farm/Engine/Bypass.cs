#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Bypass
{
	private static bool _seenUp;

	private static bool _wasHeld;

	private static bool _warnedUnfocused;

	internal static void NewRound()
	{
		_seenUp = false;
		_wasHeld = false;
		_warnedUnfocused = false;
	}

	internal static void Tick()
	{
		try
		{
			KeyCode value = FarmConfig.BypassKey.Value;
			if ((int)value == 0)
			{
				_seenUp = false;
				_wasHeld = false;
			}
			else if (!Background.Focused)
			{
				_seenUp = false;
				_wasHeld = false;
			}
			else if (!Input.GetKey(value))
			{
				_seenUp = true;
				_wasHeld = false;
			}
			else
			{
				_wasHeld = _seenUp;
			}
		}
		catch (Exception ex)
		{
			_seenUp = false;
			_wasHeld = false;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(64, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Could not read the bypass key, so the bypass is off this frame: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}

	internal static bool Open(out string why)
	{
		if (CommsSabotaged())
		{
			why = "comms sabotaged";
			return true;
		}
		if (Held())
		{
			why = ((object)FarmConfig.BypassKey.Value/*cast due to .constrained prefix*/).ToString() + " held, game focused";
			return true;
		}
		why = "";
		return false;
	}

	internal static bool CommsSabotaged()
	{
		try
		{
			if (!FarmConfig.CommsBypass.Value)
			{
				return false;
			}
			ShipStatus instance = ShipStatus.Instance;
			if ((Object)(object)instance == (Object)null || instance.Systems == null)
			{
				return false;
			}
			if (!instance.Systems.ContainsKey((SystemTypes)14))
			{
				return false;
			}
			ISystemType val = instance.Systems[(SystemTypes)14];
			if (val == null)
			{
				return false;
			}
			HudOverrideSystemType val2 = ((Il2CppObjectBase)val).TryCast<HudOverrideSystemType>();
			if (val2 != null)
			{
				return val2.IsActive;
			}
			HqHudSystemType val3 = ((Il2CppObjectBase)val).TryCast<HqHudSystemType>();
			if (val3 != null)
			{
				return val3.IsActive;
			}
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val4 = new BepInExWarningLogInterpolatedStringHandler(61, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val4).AppendLiteral("Could not read the comms system, so the comms bypass is off: ");
				((BepInExLogInterpolatedStringHandler)val4).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val4);
			return false;
		}
	}

	internal static bool Held()
	{
		if (_wasHeld)
		{
			return true;
		}
		try
		{
			KeyCode value = FarmConfig.BypassKey.Value;
			if ((int)value == 0)
			{
				return false;
			}
			if (!Background.Focused && Input.GetKey(value) && !_warnedUnfocused)
			{
				_warnedUnfocused = true;
				FarmConfig.Logger.LogWarning((object)($"The bypass key ({value}) reads as down while Among Us is NOT the focused window, so it is " + "being ignored. A background key state is not a press - this is the read that killed a crewmate before it was gated."));
			}
		}
		catch
		{
		}
		return false;
	}
}
