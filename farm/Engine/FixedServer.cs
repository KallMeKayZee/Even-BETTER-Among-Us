#nullable disable
using System;
using System.Collections.Generic;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class FixedServer
{
	private static string _ip;

	private static ushort _port;

	private static float _until;

	private static string[] _listed = new string[0];

	private static string[] _silent = new string[0];

	private static string _lastAuto = "";

	private static string _unlisted = "";

	private static int _unlistedTries;

	private static readonly Dictionary<string, int> _measured = new Dictionary<string, int>();

	private static string[] _everyListed = new string[0];

	private static readonly Dictionary<string, HashSet<string>> _regionNets = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
	{
		["Europe"] = new HashSet<string> { "170.23.", "176.58." },
		["Asia"] = new HashSet<string> { "156.59.", "129.227." },
		["North America"] = new HashSet<string> { "192.155." }
	};

	internal static bool NoneInRegion { get; private set; }

	internal static string Custom
	{
		get
		{
			string text = ((FarmConfig.CustomServer == null) ? "" : (FarmConfig.CustomServer.Value ?? ""));
			string[] array = text.Split(':');
			if (array.Length != 2 || Dotted(array[0]) == null || !ushort.TryParse(array[1], out var result) || result == 0)
			{
				return null;
			}
			return text;
		}
	}

	internal static string Dotted(string text)
	{
		string text2 = (text ?? "").Trim();
		if (text2.IndexOf('.') >= 0)
		{
			string[] array = text2.Split('.');
			if (array.Length != 4)
			{
				return null;
			}
			string[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				if (!byte.TryParse(array2[i], out var _))
				{
					return null;
				}
			}
			return text2;
		}
		if (!uint.TryParse(text2, out var result2))
		{
			return null;
		}
		return (result2 & 0xFF) + "." + ((result2 >> 8) & 0xFF) + "." + ((result2 >> 16) & 0xFF) + "." + ((result2 >> 24) & 0xFF);
	}

	internal static void SetListed(string csv)
	{
		string[] array = (csv ?? "").Split(';');
		int num = _listed.Length + _silent.Length;
		_listed = array[0].Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		_silent = ((array.Length > 1) ? array[1].Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries) : new string[0]);
		_everyListed = ((array.Length > 2) ? array[2].Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries) : _listed);
		if (_listed.Length + _silent.Length != num)
		{
			FarmConfig.Logger.LogInfo((object)((_silent.Length == 0) ? $"Fixed server: {_listed.Length} near glitched server(s) to pick from." : $"Fixed server: {_listed.Length} glitched server(s) answered a ping, all far; {_silent.Length} more did not answer and will be tried."));
		}
	}

	internal static void Learn(int ping)
	{
		if (ping > 0 && !string.IsNullOrEmpty(_lastAuto))
		{
			_measured[_lastAuto.Split(':')[0]] = ping;
		}
	}

	private static string Pick()
	{
		string[] silent = _silent;
		string[] array = new string[_listed.Length + silent.Length];
		_listed.CopyTo(array, 0);
		silent.CopyTo(array, _listed.Length);
		if (array.Length == 0)
		{
			return null;
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		int best = int.MaxValue;
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (_measured.TryGetValue(text.Split(':')[0], out var value))
			{
				list.Add(text);
				if (value < best)
				{
					best = value;
				}
			}
			else if (Array.IndexOf(silent, text) >= 0)
			{
				list3.Add(text);
			}
			else
			{
				list2.Add(text);
			}
		}
		if (list.Count > 0 && best > 80 && list3.Count > 0)
		{
			list2 = list3;
		}
		else if (list2.Count == 0)
		{
			list2 = list3;
		}
		string[] array3;
		string text2;
		if (list.Count > 0 && (best <= 80 || list2.Count == 0 || _measured.Count >= 3))
		{
			array3 = list.FindAll((string p) => _measured[p.Split(':')[0]] <= best + 25).ToArray();
			text2 = $"best measured {best} ms";
		}
		else if (list2.Count > 0)
		{
			array3 = list2.ToArray();
			text2 = ((list.Count > 0) ? $"best so far {best} ms, trying another" : "none measured yet");
		}
		else
		{
			array3 = array;
			text2 = "none measured yet";
		}
		string text3 = array3[UnityEngine.Random.Range(0, array3.Length)];
		if (text3 == _lastAuto && array3.Length > 1)
		{
			text3 = array3[(Array.IndexOf(array3, text3) + 1) % array3.Length];
		}
		_lastAuto = text3;
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(38, 3, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fixed server: picked ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text3);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" from ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(array.Length);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" listed (");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text2);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
		}
		logger.LogInfo(val);
		return text3.Replace(':', ' ');
	}

	private static void LearnRegion(string answered)
	{
		string text = Regions.CachedCurrent ?? "";
		string text2 = Net(answered);
		if (text.Length == 0 || text2.Length == 0)
		{
			return;
		}
		if (!_regionNets.TryGetValue(text, out var value))
		{
			value = (_regionNets[text] = new HashSet<string>());
		}
		if (value.Add(text2))
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(34, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fixed server: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" has servers at ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text2);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("x.x.");
			}
			logger.LogInfo(val);
		}
	}

	private static string Net(string ip)
	{
		string[] array = (ip ?? "").Split('.');
		if (array.Length != 4)
		{
			return "";
		}
		return array[0] + "." + array[1] + ".";
	}

	private static bool RegionKnown()
	{
		if (_regionNets.TryGetValue(Regions.CachedCurrent ?? "", out var value))
		{
			return value.Count > 0;
		}
		return false;
	}

	private static string InRegion()
	{
		string key = Regions.CachedCurrent ?? "";
		if (!_regionNets.TryGetValue(key, out var value))
		{
			return null;
		}
		List<string> list = new List<string>();
		string[] everyListed = _everyListed;
		foreach (string text in everyListed)
		{
			if (value.Contains(Net(text.Split(':')[0])))
			{
				list.Add(text);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		string text2 = null;
		int num = int.MaxValue;
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			if (_measured.TryGetValue(item.Split(':')[0], out var value2))
			{
				if (value2 < num)
				{
					num = value2;
					text2 = item;
				}
			}
			else
			{
				list2.Add(item);
			}
		}
		if (text2 != null && (num <= 80 || list2.Count == 0))
		{
			return text2;
		}
		if (list2.Count > 0)
		{
			return list2[UnityEngine.Random.Range(0, list2.Count)];
		}
		return text2 ?? list[0];
	}

	internal static bool Set(string arg)
	{
		NoneInRegion = false;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val;
		if ((arg ?? "").Trim() == "auto region")
		{
			if (RegionKnown())
			{
				string text = InRegion();
				if (text == null)
				{
					NoneInRegion = true;
					return false;
				}
				_lastAuto = text;
				ManualLogSource logger = FarmConfig.Logger;
				val = new BepInExInfoLogInterpolatedStringHandler(30, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fixed server: ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Regions.CachedCurrent);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" only - picked ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
				}
				logger.LogInfo(val);
				arg = text.Replace(':', ' ');
			}
			else
			{
				ManualLogSource logger2 = FarmConfig.Logger;
				val = new BepInExInfoLogInterpolatedStringHandler(88, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fixed server: nothing is known yet about where ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Regions.CachedCurrent);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("'s servers are - this lobby goes by ping.");
				}
				logger2.LogInfo(val);
				arg = "auto";
			}
		}
		if ((arg ?? "").Trim() == "auto")
		{
			arg = Pick();
			if (arg == null)
			{
				FarmConfig.Logger.LogWarning((object)"Fixed server: no glitched server with an address is listed.");
				return false;
			}
		}
		string text2 = string.Join(":", (arg ?? "").Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
		string[] listed = _listed;
		if (listed.Length != 0 && Array.IndexOf(listed, text2) < 0 && Dotted(text2.Split(':')[0]) == text2.Split(':')[0])
		{
			_unlistedTries = ((!(text2 == _unlisted)) ? 1 : (_unlistedTries + 1));
			_unlisted = text2;
			if (_unlistedTries > 2)
			{
				string text3 = Pick();
				if (text3 != null)
				{
					ManualLogSource logger3 = FarmConfig.Logger;
					BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(81, 3, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Fixed server: ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(text2);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" is not on the glitched list (try ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(_unlistedTries);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(") - using ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(text3.Replace(' ', ':'));
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" from the list instead.");
					}
					logger3.LogWarning(val2);
					arg = text3;
				}
			}
		}
		else
		{
			_unlisted = "";
			_unlistedTries = 0;
		}
		string[] array = (arg ?? "").Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length != 2)
		{
			return false;
		}
		string text4 = Dotted(array[0]);
		if (text4 == null || !ushort.TryParse(array[1], out var result) || result == 0)
		{
			return false;
		}
		if (_ip != null)
		{
			ManualLogSource logger4 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(38, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Fixed server ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(_ip);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(":");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<ushort>(_port);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" was set and never used.");
			}
			logger4.LogWarning(val2);
		}
		_ip = text4;
		_port = result;
		_until = Time.realtimeSinceStartup + 60f;
		ManualLogSource logger5 = FarmConfig.Logger;
		val = new BepInExInfoLogInterpolatedStringHandler(47, 2, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fixed server: the next lobby will be made on ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text4);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(":");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<ushort>(result);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
		}
		logger5.LogInfo(val);
		return true;
	}

	internal static bool SetCustom(string arg)
	{
		string[] array = (arg ?? "").Split(new char[2] { ' ', ':' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 2)
		{
			string text = Dotted(array[0]);
			if (text != null && ushort.TryParse(array[1], out var result) && result != 0)
			{
				FarmConfig.CustomServer.Value = text + ":" + result;
				ManualLogSource logger = FarmConfig.Logger;
				bool flag = default(bool);
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(90, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Custom server ON: every connection goes to ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(":");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<ushort>(result);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(", unless a routine names a server for a lobby.");
				}
				logger.LogInfo(val);
				return true;
			}
		}
		string value = FarmConfig.CustomServer.Value;
		FarmConfig.CustomServer.Value = "";
		if (!string.IsNullOrEmpty(value))
		{
			FarmConfig.Logger.LogInfo((object)"Custom server off.");
		}
		if (!((arg ?? "").Trim() == "off"))
		{
			return (arg ?? "").Trim() == "0";
		}
		return true;
	}

	private static void ApplyCustom(ref string addr, ref ushort port)
	{
		string custom = Custom;
		if (custom != null)
		{
			string[] array = custom.Split(':');
			ushort num = ushort.Parse(array[1]);
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(44, 4, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Custom server: connecting to ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(array[0]);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(":");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<ushort>(num);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" instead of ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(addr);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(":");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<ushort>(port);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogInfo(val);
			addr = array[0];
			port = num;
		}
	}

	internal static void Apply(ref string addr, ref ushort port)
	{
		bool flag = default(bool);
		if (_ip != null && Time.realtimeSinceStartup > _until)
		{
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(61, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fixed server ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(_ip);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(":");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<ushort>(_port);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" was set and not used within a minute. Dropped.");
			}
			logger.LogWarning(val);
			_ip = null;
		}
		if (_ip == null)
		{
			ApplyCustom(ref addr, ref port);
			return;
		}
		if (Time.realtimeSinceStartup > _until)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(61, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fixed server ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(_ip);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(":");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<ushort>(_port);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" was set and not used within a minute. Dropped.");
			}
			logger2.LogWarning(val);
			_ip = null;
			return;
		}
		LearnRegion(addr);
		ManualLogSource logger3 = FarmConfig.Logger;
		BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(43, 4, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Fixed server: connecting to ");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(_ip);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(":");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<ushort>(_port);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" instead of ");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(addr);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(":");
			((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<ushort>(port);
			((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
		}
		logger3.LogInfo(val2);
		addr = _ip;
		port = _port;
		_ip = null;
	}
}
