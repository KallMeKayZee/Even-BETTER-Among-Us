#nullable disable
using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class TabGuard
{
	private static readonly HashSet<IntPtr> Reported = new HashSet<IntPtr>();

	private static int _openThrows;

	internal static bool Whole(TabGroup tab)
	{
		if ((Object)(object)tab != (Object)null && (Object)(object)tab.Button != (Object)null && (Object)(object)tab.Rollover != (Object)null)
		{
			return (Object)(object)tab.Content != (Object)null;
		}
		return false;
	}

	internal static void Set(TabGroup tab, bool open)
	{
		if ((Object)(object)tab == (Object)null)
		{
			return;
		}
		try
		{
			if ((Object)(object)tab.Content != (Object)null)
			{
				tab.Content.SetActive(open);
			}
			if ((Object)(object)tab.Rollover != (Object)null)
			{
				if (open)
				{
					tab.Rollover.SetEnabledColors();
				}
				else
				{
					tab.Rollover.SetDisabledColors();
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(36, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Tab guard: could not ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(open ? "open" : "close");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name(tab));
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' by hand (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
			}
			logger.LogWarning(val);
		}
		Report(tab);
	}

	internal static Exception OpenTabGroup(OptionsMenuBehaviour menu, int index, Exception e)
	{
		if (e == null)
		{
			return null;
		}
		_openThrows++;
		if (_openThrows == 1 || _openThrows % 100 == 0)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(84, 4, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Tab guard: OpenTabGroup(");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(index);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(") threw ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_openThrows);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" time(s) this session - swallowed. ");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Latest: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(e.Message.Split('\n')[0]);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" | tabs: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(DescribeTabs(menu));
			}
			logger.LogWarning(val);
		}
		return null;
	}

	private static void Report(TabGroup tab)
	{
		bool flag = default(bool);
		try
		{
			if (Reported.Count < 10 && Reported.Add(((Il2CppObjectBase)tab).Pointer))
			{
				List<string> list = new List<string>();
				if ((Object)(object)tab.Button == (Object)null)
				{
					list.Add("Button");
				}
				if ((Object)(object)tab.Rollover == (Object)null)
				{
					list.Add("Rollover");
				}
				if ((Object)(object)tab.Content == (Object)null)
				{
					list.Add("Content");
				}
				OptionsMenuBehaviour componentInParent = ((Component)tab).GetComponentInParent<OptionsMenuBehaviour>();
				ManualLogSource logger = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(80, 3, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Tab guard: tab '");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name(tab));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' has no ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(string.Join(", ", list));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - opened/closed by hand ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("instead of by the game. tabs: ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(((Object)(object)componentInParent == (Object)null) ? "menu not found" : DescribeTabs(componentInParent));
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
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Tab guard: could not describe the tab (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
			}
			logger2.LogWarning(val);
		}
	}

	private static string DescribeTabs(OptionsMenuBehaviour menu)
	{
		try
		{
			Il2CppReferenceArray<TabGroup> val = ((menu != null) ? menu.Tabs : null);
			if (val == null)
			{
				return "none";
			}
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < ((Il2CppArrayBase<TabGroup>)(object)val).Length; i++)
			{
				TabGroup val2 = ((Il2CppArrayBase<TabGroup>)(object)val)[i];
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(", ");
				}
				stringBuilder.Append(i).Append('=');
				if ((Object)(object)val2 == (Object)null)
				{
					stringBuilder.Append("NULL");
					continue;
				}
				stringBuilder.Append(Name(val2));
				if (!Whole(val2))
				{
					stringBuilder.Append(" [no");
					if ((Object)(object)val2.Button == (Object)null)
					{
						stringBuilder.Append(" Button");
					}
					if ((Object)(object)val2.Rollover == (Object)null)
					{
						stringBuilder.Append(" Rollover");
					}
					if ((Object)(object)val2.Content == (Object)null)
					{
						stringBuilder.Append(" Content");
					}
					stringBuilder.Append(']');
				}
			}
			return stringBuilder.ToString();
		}
		catch (Exception ex)
		{
			return "threw " + ex.GetType().Name;
		}
	}

	private static string Name(TabGroup tab)
	{
		try
		{
			return ((Object)tab).name;
		}
		catch
		{
			return "?";
		}
	}
}
