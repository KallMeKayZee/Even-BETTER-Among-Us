#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Routine
{
	private sealed class Instruction
	{
		public string Verb;

		public string Arg;
	}

	internal static volatile bool Active;

	internal static string Status = "idle";

	internal static int Step;

	internal static int Steps;

	internal static string Name = "";

	internal static string Mark = "";

	internal static string Ask = "";

	internal static int Runs;

	internal static string Phase = "boot";

	private static readonly List<Instruction> Script = new List<Instruction>();

	private static int _at;

	private static int _sub;

	private static float _resumeAt;

	private static float _since;

	private static int _tries;

	private static int _attempt;

	private static int _wantPlayers;

	private static HashSet<string> _glitched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static volatile bool _haveList;

	private static volatile int _drain;

	private static volatile bool _haveDrain;

	private const int DrainNothing = 0;

	private const int DrainRunning = 1;

	private const int DrainDone = 2;

	private static volatile bool _expectDrop;

	private static float _phaseAt = -1f;

	private static float _phaseSince;

	private static string _dropSeen = "";

	private static string _pending;

	private static int _throws;

	private static bool _lobbyPays;

	private const float MinLobbySeconds = 6f;

	private static int _createFails;

	internal static int Loops;

	private static int _quickTestedIn;

	private static int _quickTestFrom;

	private static bool _quickTest;

	private static int _ends;

	private static float _lastEndAt;

	private static int _drainedFromEnds;

	private static bool _drainedSawRunning;

	private static int _drainedGrants;

	private static int _roundsFrom;

	private static int _people;

	private static float Now => Time.realtimeSinceStartup;

	internal static void SetGlitched(string csv)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string[] array = (csv ?? "").Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim().ToUpperInvariant();
			if (text.Length > 0)
			{
				hashSet.Add(text);
			}
		}
		_glitched = hashSet;
		_haveList = true;
	}

	internal static void SetDrain(string arg)
	{
		if (int.TryParse((arg ?? "").Trim(), out var result))
		{
			_drain = result;
			_haveDrain = true;
		}
	}

	internal static void Update(string script)
	{
		if (!Active || string.IsNullOrWhiteSpace(script))
		{
			return;
		}
		Parse(script, out var name);
		if (string.Equals(name, Name, StringComparison.Ordinal))
		{
			_pending = script;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(76, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': edited in the menu - the new version starts with the next lap.");
			}
			logger.LogInfo(val);
		}
	}

	private static void TakePending()
	{
		if (_pending == null)
		{
			return;
		}
		string pending = _pending;
		_pending = null;
		string name;
		List<Instruction> list = Parse(pending, out name);
		if (list.Count != 0)
		{
			Script.Clear();
			Script.AddRange(list);
			Steps = list.Count;
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(29, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' updated - ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(list.Count);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" steps: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(pending);
			}
			logger.LogInfo(val);
		}
	}

	internal static void Run(string script)
	{
		string name;
		List<Instruction> list = Parse(script, out name);
		if (list.Count == 0)
		{
			Status = "nothing to do";
			FarmConfig.Logger.LogWarning((object)"Routine: the script had no steps.");
			return;
		}
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val;
		if (Active)
		{
			ManualLogSource logger = FarmConfig.Logger;
			val = new BepInExInfoLogInterpolatedStringHandler(35, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' replaces the running '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("'.");
			}
			logger.LogInfo(val);
		}
		Script.Clear();
		Script.AddRange(list);
		_pending = null;
		Name = name;
		Steps = list.Count;
		Step = 1;
		Runs++;
		_lobbyPays = false;
		Loops = 0;
		Laps.NewRun();
		Mark = "";
		Ask = "";
		_at = 0;
		_sub = 0;
		_tries = 0;
		_attempt = 0;
		_resumeAt = 0f;
		_since = Now;
		_expectDrop = false;
		Active = true;
		Status = "starting";
		StandDown("the walk");
		ManualLogSource logger2 = FarmConfig.Logger;
		val = new BepInExInfoLogInterpolatedStringHandler(29, 3, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(name);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' started - ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(list.Count);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" steps: ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(script);
		}
		logger2.LogInfo(val);
	}

	private static void StandDown(string why)
	{
		bool autoStart = Drain.AutoStart;
		bool armed = Farm.Armed;
		Drain.AutoStart = false;
		FarmConfig.AutoStart.Value = false;
		Farm.Armed = false;
		Farm.ClearTimers();
		if (autoStart || armed)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(112, 5, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(autoStart ? "auto-start" : "");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>((autoStart && armed) ? " and " : "");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(armed ? "the farm" : "");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" switched off for ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(why);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - a start or a farm action in a fresh lobby on a normal server is a Hacking kick.");
			}
			logger.LogInfo(val);
		}
	}

	internal static void Stop()
	{
		if (Active)
		{
			StandDown("the stop");
			Finish("stopped");
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(33, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' stopped by the client.");
			}
			logger.LogInfo(val);
		}
	}

	internal static bool Expected(string reason)
	{
		if (!Active)
		{
			return false;
		}
		bool flag = default(bool);
		if (_expectDrop)
		{
			ManualLogSource logger = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(72, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': disconnect (");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(reason);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(") was expected - the kill switch is not tripped.");
			}
			logger.LogInfo(val);
			return true;
		}
		if (Repeats())
		{
			Loops++;
			Laps.Finished(Loops);
			Status = "dropped (" + reason + ") - starting the cycle again";
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
			}
			logger2.LogWarning(val2);
			StandDown("the next lap");
			_expectDrop = false;
			_tries = 0;
			GoTo(0);
			Wait(5f);
			return true;
		}
		Finish("dropped: " + reason);
		return false;
	}

	internal static void Tick()
	{
		bool flag = default(bool);
		try
		{
			float now = Now;
			if (now - _phaseAt >= 0.25f)
			{
				_phaseAt = now;
				Sounds.ApplyAll();
				string phase = Phase;
				Phase = Where();
				if (Phase != phase)
				{
					float num = now - _phaseSince;
					_phaseSince = now;
					if (Phase == "round")
					{
						Cycle.RoundStarted();
					}
					if (Phase == "end")
					{
						_ends++;
						_lastEndAt = now;
					}
					ManualLogSource logger = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(24, 5, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Phase: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(phase);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" -> ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Phase);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" after ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(num, "0.0");
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s in ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(phase);
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Active ? $" (routine '{Name}' at step {Step})" : "");
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
					}
					logger.LogInfo(val);
				}
			}
			if (Active)
			{
				if (Window.Missing)
				{
					Status = "paused - the menu is closed";
				}
				else if (!DeadLobby() && !(now < _resumeAt))
				{
					Advance(now);
					_throws = 0;
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(28, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("' failed at step ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(Step);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val2);
			if (++_throws >= 10)
			{
				Finish("failed ten times running: " + ex.Message);
			}
			else
			{
				Fail("threw: " + ex.Message);
			}
		}
	}

	private static bool DeadLobby()
	{
		if (!_lobbyPays || Xp.Glitched)
		{
			return false;
		}
		_lobbyPays = false;
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(122, 3, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': the lobby un-glitched at step ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Step);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - the account reads as level ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Xp.Level);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" again and nothing more is paid here. Leaving now.");
		}
		logger.LogWarning(val);
		if (!Repeats())
		{
			StandDown("a dead lobby");
			Finish("the lobby un-glitched");
			return true;
		}
		Loops++;
		Laps.Finished(Loops);
		Status = "the lobby un-glitched - starting the cycle again";
		StandDown("the next lap");
		_expectDrop = false;
		_tries = 0;
		GoTo(0);
		_resumeAt = 0f;
		return true;
	}

	private static void Advance(float now)
	{
		if (_at < 0 || _at >= Script.Count)
		{
			Finish("done");
			return;
		}
		Instruction instruction = Script[_at];
		Step = _at + 1;
		bool flag = default(bool);
		switch (instruction.Verb)
		{
		case "leave":
			Leave(now);
			break;
		case "region":
			Region(instruction.Arg);
			break;
		case "server":
			Status = "server: " + instruction.Arg;
			if (!FixedServer.Set(instruction.Arg))
			{
				if (FixedServer.NoneInRegion)
				{
					Status = "waiting for a glitch lobby in " + Regions.CachedCurrent;
					Wait(10f);
				}
				else if (instruction.Arg.Trim().StartsWith("auto") && FixedServer.Custom != null)
				{
					ManualLogSource logger6 = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(80, 2, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("': no glitched server is listed - the lobby goes to the custom server ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(FixedServer.Custom);
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
					}
					logger6.LogInfo(val2);
					Next();
				}
				else
				{
					Fail(instruction.Arg.Trim().StartsWith("auto") ? "no glitched server is listed" : ("could not read the address '" + instruction.Arg + "'"));
				}
			}
			else
			{
				Next();
			}
			break;
		case "create":
			_wantPlayers = Number(instruction.Arg, 'p', 0);
			Create(now);
			break;
		case "until":
			Until(instruction.Arg);
			break;
		case "wait":
		{
			float.TryParse(instruction.Arg, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2);
			Status = ((_at + 1 < Script.Count && Script[_at + 1].Verb == "arm") ? ("waiting " + Json.Num(result2) + "s before the farm starts") : ("waiting " + Json.Num(result2) + "s"));
			Wait(Mathf.Max(0f, result2));
			Next();
			break;
		}
		case "waitturn":
		{
			float.TryParse(instruction.Arg, NumberStyles.Float, CultureInfo.InvariantCulture, out var result3);
			if (_sub == 0)
			{
				_sub = 1;
				_since = now;
			}
			float num2 = (float)Mathf.Max(0, FarmConfig.AutoKillSeconds.Value) + Mathf.Max(0f, result3) - (now - _since);
			if (num2 <= 0f)
			{
				Next();
				break;
			}
			Status = "farming, " + Mathf.CeilToInt(num2) + "s left";
			Wait(Mathf.Min(0.25f, num2));
			break;
		}
		case "do":
			Status = "set: " + instruction.Arg;
			Link.ApplyNow(instruction.Arg);
			Next();
			break;
		case "mark":
			Mark = instruction.Arg;
			Status = "applied " + instruction.Arg;
			Next();
			break;
		case "begin":
			Begin(now);
			break;
		case "checkgl":
			CheckGl();
			break;
		case "waitgl":
			WaitGl(instruction.Arg, now);
			break;
		case "faketest":
			if (_sub == 0)
			{
				if (Phase == "lobby" && Fast.Once())
				{
					_quickTestFrom = Fast.OnceDone;
					_sub = 1;
					_since = now;
					Status = "test round: quick";
					Wait(0.25f);
				}
				else
				{
					Status = "fake test round skipped";
					Next();
				}
			}
			else if (Fast.OnceDone != _quickTestFrom)
			{
				Status = "fake test round done";
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(35, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("': ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Status);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" - nothing was checked.");
				}
				logger2.LogInfo(val2);
				Next();
			}
			else if (Phase == "menu")
			{
				Fail("the fake test round lost the lobby");
			}
			else if (now - _since > 10f)
			{
				Fast.CancelOnce();
				Status = "fake test round did not come back";
				ManualLogSource logger3 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(24, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - going on.");
				}
				logger3.LogWarning(val);
				Next();
			}
			else
			{
				Wait(0.25f);
			}
			break;
		case "drained":
			Drained(instruction.Arg, now);
			break;
		case "drainrounds":
		{
			int.TryParse((instruction.Arg ?? "").Trim(), out var result);
			result = Math.Max(1, result);
			if (_sub == 0)
			{
				_sub = 1;
				_since = now;
				_roundsFrom = Fast.Rounds + _ends;
			}
			int num = Fast.Rounds + _ends - _roundsFrom;
			if (num >= result)
			{
				Status = "drain rounds done (" + result + ")";
				ManualLogSource logger5 = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("': ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Status);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
				}
				logger5.LogInfo(val2);
				Next();
			}
			else if (now - _since > (float)result * 6f + 60f)
			{
				Fail("only " + num + " of " + result + " drain rounds were played");
			}
			else
			{
				Status = "draining, round " + Math.Min(result, num + 1) + " of " + result;
				Wait(0.25f);
			}
			break;
		}
		case "testround":
			TestRound(instruction.Arg, now);
			break;
		case "arm":
			Arm();
			break;
		case "repeat":
		{
			Loops++;
			Laps.Finished(Loops);
			Status = "cycle " + Loops + " - starting again";
			ManualLogSource logger4 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(".");
			}
			logger4.LogInfo(val2);
			StandDown("the next lap");
			_tries = 0;
			GoTo(0);
			break;
		}
		case "altjoin":
			AltJoin(now);
			break;
		case "join":
			Join(instruction.Arg, now);
			break;
		case "nextonce":
			Status = "clicking through the end screen";
			Next_Once();
			break;
		default:
		{
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(33, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine: unknown step '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(instruction.Verb);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' skipped.");
			}
			logger.LogWarning(val);
			Next();
			break;
		}
		}
	}

	private static void Next()
	{
		_at++;
		_sub = 0;
		_attempt = 0;
		_since = Now;
		if (_at >= Script.Count)
		{
			Finish("done");
		}
	}

	private static void GoTo(int index)
	{
		_at = Math.Max(0, index);
		if (_at == 0)
		{
			_lobbyPays = false;
			TakePending();
		}
		_sub = 0;
		_attempt = 0;
		_since = Now;
	}

	private static void Wait(float seconds)
	{
		_resumeAt = Now + Mathf.Max(0f, seconds);
	}

	private static void Fail(string why)
	{
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(29, 3, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' failed at step ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Step);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(": ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(why);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
		}
		logger.LogWarning(val);
		if (Repeats())
		{
			Loops++;
			Laps.Finished(Loops);
			Status = why + " - starting the cycle again";
			StandDown("the next lap");
			_expectDrop = false;
			_tries = 0;
			GoTo(0);
			Wait(10f);
		}
		else
		{
			Finish(why);
		}
	}

	private static void Finish(string status)
	{
		Active = false;
		Step = 0;
		Ask = "";
		_expectDrop = false;
		_resumeAt = 0f;
		Status = status;
		if (status == "done")
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(20, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' finished.");
			}
			logger.LogInfo(val);
		}
	}

	private static void Leave(float now)
	{
		switch (_sub)
		{
		case 0:
		{
			if (Phase == "menu")
			{
				Status = "already at the menu";
				Next();
				break;
			}
			bool flag = TickPatch.Beat < _phaseSince || now - _phaseSince < 6f;
			if (Phase == "lobby" && flag && now - _phaseSince < 15f)
			{
				Status = "waiting for the lobby to finish loading";
				Wait(0.25f);
				break;
			}
			Status = "leaving the lobby";
			_expectDrop = true;
			Fast.Stand();
			try
			{
				AmongUsClient.Instance.ExitGame((DisconnectReasons)0);
			}
			catch (Exception ex)
			{
				_expectDrop = false;
				Fail("could not leave: " + ex.Message);
				break;
			}
			_sub = 1;
			_since = now;
			Wait(0.25f);
			break;
		}
		case 1:
			if (Phase == "menu")
			{
				_sub = 2;
				Wait(1f);
			}
			else if (now - _since > 20f)
			{
				_expectDrop = false;
				Fail("still not at the menu after 20s");
			}
			else
			{
				Wait(0.25f);
			}
			break;
		default:
			_expectDrop = false;
			Next();
			break;
		}
	}

	private static string Landed()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			string text = ((instance != null) ? ((InnerNetClient)instance).networkAddress : null);
			return string.IsNullOrEmpty(text) ? "" : (" (" + text + ":" + ((InnerNetClient)instance).networkPort + ")");
		}
		catch
		{
			return "";
		}
	}

	private static void Region(string arg)
	{
		Status = "region: " + arg;
		if (!Regions.Set(arg))
		{
			Fail("no region called '" + arg + "'");
			return;
		}
		Wait(0.4f);
		Next();
	}

	private static float CoolOff()
	{
		_createFails++;
		float num = Math.Min(300f, 20f * (float)Math.Pow(2.0, Math.Min(6, _createFails - 1)));
		Status = Status + ". Waiting " + (int)num + " s before asking again";
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(82, 3, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': create failed ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_createFails);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" time(s) in a row - leaving the matchmaker alone for ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>((int)num);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" s.");
		}
		logger.LogWarning(val);
		Wedged.CreateRefused(_createFails);
		return num;
	}

	private static void Create(float now)
	{
		bool flag = default(bool);
		switch (_sub)
		{
		case 0:
			if (Phase == "lobby")
			{
				Status = "in a lobby";
				Next();
				break;
			}
			if (Phase != "menu")
			{
				Status = "waiting for the menu";
				if (now - _since > 10f)
				{
					Fail("not at the menu");
				}
				else
				{
					Wait(0.25f);
				}
				break;
			}
			_attempt++;
			if (_attempt > 3)
			{
				Fail("could not create a lobby in 3 tries");
				break;
			}
			Status = ((_attempt == 1) ? "creating a lobby" : ("creating a lobby (try " + _attempt + ")"));
			_dropSeen = Drops.Last;
			_expectDrop = true;
			_sub = 1;
			break;
		case 1:
			try
			{
				MainMenuManager val4 = Object.FindObjectOfType<MainMenuManager>();
				CreateGameOptions val5 = (((Object)(object)val4 == (Object)null) ? null : val4.createGameScreen);
				if ((Object)(object)val5 == (Object)null)
				{
					FarmConfig.Logger.LogWarning((object)"Routine: no main menu found - creating through the client directly.");
					((InnerNetClient)AmongUsClient.Instance).NetworkMode = (NetworkModes)1;
					((MonoBehaviour)AmongUsClient.Instance).StartCoroutine(AmongUsClient.Instance.CoCreateOnlineGame());
					_sub = 4;
					_since = now;
					Wait(0.25f);
					break;
				}
				if (!((Component)val5).gameObject.activeInHierarchy)
				{
					val4.OpenCreateGame();
				}
			}
			catch (Exception ex2)
			{
				_expectDrop = false;
				Fail("could not open the create screen: " + ex2.Message);
				break;
			}
			_sub = 2;
			Wait(1.2f);
			break;
		case 2:
			try
			{
				MainMenuManager val2 = Object.FindObjectOfType<MainMenuManager>();
				CreateGameOptions val3 = (((Object)(object)val2 == (Object)null) ? null : val2.createGameScreen);
				if ((Object)(object)val3 != (Object)null)
				{
					val3.CoStartGame();
				}
			}
			catch (Exception ex)
			{
				_expectDrop = false;
				Fail("could not press create: " + ex.Message);
				break;
			}
			_sub = 3;
			Wait(1f);
			break;
		case 3:
			try
			{
				MainMenuManager val6 = Object.FindObjectOfType<MainMenuManager>();
				CreateGameOptions val7 = (((Object)(object)val6 == (Object)null) ? null : val6.createGameScreen);
				GameObject val8 = (((Object)(object)val7 == (Object)null) ? null : val7.confirmPopUp);
				if ((Object)(object)val8 != (Object)null && val8.activeInHierarchy && ((InnerNetClient)AmongUsClient.Instance).GameId == 0)
				{
					val7.Confirm();
				}
			}
			catch
			{
			}
			_sub = 4;
			_since = now;
			Wait(0.25f);
			break;
		case 4:
			if (Phase == "lobby")
			{
				_expectDrop = false;
				_sub = 5;
				_createFails = 0;
				Wedged.Working();
				Wait(1.5f);
			}
			else if (_dropSeen != Drops.Last)
			{
				_expectDrop = false;
				Status = "create dropped: " + Drops.Last;
				ManualLogSource logger2 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val9 = new BepInExWarningLogInterpolatedStringHandler(13, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val9).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val9).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val9).AppendLiteral("': ");
					((BepInExLogInterpolatedStringHandler)val9).AppendFormatted<string>(Status);
					((BepInExLogInterpolatedStringHandler)val9).AppendLiteral(".");
				}
				logger2.LogWarning(val9);
				Dismiss();
				_sub = 0;
				_since = now;
				Wait(CoolOff());
			}
			else if (now - _since > 30f)
			{
				_expectDrop = false;
				Status = "no lobby after 30s";
				ManualLogSource logger3 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val9 = new BepInExWarningLogInterpolatedStringHandler(13, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val9).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val9).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val9).AppendLiteral("': ");
					((BepInExLogInterpolatedStringHandler)val9).AppendFormatted<string>(Status);
					((BepInExLogInterpolatedStringHandler)val9).AppendLiteral(".");
				}
				logger3.LogWarning(val9);
				Dismiss();
				_sub = 0;
				_since = now;
				Wait(CoolOff());
			}
			else
			{
				Wait(0.25f);
			}
			break;
		default:
		{
			if (_wantPlayers > 0)
			{
				Capacity.Want(_wantPlayers);
			}
			Capacity.Note();
			Status = "lobby " + Code() + " on " + Regions.CachedCurrent + Landed();
			ManualLogSource logger = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogInfo(val);
			Next();
			break;
		}
		}
	}

	private static void Until(string arg)
	{
		bool flag = Number(arg, 'g', 0) == 1;
		int num = Number(arg, 'p', 0);
		int max = Math.Max(1, Number(arg, 't', 10));
		if (_sub == 0 && num > 0)
		{
			Status = "measuring ping";
			_sub = 1;
			Wait(3f);
			return;
		}
		if (Phase != "lobby")
		{
			Retry("not in a lobby", max);
			return;
		}
		string text = Code();
		bool flag2 = Listed((text.Length > 4) ? text.Substring(text.Length - 4) : text);
		int num2 = 0;
		try
		{
			num2 = ((InnerNetClient)AmongUsClient.Instance).Ping;
		}
		catch
		{
		}
		string text2 = "";
		if (flag && !flag2)
		{
			text2 = (_haveList ? "not glitched" : "no AUGL list yet");
		}
		if (num > 0 && num2 > num)
		{
			text2 = ((text2.Length > 0) ? (text2 + ", ") : "") + num2 + "ms > " + num;
		}
		if (text2.Length == 0)
		{
			Status = "lobby " + text + " is right" + (flag2 ? (" (glitched" + ((num2 > 0) ? (", " + num2 + "ms)") : ")")) : "");
			FixedServer.Learn(num2);
			ManualLogSource logger = FarmConfig.Logger;
			bool flag3 = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag3);
			if (flag3)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogInfo(val);
			Next();
		}
		else
		{
			Retry(text + ": " + text2, max);
		}
	}

	private static void Retry(string why, int max)
	{
		_tries++;
		if (_tries >= max)
		{
			Fail(why + " - gave up after " + _tries + " tries");
			return;
		}
		Status = why + " - trying again (" + _tries + "/" + max + ")";
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
		}
		logger.LogInfo(val);
		int index = 0;
		for (int num = _at - 1; num >= 0; num--)
		{
			if (Script[num].Verb == "leave")
			{
				index = num;
				break;
			}
		}
		GoTo(index);
	}

	private static bool Repeats()
	{
		for (int i = 0; i < Script.Count; i++)
		{
			if (Script[i].Verb == "repeat")
			{
				return true;
			}
		}
		return false;
	}

	private static void WaitGl(string arg, float now)
	{
		int num = Number(arg, 't', 0);
		if (_haveList && _glitched.Count > 0)
		{
			Status = "a glitched server is up (" + _glitched.Count + ") - going";
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogInfo(val);
			Next();
		}
		else if (num > 0 && now - _since > (float)num * 60f)
		{
			Fail("no glitch lobby was released in " + num + " minutes");
		}
		else
		{
			int num2 = (int)((now - _since) / 60f);
			Status = ((!_haveList) ? "waiting for AUGL's list" : ("waiting for a glitch lobby release" + ((num2 > 0) ? (" (" + num2 + " min)") : "")));
			Wait(5f);
		}
	}

	private static void TestRound(string arg, float now)
	{
		int max = Math.Max(1, Number(arg, 't', 10));
		bool flag = default(bool);
		switch (_sub)
		{
		case 0:
		{
			if (Phase != "lobby")
			{
				Retry("no lobby to test from", max);
				break;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				Retry("not the host, cannot test", max);
				break;
			}
			GameStartManager val = (DestroyableSingleton<GameStartManager>.InstanceExists ? DestroyableSingleton<GameStartManager>.Instance : null);
			if ((Object)(object)val == (Object)null)
			{
				Retry("no lobby screen to test from", max);
				break;
			}
			if (_quickTestedIn != ((InnerNetClient)instance).GameId && Fast.Once())
			{
				_quickTestedIn = ((InnerNetClient)instance).GameId;
				_quickTestFrom = Fast.OnceDone;
				Status = "test round: quick";
				_sub = 10;
				_since = now;
				Wait(0.25f);
				break;
			}
			Status = "test round: starting";
			try
			{
				val.BeginGame();
			}
			catch (Exception ex)
			{
				Retry("test round could not begin: " + ex.Message, max);
				break;
			}
			_sub = 1;
			_since = now;
			Wait(1f);
			break;
		}
		case 1:
			if (Phase == "round")
			{
				Status = "test round: ending it at once";
				Round.ReleaseOnce();
				try
				{
					GameManager instance2 = GameManager.Instance;
					if ((Object)(object)instance2 != (Object)null)
					{
						instance2.RpcEndGame((GameOverReason)3, false);
					}
				}
				catch (Exception ex2)
				{
					FarmConfig.Logger.LogWarning((object)($"Routine '{Name}': could not end the test round outright ({ex2.Message}) - " + "falling back on the game noticing by itself."));
				}
				_sub = 2;
				_since = now;
				Wait(1f);
			}
			else if (now - _since > 30f)
			{
				Retry("the test round never started", max);
			}
			else
			{
				Wait(0.5f);
			}
			break;
		case 2:
			if (Phase != "round")
			{
				_sub = 3;
				_since = now;
				Wait(3f);
			}
			else if (now - _since > 15f)
			{
				Retry("the test round would not end", max);
			}
			else
			{
				Wait(0.5f);
			}
			break;
		case 10:
			if (Fast.OnceDone != _quickTestFrom)
			{
				_quickTest = true;
				_sub = 3;
				_since = now;
				Wait(0.5f);
			}
			else if (Phase == "menu")
			{
				Retry("the quick test round lost the lobby", max);
			}
			else if (now - _since > 10f)
			{
				Fast.CancelOnce();
				ManualLogSource logger = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(83, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("': the quick test round did not come back in 10 s - doing an ordinary one.");
				}
				logger.LogWarning(val2);
				_sub = 0;
				Wait(0.5f);
			}
			else
			{
				Wait(0.25f);
			}
			break;
		case 3:
		{
			if (!Xp.Glitched)
			{
				_quickTest = false;
				Retry("the server did not reset the level (reads " + Xp.Level + ")", max);
				break;
			}
			Status = "the level reset to " + Xp.Level + " - this lobby pays";
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(".");
			}
			logger2.LogInfo(val3);
			_lobbyPays = true;
			if (_quickTest)
			{
				_quickTest = false;
				Next();
				break;
			}
			_sub = 4;
			_since = now;
			Next_Once();
			Wait(1.5f);
			break;
		}
		default:
			if (Phase == "lobby")
			{
				Next();
				break;
			}
			if (now - _since > 30f)
			{
				Fail("stuck past the test round's end screen");
				break;
			}
			Next_Once();
			Wait(1.5f);
			break;
		}
	}

	private static void Drained(string arg, float now)
	{
		int num = Number(arg, 't', 0);
		if (_sub == 0)
		{
			_drainedFromEnds = _ends;
			_drainedSawRunning = false;
			_drainedGrants = Xp.SessionGrants;
			_sub = 1;
		}
		bool flag = default(bool);
		if (Xp.SessionGrants != _drainedGrants)
		{
			_drainedGrants = Xp.SessionGrants;
			if (Xp.Glitched && Xp.LastGrantCracks == 0 && Xp.LastNewLevel <= Xp.LastOldLevel)
			{
				Status = "the pocket has drained";
				ManualLogSource logger = FarmConfig.Logger;
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(47, 3, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - a round added no level (still ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Xp.LastNewLevel);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(").");
				}
				logger.LogInfo(val);
				Next();
				return;
			}
		}
		if (_haveDrain && _drain == 1)
		{
			_drainedSawRunning = true;
		}
		bool flag2 = _ends > _drainedFromEnds && now - _lastEndAt > 5f;
		bool flag3 = _drainedSawRunning || flag2;
		int num2 = FarmConfig.DrainStopLevel?.Value ?? 0;
		if (num2 > 0 && Xp.Glitched && Xp.Level >= num2)
		{
			Status = "reached level " + Xp.Level + " - the drain stops here";
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger2.LogInfo(val);
			Next();
		}
		else if (_haveDrain && _drain == 2 && flag3)
		{
			Status = "the pocket has drained";
			ManualLogSource logger3 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger3.LogInfo(val);
			Next();
		}
		else if (num > 0 && now - _since > (float)num * 60f)
		{
			Fail("the pocket had not drained after " + num + " minutes");
		}
		else
		{
			int num3 = (int)((now - _since) / 60f);
			string text = ((num3 > 0) ? (" (" + num3 + "m)") : "");
			Status = ((!_haveDrain) ? "waiting for the drain reading" : ((_drain == 1) ? ("draining" + text) : ((!flag3) ? ("waiting for this round to end" + text) : ("nothing to drain yet" + text))));
			Wait(0.25f);
		}
	}

	private static void Arm()
	{
		Watchdog.Clear();
		Farm.Armed = true;
		Farm.ReleaseTurns();
		Farm.StartTimers();
		Status = "armed";
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(18, 1, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': armed.");
		}
		logger.LogInfo(val);
		Wait(0.5f);
		Next();
	}

	private static bool Listed(string server)
	{
		if (_haveList)
		{
			return _glitched.Contains(server);
		}
		return false;
	}

	private static void CheckGl()
	{
		if (Phase != "lobby")
		{
			Fail("not in a lobby to check");
			return;
		}
		string text = Code();
		string server = ((text.Length > 4) ? text.Substring(text.Length - 4) : text);
		if (!_haveList)
		{
			Fail("no AUGL list yet - staying put");
			return;
		}
		if (!Listed(server))
		{
			Fail("lobby " + text + " is not on the glitched list - staying put");
			return;
		}
		Status = "lobby " + text + " is still glitched - going on";
		ManualLogSource logger = FarmConfig.Logger;
		bool flag = default(bool);
		BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
		if (flag)
		{
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
			((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
			((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
		}
		logger.LogInfo(val);
		Next();
	}

	private static int People()
	{
		try
		{
			GameData instance = GameData.Instance;
			if ((Object)(object)instance == (Object)null || instance.AllPlayers == null)
			{
				return 0;
			}
			int num = 0;
			for (int i = 0; i < instance.AllPlayers.Count; i++)
			{
				NetworkedPlayerInfo val = instance.AllPlayers[i];
				if ((Object)(object)val == (Object)null || val.Disconnected)
				{
					continue;
				}
				try
				{
					PlayerControl val2 = val.Object;
					if ((Object)(object)val2 != (Object)null && val2.isDummy)
					{
						continue;
					}
				}
				catch
				{
				}
				num++;
			}
			return num;
		}
		catch
		{
			return 0;
		}
	}

	private static void AltJoin(float now)
	{
		bool flag = default(bool);
		if (_sub == 0)
		{
			if (Phase != "lobby")
			{
				Fail("not in a lobby for the alt to join");
				return;
			}
			string text = Code();
			if (text.Length == 0)
			{
				Fail("no lobby code yet");
				return;
			}
			_people = People();
			Ask = "join " + text;
			Status = "asking the alt to join " + text;
			ManualLogSource logger = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogInfo(val);
			_sub = 1;
			_since = now;
			Wait(1f);
		}
		else if (People() > _people)
		{
			Ask = "";
			Status = "the alt has joined";
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger2.LogInfo(val);
			Wait(1f);
			Next();
		}
		else if (now - _since > 90f)
		{
			Ask = "";
			Fail("nobody joined in 90s");
		}
		else
		{
			Wait(0.5f);
		}
	}

	private static void Join(string arg, float now)
	{
		string text = (arg ?? "").Trim().ToUpperInvariant();
		bool flag = default(bool);
		if (_sub == 0)
		{
			if (text.Length < 4)
			{
				Fail("no code to join");
				return;
			}
			if (Phase == "lobby" && Code() == text)
			{
				Status = "already in " + text;
				Next();
				return;
			}
			if (Phase != "menu")
			{
				if (now - _since > 10f)
				{
					Fail("not at the menu");
					return;
				}
				Status = "waiting for the menu";
				Wait(0.25f);
				return;
			}
			Status = "joining " + text;
			ManualLogSource logger = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger.LogInfo(val);
			_dropSeen = Drops.Last;
			_expectDrop = true;
			try
			{
				int num = GameCode.GameNameToInt(text);
				((MonoBehaviour)AmongUsClient.Instance).StartCoroutine(AmongUsClient.Instance.CoJoinOnlineGameFromCode(num, true));
			}
			catch (Exception ex)
			{
				_expectDrop = false;
				Fail("could not join: " + ex.Message);
				return;
			}
			_sub = 1;
			_since = now;
			Wait(0.5f);
		}
		else if (Phase == "lobby")
		{
			_expectDrop = false;
			Status = "joined " + Code();
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(13, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
			}
			logger2.LogInfo(val);
			Wait(1f);
			Next();
		}
		else if (_dropSeen != Drops.Last)
		{
			_expectDrop = false;
			Fail("join dropped: " + Drops.Last);
		}
		else if (now - _since > 30f)
		{
			_expectDrop = false;
			Fail("no lobby after 30s");
		}
		else
		{
			Wait(0.25f);
		}
	}

	private static void Begin(float now)
	{
		switch (_sub)
		{
		case 0:
			_sub = 1;
			_since = now;
			Wait(_lobbyPays ? 0.1f : 1f);
			break;
		case 1:
		{
			if (Phase != "lobby")
			{
				if (now - _since > 20f)
				{
					Status = "not in a lobby, nothing to begin";
					Next();
				}
				else
				{
					Status = "waiting to be back in the lobby";
					Wait(0.5f);
				}
				break;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null || !((InnerNetClient)instance).AmHost)
			{
				Status = "not the host, cannot begin";
				Next();
			}
			else if ((Object)(object)(DestroyableSingleton<GameStartManager>.InstanceExists ? DestroyableSingleton<GameStartManager>.Instance : null) == (Object)null)
			{
				if (now - _since > 20f)
				{
					Status = "no lobby screen to press";
					Next();
				}
				else
				{
					Status = "waiting for the lobby screen";
					Wait(0.5f);
				}
			}
			else if ((Object)(object)PlayerControl.LocalPlayer == (Object)null)
			{
				if (now - _since > 20f)
				{
					Status = "no body in the lobby to start with";
					Next();
				}
				else
				{
					Status = "waiting for the lobby to finish building";
					Wait(0.5f);
				}
			}
			else
			{
				_sub = 2;
				_since = now;
				Wait(_lobbyPays ? 0.2f : 1.5f);
			}
			break;
		}
		case 2:
		{
			AmongUsClient instance2 = AmongUsClient.Instance;
			if ((Object)(object)instance2 == (Object)null || !((InnerNetClient)instance2).AmHost)
			{
				Status = "not the host, cannot begin";
				Next();
				break;
			}
			GameStartManager val = (DestroyableSingleton<GameStartManager>.InstanceExists ? DestroyableSingleton<GameStartManager>.Instance : null);
			if ((Object)(object)val == (Object)null)
			{
				Status = "no lobby screen to press";
				Next();
				break;
			}
			string text = "?";
			bool flag = default(bool);
			try
			{
				text = ((object)val.startState/*cast due to .constrained prefix*/).ToString();
				if ((int)val.startState != 0)
				{
					val.ResetStartState();
				}
			}
			catch (Exception ex)
			{
				ManualLogSource logger = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(59, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Routine '");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("': could not read or reset the lobby start state: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
				}
				logger.LogWarning(val2);
			}
			Status = "pressing BEGIN";
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExInfoLogInterpolatedStringHandler val3 = new BepInExInfoLogInterpolatedStringHandler(38, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("Routine '");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Name);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("': ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(Status);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(" (lobby start state was ");
				((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(text);
				((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(").");
			}
			logger2.LogInfo(val3);
			try
			{
				val.BeginGame();
			}
			catch (Exception ex2)
			{
				Status = "could not begin: " + ex2.Message;
			}
			_sub = 3;
			_since = now;
			Wait(1f);
			break;
		}
		default:
			if (Phase == "round" || Phase == "end")
			{
				Next();
				break;
			}
			if (now - _since > 20f)
			{
				Fail("BEGIN did not start a round");
				break;
			}
			Status = "waiting for the round to start";
			Wait(0.5f);
			break;
		}
	}

	private static void Next_Once()
	{
		BetterAmongUs.Farm.Next.Once();
		Wait(0.5f);
		Next();
	}

	private static void Dismiss()
	{
		try
		{
			DisconnectPopup val = Object.FindObjectOfType<DisconnectPopup>();
			if ((Object)(object)val != (Object)null)
			{
				val.Close();
			}
		}
		catch
		{
		}
	}

	private static string Where()
	{
		AmongUsClient instance = AmongUsClient.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			return "boot";
		}
		bool flag = false;
		bool flag2 = false;
		try
		{
			flag = ((InnerNetClient)instance).AmConnected;
		}
		catch
		{
		}
		try
		{
			flag2 = ((InnerNetClient)instance).isConnecting;
		}
		catch
		{
		}
		if (!flag)
		{
			if (!flag2)
			{
				return "menu";
			}
			return "joining";
		}
		int num = 0;
		try
		{
			num = ((InnerNetClient)instance).GameId;
		}
		catch
		{
		}
		if (num == 0)
		{
			return "joining";
		}
		try
		{
			if ((Object)(object)Object.FindObjectOfType<MainMenuManager>() != (Object)null)
			{
				return "menu";
			}
		}
		catch
		{
		}
		try
		{
			if (((InnerNetClient)instance).IsGameOver)
			{
				return "end";
			}
		}
		catch
		{
		}
		try
		{
			if (((InnerNetClient)instance).IsGameStarted)
			{
				return "round";
			}
		}
		catch
		{
		}
		try
		{
			if ((Object)(object)ShipStatus.Instance != (Object)null)
			{
				return "round";
			}
		}
		catch
		{
		}
		return "lobby";
	}

	private static string Code()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			return ((Object)(object)instance != (Object)null && ((InnerNetClient)instance).GameId != 0) ? (GameCode.IntToGameName(((InnerNetClient)instance).GameId) ?? "") : "";
		}
		catch
		{
			return "";
		}
	}

	private static List<Instruction> Parse(string script, out string name)
	{
		name = "";
		List<Instruction> list = new List<Instruction>();
		string[] array = (script ?? "").Split('|');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length != 0)
			{
				if (text.StartsWith("name=", StringComparison.OrdinalIgnoreCase))
				{
					name = text.Substring(5).Trim();
					continue;
				}
				int num = text.IndexOf(' ');
				list.Add(new Instruction
				{
					Verb = ((num < 0) ? text : text.Substring(0, num)).ToLowerInvariant(),
					Arg = ((num < 0) ? "" : text.Substring(num + 1).Trim())
				});
			}
		}
		if (name.Length == 0)
		{
			name = "routine";
		}
		return list;
	}

	private static int Number(string arg, char key, int fallback)
	{
		string[] array = (arg ?? "").Split(' ');
		foreach (string text in array)
		{
			if (text.Length >= 3 && char.ToLowerInvariant(text[0]) == key && text[1] == '=' && int.TryParse(text.Substring(2), out var result))
			{
				return result;
			}
		}
		return fallback;
	}
}
