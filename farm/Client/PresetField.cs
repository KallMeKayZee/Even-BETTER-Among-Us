#nullable disable
using System;
using System.Globalization;

namespace BetterAmongUs.Farm.Client;

public sealed class PresetField
{
	public static readonly PresetField[] All = new PresetField[32]
	{
		F("killgap", "Kill rate limit", "", "", PresetKind.Millis, 0.0, 2000.0, 10.0, null, 120.0, 5.0, 100.0, hidden: true),
		F("minshieldage", "Shield settle", "", "", PresetKind.Millis, 0.0, 2000.0, 5.0, null, 60.0, 0.0, 0.0, hidden: true),
		F("killseconds", "Turn", "Solo", "", PresetKind.Seconds, 0.0, 3600.0),
		F("killguard", "Kill guard", "", "", PresetKind.Toggle, 0.0, 0.0, 1.0, null, 1.0, 0.0, 0.0, hidden: true),
		F("autokill", "Auto-kill", "", "", PresetKind.Toggle, 0.0, 0.0, 1.0, null, 0.0, 0.0, 0.0, hidden: true),
		F("sololoop", "Crack Loop", "Solo", "", PresetKind.Toggle),
		F("sologap", "Crack Interval", "Solo", "", PresetKind.Millis, 0.0, 200.0, 5.0, null, 25.0),
		F("map", "Map", "Rounds", "", PresetKind.Choice, 0.0, 5.0, 1.0, new string[6] { "Skeld", "Mira HQ", "Polus", "dlekS", "Airship", "Fungle" }),
		F("soloburst", "Packet Size", "Solo", "", PresetKind.Count, 1.0, 1000000.0, 1.0, null, 1.0),
		F("solopack", "Pack the Packets", "Solo", "", PresetKind.Toggle),
		F("soloadaptive", "Adaptive mode", "Solo", "", PresetKind.Toggle),
		F("solotarget", "Target crack rate", "Solo", "", PresetKind.Count, 50.0, 1000000.0, 100.0, null, 1400.0, 50.0, 2000.0),
		F("protectseconds", "Auto-protect turn", "", "", PresetKind.Seconds, 0.0, 3600.0, 1.0, null, 0.0, 0.0, 0.0, hidden: true),
		F("autoprotect", "Auto-protect", "", "", PresetKind.Toggle, 0.0, 0.0, 1.0, null, 0.0, 0.0, 0.0, hidden: true),
		F("roundseconds", "Round duration", "Rounds", "", PresetKind.Seconds, 0.0, 3600.0),
		F("endatalive", "End at alive", "Rounds", "", PresetKind.Count, 0.0, 15.0),
		F("endonturn", "End on turn end", "Rounds", "", PresetKind.Toggle),
		F("forceroles", "Force roles", "Rounds", "", PresetKind.Toggle),
		F("keepalive", "Dont end Round", "Rounds", "", PresetKind.Toggle),
		F("autostart", "Auto-start", "Drain", "", PresetKind.Toggle),
		F("autonext", "Quick Next", "Drain", "", PresetKind.Toggle),
		F("startdelay", "Idle wait", "Drain", "", PresetKind.Millis, 0.0, 10000.0, 250.0, null, 2000.0),
		F("countdown", "Start countdown", "Drain", "", PresetKind.Beats, 0.0, 10.0),
		F("skipcutscene", "Intro Skip", "Drain", "", PresetKind.Toggle),
		F("drainspeed", "Fast drain", "Drain", "", PresetKind.Choice, 0.0, 3.0, 1.0, new string[4] { "Off", "Low", "Mid", "Max" }),
		F("drainstop", "Stop draining at level", "Drain", "", PresetKind.Count, 0.0, 299.0, 5.0, null, 100.0),
		F("fastgap", "Fast drain gap", "Drain", "", PresetKind.Millis, 0.0, 5000.0, 50.0, null, 500.0),
		F("nextdelay", "Wait on Endscreen", "Drain", "", PresetKind.Millis, 0.0, 10000.0, 250.0, null, 2500.0),
		F("killrange", "Kill range", "", "", PresetKind.Units, 0.0, 10.0, 0.25, null, 0.0, 0.0, 0.0, hidden: true),
		F("ultrarange", "Ultra distance", "", "", PresetKind.Toggle, 0.0, 0.0, 1.0, null, 0.0, 0.0, 0.0, hidden: true),
		F("autokickmode", "Gatekeeper", "", "", PresetKind.Choice, 0.0, 2.0, 1.0, new string[3] { "Off", "Kick", "Ban" }, 0.0, 0.0, 0.0, hidden: true),
		F("disablevotekick", "Disable vote kick", "Rounds", "", PresetKind.Toggle, 0.0, 0.0, 1.0, null, 1.0)
	};

	public static readonly (string Group, string Tab)[] Tabs = new(string, string)[3]
	{
		("Solo", "ACTION"),
		("Rounds", "ROUNDS"),
		("Drain", "DRAIN")
	};

	public string Command { get; private set; }

	public string Label { get; private set; }

	public string Group { get; private set; }

	public string Note { get; private set; }

	public PresetKind Kind { get; private set; }

	public double Min { get; private set; }

	public double Max { get; private set; }

	public double Step { get; private set; }

	public double FineStep { get; private set; }

	public double FineBelow { get; private set; }

	public string[] Choices { get; private set; }

	public bool Hidden { get; private set; }

	public double Default { get; private set; }

	public string Wire(double value)
	{
		if (Kind == PresetKind.Toggle)
		{
			if (!(value >= 0.5))
			{
				return "0";
			}
			return "1";
		}
		if (Kind == PresetKind.Units)
		{
			return value.ToString("0.##", CultureInfo.InvariantCulture);
		}
		return ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
	}

	public string Show(double value)
	{
		switch (Kind)
		{
		case PresetKind.Toggle:
			if (!(value >= 0.5))
			{
				return "Off";
			}
			return "On";
		case PresetKind.Choice:
		{
			int num2 = (int)Math.Round(value);
			if (Choices == null || num2 < 0 || num2 >= Choices.Length)
			{
				return num2.ToString();
			}
			return Choices[num2];
		}
		case PresetKind.Millis:
			return (int)Math.Round(value) + " ms";
		case PresetKind.Wait:
			if (!(value <= 0.0))
			{
				return (Math.Round(value) / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " s";
			}
			return "off";
		case PresetKind.Count:
			if (!(value <= 0.0))
			{
				return ((int)Math.Round(value)).ToString();
			}
			return "off";
		case PresetKind.Beats:
			if (!(value <= 0.0))
			{
				return (int)Math.Round(value) + "s";
			}
			return "off";
		case PresetKind.Units:
			if (!(value <= 0.0))
			{
				return value.ToString("0.##", CultureInfo.InvariantCulture) + "u";
			}
			return "lobby";
		default:
		{
			int num = (int)Math.Round(value);
			if (num <= 0)
			{
				return "no limit";
			}
			if (num < 60)
			{
				return num + "s";
			}
			if (num % 60 != 0)
			{
				return num / 60 + "m " + num % 60 + "s";
			}
			return num / 60 + "m";
		}
		}
	}

	public double Clamp(double value)
	{
		return Math.Max(Min, Math.Min(Max, value));
	}

	public double Nudge(double value, int by)
	{
		if (Kind == PresetKind.Toggle)
		{
			return (!(value >= 0.5)) ? 1 : 0;
		}
		if (Kind == PresetKind.Choice)
		{
			string[] choices = Choices;
			int num = ((choices == null) ? 1 : choices.Length);
			return (((int)Math.Round(value) + by) % num + num) % num;
		}
		if (FineStep > 0.0)
		{
			int num2 = (int)Math.Round(value);
			double num3 = (((double)num2 < FineBelow || (by < 0 && (double)num2 == FineBelow)) ? FineStep : Step);
			return Clamp((double)num2 + (double)by * num3);
		}
		if (Kind == PresetKind.Seconds)
		{
			int num4 = (int)Math.Round(value);
			int num5 = ((num4 > 300 || (num4 == 300 && by > 0)) ? 60 : 30);
			return Clamp(num4 + by * num5);
		}
		return Clamp(value + (double)by * Step);
	}

	private static PresetField F(string command, string label, string group, string note, PresetKind kind, double min = 0.0, double max = 0.0, double step = 1.0, string[] choices = null, double fallback = 0.0, double fineStep = 0.0, double fineBelow = 0.0, bool hidden = false)
	{
		return new PresetField
		{
			Command = command,
			Label = label,
			Group = group,
			Note = note,
			Kind = kind,
			Min = min,
			Max = max,
			Step = step,
			Choices = choices,
			Default = fallback,
			FineStep = fineStep,
			FineBelow = fineBelow,
			Hidden = hidden
		};
	}

	public static PresetField Find(string command)
	{
		PresetField[] all = All;
		foreach (PresetField presetField in all)
		{
			if (presetField.Command == command)
			{
				return presetField;
			}
		}
		return null;
	}
}
