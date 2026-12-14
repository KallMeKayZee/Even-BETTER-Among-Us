#nullable disable
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class NeverKill
{
	internal static string Named => FarmConfig.NeverKillName.Value ?? "";

	internal static bool Any => !string.IsNullOrWhiteSpace(Named);

	internal static bool Is(PlayerControl player)
	{
		try
		{
			if ((Object)(object)player == (Object)null)
			{
				return false;
			}
			int targetId = Bots.TargetId;
			if (targetId >= 0 && player.PlayerId == targetId)
			{
				return true;
			}
			string value = FarmConfig.NeverKillName.Value;
			if (string.IsNullOrWhiteSpace(value))
			{
				return false;
			}
			string text = Snapshot.NameOf(player);
			if (string.IsNullOrWhiteSpace(text))
			{
				return false;
			}
			return string.Equals(text.Trim(), value.Trim(), StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return true;
		}
	}
}
