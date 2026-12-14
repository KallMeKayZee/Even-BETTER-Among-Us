#nullable disable
using System;
using System.IO;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Dump
{
	private static bool _tried;

	private static bool _saidWhy;

	private static bool _triedCrew;

	private static bool _saidWhyCrew;

	internal static string Folder => Path.Combine(BepInEx.Paths.GameRootPath, "Better_Data", "AutoFarm", "Sprites");

	internal static void Tick()
	{
		if (_tried || (Object)(object)MeetingHud.Instance == (Object)null)
		{
			return;
		}
		if (Solo.Safe)
		{
			if (!_saidWhy)
			{
				_saidWhy = true;
				FarmConfig.Logger.LogWarning((object)"Dump: a meeting is open, but developer mode is off so nothing was saved. Turn developer mode on and call another meeting.");
			}
		}
		else
		{
			_tried = true;
			VoteThumb();
		}
	}

	internal static void CrewTick()
	{
		if (_triedCrew)
		{
			return;
		}
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if ((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.cosmetics == (Object)null || localPlayer.cosmetics.currentBodySprite == null || (Object)(object)localPlayer.cosmetics.currentBodySprite.BodySprite == (Object)null)
		{
			return;
		}
		if (Solo.Safe)
		{
			if (!_saidWhyCrew)
			{
				_saidWhyCrew = true;
				FarmConfig.Logger.LogWarning((object)"Dump: there is a crewmate on screen, but developer mode is off so nothing was saved. Turn developer mode on and go back into a lobby.");
			}
		}
		else
		{
			_triedCrew = true;
			Crewmate();
		}
	}

	internal static void VoteThumb()
	{
		try
		{
			MeetingHud instance = MeetingHud.Instance;
			if ((Object)(object)instance == (Object)null || instance.playerStates == null || ((Il2CppArrayBase<PlayerVoteArea>)(object)instance.playerStates).Length == 0)
			{
				FarmConfig.Logger.LogWarning((object)"Dump: no meeting open. Call one, then send the command again.");
				return;
			}
			int num = 0;
			for (int i = 0; i < ((Il2CppArrayBase<PlayerVoteArea>)(object)instance.playerStates).Length; i++)
			{
				PlayerVoteArea val = ((Il2CppArrayBase<PlayerVoteArea>)(object)instance.playerStates)[i];
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.ThumbsDown == (Object)null) && !((Object)(object)val.ThumbsDown.sprite == (Object)null))
				{
					if (Save(val.ThumbsDown.sprite, "vote-thumb"))
					{
						num++;
					}
					break;
				}
			}
			FarmConfig.Logger.LogInfo((object)((num > 0) ? ("Dump: the vote thumb is in " + Folder + ".") : "Dump: the meeting is open but no thumb sprite was set on any player."));
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Dump: " + ex.Message));
		}
	}

	internal static void Crewmate()
	{
		Material val = null;
		try
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			SpriteRenderer val2 = (((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.cosmetics == (Object)null || localPlayer.cosmetics.currentBodySprite == null) ? null : localPlayer.cosmetics.currentBodySprite.BodySprite);
			if ((Object)(object)val2 == (Object)null || (Object)(object)val2.sprite == (Object)null)
			{
				FarmConfig.Logger.LogWarning((object)"Dump: no crewmate on screen yet. Get into a lobby and it is saved there.");
				return;
			}
			int num = CyanId();
			val = new Material(((Renderer)val2).sharedMaterial);
			PlayerMaterial.SetColors(num, val);
			if (Save(val2.sprite, "crewmate-cyan", val))
			{
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(41, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Dump: the cyan crewmate (colour ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(num);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(") is in ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Folder);
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(".");
				}
				logger.LogInfo(val3);
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Dump: could not save the crewmate: " + ex.Message));
		}
		finally
		{
			if ((Object)(object)val != (Object)null)
			{
				Object.Destroy((Object)(object)val);
			}
		}
	}

	private static int CyanId()
	{
		try
		{
			Color val = default(Color);
			val = new Color(0.21960784f, 0.99607843f, 44f / 51f);
			for (int i = 0; i < ((Il2CppArrayBase<Color32>)(object)Palette.PlayerColors).Length; i++)
			{
				Color32 val2 = ((Il2CppArrayBase<Color32>)(object)Palette.PlayerColors)[i];
				if (Mathf.Abs((float)(int)val2.r - val.r) < 0.04f && Mathf.Abs((float)(int)val2.g - val.g) < 0.04f && Mathf.Abs((float)(int)val2.b - val.b) < 0.04f)
				{
					return i;
				}
			}
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(42, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Dump: cyan was not in the palette, using ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(10);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(".");
			}
			logger.LogWarning(val3);
		}
		catch
		{
		}
		return 10;
	}

	private static bool Save(Sprite sprite, string name, Material through = null)
	{
		RenderTexture val = null;
		RenderTexture active = RenderTexture.active;
		try
		{
			Texture2D texture = sprite.texture;
			Rect textureRect = sprite.textureRect;
			int num = Mathf.Max(1, Mathf.RoundToInt(textureRect.width));
			int num2 = Mathf.Max(1, Mathf.RoundToInt(textureRect.height));
			val = RenderTexture.GetTemporary(((Texture)texture).width, ((Texture)texture).height, 0, (RenderTextureFormat)0);
			RenderTexture active2 = RenderTexture.active;
			RenderTexture.active = val;
			GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
			RenderTexture.active = active2;
			if ((Object)(object)through != (Object)null)
			{
				Graphics.Blit((Texture)(object)texture, val, through);
			}
			else
			{
				Graphics.Blit((Texture)(object)texture, val);
			}
			RenderTexture.active = val;
			Texture2D val2 = new Texture2D(num, num2, (TextureFormat)4, false);
			val2.ReadPixels(new Rect(textureRect.x, (float)((Texture)texture).height - textureRect.y - (float)num2, (float)num, (float)num2), 0, 0);
			val2.Apply();
			Directory.CreateDirectory(Folder);
			File.WriteAllBytes(Path.Combine(Folder, name + ".png"), (byte[])((Il2CppArrayBase<byte>)(object)ImageConversion.EncodeToPNG(val2)));
			Object.Destroy((Object)(object)val2);
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(36, 4, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Dump: saved ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(name);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(".png (");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(num);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("x");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<int>(num2);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(") from sprite '");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(((Object)sprite).name);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("'.");
			}
			logger.LogInfo(val3);
			return true;
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Dump: could not save " + name + ": " + ex.Message));
			return false;
		}
		finally
		{
			RenderTexture.active = active;
			if ((Object)(object)val != (Object)null)
			{
				RenderTexture.ReleaseTemporary(val);
			}
		}
	}
}
