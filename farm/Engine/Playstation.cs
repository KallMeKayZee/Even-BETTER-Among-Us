#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Playstation
{
	private static bool _inHello;

	private static bool _held;

	private static Platforms _was;

	private static float _polledAt;

	private static int _saidFor = -1;

	private static bool _swapped;

	private static Platforms _realPlatform;

	internal static bool On
	{
		get
		{
			if (FarmConfig.PlaystationMode != null)
			{
				return FarmConfig.PlaystationMode.Value && Lock.Engaged;
			}
			return false;
		}
	}

	internal static void Tick()
	{
		try
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (!(realtimeSinceStartup - _polledAt < 1f))
			{
				_polledAt = realtimeSinceStartup;
				if (On)
				{
					Hold();
				}
				else
				{
					Release();
				}
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Playstation mode: " + ex.Message));
		}
	}

	private static void Hold()
	{
		PlatformSpecificData val = Mine();
		if (val == null || (int)val.Platform == 10)
		{
			return;
		}
		Remember(val.Platform);
		val.Platform = (Platforms)10;
		int num = ((!((Object)(object)AmongUsClient.Instance == (Object)null)) ? ((InnerNetClient)AmongUsClient.Instance).GameId : 0);
		if (_saidFor != num)
		{
			_saidFor = num;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(75, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Playstation mode: this client reads as a PlayStation in the lobby (it is ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<Platforms>(_was);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(").");
			}
			logger.LogInfo(val2);
		}
	}

	private static void Release()
	{
		if (_held)
		{
			PlatformSpecificData val = Mine();
			if (val != null && (int)val.Platform == 10)
			{
				val.Platform = _was;
			}
			_held = false;
			_saidFor = -1;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(43, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Playstation mode off: the client is ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<Platforms>(_was);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" again.");
			}
			logger.LogInfo(val2);
		}
	}

	private static void Remember(Platforms real)
	{
		if (!_held && (int)real != 10)
		{
			_held = true;
			_was = real;
		}
	}

	private static PlatformSpecificData Mine()
	{
		AmongUsClient instance = AmongUsClient.Instance;
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if ((Object)(object)instance == (Object)null || (Object)(object)localPlayer == (Object)null)
		{
			return null;
		}
		ClientData clientFromCharacter = ((InnerNetClient)instance).GetClientFromCharacter(localPlayer);
		if (clientFromCharacter != null)
		{
			return clientFromCharacter.PlatformData;
		}
		return null;
	}

	internal static void Forget()
	{
		if (!On)
		{
			Release();
		}
	}

	internal static void Hello(bool on)
	{
		_inHello = on;
	}

	internal static void Lend(PlatformSpecificData data)
	{
		if (_swapped || !_inHello || !On || data == null)
		{
			return;
		}
		_realPlatform = data.Platform;
		if ((int)_realPlatform != 10)
		{
			data.Platform = (Platforms)10;
			_swapped = true;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(63, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Playstation mode: connecting as a PlayStation (the client is ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<Platforms>(_realPlatform);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
			}
			logger.LogInfo(val);
		}
	}

	internal static void TakeBack(PlatformSpecificData data)
	{
		if (!_swapped)
		{
			return;
		}
		_swapped = false;
		try
		{
			if (data != null)
			{
				data.Platform = _realPlatform;
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Playstation mode: could not put the real platform back: " + ex.Message));
		}
	}
}
