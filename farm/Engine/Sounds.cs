#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Sounds
{
	private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

	internal static string Status = "none";

	internal static bool Ours;

	internal static string Folder => Path.Combine(BepInEx.Paths.GameRootPath, "Better_Data", "AutoFarm", "Sounds");

	internal static void ApplyAll()
	{
		try
		{
			float num = ((FarmConfig.MuteAllSound != null && FarmConfig.MuteAllSound.Value && Routine.Active) ? 0f : 1f);
			if (AudioListener.volume != num)
			{
				AudioListener.volume = num;
			}
		}
		catch
		{
		}
	}

	internal static bool Muted(AudioClip clip)
	{
		if ((Object)(object)clip == (Object)null || !Routine.Active)
		{
			return false;
		}
		if (FarmConfig.MuteStartSound.Value && DestroyableSingleton<GameStartManager>.InstanceExists)
		{
			GameStartManager instance = DestroyableSingleton<GameStartManager>.Instance;
			if ((Object)(object)instance != (Object)null && (Object)(object)instance.gameStartSound != (Object)null && ((Il2CppObjectBase)clip).Pointer == ((Il2CppObjectBase)instance.gameStartSound).Pointer)
			{
				return true;
			}
		}
		if (FarmConfig.MuteRoleSound.Value)
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			RoleBehaviour val = (((Object)(object)localPlayer != (Object)null && (Object)(object)localPlayer.Data != (Object)null) ? localPlayer.Data.Role : null);
			if ((Object)(object)val != (Object)null && (Object)(object)val.IntroSound != (Object)null && ((Il2CppObjectBase)clip).Pointer == ((Il2CppObjectBase)val.IntroSound).Pointer)
			{
				return true;
			}
			if ((((Object)clip).name ?? "").IndexOf("Stinger", StringComparison.OrdinalIgnoreCase) >= 0 && Routine.Phase != "end")
			{
				return true;
			}
		}
		if (FarmConfig.MuteEndSound.Value && Routine.Phase == "end")
		{
			return true;
		}
		return false;
	}

	internal static void Play(string file)
	{
		if (string.IsNullOrEmpty(file) || file == "-" || FarmConfig.MuteRoleSound.Value)
		{
			return;
		}
		bool flag = default(bool);
		try
		{
			AudioClip val = Load(file);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			SoundManager instance = SoundManager.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				Status = "no sound manager";
				return;
			}
			Ours = true;
			try
			{
				instance.PlaySound(val, false, 1f, (AudioMixerGroup)null);
			}
			finally
			{
				Ours = false;
			}
			Status = "played " + file;
			ManualLogSource logger = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(20, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Role sound: played ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(file);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
			}
			logger.LogInfo(val2);
		}
		catch (Exception ex)
		{
			Status = "failed: " + ex.Message;
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(19, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Could not play '");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(file);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val3);
		}
	}

	private static AudioClip Load(string file)
	{
		if (Cache.TryGetValue(file, out var value) && (Object)(object)value != (Object)null)
		{
			return value;
		}
		string path = Path.Combine(Folder, file);
		if (!File.Exists(path))
		{
			Status = "not found: " + file;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(25, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Role sound '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(file);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' is not in ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Folder);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogWarning(val);
			return null;
		}
		AudioClip val2 = FromWav(File.ReadAllBytes(path), file);
		if ((Object)(object)val2 == (Object)null)
		{
			return null;
		}
		((Object)val2).hideFlags = (HideFlags)61;
		Cache[file] = val2;
		return val2;
	}

	private static AudioClip FromWav(byte[] bytes, string name)
	{
		if (bytes == null || bytes.Length < 44)
		{
			Status = "too short: " + name;
			return null;
		}
		bool flag = default(bool);
		if (bytes[0] != 82 || bytes[1] != 73 || bytes[2] != 70 || bytes[3] != 70 || bytes[8] != 87 || bytes[9] != 65 || bytes[10] != 86 || bytes[11] != 69)
		{
			Status = "not a WAV: " + name;
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(67, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Role sound '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' is not a WAV. Save it as one - see the Sounds folder.");
			}
			logger.LogWarning(val);
			return null;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 1;
		int num5 = -1;
		int num6 = 0;
		int num7;
		for (int i = 12; i + 8 <= bytes.Length; i += 8 + num7 + num7 % 2)
		{
			string text = Encoding.ASCII.GetString(bytes, i, 4);
			num7 = BitConverter.ToInt32(bytes, i + 4);
			if (num7 < 0 || i + 8 + num7 > bytes.Length)
			{
				num7 = bytes.Length - i - 8;
			}
			if (text == "fmt ")
			{
				num4 = BitConverter.ToInt16(bytes, i + 8);
				num = BitConverter.ToInt16(bytes, i + 10);
				num2 = BitConverter.ToInt32(bytes, i + 12);
				num3 = BitConverter.ToInt16(bytes, i + 22);
			}
			else if (text == "data")
			{
				num5 = i + 8;
				num6 = num7;
				break;
			}
		}
		if (num5 < 0 || num <= 0 || num2 <= 0)
		{
			Status = "no audio in " + name;
			return null;
		}
		float[] array;
		if (num3 == 16 && num4 == 1)
		{
			int num8 = num6 / 2;
			array = new float[num8];
			for (int j = 0; j < num8; j++)
			{
				array[j] = (float)BitConverter.ToInt16(bytes, num5 + j * 2) / 32768f;
			}
		}
		else
		{
			if (num3 != 32 || num4 != 3)
			{
				Status = $"{num3}-bit is not supported";
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(57, 3, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Role sound '");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(name);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' is ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num3);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("-bit format ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(num4);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Save it as 16-bit PCM WAV.");
				}
				logger2.LogWarning(val);
				return null;
			}
			int num9 = num6 / 4;
			array = new float[num9];
			for (int k = 0; k < num9; k++)
			{
				array[k] = BitConverter.ToSingle(bytes, num5 + k * 4);
			}
		}
		AudioClip obj = AudioClip.Create(name, array.Length / num, num, num2, false);
		obj.SetData((Il2CppStructArray<float>)(array), 0);
		ManualLogSource logger3 = FarmConfig.Logger;
		BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(39, 4, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Role sound loaded: ");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(name);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" (");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(num);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("ch, ");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(num2);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Hz, ");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(array.Length / num);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" samples).");
		}
		logger3.LogInfo(val2);
		return obj;
	}
}
