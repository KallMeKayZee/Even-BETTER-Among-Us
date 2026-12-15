#nullable disable
using System;
using AmongUs.GameOptions;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

/// <summary>
/// "Do tasks": for the Bean Farm. Beans at the end of a round grow with the tasks completed and a win, and are
/// multiplied when the round levels you up (every round of a glitch lobby drain does). With this on, the lobby
/// you host gets the most tasks the game allows, and in a round where you are a crewmate your tasks are finished
/// one after another, spread over the round, so it ends as a task win once the round is let go.
/// </summary>
internal static class CrewTasks
{
	private const int MaxCommon = 2;

	private const int MaxLong = 3;

	private const int MaxShort = 5;

	private static float _next;

	private static int _done;

	private static int _lobbySet = -1;

	internal static string Status = "off";

	internal static int Done => _done;

	internal static void NewRound()
	{
		_next = Time.time + 2.5f;
		_done = 0;
	}

	internal static void Tick()
	{
		if (FarmConfig.DoTasks == null || !FarmConfig.DoTasks.Value)
		{
			Status = "off";
			return;
		}
		try
		{
			AmongUsClient client = AmongUsClient.Instance;
			if ((Object)(object)client == (Object)null || ((InnerNetClient)client).GameId == 0)
			{
				Status = "waiting for a lobby";
				return;
			}
			if ((Object)(object)ShipStatus.Instance == (Object)null)
			{
				MostTasks((InnerNetClient)(object)client);
				return;
			}
			PlayerControl me = PlayerControl.LocalPlayer;
			if ((Object)(object)me == (Object)null || me.Data == null || me.Data.IsDead)
			{
				Status = "not playing this round";
				return;
			}
			if ((Object)(object)me.Data.Role != (Object)null && me.Data.Role.IsImpostor)
			{
				Status = "impostor this round - no tasks to do";
				return;
			}
			if (Time.time < _next)
			{
				return;
			}
			PlayerTask open = null;
			int left = 0;
			var tasks = me.myTasks;
			for (int i = 0; i < tasks.Count; i++)
			{
				PlayerTask task = tasks[i];
				if ((Object)(object)task == (Object)null || task.TryCast<NormalPlayerTask>() == null || task.IsComplete)
				{
					continue;
				}
				left++;
				if (open == null)
				{
					open = task;
				}
			}
			if (open == null)
			{
				Status = $"all tasks done ({_done} this round)";
				_next = Time.time + 1f;
				return;
			}
			me.RpcCompleteTask(open.Id);
			_done++;
			left--;
			// Spread what is left over the time the round is held, a task every 1.2 to 6 seconds
			float hold = Round.Left > 0f ? Round.Left - 3f : 20f;
			float gap = left > 0 ? Mathf.Clamp(hold / left, 1.2f, 6f) : 1f;
			_next = Time.time + gap;
			Status = $"{_done} task(s) done, {left} to go";
		}
		catch (Exception ex)
		{
			Status = "error: " + ex.Message;
			_next = Time.time + 3f;
		}
	}

	// In the lobby, as host: the most tasks the game allows, once per lobby
	private static void MostTasks(InnerNetClient client)
	{
		if (!client.AmHost || client.GameId == _lobbySet)
		{
			Status = "ready";
			return;
		}
		GameOptionsManager manager = GameOptionsManager.Instance;
		IGameOptions options = (manager != null) ? manager.CurrentGameOptions : null;
		if (options == null)
		{
			return;
		}
		options.SetInt(Int32OptionNames.NumCommonTasks, MaxCommon);
		options.SetInt(Int32OptionNames.NumLongTasks, MaxLong);
		options.SetInt(Int32OptionNames.NumShortTasks, MaxShort);
		GameManager gameManager = GameManager.Instance;
		LogicOptions logic = ((Object)(object)gameManager != (Object)null) ? gameManager.LogicOptions : null;
		if (logic != null)
		{
			logic.SyncOptions();
		}
		_lobbySet = client.GameId;
		Status = "lobby set to the most tasks";
		FarmConfig.Logger.LogInfo((object)$"Do tasks: the lobby now has {MaxCommon} common, {MaxLong} long and {MaxShort} short tasks.");
	}
}
