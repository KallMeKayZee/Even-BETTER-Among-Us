#nullable disable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AmongUs.GameOptions;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

internal static class Farm
{
	internal static volatile bool Armed;

	internal static volatile bool AutoKill = true;

	internal static volatile bool AutoProtect = true;

	internal static volatile bool KillGuard = true;

	internal static bool IntentionalKill;

	internal static string Hold = "not in a round";

	internal static string RoleName = "-";

	internal static bool Alive;

	internal static float KillCooldown;

	internal static float AngelCooldown;

	internal static int TargetId = -1;

	internal static string TargetName = "";

	internal static bool TargetProtected;

	internal static float ShieldLeft;

	internal static bool ShieldKnown;

	private static float _killUntil = -1f;

	private static float _protectUntil = -1f;

	private static bool _killSpent;

	private static bool _protectSpent;

	private static bool _killTurnRanOut;

	private static bool _protectTurnRanOut;

	private static readonly Dictionary<int, float> MurderSentAt = new Dictionary<int, float>();

	private static readonly Dictionary<int, float> CrackedShield = new Dictionary<int, float>();

	private static float _lastPress;

	private static int _firedFrame = -1;

	private static int _protectedFrame = -1;

	private static bool _firing;

	private static bool _protecting;

	private static readonly Dictionary<int, float> ProtectSentAt = new Dictionary<int, float>();

	private static float _lastKillSentAt = -999f;

	private static int _angelAudits;

	internal static float KillLeft
	{
		get
		{
			if (!(_killUntil < 0f))
			{
				return Mathf.Max(0f, _killUntil - Time.time);
			}
			return -1f;
		}
	}

	internal static float ProtectLeft
	{
		get
		{
			if (!(_protectUntil < 0f))
			{
				return Mathf.Max(0f, _protectUntil - Time.time);
			}
			return -1f;
		}
	}

	internal static bool KillSpent => _killSpent;

	internal static bool ProtectSpent => _protectSpent;

	internal static bool TurnsSpent
	{
		get
		{
			bool result = false;
			if (AutoKill && FarmConfig.AutoKillSeconds.Value > 0)
			{
				result = true;
				if (!_killSpent)
				{
					return false;
				}
			}
			if (AutoProtect && FarmConfig.AutoProtectSeconds.Value > 0)
			{
				result = true;
				if (!_protectSpent)
				{
					return false;
				}
			}
			return result;
		}
	}

	internal static bool AnyTurnRunning
	{
		get
		{
			if (!AutoKill || FarmConfig.AutoKillSeconds.Value <= 0)
			{
				if (AutoProtect)
				{
					return FarmConfig.AutoProtectSeconds.Value > 0;
				}
				return false;
			}
			return true;
		}
	}

	private static float Gap => (float)FarmConfig.MinGapMs.Value / 1000f;

	internal static void StartTimers()
	{
		StartKill();
		StartProtect();
	}

	internal static void ClearTimers()
	{
		_killUntil = -1f;
		_protectUntil = -1f;
	}

	internal static void StartKill()
	{
		int value = FarmConfig.AutoKillSeconds.Value;
		_killUntil = ((Armed && AutoKill && value > 0) ? (Time.time + (float)value) : (-1f));
	}

	internal static void RetimeKill(int before)
	{
		int value = FarmConfig.AutoKillSeconds.Value;
		if (_killUntil >= 0f && !_killSpent && before > 0 && value > 0 && Armed && AutoKill)
		{
			_killUntil += value - before;
		}
		else if (!_killSpent)
		{
			StartKill();
		}
	}

	internal static void StartProtect()
	{
		int value = FarmConfig.AutoProtectSeconds.Value;
		_protectUntil = ((Armed && AutoProtect && value > 0) ? (Time.time + (float)value) : (-1f));
	}

	internal static void CheckTimers()
	{
		if (Armed)
		{
			if (AutoKill && !_killSpent && _killUntil >= 0f && Time.time >= _killUntil)
			{
				_killSpent = true;
				FarmConfig.Logger.LogInfo((object)($"Auto-kill turn over after {FarmConfig.AutoKillSeconds.Value}s - held. The switch is " + "untouched; disarm and arm again to release it."));
			}
			if (AutoProtect && !_protectSpent && _protectUntil >= 0f && Time.time >= _protectUntil)
			{
				_protectSpent = true;
				FarmConfig.Logger.LogInfo((object)($"Auto-protect turn over after {FarmConfig.AutoProtectSeconds.Value}s - held. The switch is " + "untouched; disarm and arm again to release it."));
			}
		}
	}

	internal static void ReleaseTurns()
	{
		_killSpent = false;
		_protectSpent = false;
	}

	internal static void ForgetTurn(bool kill)
	{
		if (kill)
		{
			_killTurnRanOut = false;
		}
		else
		{
			_protectTurnRanOut = false;
		}
	}

	internal static void NewRound()
	{
		_killTurnRanOut = false;
		_protectTurnRanOut = false;
		if (Armed)
		{
			StartTimers();
		}
	}

	private static bool AlreadySentAtThisShield(int playerId)
	{
		float num = Shield.StartedAt(playerId);
		if (num < 0f)
		{
			return false;
		}
		if (CrackedShield.TryGetValue(playerId, out var value))
		{
			return value == num;
		}
		return false;
	}

	internal static void ClearMurderLog()
	{
		MurderSentAt.Clear();
		CrackedShield.Clear();
		ProtectSentAt.Clear();
	}

	internal static float SinceMurderAt(int playerId)
	{
		if (!MurderSentAt.TryGetValue(playerId, out var value))
		{
			return -1f;
		}
		return Time.time - value;
	}

	private static bool KillTooSoon()
	{
		return Time.time - _lastKillSentAt < (float)FarmConfig.KillGapMs.Value / 1000f;
	}

	private static bool ProtectInFlight(PlayerControl target)
	{
		if ((Object)(object)target == (Object)null)
		{
			return false;
		}
		if (!ProtectSentAt.TryGetValue(target.PlayerId, out var value))
		{
			return false;
		}
		if (Shield.IsProtected(target))
		{
			ProtectSentAt.Remove(target.PlayerId);
			return false;
		}
		if (Time.time - value > Gap)
		{
			ProtectSentAt.Remove(target.PlayerId);
			return false;
		}
		return true;
	}

	internal static void Idle(string why)
	{
		Hold = why;
		RoleName = "-";
		Alive = false;
		KillCooldown = 0f;
		AngelCooldown = 0f;
		TargetId = -1;
		TargetName = "";
		TargetProtected = false;
		ShieldLeft = 0f;
		ShieldKnown = false;
	}

	internal static void OnShieldUp(PlayerControl shielded)
	{
		if (Lock.Locked || Window.Missing || _firing || (Object)(object)shielded == (Object)null || !Armed || !AutoKill)
		{
			return;
		}
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if ((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.Data == (Object)null || localPlayer.Data.IsDead)
		{
			return;
		}
		RoleBehaviour role = localPlayer.Data.Role;
		if ((Object)(object)role == (Object)null || !role.IsImpostor)
		{
			return;
		}
		HudManager val = (DestroyableSingleton<HudManager>.InstanceExists ? DestroyableSingleton<HudManager>.Instance : null);
		KillButton val2 = (((Object)(object)val == (Object)null) ? null : val.KillButton);
		if ((Object)(object)val2 == (Object)null || !((Behaviour)val2).isActiveAndEnabled)
		{
			return;
		}
		PlayerControl currentTarget = val2.currentTarget;
		if (!((Object)(object)currentTarget == (Object)null) && currentTarget.PlayerId == shielded.PlayerId && !(localPlayer.killTimer > 0f) && !((ActionButton)val2).isCoolingDown && _firedFrame != Time.frameCount)
		{
			if (!Shield.SafeToCrack(shielded.PlayerId, out var _, out var _))
			{
				Hold = "shield too young to crack safely - waiting for it to reach them";
			}
			else if (!AlreadySentAtThisShield(shielded.PlayerId) && !KillTooSoon())
			{
				Press(val2, currentTarget, "on the shield");
			}
		}
	}

	internal static void OnShieldDown(PlayerControl freed)
	{
		if ((Object)(object)freed == (Object)null)
		{
			return;
		}
		ProtectSentAt.Remove(freed.PlayerId);
		if (Lock.Locked || Window.Missing || _protecting || !Armed || !AutoProtect)
		{
			return;
		}
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if ((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.Data == (Object)null)
		{
			return;
		}
		RoleBehaviour role = localPlayer.Data.Role;
		if ((Object)(object)role == (Object)null || (int)role.Role != 4)
		{
			return;
		}
		GuardianAngelRole val = ((Il2CppObjectBase)role).TryCast<GuardianAngelRole>();
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		PlayerControl currentTarget = val.currentTarget;
		if ((Object)(object)currentTarget == (Object)null || currentTarget.PlayerId != freed.PlayerId || val.IsCoolingDown || val.cooldownSecondsRemaining > 0f || _protectedFrame == Time.frameCount || ProtectInFlight(currentTarget))
		{
			return;
		}
		_protecting = true;
		try
		{
			_protectedFrame = Time.frameCount;
			_lastPress = Time.time;
			ProtectSentAt[currentTarget.PlayerId] = Time.time;
			((RoleBehaviour)val).UseAbility();
			Hold = "protect sent on the crack to " + Snapshot.NameOf(currentTarget);
		}
		finally
		{
			_protecting = false;
		}
	}

	private static void Press(KillButton button, PlayerControl target, string why)
	{
		_firing = true;
		try
		{
			_firedFrame = Time.frameCount;
			_lastPress = Time.time;
			_lastKillSentAt = Time.time;
			if ((Object)(object)target != (Object)null)
			{
				MurderSentAt[target.PlayerId] = Time.time;
				CrackedShield[target.PlayerId] = Shield.StartedAt(target.PlayerId);
			}
			((ActionButton)button).DoClick();
			Hold = "kill sent " + why + " at " + Snapshot.NameOf(target);
		}
		finally
		{
			_firing = false;
		}
	}

	internal static void Tick()
	{
		if (StoreBlock.Blocked)
		{
			if (Armed)
			{
				Armed = false;
				ClearTimers();
			}
			if (Routine.Active)
			{
				Routine.Stop();
			}
			StoreBlock.Announce();
			Idle("off on the Microsoft Store version of Among Us");
			return;
		}
		if (Lock.Locked)
		{
			if (Armed)
			{
				Armed = false;
				ClearTimers();
				FarmConfig.Logger.LogWarning((object)"DISARMED: this is not your lobby. The Auto Farm does not run in games you do not host.");
			}
			Lock.Announce();
			Idle("locked - you are not the host of this lobby");
			return;
		}
		if (Watchdog.Tripped)
		{
			if (Armed)
			{
				Armed = false;
				ClearTimers();
			}
			Idle("STOPPED at " + Watchdog.At + " - " + Watchdog.Reason);
			return;
		}
		if (Window.Missing)
		{
			if (Armed)
			{
				Armed = false;
				ClearTimers();
				FarmConfig.Logger.LogWarning((object)"DISARMED: the Auto Farm menu is closed.");
			}
			Window.Announce();
			Idle("Auto Farm menu closed - nothing will be pressed");
			return;
		}
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if ((Object)(object)localPlayer == (Object)null || (Object)(object)localPlayer.Data == (Object)null)
		{
			Idle("waiting for a round");
			return;
		}
		RoleBehaviour role = localPlayer.Data.Role;
		RoleName = (((Object)(object)role == (Object)null) ? "-" : ((object)role.Role/*cast due to .constrained prefix*/).ToString());
		Alive = !localPlayer.Data.IsDead;
		KillCooldown = localPlayer.killTimer;
		TargetId = -1;
		TargetName = "";
		TargetProtected = false;
		ShieldLeft = 0f;
		ShieldKnown = false;
		if ((Object)(object)role == (Object)null)
		{
			Hold = "no role yet";
		}
		else if ((Object)(object)ShipStatus.Instance == (Object)null)
		{
			AngelCooldown = 0f;
			Hold = "in the lobby - nothing is pressed until a round starts";
		}
		else if ((int)role.Role == 4)
		{
			TickAngel(role);
		}
		else if (role.IsImpostor)
		{
			TickImpostor(localPlayer);
		}
		else
		{
			AngelCooldown = 0f;
			Hold = "nothing to drive as " + RoleName;
		}
	}

	private static void TickImpostor(PlayerControl local)
	{
		AngelCooldown = 0f;
		if (local.Data.IsDead)
		{
			Hold = "dead";
			return;
		}
		HudManager val = (DestroyableSingleton<HudManager>.InstanceExists ? DestroyableSingleton<HudManager>.Instance : null);
		KillButton val2 = (((Object)(object)val == (Object)null) ? null : val.KillButton);
		if ((Object)(object)val2 == (Object)null || !((Behaviour)val2).isActiveAndEnabled)
		{
			Hold = "kill button is not up";
			return;
		}
		PlayerControl currentTarget = val2.currentTarget;
		if ((Object)(object)currentTarget != (Object)null)
		{
			TargetId = currentTarget.PlayerId;
			TargetName = Snapshot.NameOf(currentTarget);
			TargetProtected = Shield.IsProtected(currentTarget);
			ShieldLeft = Shield.Remaining(currentTarget.PlayerId, out var known);
			ShieldKnown = known;
		}
		float remaining;
		bool known2;
		if (!Armed)
		{
			Hold = "disarmed";
		}
		else if (!AutoKill)
		{
			Hold = "auto-kill is off";
		}
		else if (_killSpent)
		{
			Hold = "auto-kill's turn is up - disarm and arm again";
		}
		else if ((Object)(object)currentTarget == (Object)null)
		{
			Hold = "no target in reach";
		}
		else if (!TargetProtected)
		{
			Hold = (Shield.ImpostorsSeeShields() ? "waiting for a shield" : "lobby has Impostors See Protect OFF - this client cannot see shields");
		}
		else if (!Shield.SafeToCrack(currentTarget.PlayerId, out remaining, out known2))
		{
			Hold = (known2 ? ("shield expiring, " + Json.Num(remaining) + "s left") : "shield age unknown");
		}
		else if (KillCooldown > 0f)
		{
			Hold = "cooldown " + Json.Num(KillCooldown) + "s";
		}
		else if (((ActionButton)val2).isCoolingDown)
		{
			Hold = "button still cooling down";
		}
		else if (AlreadySentAtThisShield(currentTarget.PlayerId))
		{
			Hold = "cracked - waiting for the next shield";
		}
		else if (KillTooSoon())
		{
			Hold = "holding the kill rate - " + FarmConfig.KillGapMs.Value + "ms between kills";
		}
		else
		{
			Press(val2, currentTarget, "late");
		}
	}

	internal static void ResetAngelAudit()
	{
		_angelAudits = 0;
	}

	private static void AuditAngel(GuardianAngelRole angel, PlayerControl local, PlayerControl target)
	{
		if (_angelAudits >= 3)
		{
			return;
		}
		_angelAudits++;
		try
		{
			PlayerControl val = Ultra.Nearest(local, 1000f);
			string value = (((Object)(object)val == (Object)null) ? "nobody else alive" : (Snapshot.NameOf(val) + " at " + Json.Num(Vector2.Distance(local.GetTruePosition(), val.GetTruePosition())) + "u"));
			ManualLogSource logger = FarmConfig.Logger;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(112, 8);
			defaultInterpolatedStringHandler.AppendLiteral("ANGEL AUDIT #");
			defaultInterpolatedStringHandler.AppendFormatted(_angelAudits);
			defaultInterpolatedStringHandler.AppendLiteral(": role=");
			RoleBehaviour role = local.Data.Role;
			defaultInterpolatedStringHandler.AppendFormatted((role != null) ? new RoleTypes?(role.Role) : ((RoleTypes?)null));
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendLiteral("gameThinksImDead=");
			defaultInterpolatedStringHandler.AppendFormatted(local.Data.IsDead);
			defaultInterpolatedStringHandler.AppendLiteral(", cooldown=");
			defaultInterpolatedStringHandler.AppendFormatted(Json.Num(angel.cooldownSecondsRemaining));
			defaultInterpolatedStringHandler.AppendLiteral("s, ");
			defaultInterpolatedStringHandler.AppendLiteral("coolingDown=");
			defaultInterpolatedStringHandler.AppendFormatted(angel.IsCoolingDown);
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendLiteral("gameFoundTarget=");
			defaultInterpolatedStringHandler.AppendFormatted(((Object)(object)target == (Object)null) ? "none" : Snapshot.NameOf(target));
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendLiteral("nearest=");
			defaultInterpolatedStringHandler.AppendFormatted(value);
			defaultInterpolatedStringHandler.AppendLiteral(", reachOverride=");
			defaultInterpolatedStringHandler.AppendFormatted(Json.Num(Ultra.Reach));
			defaultInterpolatedStringHandler.AppendLiteral("u. ");
			logger.LogInfo((object)(defaultInterpolatedStringHandler.ToStringAndClear() + "If the game found nobody while somebody is standing close, the reach is the problem."));
		}
		catch (Exception ex)
		{
			ManualLogSource logger2 = FarmConfig.Logger;
			bool flag = default(bool);
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(27, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Could not audit the angel: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger2.LogWarning(val2);
		}
	}

	private static void TickAngel(RoleBehaviour role)
	{
		GuardianAngelRole val = ((Il2CppObjectBase)role).TryCast<GuardianAngelRole>();
		if ((Object)(object)val == (Object)null)
		{
			Hold = "angel role could not be read";
			return;
		}
		AngelCooldown = val.cooldownSecondsRemaining;
		PlayerControl currentTarget = val.currentTarget;
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if ((Object)(object)localPlayer != (Object)null && (Object)(object)localPlayer.Data != (Object)null)
		{
			AuditAngel(val, localPlayer, currentTarget);
		}
		if ((Object)(object)currentTarget != (Object)null)
		{
			TargetId = currentTarget.PlayerId;
			TargetName = Snapshot.NameOf(currentTarget);
			TargetProtected = Shield.IsProtected(currentTarget);
			ShieldLeft = Shield.Remaining(currentTarget.PlayerId, out var known);
			ShieldKnown = known;
		}
		if (!Armed)
		{
			Hold = "disarmed";
			return;
		}
		if (!AutoProtect)
		{
			Hold = "auto-protect is off";
			return;
		}
		if (_protectSpent)
		{
			Hold = "auto-protect's turn is up - disarm and arm again";
			return;
		}
		if ((Object)(object)currentTarget == (Object)null)
		{
			Hold = "no crewmate in reach";
			return;
		}
		if (TargetProtected)
		{
			Hold = "shield already up on " + TargetName;
			return;
		}
		if (val.IsCoolingDown || AngelCooldown > 0f)
		{
			Hold = "cooldown " + Json.Num(AngelCooldown) + "s";
			return;
		}
		if (ProtectInFlight(currentTarget))
		{
			Hold = "protect already on its way to " + TargetName;
			return;
		}
		_lastPress = Time.time;
		ProtectSentAt[currentTarget.PlayerId] = Time.time;
		((RoleBehaviour)val).UseAbility();
		Hold = "protect sent to " + TargetName;
	}
}
