#nullable disable
using System;
using System.Text;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Regions
{
	private static float _refreshedAt = -99f;

	internal static string CachedCurrent { get; private set; } = "";

	internal static bool Glitch { get; private set; }

	internal static void Refresh(bool now = false)
	{
		try
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (now || !(realtimeSinceStartup - _refreshedAt < 1f))
			{
				_refreshedAt = realtimeSinceStartup;
				string text = Current();
				Glitch = text.IndexOf("</color>", StringComparison.OrdinalIgnoreCase) >= 0;
				CachedCurrent = Plain(text);
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Could not read the region: " + ex.Message));
		}
	}

	internal static bool Set(string name)
	{
		string text = (name ?? "").Trim();
		if (text.Length == 0)
		{
			return false;
		}
		if (text.Equals("eu", StringComparison.OrdinalIgnoreCase))
		{
			text = "Europe";
		}
		else if (text.Equals("na", StringComparison.OrdinalIgnoreCase))
		{
			text = "North America";
		}
		else if (text.Equals("as", StringComparison.OrdinalIgnoreCase))
		{
			text = "Asia";
		}
		bool flag = default(bool);
		try
		{
			ServerManager instance = DestroyableSingleton<ServerManager>.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return false;
			}
			Il2CppReferenceArray<IRegionInfo> availableRegions = instance.AvailableRegions;
			if (availableRegions == null)
			{
				return false;
			}
			foreach (IRegionInfo item in (Il2CppArrayBase<IRegionInfo>)(object)availableRegions)
			{
				if (item == null)
				{
					continue;
				}
				string text2 = Plain(item.Name ?? "");
				if (text2.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					instance.SetRegion(item);
					Refresh(now: true);
					ManualLogSource logger = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(15, 1, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Region set to ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text2);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
					}
					logger.LogInfo(val);
					return true;
				}
			}
			if (text.IndexOf('.') > 0 && text.IndexOf(' ') < 0)
			{
				return SetHost(instance, text);
			}
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(21, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("No region matches '");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(text);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("'.");
			}
			logger2.LogWarning(val2);
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger3 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(26, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not set the region: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger3.LogWarning(val2);
			return false;
		}
	}

	private static string Bare(string host)
	{
		string text = (host ?? "").Trim().TrimEnd('/');
		int num = text.IndexOf("://", StringComparison.Ordinal);
		return ((num >= 0) ? text.Substring(num + 3) : text).ToLowerInvariant();
	}

	private static bool SetHost(ServerManager manager, string host)
	{
		string text = Bare(host);
		bool flag2 = default(bool);
		BepInExInfoLogInterpolatedStringHandler val;
		foreach (IRegionInfo item in (Il2CppArrayBase<IRegionInfo>)(object)manager.AvailableRegions)
		{
			if (item == null)
			{
				continue;
			}
			bool flag = Bare(item.PingServer) == text;
			Il2CppReferenceArray<ServerInfo> servers = item.Servers;
			if (!flag && servers != null)
			{
				foreach (ServerInfo item2 in (Il2CppArrayBase<ServerInfo>)(object)servers)
				{
					if (item2 != null && Bare(item2.Ip) == text)
					{
						flag = true;
						break;
					}
				}
			}
			if (flag)
			{
				manager.SetRegion(item);
				Refresh(now: true);
				ManualLogSource logger = FarmConfig.Logger;
				val = new BepInExInfoLogInterpolatedStringHandler(18, 2, out flag2);
				if (flag2)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Region set to ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Plain(item.Name ?? ""));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" (");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
				}
				logger.LogInfo(val);
				return true;
			}
		}
		IRegionInfo val2 = ((Il2CppObjectBase)new StaticHttpRegionInfo(text, (StringNames)1003, text, new Il2CppReferenceArray<ServerInfo>((ServerInfo[])(object)new ServerInfo[1]
		{
			new ServerInfo("Http-1", "https://" + text, (ushort)443, false)
		}), (string)null)).Cast<IRegionInfo>();
		manager.AddOrUpdateRegion(val2);
		manager.SetRegion(val2);
		Refresh(now: true);
		ManualLogSource logger2 = FarmConfig.Logger;
		bool flag3 = default(bool);
		val = new BepInExInfoLogInterpolatedStringHandler(41, 1, out flag3);
		if (flag3)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Region added and set: ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" (https, port 443).");
		}
		logger2.LogInfo(val);
		return true;
	}

	internal static string Plain(string name)
	{
		if (string.IsNullOrEmpty(name) || name.IndexOf('<') < 0)
		{
			return name ?? "";
		}
		StringBuilder stringBuilder = new StringBuilder(name.Length);
		bool flag = false;
		foreach (char c in name)
		{
			switch (c)
			{
			case '<':
				flag = true;
				continue;
			case '>':
				flag = false;
				continue;
			}
			if (!flag)
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString().Trim();
	}

	private static string Current()
	{
		try
		{
			ServerManager instance = DestroyableSingleton<ServerManager>.Instance;
			IRegionInfo val = (((Object)(object)instance == (Object)null) ? null : instance.CurrentRegion);
			return (val == null) ? "" : (val.Name ?? "");
		}
		catch
		{
			return "";
		}
	}
}
