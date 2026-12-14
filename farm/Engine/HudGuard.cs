#nullable disable
using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes;
using InnerNet;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class HudGuard
{
	private static readonly HashSet<IntPtr> Reported = new HashSet<IntPtr>();

	private static int _startThrows;

	private static int _updateThrows;

	internal static Exception Start(HudManager hud, Exception e)
	{
		if (e == null)
		{
			return null;
		}
		_startThrows++;
		bool flag = default(bool);
		try
		{
			if ((Object)(object)hud != (Object)null && Reported.Count < 5 && Reported.Add(((Il2CppObjectBase)hud).Pointer))
			{
				ManualLogSource logger = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(38, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("HUD guard: HudManager.Start threw (");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(e.GetType().Name);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("). ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Describe(hud));
				}
				logger.LogWarning(val);
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(41, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("HUD guard: could not describe the HUD (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
			}
			logger2.LogWarning(val);
		}
		return null;
	}

	internal static Exception Update(Exception e)
	{
		if (e == null)
		{
			return null;
		}
		_updateThrows++;
		if (_updateThrows == 1 || _updateThrows % 10000 == 0)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(116, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("HUD guard: HudManager.Update has thrown ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_updateThrows);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" time(s) this session ");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("(Start: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_startThrows);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(") - swallowed, not logged each frame. Latest: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(e.Message.Split('\n')[0]);
			}
			logger.LogWarning(val);
		}
		return null;
	}

	private static string Describe(HudManager hud)
	{
		StringBuilder stringBuilder = new StringBuilder();
		Part(stringBuilder, "scene", delegate
		{
			Scene activeScene = SceneManager.GetActiveScene();
			return activeScene.name;
		});
		Part(stringBuilder, "client", delegate
		{
			AmongUsClient instance = AmongUsClient.Instance;
			return (!((Object)(object)instance == (Object)null)) ? $"{((InnerNetClient)instance).GameState}, {((InnerNetClient)instance).NetworkMode}, host={((InnerNetClient)instance).AmHost}" : "none";
		});
		Part(stringBuilder, "ship", () => (!((Object)(object)ShipStatus.Instance != (Object)null)) ? "no" : "yes");
		Part(stringBuilder, "lobby", () => (!((Object)(object)LobbyBehaviour.Instance != (Object)null)) ? "no" : "yes");
		Part(stringBuilder, "meeting", () => (!((Object)(object)MeetingHud.Instance != (Object)null)) ? "no" : "yes");
		Part(stringBuilder, "localPlayer", delegate
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			return (!((Object)(object)localPlayer == (Object)null)) ? ((!((Object)(object)localPlayer.Data == (Object)null)) ? $"{localPlayer.Data.PlayerName}, dead={localPlayer.Data.IsDead}" : "no Data") : "none";
		});
		Part(stringBuilder, "singleton", delegate
		{
			if (!DestroyableSingleton<HudManager>.InstanceExists)
			{
				return "none";
			}
			HudManager instance = DestroyableSingleton<HudManager>.Instance;
			return (!((Object)(object)instance == (Object)null)) ? ((!(((Il2CppObjectBase)instance).Pointer == ((Il2CppObjectBase)hud).Pointer)) ? $"ANOTHER ({((Il2CppObjectBase)instance).Pointer})" : "this one") : "null";
		});
		Part(stringBuilder, "null parts", delegate
		{
			List<string> missing = new List<string>();
			Check("Chat", hud.Chat);
			Check("TaskPanel", hud.TaskPanel);
			Check("KillButton", hud.KillButton);
			Check("UseButton", hud.UseButton);
			Check("ReportButton", hud.ReportButton);
			Check("SabotageButton", hud.SabotageButton);
			Check("AbilityButton", hud.AbilityButton);
			Check("MapButton", hud.MapButton);
			Check("SettingsButton", hud.SettingsButton);
			Check("Notifier", hud.Notifier);
			Check("FullScreen", hud.FullScreen);
			return (missing.Count != 0) ? string.Join(", ", missing) : "none";
			void Check(string name, object value)
			{
				if (value == null)
				{
					missing.Add(name);
				}
			}
		});
		return stringBuilder.ToString();
	}

	private static void Part(StringBuilder sb, string name, Func<string> read)
	{
		string value;
		try
		{
			value = read();
		}
		catch (Exception ex)
		{
			value = "threw " + ex.GetType().Name;
		}
		if (sb.Length > 0)
		{
			sb.Append(" | ");
		}
		sb.Append(name).Append(": ").Append(value);
	}
}
