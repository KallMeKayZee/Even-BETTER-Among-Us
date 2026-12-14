#nullable disable
using System;
using AmongUs.GameOptions;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Maps
{
	internal const int Skeld = 0;

	internal static string Status = "untouched";

	internal const int VoidChoice = 6;

	internal static bool IsVoid(int choice)
	{
		return choice == 6;
	}

	internal static void Set(int choice)
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				Status = "not the host - the map is the host's to set";
				return;
			}
			GameOptionsManager instance2 = GameOptionsManager.Instance;
			if (instance2 == null)
			{
				Status = "no options yet";
				return;
			}
			IGameOptions currentGameOptions = instance2.CurrentGameOptions;
			if (currentGameOptions == null)
			{
				Status = "no options yet";
				return;
			}
			byte b = (byte)((!IsVoid(choice)) ? ((uint)choice) : 0u);
			currentGameOptions.SetByte((ByteOptionNames)1, b);
			GameManager instance3 = GameManager.Instance;
			LogicOptions val = ((instance3 != null) ? instance3.LogicOptions : null);
			if (val != null)
			{
				val.SyncOptions();
			}
			Status = (IsVoid(choice) ? "Void - Skeld, unpainted" : ("map " + b));
			FarmConfig.Logger.LogInfo((object)($"Map set to id {b}" + (IsVoid(choice) ? " with the map hidden - 'Void' is the fastest map the game has with nothing drawn on it." : ".") + " Synced to the lobby."));
		}
		catch (Exception ex)
		{
			Status = "failed: " + ex.Message;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(23, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not set the map: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val2);
		}
	}
}
