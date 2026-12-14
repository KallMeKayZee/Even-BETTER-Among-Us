#nullable disable
using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterAmongUs.Farm;

[HarmonyPatch(typeof(PlayerControl), "CmdCheckMurder")]
internal static class KillGuardPatch
{
	[HarmonyPrefix]
	public static bool Prefix(PlayerControl __instance, PlayerControl target)
	{
		if (Lock.Inert)
		{
			return true;
		}
		return Allow(__instance, target);
	}

	internal static bool Allow(PlayerControl __instance, PlayerControl target)
	{
		bool flag = default(bool);
		try
		{
			if (Lock.Locked)
			{
				return true;
			}
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if ((Object)(object)__instance == (Object)null || (Object)(object)localPlayer == (Object)null || (Object)(object)target == (Object)null)
			{
				return true;
			}
			if (__instance.PlayerId != localPlayer.PlayerId && !Bots.Owns(__instance))
			{
				return true;
			}
			Farm.IntentionalKill = false;
			if ((Object)(object)target.Data != (Object)null && target.Data.IsDead)
			{
				if (FarmConfig.LogDiagnostics.Value)
				{
					ManualLogSource logger = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(77, 1, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Kill refused on ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Snapshot.NameOf(target));
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - they are already dead, so there is nothing there to crack.");
					}
					logger.LogInfo(val);
				}
				return false;
			}
			if (!Farm.KillGuard)
			{
				return true;
			}
			bool flag2 = Shield.IsProtected(target);
			float num = 0f;
			bool known = false;
			if (flag2)
			{
				num = Shield.Remaining(target.PlayerId, out known);
			}
			float num2 = Shield.AgeOf(target.PlayerId);
			bool flag3 = flag2 && known && num2 >= 0f && num2 < Shield.MinAge();
			if (flag2 && known && num > Shield.Margin() && !flag3)
			{
				return true;
			}
			if (flag3)
			{
				Counters.Block();
				if (FarmConfig.LogDiagnostics.Value)
				{
					ManualLogSource logger2 = FarmConfig.Logger;
					BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(112, 3, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("Kill held on ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(Snapshot.NameOf(target));
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" - shield is only ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(num2, "0.000");
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s old and needs ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<float>(Shield.MinAge(), "0.000");
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("s to have reached them. Cracking it now would kill them for real.");
					}
					logger2.LogInfo(val);
				}
				return false;
			}
			bool flag4 = (FarmConfig.NeverLandWhileFarming.Value && Farm.Armed && Farm.AutoKill) || NeverKill.Is(target);
			if (flag2 && !known)
			{
				if (flag4)
				{
					Counters.Block();
					FarmConfig.Logger.LogWarning((object)("Kill guard blocked a kill on " + Snapshot.NameOf(target) + " - they are the farm target and this client never saw that shield go up, so it cannot vouch for it."));
					return false;
				}
				ManualLogSource logger3 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(82, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Letting a kill through on ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Snapshot.NameOf(target));
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" - shielded, but this client never saw the shield go up.");
				}
				logger3.LogWarning(val2);
				return true;
			}
			if (FarmConfig.GuardNeedsAngel.Value && !Round.AnyAngel() && !Round.Alone())
			{
				if (flag4)
				{
					Counters.Block();
					if (Round.SayNoAngelBlock())
					{
						if (NeverKill.Is(target))
						{
							FarmConfig.Logger.LogWarning((object)("Kill guard blocked a kill on " + Snapshot.NameOf(target) + " - there is no Guardian Angel yet and they are on the never-kill list, so the angel has to be made out of somebody else. Kill another crewmate to make one."));
						}
						else
						{
							FarmConfig.Logger.LogWarning((object)("Kill guard blocked a kill on " + Snapshot.NameOf(target) + " - THE FARM CANNOT START THIS ROUND. There is no Guardian Angel, and NeverLandWhileFarming treats every crewmate as unkillable while the farm is armed with auto-kill on - so the round's one stand-down kill, which is the only other way an angel gets made, cannot go out either. Nobody is on the never-kill list; this is not about who you aimed at. Fix it at the source: put an angel on the PLAYERS tab so force roles makes one without anybody dying. To start this round now: disarm, kill once, arm again."));
						}
					}
					return false;
				}
				if (!Round.StandDownAvailable())
				{
					Counters.Block();
					FarmConfig.Logger.LogWarning((object)("Kill guard blocked a kill on " + Snapshot.NameOf(target) + " - the round's one stand-down kill has already been used and there is still no Guardian Angel. Something is wrong with the round rather than with this kill, so nothing more is going through."));
					return false;
				}
				FarmConfig.Logger.LogInfo((object)("Kill guard standing down on " + Snapshot.NameOf(target) + " - no Guardian Angel in the game yet, so this kill has to land. This is the round's one free kill; the guard is absolute from here."));
				Farm.IntentionalKill = true;
				return true;
			}
			if (Bypass.Open(out var why))
			{
				if (flag4)
				{
					Counters.Block();
					FarmConfig.Logger.LogWarning((object)($"Kill guard blocked a kill on {Snapshot.NameOf(target)} - the gate is open ({why}) but they are " + "the farm target. Turn keep-alive off to end the round; it does not need them dead."));
					return false;
				}
				ManualLogSource logger4 = FarmConfig.Logger;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(43, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Kill guard BYPASSED (");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(why);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(") - killing ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(Snapshot.NameOf(target));
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" for real.");
				}
				logger4.LogWarning(val2);
				return true;
			}
			Counters.Block();
			bool flag5 = !flag2 && !Shield.ImpostorsSeeShields();
			FarmConfig.Logger.LogWarning((object)(flag2 ? $"Kill guard blocked a kill on {Snapshot.NameOf(target)} - shield has only {num:0.00}s left, inside the {Shield.Margin():0.00}s margin." : (flag5 ? ("Kill guard blocked a kill on " + Snapshot.NameOf(target) + " - no shield seen, and this lobby has Impostors See Protect OFF, so this client is never told about shields. Turn that option on.") : $"Kill guard blocked a kill on {Snapshot.NameOf(target)} - no shield on them. (flag=false, {Shield.LastSeen(target.PlayerId)})")));
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource logger5 = FarmConfig.Logger;
			BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(45, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("Kill guard failed, letting the kill through: ");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
			}
			logger5.LogWarning(val2);
			return true;
		}
	}
}
