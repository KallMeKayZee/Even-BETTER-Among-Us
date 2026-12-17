#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using BepInEx;
using UnityEngine;

namespace BetterAmongUs.Farm.Client;

public sealed class FarmSettings
{
	public List<Preset> Presets { get; set; } = new List<Preset>();

	public List<Routine> Routines { get; set; } = new List<Routine>();

	public string ActivePreset { get; set; } = "";

	public string LastRoutine { get; set; } = "";

	public int Turn { get; set; } = 60;

	public int XpGoal { get; set; }

	public bool StopAtGoal { get; set; }

	public bool SpoofOn { get; set; }

	public bool SpoofAuto { get; set; }

	public int SpoofLevel { get; set; } = 50;

	public string GlitchUrl { get; set; } = "";

	public int GlitchEverySeconds { get; set; } = 5;

	public string FakeGlitched { get; set; } = "";

	public string TrustedGlitched { get; set; } = "";

	public Dictionary<string, int> Keys { get; set; } = new Dictionary<string, int>
	{
		["DeadSwitch"] = 119,
		["Arm"] = 120,
		["Routine"] = 121,
		["KeepAlive"] = 117,
		["EndRound"] = 116,
		["AutoStart"] = 0,
		["SoloLoop"] = 0,
		["AutoNext"] = 0,
		["ForceRoles"] = 0,
		["VoteKick"] = 0,
		["Menu"] = 46
	};

	/// <summary>Bumped when a default key moves, so saved settings follow it once.</summary>
	public int KeysVersion { get; set; }

	public string SpoofIp { get; set; } = "";

	public int SpoofPort { get; set; } = 22023;

	public bool SpoofRegionPicked { get; set; }

	public bool RestartOnHang { get; set; } = true;

	public int HangSeconds { get; set; } = 45;

	public bool KeepAwake { get; set; } = true;

	public bool ResumeAfterRestart { get; set; } = true;

	public string ResumeRoutine { get; set; } = "";

	public bool ShowHud { get; set; } = true;

	public float MenuX { get; set; }

	public float MenuY { get; set; }

	public string SpoofBaseRegion { get; set; } = "";

	/// <summary>Colour theme of the window.</summary>
	public string Theme { get; set; } = "EBAU";

	/// <summary>Window size in percent.</summary>
	public int MenuScale { get; set; } = 100;

	public bool Animations { get; set; } = true;

	public bool Glow { get; set; } = true;

	/// <summary>Square corners instead of rounded ones.</summary>
	public bool Blocky { get; set; }

	public int Version { get; set; } = 1;

	/// <summary>Which set of built-in presets and routines these settings were brought up to.</summary>
	public int DefaultsVersion { get; set; }
}

/// <summary>
/// The Auto Farm's controller: presets, routines, the glitched-server list, the drain reading and hotkeys.
/// The engine runs the game side; this class tells it what to do.
/// </summary>
public static class FarmClient
{
	public static FarmSettings S = new FarmSettings();

	private static string FilePath => Path.Combine(Paths.ConfigPath, "ebau.farm.json");

	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	private static GlitchList _gl;

	private static string _raw = "";

	private static JsonElement _state;

	private static bool _have;

	private static float _nextParse;

	private static int _lastFrame = -1;

	private static string _routineSent;

	private static int _routineStoppedRun = -1;

	private static bool _drainSawPocket;

	private static int _drainSent = -1;

	private static DateTime _drainSentAt;

	private static string _glitchedSent;

	private static string _nearSent;

	private static DateTime _glitchedSentAt;

	private static List<string> _onlyCodes = new List<string>();

	private static readonly Dictionary<int, bool> _down = new Dictionary<int, bool>();

	public static Action OpenMenu;

	public static Action<string> Toast;

	public static string LastMessage = "";

	public static bool Ready { get; private set; }

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vKey);

	public static void Init()
	{
		Load();
		XpTable.Load();
		GlitchList.SetFakes(S.FakeGlitched);
		_gl = new GlitchList(null);
		FarmHotkeys.Handler = Frame;
		Ready = true;
		Send("killseconds " + S.Turn.ToString(CultureInfo.InvariantCulture));
		Send("protectseconds " + S.Turn.ToString(CultureInfo.InvariantCulture));
		PushSpoof();
	}

	// ---------- storage ----------

	public static void Load()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				FarmSettings farmSettings = JsonSerializer.Deserialize<FarmSettings>(File.ReadAllText(FilePath), Json);
				if (farmSettings != null)
				{
					S = farmSettings;
				}
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Auto Farm settings could not be read, using defaults: " + ex.Message));
		}
		if (S.Presets == null || S.Presets.Count == 0)
		{
			S.Presets = Preset.Defaults();
		}
		foreach (Preset preset in S.Presets)
		{
			preset.Complete();
		}
		if (S.Routines == null || S.Routines.Count == 0)
		{
			S.Routines = DefaultRoutines();
		}
		BringDefaultsUp();
		foreach (Preset preset in S.Presets)
		{
			preset.Complete();
		}
		if (S.Keys == null)
		{
			S.Keys = new FarmSettings().Keys;
		}
		foreach (KeyValuePair<string, int> key in new FarmSettings().Keys)
		{
			if (!S.Keys.ContainsKey(key.Key))
			{
				S.Keys[key.Key] = key.Value;
			}
		}
		if (S.KeysVersion < 1)
		{
			// The menu key moved from F7 to Delete
			if (S.Keys.TryGetValue("Menu", out int menuKey) && menuKey == 118)
			{
				S.Keys["Menu"] = 46;
			}
			S.KeysVersion = 1;
		}
		Save();
	}

	public static void Save()
	{
		try
		{
			File.WriteAllText(FilePath, JsonSerializer.Serialize(S, Json));
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Auto Farm settings could not be saved: " + ex.Message));
		}
	}

	private static RoutineStep St(string kind, string text = "", int n = 0, int n2 = 0, bool flag = false)
	{
		return new RoutineStep
		{
			Kind = kind,
			Text = text,
			Number = n,
			Number2 = n2,
			Flag = flag
		};
	}

	private static List<SideStack> Quiet()
	{
		return new List<SideStack>
		{
			new SideStack
			{
				Steps = new List<RoutineStep>
				{
					St("set", "soloquiet 1"),
					St("set", "mutejoin 1"),
					St("set", "muterole 1"),
					St("set", "mutestart 1"),
					St("set", "muteend 1")
				}
			}
		};
	}

	public static List<Routine> DefaultRoutines()
	{
		return new List<Routine>
		{
			LevelFarm("Automatic Level Farm", "Drain"),
			LevelFarm("Bean Farm", "Bean Drain")
		};
	}

	/// <summary>
	/// Banks XP in a glitch lobby with Solo Farm, then plays 30 second rounds back to back with the drain preset
	/// until the XP is spent, and starts again. The Bean Farm drains as a crewmate who finishes every task.
	/// </summary>
	private static Routine LevelFarm(string name, string drainPreset)
	{
		return new Routine
		{
			Name = name,
			AutoArm = false,
			Sides = Quiet(),
			Steps = new List<RoutineStep>
			{
				St("set", "playstation 1"),
				St("leave"),
				St("region", "Europe"),
				St("create", "", 4),
				St("testround", "", 0, 5),
				St("preset", "Solo Farm"),
				St("set", "startcountdown 1"),
				St("begin"),
				St("wait", "", 1),
				St("arm"),
				St("wait", "", 3, 0, flag: true),
				St("preset", drainPreset),
				St("drained", "", 40),
				St("repeat")
			}
		};
	}

	private static readonly string[] RetiredRoutines = new string[1] { "Level Farm (glitched servers)" };

	/// <summary>
	/// Once, on the first start of 1.18.7: the built-in presets and routines become the ones that run as they come,
	/// and the ones a player made are kept. The old settings file is copied aside first.
	/// </summary>
	private static void BringDefaultsUp()
	{
		if (S.DefaultsVersion >= 2)
		{
			return;
		}
		try
		{
			if (File.Exists(FilePath))
			{
				File.Copy(FilePath, Path.Combine(Path.GetDirectoryName(FilePath) ?? "", "ebau.farm.before-1.18.7.json"), true);
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Auto Farm: the old settings could not be copied aside: " + ex.Message));
		}
		foreach (Preset fresh in Preset.Defaults())
		{
			int at = S.Presets.FindIndex((Preset x) => x.Name == fresh.Name);
			if (at >= 0)
			{
				fresh.Favourite = S.Presets[at].Favourite;
				fresh.IconFile = S.Presets[at].IconFile;
				S.Presets[at] = fresh;
				continue;
			}
			int drain = S.Presets.FindIndex((Preset x) => x.Name == "Drain");
			if (drain >= 0)
			{
				S.Presets.Insert(drain + 1, fresh);
			}
			else
			{
				S.Presets.Add(fresh);
			}
		}
		S.Routines.RemoveAll((Routine r) => Array.IndexOf(RetiredRoutines, r.Name) >= 0);
		foreach (Routine fresh in DefaultRoutines())
		{
			int at = S.Routines.FindIndex((Routine x) => x.Name == fresh.Name);
			if (at >= 0)
			{
				fresh.Key = S.Routines[at].Key;
				S.Routines[at] = fresh;
			}
			else
			{
				S.Routines.Add(fresh);
			}
		}
		if (FindRoutine(S.LastRoutine) == null)
		{
			S.LastRoutine = "Automatic Level Farm";
		}
		S.DefaultsVersion = 2;
		FarmConfig.Logger.LogInfo((object)"Auto Farm: the built-in presets and routines were updated for 1.18.7 (your own are kept; the old file is ebau.farm.before-1.18.7.json).");
	}

	// ---------- engine link ----------

	public static void Send(string command)
	{
		Link.Send(command);
	}

	public static bool Has => _have;

	public static JsonElement State => _state;

	private static Dictionary<string, JsonElement> _index = new Dictionary<string, JsonElement>();

	private static bool Get(string key, out JsonElement value)
	{
		if (_have)
		{
			return _index.TryGetValue(key, out value);
		}
		value = default(JsonElement);
		return false;
	}

	private static void Parse()
	{
		string latest = Link.Latest;
		if (latest.Length == 0 || ReferenceEquals(latest, _raw))
		{
			return;
		}
		_raw = latest;
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(latest);
			_state = jsonDocument.RootElement.Clone();
			// Index the fields once, so every lookup this frame is a dictionary hit instead of a scan
			var index = new Dictionary<string, JsonElement>(256);
			if (_state.ValueKind == JsonValueKind.Object)
			{
				foreach (JsonProperty item in _state.EnumerateObject())
				{
					index[item.Name] = item.Value;
				}
			}
			_index = index;
			_drainFrame = -1;
			_have = true;
		}
		catch
		{
		}
	}

	public static float F(string key, float fallback = 0f)
	{
		if (Get(key, out var value) && value.ValueKind == JsonValueKind.Number)
		{
			return (float)value.GetDouble();
		}
		return fallback;
	}

	public static int I(string key, int fallback = 0)
	{
		if (Get(key, out var value) && value.ValueKind == JsonValueKind.Number)
		{
			return (int)Math.Round(value.GetDouble());
		}
		return fallback;
	}

	public static bool B(string key)
	{
		if (Get(key, out var value))
		{
			if (value.ValueKind == JsonValueKind.True)
			{
				return true;
			}
			if (value.ValueKind == JsonValueKind.Number)
			{
				return value.GetDouble() != 0.0;
			}
		}
		return false;
	}

	public static string T(string key)
	{
		if (Get(key, out var value))
		{
			if (value.ValueKind == JsonValueKind.String)
			{
				return value.GetString() ?? "";
			}
			if (value.ValueKind == JsonValueKind.Number)
			{
				return value.GetDouble().ToString(CultureInfo.InvariantCulture);
			}
		}
		return "";
	}

	// ---------- every frame ----------

	private static void Frame(bool gameReady)
	{
		if (Time.frameCount == _lastFrame)
		{
			return;
		}
		_lastFrame = Time.frameCount;
		Keys(gameReady);
		if (Time.unscaledTime < _nextParse)
		{
			return;
		}
		_nextParse = Time.unscaledTime + 0.1f;
		Parse();
		if (!_have)
		{
			return;
		}
		try
		{
			_gl.Watch(T("lobbyCode"), S.GlitchUrl, S.GlitchEverySeconds);
			_gl.Tick();
			PushGlitched(force: false);
			PushDrain();
			PushRoutine();
			GoalCheck();
			if (!LobbyReading() && I("level") > 0 && I("xpForNext") > 0)
			{
				XpTable.Record(I("level"), I("xpForNext"));
			}
		}
		catch (Exception ex)
		{
			FarmConfig.Logger.LogWarning((object)("Auto Farm tick: " + ex.Message));
		}
	}

	private static bool Pressed(int vk)
	{
		if (vk <= 0)
		{
			return false;
		}
		bool flag = (GetAsyncKeyState(vk) & 0x8000) != 0;
		_down.TryGetValue(vk, out var value);
		_down[vk] = flag;
		return flag && !value;
	}

	private static void Keys(bool gameReady)
	{
		bool chat = B("chatOpen");
		foreach (KeyValuePair<string, int> key in S.Keys)
		{
			if (!Pressed(key.Value))
			{
				continue;
			}
			if (chat && key.Key != "DeadSwitch")
			{
				continue;
			}
			try
			{
				OnKey(key.Key);
			}
			catch (Exception ex)
			{
				FarmConfig.Logger.LogWarning((object)("Hotkey " + key.Key + ": " + ex.Message));
			}
		}
	}

	public static void OnKey(string name)
	{
		switch (name)
		{
		case "DeadSwitch":
			DeadSwitch();
			break;
		case "Arm":
			SetArmed(!B("armed"));
			break;
		case "Routine":
			ToggleRoutine();
			break;
		case "SoloLoop":
			Send("sololoop " + (B("soloFarming") ? "0" : "1"));
			break;
		case "AutoNext":
			Send("autonext " + (B("autoNext") ? "0" : "1"));
			break;
		case "ForceRoles":
			Send("forceroles " + (B("forceRoles") ? "0" : "1"));
			break;
		case "VoteKick":
			Send("disablevotekick " + (B("disableVoteKick") ? "0" : "1"));
			break;
		case "AutoStart":
			Send("autostart " + (B("autoStart") ? "0" : "1"));
			break;
		case "KeepAlive":
			Send("keepalive " + (B("keepAlive") ? "0" : "1"));
			break;
		case "EndRound":
			Send("endround");
			break;
		case "Menu":
			OpenMenu?.Invoke();
			break;
		}
	}

	public static void SetArmed(bool on)
	{
		Send("arm " + (on ? "1" : "0"));
	}

	public static void DeadSwitch()
	{
		Send("arm 0");
		Say("Actions paused.");
	}

	private static void Say(string text)
	{
		LastMessage = text;
		Toast?.Invoke(text);
	}

	// ---------- presets ----------

	public static Preset FindPreset(string name)
	{
		return S.Presets.FirstOrDefault((Preset p) => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
	}

	public static void ApplyPreset(Preset preset)
	{
		if (preset == null)
		{
			return;
		}
		Send("arm 0");
		foreach (string item in preset.Commands())
		{
			Send(item);
		}
		S.ActivePreset = preset.Name;
		Save();
		Say("Preset " + preset.Name + " applied.");
	}

	public static void SetTurn(int seconds)
	{
		S.Turn = Math.Max(0, Math.Min(3600, seconds));
		Save();
		Send("killseconds " + S.Turn.ToString(CultureInfo.InvariantCulture));
		Send("protectseconds " + S.Turn.ToString(CultureInfo.InvariantCulture));
	}

	public static void PushSpoof()
	{
		Send("shownlevel " + (S.SpoofOn ? S.SpoofLevel : 0).ToString(CultureInfo.InvariantCulture));
		Send("autospoof " + (S.SpoofAuto ? S.SpoofLevel : 0).ToString(CultureInfo.InvariantCulture));
	}

	// ---------- routines ----------

	public static Routine FindRoutine(string name)
	{
		return S.Routines.FirstOrDefault((Routine r) => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
	}

	public static bool RoutineRunning
	{
		get
		{
			if (B("routineActive"))
			{
				return I("routineRuns") != _routineStoppedRun;
			}
			return false;
		}
	}

	private static string Clean(string text)
	{
		return (text ?? "").Replace("|", " ").Trim();
	}

	public static bool IsServerAuto(RoutineStep step)
	{
		if (step != null && step.Kind == "server")
		{
			if (!((step.Text ?? "") == "auto"))
			{
				return (step.Text ?? "").StartsWith("auto:", StringComparison.Ordinal);
			}
			return true;
		}
		return false;
	}

	private static List<string> ServerCodes(RoutineStep step)
	{
		string text = ((step == null) ? "" : (step.Text ?? ""));
		int num = text.IndexOf(':');
		if (num < 0)
		{
			return new List<string>();
		}
		return (from c in text.Substring(num + 1).Split(new char[3] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
			select c.Trim().ToUpperInvariant() into c
			where c.Length > 0
			select c).Distinct().ToList();
	}

	public static readonly string[] RegionNames = new string[4] { "Europe", "North America", "Asia", "AUGL" };

	public static string Compile(Routine routine)
	{
		return string.Join("|", CompileLines(routine, null));
	}

	/// <summary>For each line the engine runs, the index of the block in the routine that made it.</summary>
	public static List<int> StepOwners(Routine routine)
	{
		List<int> owners = new List<int>();
		CompileLines(routine, owners);
		return owners;
	}

	private static List<string> CompileLines(Routine routine, List<int> owners)
	{
		List<string> list = new List<string> { "name=" + Clean(routine.Name) };
		for (int stepIndex = 0; stepIndex < routine.Steps.Count; stepIndex++)
		{
			RoutineStep step = routine.Steps[stepIndex];
			int before = list.Count;
			switch (step.Kind)
			{
			case "leave":
			case "begin":
			case "nextonce":
			case "checkgl":
			case "altjoin":
			case "arm":
			case "repeat":
			case "faketest":
				list.Add(step.Kind);
				break;
			case "create":
				list.Add((step.Number > 0) ? ("create p=" + step.Number) : "create");
				break;
			case "waitgl":
				list.Add("waitgl t=" + Math.Max(0, step.Number));
				break;
			case "testround":
				list.Add("testround t=" + Math.Max(1, (step.Number2 <= 0) ? 10 : step.Number2));
				break;
			case "drained":
				list.Add("drained t=" + Math.Max(1, (step.Number <= 0) ? 20 : step.Number));
				break;
			case "drainrounds":
				list.Add("drainrounds " + Math.Max(1, (step.Number <= 0) ? 80 : step.Number));
				break;
			case "region":
				list.Add("region " + Clean((step.Text.Length == 0) ? RegionNames[0] : step.Text));
				break;
			case "server":
				if (IsServerAuto(step))
				{
					list.Add(step.Flag ? "server auto region" : "server auto");
				}
				else if (Clean(step.Text).Length > 0 && step.Number > 0)
				{
					list.Add("server " + Clean(step.Text).Replace(" ", "") + " " + step.Number.ToString(CultureInfo.InvariantCulture));
				}
				break;
			case "until":
				list.Add("until g=" + (step.Flag ? 1 : 0) + " p=" + Math.Max(0, step.Number) + " t=" + Math.Max(1, (step.Number2 <= 0) ? 10 : step.Number2));
				break;
			case "wait":
				list.Add((step.Flag ? "waitturn " : "wait ") + (Math.Max(0, step.Number) * ((step.Number2 == 1) ? 60 : 1)).ToString(CultureInfo.InvariantCulture));
				break;
			case "set":
				if (step.Text.Trim().Length > 0)
				{
					list.Add("do " + Clean(step.Text.Trim()));
				}
				break;
			case "preset":
			{
				Preset preset = FindPreset(step.Text);
				if (preset == null)
				{
					break;
				}
				list.Add("do arm 0");
				foreach (string item in preset.Commands())
				{
					list.Add("do " + item);
				}
				list.Add("mark " + Clean(preset.Name));
				if (routine.AutoArm)
				{
					list.Add("arm");
				}
				break;
			}
			}
			if (owners != null)
			{
				for (int k = before; k < list.Count; k++)
				{
					owners.Add(stepIndex);
				}
			}
		}
		return list;
	}

	public static bool AtLevelLimit(out string why)
	{
		why = "";
		int num = ShownLevel();
		if (S.StopAtGoal && S.XpGoal > 0 && num > 0 && num >= S.XpGoal)
		{
			why = "Level " + num.ToString("N0", CultureInfo.InvariantCulture) + " has reached the goal of " + S.XpGoal.ToString("N0", CultureInfo.InvariantCulture) + ". Raise the goal or switch off Stop at goal.";
			return true;
		}
		return false;
	}

	public static void StartRoutine(Routine routine)
	{
		if (routine == null)
		{
			return;
		}
		if (StoreBlock.Blocked)
		{
			S.ResumeRoutine = "";
			Save();
			Say(StoreBlock.Why);
			return;
		}
		if (AtLevelLimit(out var why))
		{
			Say(why);
			return;
		}
		_routineStoppedRun = -1;
		_onlyCodes = ServerCodes(routine.Steps.FirstOrDefault(IsServerAuto));
		PushGlitched(force: true);
		_drainSawPocket = false;
		_drainSent = -1;
		string text = Compile(routine);
		_routineSent = text;
		Send("routine " + text);
		RunSides(routine);
		S.ActivePreset = "routine:" + routine.Name;
		S.LastRoutine = routine.Name;
		S.ResumeRoutine = routine.Name;
		Save();
		Say(routine.Name + " started.");
	}

	public static void StopRoutine()
	{
		_routineStoppedRun = I("routineRuns");
		Send("routinestop");
		S.ResumeRoutine = "";
		Save();
		Say("Routine stopped.");
	}

	/// <summary>Set by the mod: what a stop pressed by the player does after the routine stops.</summary>
	public static Action LeaveToMenu;

	public static void ToggleRoutine()
	{
		if (RoutineRunning)
		{
			StopRoutine();
			LeaveToMenu?.Invoke();
			return;
		}
		StartRoutine(FindRoutine(S.LastRoutine) ?? S.Routines.FirstOrDefault());
	}

	private static void RunSides(Routine routine)
	{
		if (routine.Sides == null)
		{
			return;
		}
		foreach (SideStack side in routine.Sides)
		{
			if ((side.Start ?? "") != "")
			{
				continue;
			}
			foreach (RoutineStep step in side.Steps)
			{
				if (step.Kind == "arm")
				{
					Send("arm 1");
				}
				else if (step.Kind == "set" && !string.IsNullOrWhiteSpace(step.Text))
				{
					Send(Clean(step.Text));
				}
			}
		}
	}

	private static void PushRoutine()
	{
		if (!RoutineRunning)
		{
			_routineSent = null;
			return;
		}
		Routine routine = S.Routines.FirstOrDefault((Routine r) => Clean(r.Name) == T("routineName"));
		if (routine != null)
		{
			string text = Compile(routine);
			if (text != _routineSent)
			{
				_routineSent = text;
				Send("routineupdate " + text);
			}
		}
	}

	private static void GoalCheck()
	{
		if (RoutineRunning && AtLevelLimit(out var why))
		{
			StopRoutine();
			S.ResumeRoutine = "";
			Send("arm 0");
			Say(why);
		}
	}

	// ---------- glitched servers and the drain reading ----------

	public static GlitchList Glitch => _gl;

	private static List<string> List(string csv)
	{
		return (from s in (csv ?? "").Split(new char[3] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
			select s.Trim().ToUpperInvariant() into s
			where s.Length > 0
			select s).Distinct().ToList();
	}

	public static void PushGlitched(bool force)
	{
		if (_gl == null || !_gl.Answered)
		{
			return;
		}
		string text = string.Join(",", _gl.Servers.OrderBy((string s) => s, StringComparer.Ordinal));
		bool flag = (DateTime.UtcNow - _glitchedSentAt).TotalSeconds > 30.0;
		List<string> list = GlitchList.PlacesOf(_gl.Servers);
		List<string> only = List(S.TrustedGlitched);
		if (only.Count == 0)
		{
			only = _onlyCodes;
		}
		string text2;
		List<string> values;
		if (only != null && only.Count > 0)
		{
			values = GlitchList.PlacesOf(_gl.Servers.Where((string s) => only.Contains((s ?? "").Trim().ToUpperInvariant())));
			text2 = string.Join(",", values);
		}
		else
		{
			values = list;
			text2 = string.Join(",", GlitchList.Nearest(list));
			List<string> list2 = GlitchList.Unanswered(list);
			if (list2.Count > 0)
			{
				text2 = text2 + ";" + string.Join(",", list2);
			}
		}
		text2 = text2 + (text2.Contains(";") ? ";" : ";;") + string.Join(",", values);
		if (text2 != _nearSent || force || flag)
		{
			_nearSent = text2;
			Send("glservers " + text2);
		}
		if (force || flag || text != _glitchedSent)
		{
			_glitchedSent = text;
			_glitchedSentAt = DateTime.UtcNow;
			Send("glitched " + text);
		}
	}

	/// <summary>The last lobby was a glitch lobby and its level reading is known.</summary>
	public static bool GlitchKnown()
	{
		if (B("glitched") && I("realLevel") > 0 && I("level") > 0)
		{
			// The engine keeps a glitch lobby glitched when a long drain takes its level past the floor
			if (B("lobbyGlitched"))
			{
				return true;
			}
			int num = I("glitchFloor");
			return I("level") < ((num <= 0) ? 101 : num);
		}
		return false;
	}

	/// <summary>In a glitch lobby right now: in it or in one of its rounds, not back at the menus.</summary>
	public static bool LobbyReading()
	{
		if (GlitchKnown())
		{
			return B("inRound") || T("lobbyCode").Length > 0;
		}
		return false;
	}

	private static int _drainFrame = -1;

	private static int _drainLeft;

	private static bool _drainUnsure;

	public static int ToDrain(out bool unsure)
	{
		// Asked many times a frame by the window; the answer only changes with a new snapshot
		int frame = UnityEngine.Time.frameCount;
		if (frame == _drainFrame)
		{
			unsure = _drainUnsure;
			return _drainLeft;
		}
		_drainFrame = frame;
		unsure = false;
		_drainLeft = LobbyReading() ? XpTable.Remaining(I("level"), I("pocket"), I("xpForNext"), out unsure) : 0;
		_drainUnsure = unsure;
		return _drainLeft;
	}

	/// <summary>The level reached so far: in a glitch lobby, the real level plus what has drained in, without what is still to come.</summary>
	public static int LevelNow()
	{
		if (!GlitchKnown())
		{
			return I("level");
		}
		return I("realLevel") + I("carriedLevels") + Math.Max(0, I("level") - GlitchBase());
	}

	/// <summary>The level the glitch lobby started at (1 unless the server handed it a higher one).</summary>
	private static int GlitchBase()
	{
		int num = I("glitchBase");
		return (num <= 0) ? 1 : num;
	}

	public static int ShownLevel()
	{
		if (!LobbyReading())
		{
			return LevelNow();
		}
		bool unsure;
		return I("realLevel") + I("carriedLevels") + Math.Max(0, I("level") - GlitchBase()) + ToDrain(out unsure);
	}

	private static void PushDrain()
	{
		bool flag = LobbyReading();
		bool unsure;
		int num = ToDrain(out unsure);
		if (flag && num > 0 && !unsure)
		{
			_drainSawPocket = true;
		}
		if (!flag)
		{
			_drainSawPocket = false;
		}
		int num2 = (flag ? ((num > 0) ? 1 : ((_drainSawPocket && !unsure) ? 2 : 0)) : 0);
		if ((DateTime.UtcNow - _drainSentAt).TotalSeconds > 30.0 || num2 != _drainSent)
		{
			_drainSent = num2;
			_drainSentAt = DateTime.UtcNow;
			Send("drain " + num2);
		}
	}
}
