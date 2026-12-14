#nullable disable
using System.Collections.Generic;

namespace BetterAmongUs.Farm.Client;

public sealed class Preset
{
	private static readonly HashSet<string> LaterFields = new HashSet<string> { "soloadaptive", "solotarget" };

	public const string FirstRun = "Solo Farm";

	public string Name { get; set; } = "";

	public string Icon { get; set; } = "";

	public string IconFile { get; set; } = "";

	public bool Favourite { get; set; }

	public Dictionary<string, double> Values { get; set; } = new Dictionary<string, double>();

	public List<string> Leave { get; set; } = new List<string>();

	public double Get(string command, double fallback = 0.0)
	{
		if (!Values.TryGetValue(command, out var value))
		{
			return fallback;
		}
		return value;
	}

	public bool On(string command)
	{
		return Get(command) >= 0.5;
	}

	public void Set(string command, double value)
	{
		Values[command] = value;
	}

	public Preset Copy()
	{
		Preset preset = new Preset
		{
			Name = Name,
			Icon = Icon,
			IconFile = IconFile
		};
		if (Leave != null)
		{
			preset.Leave = new List<string>(Leave);
		}
		foreach (KeyValuePair<string, double> value in Values)
		{
			preset.Values[value.Key] = value.Value;
		}
		return preset;
	}

	public static bool IsGlobal(string command)
	{
		switch (command)
		{
		default:
			return command == "solotarget";
		case "killseconds":
		case "protectseconds":
		case "soloadaptive":
			return true;
		}
	}

	public IEnumerable<string> Commands()
	{
		PresetField[] all = PresetField.All;
		foreach (PresetField presetField in all)
		{
			if (!IsGlobal(presetField.Command))
			{
				string text = ((presetField.Command == "protectseconds") ? "killseconds" : presetField.Command);
				if (!Leaves(text) && (!LaterFields.Contains(presetField.Command) || Values.ContainsKey(text)))
				{
					yield return presetField.Command + " " + presetField.Wire(Get(text, presetField.Default));
				}
			}
		}
	}

	public bool Leaves(string command)
	{
		if (Leave != null)
		{
			return Leave.Contains(command);
		}
		return false;
	}

	public void SetLeave(string command, bool leave)
	{
		if (Leave == null)
		{
			Leave = new List<string>();
		}
		Leave.Remove(command);
		if (leave)
		{
			Leave.Add(command);
		}
	}

	public void Complete()
	{
		PresetField[] all = PresetField.All;
		foreach (PresetField presetField in all)
		{
			if (!Values.ContainsKey(presetField.Command))
			{
				Values[presetField.Command] = presetField.Default;
			}
		}
	}

	public static Preset SoloFarm()
	{
		return new Preset
		{
			Name = "Solo Farm",
			Icon = "au_vanish",
			Values = 
			{
				["killgap"] = 85.0,
				["minshieldage"] = 20.0,
				["killseconds"] = 60.0,
				["killguard"] = 1.0,
				["autokill"] = 1.0,
				["sololoop"] = 1.0,
				["sologap"] = 25.0,
				["soloburst"] = 40.0,
				["solopack"] = 1.0,
				["protectseconds"] = 60.0,
				["autoprotect"] = 0.0,
				["roundseconds"] = 0.0,
				["endatalive"] = 0.0,
				["endonturn"] = 1.0,
				["forceroles"] = 1.0,
				["keepalive"] = 1.0,
				["autostart"] = 0.0,
				["autonext"] = 0.0,
				["startdelay"] = 2000.0,
				["countdown"] = 0.0,
				["skipcutscene"] = 0.0,
				["nextdelay"] = 2500.0,
				["killrange"] = 10.0,
				["ultrarange"] = 1.0,
				["autokickmode"] = 0.0,
				["disablevotekick"] = 1.0,
				["drainspeed"] = 0.0,
				["fastgap"] = 500.0,
				["drainstop"] = 100.0
			}
		};
	}

	public static Preset Drain()
	{
		return new Preset
		{
			Name = "Drain",
			Icon = "au_dead_body_symbol",
			Values = 
			{
				["killgap"] = 80.0,
				["minshieldage"] = 20.0,
				["killseconds"] = 300.0,
				["killguard"] = 0.0,
				["autokill"] = 0.0,
				["sololoop"] = 0.0,
				["sologap"] = 40.0,
				["soloburst"] = 1.0,
				["solopack"] = 0.0,
				["protectseconds"] = 300.0,
				["autoprotect"] = 0.0,
				["roundseconds"] = 300.0,
				["endatalive"] = 0.0,
				["endonturn"] = 0.0,
				["forceroles"] = 1.0,
				["keepalive"] = 0.0,
				["autostart"] = 1.0,
				["autonext"] = 1.0,
				["startdelay"] = 250.0,
				["countdown"] = 1.0,
				["skipcutscene"] = 1.0,
				["nextdelay"] = 250.0,
				["killrange"] = 10.0,
				["ultrarange"] = 0.0,
				["autokickmode"] = 0.0,
				["disablevotekick"] = 1.0,
				["drainspeed"] = 3.0,
				["fastgap"] = 200.0,
				["drainstop"] = 100.0
			}
		};
	}

	public static Preset Off()
	{
		return new Preset
		{
			Name = "OFF",
			Icon = "au_settings",
			Values = 
			{
				["killgap"] = 120.0,
				["minshieldage"] = 60.0,
				["killseconds"] = 0.0,
				["killguard"] = 1.0,
				["autokill"] = 0.0,
				["sololoop"] = 0.0,
				["sologap"] = 40.0,
				["soloburst"] = 1.0,
				["solopack"] = 0.0,
				["protectseconds"] = 0.0,
				["autoprotect"] = 0.0,
				["roundseconds"] = 60.0,
				["endatalive"] = 0.0,
				["endonturn"] = 0.0,
				["forceroles"] = 0.0,
				["keepalive"] = 0.0,
				["autostart"] = 0.0,
				["autonext"] = 0.0,
				["startdelay"] = 2000.0,
				["countdown"] = 0.0,
				["skipcutscene"] = 0.0,
				["nextdelay"] = 2500.0,
				["killrange"] = 0.0,
				["ultrarange"] = 0.0,
				["autokickmode"] = 0.0,
				["disablevotekick"] = 1.0,
				["drainspeed"] = 0.0,
				["fastgap"] = 500.0,
				["drainstop"] = 100.0
			}
		};
	}

	public static List<Preset> Defaults()
	{
		return new List<Preset>
		{
			SoloFarm(),
			Drain(),
			Off()
		};
	}
}
