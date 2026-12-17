using BetterAmongUs.Attributes;
using BetterAmongUs.Commands.Arguments;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.AntiCheat;
using BetterAmongUs.Utilities;

namespace BetterAmongUs.Commands;

/// <summary>/y: yes to the Anti-Cheat's question (kick or ban the detected player).</summary>
[RegisterCommand]
internal sealed class YesCommand : BaseCommand
{
    internal override string Name => "y";
    internal override string Description => "Yes: let the <color=#4f92ff>Anti-Cheat</color> kick or ban the player it asked about";

    internal override bool CanRunCommand(out string reason)
    {
        if (!GameState.IsHost)
        {
            reason = "Can only run as host";
            return false;
        }
        return base.CanRunCommand(out reason);
    }

    internal override void Run() => AntiCheatPrompt.Answer(true);
}

/// <summary>/n: no to the Anti-Cheat's question (the player stays).</summary>
[RegisterCommand]
internal sealed class NoCommand : BaseCommand
{
    internal override string Name => "n";
    internal override string Description => "No: the player the <color=#4f92ff>Anti-Cheat</color> asked about stays";

    internal override bool CanRunCommand(out string reason)
    {
        if (!GameState.IsHost)
        {
            reason = "Can only run as host";
            return false;
        }
        return base.CanRunCommand(out reason);
    }

    internal override void Run() => AntiCheatPrompt.Answer(false);
}

/// <summary>/whitelist, /whitelist add {player}, /whitelist remove {player}.</summary>
[RegisterCommand]
internal sealed class WhitelistCommand : BaseCommand
{
    internal override string Name => "whitelist";
    internal override string Description => "Players the <color=#4f92ff>Anti-Cheat</color> always leaves alone (add / remove, or nothing to list them)";

    public WhitelistCommand()
    {
        _action = new StringArgument(this, "{add|remove}")
        {
            ArgSuggestions = () => ["add", "remove"]
        };
        _target = new StringArgument(this, "{player}")
        {
            ArgSuggestions = () =>
            {
                if (_action.Arg.Equals("remove", StringComparison.OrdinalIgnoreCase))
                    return [.. AntiCheatWhitelist.All.Select(e => e.FriendCode.Length > 0 ? e.FriendCode : e.Name.Replace(' ', '_'))];
                return [.. BAUPlugin.AllPlayerControls
                    .Where(pc => pc.Data != null && !pc.IsLocalPlayer())
                    .Select(pc => string.IsNullOrEmpty(pc.Data.FriendCode) ? pc.Data.PlayerName.Replace(' ', '_') : pc.Data.FriendCode)];
            }
        };
        Arguments = [_action, _target];
    }

    private readonly StringArgument _action;
    private readonly StringArgument _target;

    internal override void Run()
    {
        string action = _action.Arg.Trim().ToLowerInvariant();
        string target = _target.Arg.Trim();

        if (action.Length == 0 || action == "list")
        {
            ShowList();
            return;
        }

        if (action is not ("add" or "remove"))
        {
            CommandErrorText("Use /whitelist, /whitelist add {player} or /whitelist remove {player}.");
            return;
        }

        if (target.Length == 0)
        {
            CommandErrorText($"Who? For example /whitelist {action} {(action == "add" ? "Name" : "1")} (a name, friend code or ID# from this lobby{(action == "remove" ? ", or the number from /whitelist" : "")}).");
            return;
        }

        if (action == "add")
        {
            var player = FindPlayer(target);
            AntiCheatWhitelist.Entry entry;
            bool added;
            if (player != null)
            {
                if (player.IsLocalPlayer())
                {
                    CommandErrorText("That is you; the Anti-Cheat already leaves you alone.");
                    return;
                }
                added = AntiCheatWhitelist.Add(player, out entry);
            }
            else if (target.Contains('#'))
            {
                added = AntiCheatWhitelist.AddFriendCode(target, out entry);
            }
            else
            {
                CommandErrorText($"No player called {target} is in this lobby. To add someone who is not here, use their friend code (name#1234).");
                return;
            }

            CommandResultText(added
                ? $"<#00ff44>Whitelisted</color> {entry.Label}. The <color=#4f92ff>Anti-Cheat</color> will never check, flag or ask about them again, in any lobby."
                : $"{entry.Label} is already on the whitelist.");
            return;
        }

        var removed = AntiCheatWhitelist.Remove(target);
        if (removed == null)
        {
            CommandErrorText($"{target} is not on the whitelist. Type /whitelist to see who is.");
            return;
        }
        CommandResultText($"Took {removed.Label} off the whitelist. The <color=#4f92ff>Anti-Cheat</color> checks them again.");
    }

    private static void ShowList()
    {
        var all = AntiCheatWhitelist.All;
        if (all.Count == 0)
        {
            CommandResultText("<b>Anti-Cheat whitelist</b>: empty.\n<#a6a6a6>/whitelist add {player} adds someone (a name, friend code or ID# from this lobby, or any friend code).</color>");
            return;
        }
        var lines = all.Select((e, i) => $"{i + 1}. {e.Label}");
        CommandResultText($"<b>Anti-Cheat whitelist</b> ({all.Count}):\n{string.Join("\n", lines)}\n<#a6a6a6>/whitelist remove {{number or name}} takes someone off.</color>");
    }

    internal static PlayerControl? FindPlayer(string arg)
    {
        string underscored = arg.Replace(' ', '_');
        foreach (var pc in BAUPlugin.AllPlayerControls)
        {
            var data = pc?.Data;
            if (data == null)
                continue;
            if (underscored.Equals((data.PlayerName ?? "").Replace(' ', '_'), StringComparison.OrdinalIgnoreCase)
                || arg.Equals(data.FriendCode, StringComparison.OrdinalIgnoreCase)
                || arg.Equals($"ID{data.PlayerId}", StringComparison.OrdinalIgnoreCase))
                return pc;
        }
        return null;
    }
}

/// <summary>/banlist: who is banned from the lobby you host.</summary>
[RegisterCommand]
internal sealed class BanListCommand : BaseCommand
{
    internal override string Name => "banlist";
    internal override string Description => "List the players banned from this lobby";

    internal override bool CanRunCommand(out string reason)
    {
        if (!GameState.IsHost)
        {
            reason = "Can only run as host";
            return false;
        }
        return base.CanRunCommand(out reason);
    }

    internal override void Run()
    {
        var all = LobbyBans.All;
        if (all.Count == 0)
        {
            CommandResultText("<b>Banned from this lobby</b>: nobody.");
            return;
        }
        var lines = all.Select((e, i) => $"{i + 1}. {e.Label} <#a6a6a6>- {Ago(e.At)}</color>");
        CommandResultText($"<b>Banned from this lobby</b> ({all.Count}):\n{string.Join("\n", lines)}\n<#a6a6a6>/unban {{number or name}} lets someone back in.</color>");
    }

    private static string Ago(DateTime at)
    {
        var span = DateTime.Now - at;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalHours < 1) return $"{(int)span.TotalMinutes}m ago";
        return $"{(int)span.TotalHours}h {span.Minutes}m ago";
    }
}

/// <summary>/unban {player}: lets a player banned from this lobby back in.</summary>
[RegisterCommand]
internal sealed class UnbanCommand : BaseCommand
{
    internal override string Name => "unban";
    internal override string Description => "Let a player banned from this lobby back in";

    public UnbanCommand()
    {
        _target = new StringArgument(this, "{player}")
        {
            ArgSuggestions = () => [.. LobbyBans.All.Select(e => e.FriendCode.Length > 0 ? e.FriendCode : e.Name.Replace(' ', '_'))]
        };
        Arguments = [_target];
    }

    private readonly StringArgument _target;

    internal override bool CanRunCommand(out string reason)
    {
        if (!GameState.IsHost)
        {
            reason = "Can only run as host";
            return false;
        }
        return base.CanRunCommand(out reason);
    }

    internal override void Run()
    {
        string target = _target.Arg.Trim();
        if (target.Length == 0)
        {
            CommandErrorText("Who? /unban {number or name} (type /banlist to see who is banned).");
            return;
        }

        var entry = LobbyBans.Match(target);
        if (entry == null)
        {
            // Not banned in this lobby, but maybe still on the permanent ban list
            if (target.Contains('#') && LobbyBans.RemoveFromBanPlayerList(target, ""))
            {
                CommandResultText($"Took {target} off the permanent ban list. They can join your lobbies again.");
                return;
            }
            CommandErrorText($"{target} is not banned from this lobby. Type /banlist to see who is.");
            return;
        }

        LobbyBans.Unban(entry, out bool offPermanent);
        CommandResultText($"<#00ff44>Unbanned</color> {entry.Label}. They can join this lobby again" +
            (offPermanent ? " (and were taken off the permanent ban list)." : "."));
    }
}
