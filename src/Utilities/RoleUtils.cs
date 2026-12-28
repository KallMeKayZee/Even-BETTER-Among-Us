using AmongUs.GameOptions;
using BetterAmongUs.Modules;
using BetterAmongUs.MonoScripts.Extended;

namespace BetterAmongUs.Utilities;

/// <summary>
/// Provides helper methods for working with Among Us roles and their properties.
/// </summary>
internal static class RoleUtils
{
    /// <summary>
    /// Provides a lazily initialized lookup dictionary that maps each role type to its corresponding role behavior.
    /// </summary>
    private static readonly Lazy<Dictionary<RoleTypes, RoleBehaviour>> roleLookup =
        new(() =>
        {
            var dict = new Dictionary<RoleTypes, RoleBehaviour>();
            foreach (var r in RoleManager.Instance.AllRoles)
            {
                dict[r.Role] = r;
            }
            return dict;
        });

    /// <summary>
    /// Gets the RoleBehaviour associated with a RoleTypes enum value.
    /// </summary>
    /// <param name="role">The role type to look up.</param>
    /// <returns>The RoleBehaviour if found, null otherwise.</returns>
    internal static RoleBehaviour? GetBehaviourPrefab(this RoleTypes role)
    {
        var lookup = roleLookup.Value;
        return lookup.TryGetValue(role, out var behaviour) ? behaviour : null;
    }

    /// <summary>
    /// Determines whether a role type belongs to the impostor team.
    /// </summary>
    /// <param name="role">The role type to check.</param>
    /// <returns>True if the role is part of the impostor team, false otherwise.</returns>
    internal static bool IsImpostorRole(this RoleTypes role) =>
        role.GetBehaviourPrefab().TeamType is RoleTeamTypes.Impostor;

    /// <summary>
    /// Determines whether the specified role is considered a ghost role.
    /// </summary>
    /// <param name="role">The role type to check.</param>
    /// <returns>true if the role is classified as a ghost role; otherwise, false.</returns>
    internal static bool IsGhostRole(this RoleTypes role) =>
        RoleManager.IsGhostRole(role);

    /// <summary>
    /// Gets the display name of a role type.
    /// </summary>
    /// <param name="role">The role type to get the name for.</param>
    /// <returns>The display name of the role, or "???" if not found.</returns>
    internal static string GetRoleName(this RoleTypes role)
    {
        if (role is RoleTypes.ImpostorGhost)
        {
            return RoleTypes.Impostor.GetBehaviourPrefab()?.NiceName ?? "???";
        }
        else if (role is RoleTypes.CrewmateGhost)
        {
            return RoleTypes.Crewmate.GetBehaviourPrefab()?.NiceName ?? "???";
        }

        return role.GetBehaviourPrefab()?.NiceName ?? "???";
    }

    /// <summary>
    /// The role a player had while alive. For a living player that is their role; for a dead one it is the role they
    /// died with (Engineer, Shapeshifter and so on) instead of the plain ghost role.
    /// </summary>
    internal static RoleTypes RoleWhileAlive(this NetworkedPlayerInfo playerData)
    {
        var current = playerData.RoleType;
        if (!current.IsGhostRole())
            return current;

        // Recorded by EBAU the moment they died
        var recorded = playerData.ExtendedData()?.RoleInfo?.DeadDisplayRole;
        if (recorded.HasValue && !recorded.Value.IsGhostRole())
            return recorded.Value;

        // Kept by the game itself
        try
        {
            var whenAlive = playerData.RoleWhenAlive;
            if (whenAlive != null && whenAlive.HasValue && !whenAlive.Value.IsGhostRole())
                return whenAlive.Value;
        }
        catch
        {
            // Not available
        }

        return current;
    }

    /// <summary>
    /// The role name to show for a player. Dead players show the role they had while alive; when their ghost role is
    /// one of its own (Guardian Angel, Influencer) it is added after an arrow, like "Engineer → Guardian Angel".
    /// </summary>
    internal static string ShownRoleName(this NetworkedPlayerInfo playerData)
    {
        var alive = playerData.RoleWhileAlive();
        string name = alive.GetRoleName();
        var current = playerData.RoleType;
        if (current != alive && current is not (RoleTypes.CrewmateGhost or RoleTypes.ImpostorGhost))
            name += " → " + current.GetRoleName();
        return name;
    }

    /// <summary>
    /// Gets the hexadecimal color code associated with a role type.
    /// </summary>
    /// <param name="role">The role type to get the color for.</param>
    /// <returns>The hexadecimal color string, or empty string if not found.</returns>
    internal static string GetRoleHex(this RoleTypes role)
    {
        if (RoleColor.TryGetValue(role, out var color))
        {
            return color;
        }

        return "#ffffff";
    }

    /// <summary>
    /// Gets the role information for a specified player, optionally including task progress.
    /// </summary>
    /// <param name="player">The player to get role information for.</param>
    /// <param name="displayTask">Whether to display the player's task completion progress.</param>
    /// <returns>Returns role info or <see cref="string.Empty"/> if the player's role information cannot be displayed.</returns>
    internal static string GetRoleInfo(this PlayerControl player, bool displayTask)
    {
        return player.Data.GetRoleInfo(displayTask);
    }

    /// <summary>
    /// Gets the role information for a specified player, optionally including task progress.
    /// </summary>
    /// <param name="playerData">The player data to get role information for.</param>
    /// <param name="displayTask">Whether to display the player's task completion progress.</param>
    /// <returns>Returns role info or <see cref="string.Empty"/> if the player's role information cannot be displayed.</returns>
    internal static string GetRoleInfo(this NetworkedPlayerInfo playerData, bool displayTask)
    {
        if (!GameState.IsInGamePlay)
        {
            return string.Empty;
        }

        if (playerData.PlayerId != PlayerControl.LocalPlayer.PlayerId && !playerData.IsImpostorTeammate())
        {
            if (PlayerControl.LocalPlayer.IsAlive())
            {
                return string.Empty;
            }

            if (PlayerControl.LocalPlayer.IsGhostRole())
            {
                return string.Empty;
            }
        }

        // Dead players show the role they had while alive, not just Crewmate or Impostor
        string roleInfo = playerData.ShownRoleName().ToColor(playerData.Role.TeamColor);

        if (!playerData.IsImpostorTeam() && playerData.Tasks.Count > 0)
        {
            if (displayTask)
            {
                int completedTasks = 0;
                foreach (var task in playerData.Tasks)
                {
                    if (task.Complete)
                        completedTasks++;
                }
                roleInfo += $" <color=#cbcbcb>({completedTasks}/{playerData.Tasks.Count})</color>";
            }
        }

        return roleInfo;
    }

    /// <summary>
    /// Dictionary mapping role types to their hexadecimal color codes.
    /// </summary>
    internal static Dictionary<RoleTypes, string> RoleColor => new()
    {
        { RoleTypes.CrewmateGhost, Colors.CrewmateBlue.ColorToHex() },
        { RoleTypes.GuardianAngel, "#8cffff" },
        { RoleTypes.SpiritGuide, "#ff0066" },
        { RoleTypes.Crewmate, Colors.CrewmateBlue.ColorToHex() },
        { RoleTypes.Scientist, "#00d9d9" },
        { RoleTypes.Engineer, "#8f8f8f" },
        { RoleTypes.Noisemaker, "#fc7c7c" },
        { RoleTypes.Tracker, "#59f002" },
        { RoleTypes.Detective, "#0027ff" },
        { RoleTypes.Judge, "#e3d12b" },
        { RoleTypes.ImpostorGhost, Colors.ImpostorRed.ColorToHex() },
        { RoleTypes.Impostor, Colors.ImpostorRed.ColorToHex() },
        { RoleTypes.Shapeshifter, "#f06102" },
        { RoleTypes.Phantom, "#d100b9" },
        { RoleTypes.Viper, "#367400" }
    };
}