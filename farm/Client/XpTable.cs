#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BetterAmongUs.Farm.Client;

public static class XpTable
{
	private static readonly object Gate = new object();

	private static readonly string File_ = Path.Combine(BepInEx.Paths.ConfigPath, "ebau.farm.xp.json");

	private static readonly string GameLogs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "Innersloth", "Among Us");

	private static readonly SortedDictionary<int, int> Levels = new SortedDictionary<int, int>();

	private static readonly int[] Seed = new int[100]
	{
		100, 134, 166, 196, 224, 250, 275, 299, 322, 343,
		365, 385, 405, 424, 443, 462, 480, 499, 517, 535,
		553, 571, 589, 608, 626, 645, 665, 684, 705, 725,
		746, 768, 791, 814, 839, 864, 890, 918, 946, 977,
		1008, 1041, 1076, 1113, 1151, 1192, 1235, 1280, 1328, 1379,
		1433, 1491, 1552, 1616, 1685, 1758, 1835, 1918, 2006, 2099,
		2199, 2306, 2419, 2540, 2669, 2806, 2953, 3110, 3277, 3456,
		3647, 3851, 4068, 4301, 4549, 4815, 5099, 5402, 5726, 6073,
		6444, 6840, 7264, 7717, 8201, 8719, 9273, 9866, 10499, 11177,
		11902, 12677, 13507, 14394, 15343, 16358, 17444, 18606, 19849, 21178
	};

	private static bool _loaded;

	private const int MaxLevel = 299;

	private static readonly Regex Cached = new Regex("Setting cached \\[(Level|XpForNextLevel)\\] value to \\[(\\d+)\\]", RegexOptions.Compiled);

	public static int Count
	{
		get
		{
			lock (Gate)
			{
				return Levels.Count;
			}
		}
	}

	public static void Load()
	{
		lock (Gate)
		{
			if (_loaded)
			{
				return;
			}
			_loaded = true;
			for (int i = 0; i < Seed.Length; i++)
			{
				Levels[i + 1] = Seed[i];
			}
			try
			{
				if (File.Exists(File_))
				{
					Dictionary<string, int> dictionary = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(File_));
					if (dictionary != null)
					{
						foreach (KeyValuePair<string, int> item in dictionary)
						{
							if (int.TryParse(item.Key, out var result) && result > 0 && result < 299 && item.Value > 0)
							{
								Levels[result] = item.Value;
							}
						}
					}
				}
			}
			catch
			{
			}
		}
		Task.Run(delegate
		{
			if (ScanLogs() > 0)
			{
				Save();
			}
		});
	}

	public static bool Record(int level, int xpForNext)
	{
		if (level <= 0 || xpForNext <= 0)
		{
			return false;
		}
		if (level >= 299)
		{
			return false;
		}
		lock (Gate)
		{
			if (Levels.ContainsKey(level))
			{
				return false;
			}
			Levels[level] = xpForNext;
		}
		Save();
		return true;
	}

	public static int Formula(int level)
	{
		if (level <= 0)
		{
			return 0;
		}
		double num = 800.0 * Math.Log10(level + 9) + 25.0 * Math.Pow(1.07, level - 1) - 725.0;
		if (!(num >= 2147483647.0))
		{
			return (int)Math.Floor(num + 1E-06);
		}
		return int.MaxValue;
	}

	public static int CostOf(int level)
	{
		lock (Gate)
		{
			int value;
			return Levels.TryGetValue(level, out value) ? value : Formula(level);
		}
	}

	public static int Remaining(int level, long pocket, int forNextNow, out bool unsure)
	{
		unsure = false;
		if (level <= 0 || pocket <= 0)
		{
			return 0;
		}
		int num = 0;
		lock (Gate)
		{
			while (true)
			{
				int value;
				if (num == 0 && forNextNow > 0)
				{
					value = forNextNow;
				}
				else if (!Levels.TryGetValue(level, out value))
				{
					value = Formula(level);
				}
				if (value <= 0)
				{
					unsure = true;
					break;
				}
				if (pocket < value)
				{
					break;
				}
				pocket -= value;
				level++;
				num++;
			}
		}
		return num;
	}

	private static void Save()
	{
		try
		{
			Dictionary<string, int> value;
			lock (Gate)
			{
				value = Levels.ToDictionary((KeyValuePair<int, int> p) => p.Key.ToString(), (KeyValuePair<int, int> p) => p.Value);
			}
			Directory.CreateDirectory(Path.GetDirectoryName(File_));
			File.WriteAllText(File_, JsonSerializer.Serialize(value, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}

	private static int ScanLogs()
	{
		int num = 0;
		string[] array = new string[2] { "Player-prev.log", "Player.log" };
		foreach (string path in array)
		{
			try
			{
				string path2 = Path.Combine(GameLogs, path);
				if (!File.Exists(path2))
				{
					continue;
				}
				int num2 = -1;
				using FileStream stream = new FileStream(path2, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				using StreamReader streamReader = new StreamReader(stream);
				string text;
				while ((text = streamReader.ReadLine()) != null)
				{
					if (text.IndexOf("Setting cached [", StringComparison.Ordinal) < 0)
					{
						continue;
					}
					Match match = Cached.Match(text);
					if (!match.Success)
					{
						continue;
					}
					int num3 = int.Parse(match.Groups[2].Value);
					if (match.Groups[1].Value == "Level")
					{
						num2 = num3;
						continue;
					}
					if (num2 >= 0 && num3 > 0)
					{
						lock (Gate)
						{
							int num4 = num2 + 1;
							if (num4 >= 299)
							{
								num2 = -1;
								continue;
							}
							if (!Levels.ContainsKey(num4))
							{
								Levels[num4] = num3;
								num++;
							}
						}
					}
					num2 = -1;
				}
			}
			catch
			{
			}
		}
		return num;
	}
}
