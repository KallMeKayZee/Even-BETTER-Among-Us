#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Hazel;
using InnerNet;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Fast
{
	private enum Stage
	{
		Idle,
		Starting,
		Ending,
		Rejoining
	}

	private const byte TagStartGame = 2;

	private const byte TagEndGame = 8;

	internal const float Countdown = 1f;

	private static Stage _stage = Stage.Idle;

	private static float _since;

	private static float _last;

	private static float _readySince = -1f;

	private static bool _joinSent;

	private static float _joinedAt = -1f;

	private static bool _broken;

	private static bool _rejoin;

	private static float _rejoinedAt = -1f;

	internal static int Rounds;

	internal static string Note = "";

	private static int _lobby;

	private static int _roundsHere;

	private static bool _once;

	private static bool _onceRunning;

	private static float _lobbySeenAt = -1f;

	private static int _fails;

	private static int _goodSince;

	internal static float Gap => Mathf.Max(Solo.Safe ? 0.2f : 0f, (float)(FarmConfig.FastGapMs?.Value ?? 500) / 1000f);

	private static int Speed => FarmConfig.DrainSpeed?.Value ?? 0;

	internal static int OnceDone { get; private set; }

	internal static bool Blitzing
	{
		get
		{
			if (!_broken && On(3))
			{
				return Alone();
			}
			return false;
		}
	}

	internal static void RoundStarted()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if (!((Object)(object)instance == (Object)null))
			{
				if (((InnerNetClient)instance).GameId != _lobby)
				{
					_lobby = ((InnerNetClient)instance).GameId;
					_roundsHere = 0;
				}
				_roundsHere++;
				Drain.NextCountdown = -1f;
			}
		}
		catch
		{
		}
	}

	private static bool Settled(InnerNetClient client)
	{
		if (_roundsHere > 0)
		{
			return client.GameId == _lobby;
		}
		return false;
	}

	internal static bool Once()
	{
		if (_broken || Window.Missing || _stage != Stage.Idle)
		{
			return false;
		}
		_once = true;
		return true;
	}

	internal static void CancelOnce()
	{
		_once = false;
	}

	internal static bool PlayedHere(InnerNetClient client)
	{
		if ((Object)(object)client != (Object)null)
		{
			return Settled(client);
		}
		return false;
	}

	internal static bool On(int step)
	{
		try
		{
			if (Speed < step || !Drain.AutoStart || Farm.Armed)
			{
				return false;
			}
			if (Lock.Locked || Window.Missing)
			{
				return false;
			}
			AmongUsClient instance = AmongUsClient.Instance;
			return (Object)(object)instance != (Object)null && ((InnerNetClient)instance).AmHost && Settled((InnerNetClient)(object)instance);
		}
		catch
		{
			return false;
		}
	}

	private static bool Leaving(int step)
	{
		if (Speed < step || !Drain.AutoStart || Farm.Armed || Window.Missing)
		{
			return false;
		}
		AmongUsClient instance = AmongUsClient.Instance;
		if ((Object)(object)instance != (Object)null)
		{
			return Settled((InnerNetClient)(object)instance);
		}
		return false;
	}

	private static bool Alone()
	{
		try
		{
			return (Object)(object)GameData.Instance != (Object)null && GameData.Instance.PlayerCount <= 1;
		}
		catch
		{
			return false;
		}
	}

	private static bool LobbyReady(InnerNetClient client)
	{
		if ((int)client.GameState == 1 && (Object)(object)LobbyBehaviour.Instance != (Object)null && (Object)(object)PlayerControl.LocalPlayer != (Object)null)
		{
			return (Object)(object)ShipStatus.Instance == (Object)null;
		}
		return false;
	}

	internal static bool EndScreen(ref bool __result)
	{
		try
		{
			bool flag = Routine.Active && !Window.Missing && !_broken;
			if (_stage == Stage.Idle && !Leaving(2) && !flag)
			{
				return true;
			}
			__result = false;
			_rejoin = true;
			Beans.RoundEnded();
			return false;
		}
		catch
		{
			return true;
		}
	}

	internal static bool Message(InnerNetClient client, MessageReader reader)
	{
		if (_stage == Stage.Idle || reader == null)
		{
			return true;
		}
		byte tag = reader.Tag;
		if (tag == 2 && _stage == Stage.Starting)
		{
			MessageWriter val = client.StartEndGame();
			val.Write((byte)3);
			val.Write(false);
			client.FinishEndGame(val);
			Enter(Stage.Ending);
			return false;
		}
		if (tag == 8 && _stage == Stage.Ending)
		{
			_joinSent = false;
			_joinedAt = -1f;
			Enter(Stage.Rejoining);
		}
		return true;
	}

	private static void Enter(Stage stage)
	{
		_stage = stage;
		_since = Time.realtimeSinceStartup;
	}

	internal static void Tick()
	{
		try
		{
			AmongUsClient instance = AmongUsClient.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				_stage = Stage.Idle;
				_rejoin = false;
				return;
			}
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			Rejoin((InnerNetClient)(object)instance, realtimeSinceStartup);
			if (_stage == Stage.Idle)
			{
				if (!LobbyReady((InnerNetClient)(object)instance))
				{
					_lobbySeenAt = -1f;
				}
				else if (_lobbySeenAt < 0f)
				{
					_lobbySeenAt = realtimeSinceStartup;
				}
			}
			bool num;
			if (_stage != Stage.Idle)
			{
				if (!_broken)
				{
					num = !Window.Missing;
					goto IL_0091;
				}
			}
			else
			{
				if (Blitzing)
				{
					goto IL_00f8;
				}
				if (_once)
				{
					num = !_broken;
					goto IL_0091;
				}
			}
			goto IL_0093;
			IL_00f8:
			if ((_stage == Stage.Starting || _stage == Stage.Ending) && (int)((InnerNetClient)instance).GameState == 0)
			{
				_stage = Stage.Idle;
				_readySince = -1f;
				return;
			}
			switch (_stage)
			{
			case Stage.Idle:
				if (!LobbyReady((InnerNetClient)(object)instance))
				{
					_readySince = -1f;
					break;
				}
				if (_readySince < 0f)
				{
					_readySince = realtimeSinceStartup;
				}
				if (_once)
				{
					if (_lobbySeenAt < 0f || realtimeSinceStartup - _lobbySeenAt < 1.5f)
					{
						break;
					}
				}
				else if (realtimeSinceStartup - _readySince < Gap)
				{
					break;
				}
				_onceRunning = _once;
				_once = false;
				_readySince = -1f;
				((InnerNetClient)instance).SendStartGame();
				Drain.Started++;
				Enter(Stage.Starting);
				break;
			case Stage.Starting:
				if ((Object)(object)ShipStatus.Instance != (Object)null)
				{
					Broken("the start message was not intercepted, so a normal round ran instead");
					_stage = Stage.Idle;
				}
				else if (realtimeSinceStartup - _since > 3f)
				{
					Abort((InnerNetClient)(object)instance, "the server never confirmed the start");
				}
				break;
			case Stage.Ending:
				if (realtimeSinceStartup - _since > 3f)
				{
					Abort((InnerNetClient)(object)instance, "the server never confirmed the end");
				}
				break;
			case Stage.Rejoining:
				if (_joinSent && (int)((InnerNetClient)instance).GameState == 1 && _joinedAt < 0f)
				{
					_joinedAt = realtimeSinceStartup;
				}
				if (_joinSent && _joinedAt >= 0f && realtimeSinceStartup - _joinedAt > 0.15f && LobbyReady((InnerNetClient)(object)instance))
				{
					Rounds++;
					if (_onceRunning)
					{
						_onceRunning = false;
						OnceDone++;
					}
					if (++_goodSince >= 20)
					{
						_fails = 0;
					}
					_last = realtimeSinceStartup;
					_stage = Stage.Idle;
					if (Rounds == 1 || Rounds % 50 == 0)
					{
						ManualLogSource logger = FarmConfig.Logger;
						bool flag = default(bool);
						BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(64, 2, out flag);
						if (flag)
						{
							((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fast drain: ");
							((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Rounds);
							((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" round(s) without a map this session - level reads ");
							((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Xp.Level);
							((BepInExLogInterpolatedStringHandler)val).AppendLiteral(".");
						}
						logger.LogInfo(val);
					}
					Note = "step 3 - " + Rounds + " rounds";
				}
				else if (realtimeSinceStartup - _since > 8f)
				{
					if ((int)((InnerNetClient)instance).GameState == 0)
					{
						Stand();
					}
					else
					{
						Abort((InnerNetClient)(object)instance, "the lobby did not come back after the end");
					}
				}
				break;
			}
			return;
			IL_0091:
			if (!num)
			{
				goto IL_0093;
			}
			goto IL_00f8;
			IL_0093:
			if (_stage != Stage.Idle)
			{
				Abort((InnerNetClient)(object)instance, "the menu closed mid-round");
			}
			Note = ((Speed <= 0) ? "" : (_broken ? Note : (On(1) ? ("step " + Math.Min(Speed, 2)) : "waiting for a drain")));
		}
		catch (Exception ex)
		{
			Broken("threw: " + ex.Message);
			_stage = Stage.Idle;
		}
	}

	private static void Rejoin(InnerNetClient client, float now)
	{
		if (_rejoin)
		{
			_rejoin = false;
			if ((int)client.GameState == 3)
			{
				client.JoinGame();
				_joinSent = true;
				_rejoinedAt = now;
			}
		}
		if (!(_rejoinedAt < 0f) && !(now - _rejoinedAt < 1f))
		{
			_rejoinedAt = -1f;
			if (!((Object)(object)ShipStatus.Instance == (Object)null))
			{
				FarmConfig.Logger.LogInfo((object)"Fast drain: the join did not reload the lobby by itself - loading it.");
				SceneManager.LoadScene("OnlineGame");
			}
		}
	}

	internal static void Stand()
	{
		_stage = Stage.Idle;
		_readySince = -1f;
	}

	private static void Abort(InnerNetClient client, string why)
	{
		_once = false;
		_onceRunning = false;
		Broken(why);
		_stage = Stage.Idle;
		try
		{
			if ((Object)(object)AmongUsClient.Instance != (Object)null)
			{
				AmongUsClient.Instance.ExitGame((DisconnectReasons)0);
			}
		}
		catch (Exception ex)
		{
			ManualLogSource logger = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(44, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fast drain: could not leave after stopping: ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
			}
			logger.LogWarning(val);
		}
	}

	private static void Broken(string why)
	{
		_fails++;
		_goodSince = 0;
		bool flag = default(bool);
		if (_fails < 3)
		{
			Note = "step 3: " + why + ", trying again in the next lobby";
			ManualLogSource logger = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(129, 3, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fast drain: step 3 gave up on this lobby after ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Rounds);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" round(s) - ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(why);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Failure ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(_fails);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" of 3 before it is switched off; the next lobby tries again.");
			}
			logger.LogWarning(val);
		}
		else
		{
			_broken = true;
			Note = "step 3 off: " + why;
			ManualLogSource logger2 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(115, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Fast drain: step 3 stopped after ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Rounds);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" round(s) - ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(why);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(". Steps 1 and 2 still apply; step 3 stays off until the game restarts.");
			}
			logger2.LogWarning(val);
		}
	}
}
