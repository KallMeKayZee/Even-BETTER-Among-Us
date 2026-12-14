#nullable disable
using System;
using System.Reflection;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;

namespace BetterAmongUs.Farm;

internal static class Anim
{
	internal static volatile bool Skip;

	internal static int Cut;

	internal static bool Cancelling
	{
		get
		{
			if (Skip)
			{
				return !Lock.Inert;
			}
			return false;
		}
	}

	internal static void NewSession()
	{
		Cut = 0;
	}

	internal static void Cancelled(string what)
	{
		Cut++;
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(47, 2, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Animation cancel: skipped the ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(what);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" (");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Cut);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" this session).");
		}
		logger.LogInfo(val);
	}

	internal static MethodBase StepOf(Type owner, string coroutine)
	{
		string value = "_" + coroutine + "_d__";
		Type[] nestedTypes = owner.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
		foreach (Type type in nestedTypes)
		{
			if (type.Name.IndexOf(value, StringComparison.Ordinal) >= 0)
			{
				MethodInfo methodInfo = AccessTools.Method(type, "MoveNext", (Type[])null, (Type[])null);
				if (methodInfo != null)
				{
					return methodInfo;
				}
			}
		}
		FarmConfig.Logger.LogWarning((object)($"Animation cancel: no state machine on {owner.Name} matching '{value}' - " + "the game has renamed or restructured that coroutine, so this step cannot be skipped."));
		return null;
	}
}
