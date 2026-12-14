#nullable disable
using System.Collections.Generic;
using UnityEngine;

namespace BetterAmongUs.Farm;

internal static class Rpc
{
	internal static volatile bool Watching;

	private static readonly Dictionary<byte, int> Seen = new Dictionary<byte, int>();

	private static readonly Dictionary<byte, string> From = new Dictionary<byte, string>();

	private static float _reportedAt;

	private static int _total;

	private static string Name(byte call)
	{
		return call switch
		{
			12 => "MurderPlayer", 
			44 => "SetRole", 
			45 => "ProtectPlayer", 
			47 => "CheckMurder", 
			48 => "CheckProtect", 
			_ => "rpc" + call, 
		};
	}

	internal static void Note(byte call, PlayerControl who)
	{
		if (!Watching)
		{
			return;
		}
		try
		{
			Seen.TryGetValue(call, out var value);
			Seen[call] = value + 1;
			_total++;
			if ((Object)(object)who != (Object)null)
			{
				From[call] = Snapshot.NameOf(who);
			}
		}
		catch
		{
		}
	}

	internal static void Tick()
	{
		if (!Watching)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup - _reportedAt < 1f)
		{
			return;
		}
		_reportedAt = realtimeSinceStartup;
		if (_total == 0)
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (KeyValuePair<byte, int> item in Seen)
		{
			if (item.Value != 0)
			{
				From.TryGetValue(item.Key, out var value);
				list.Add($"{Name(item.Key)} x{item.Value}{(string.IsNullOrEmpty(value) ? "" : (" from " + value))}");
			}
		}
		FarmConfig.Logger.LogWarning((object)($"RPC WATCH ({_total}/sec): " + string.Join(", ", list)));
		Seen.Clear();
		_total = 0;
	}

	internal static void Set(bool on)
	{
		Watching = on;
		Seen.Clear();
		From.Clear();
		_total = 0;
		_reportedAt = 0f;
		FarmConfig.Logger.LogWarning((object)(on ? "RPC WATCH ON - every RPC this client receives is counted and summarised once a second. Nothing is sent and nothing is changed. Turn it off when you are done; in a farming round it will tally the farm's own traffic." : "RPC WATCH off."));
	}
}
