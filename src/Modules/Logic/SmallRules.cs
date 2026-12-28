namespace BetterAmongUs.Modules.Logic;

/// <summary>Small rules used by commands and the chat helper. Plain .NET only, so they can be unit tested.</summary>
internal static class SmallRules
{
    /// <summary>The fewest and most players an Among Us lobby can hold.</summary>
    internal const int MinLobbySize = 4;
    internal const int MaxLobbySize = 15;

    /// <summary>Checks a /maxplayers value. Error is a message for the player when it can't be used.</summary>
    internal static bool ValidateMaxPlayers(string? typed, int playersInLobby, out int value, out string error)
    {
        value = 0;
        error = "";
        if (string.IsNullOrWhiteSpace(typed) || !int.TryParse(typed.Trim(), out value))
        {
            error = $"Type a number from {MinLobbySize} to {MaxLobbySize}, for example /maxplayers 10.";
            return false;
        }
        if (value < MinLobbySize || value > MaxLobbySize)
        {
            error = $"{value} is not possible: Among Us lobbies hold {MinLobbySize} to {MaxLobbySize} players.";
            return false;
        }
        if (value < playersInLobby)
        {
            error = $"There are already {playersInLobby} players in the lobby, so the limit can't go below {playersInLobby}.";
            return false;
        }
        return true;
    }

    /// <summary>One of the candidates, chosen by <paramref name="roll"/> (any number); the fallback when there are none.</summary>
    internal static T PickRandom<T>(IReadOnlyList<T> candidates, T fallback, int roll)
    {
        if (candidates == null || candidates.Count == 0)
            return fallback;
        return candidates[(roll & int.MaxValue) % candidates.Count];
    }

    /// <summary>The most Impostors the game allows for a lobby of this size (the same table the Create Game screen uses).</summary>
    internal static int MaxImpostorsFor(int maxPlayers) => maxPlayers switch
    {
        <= 6 => 1,
        <= 8 => 2,
        _ => 3,
    };

    /// <summary>
    /// Removes the empty outfit presets older versions always filled the list up with, so only presets the player
    /// actually made are left. The first entry (the Among Us preset) and the selected preset are always kept.
    /// Returns the index of the selected preset after the removal.
    /// </summary>
    internal static int RemoveBlankPresets<T>(List<T> presets, Func<T, bool> isBlank, int selected)
    {
        if (presets.Count == 0)
            return 0;
        selected = Math.Clamp(selected, 0, presets.Count - 1);
        for (int i = presets.Count - 1; i >= 1; i--)
        {
            if (i == selected || !isBlank(presets[i]))
                continue;
            presets.RemoveAt(i);
            if (i < selected)
                selected--;
        }
        return Math.Clamp(selected, 0, presets.Count - 1);
    }

    /// <summary>
    /// The ghost text shown behind what the player typed. Keeps the player's own letters (so capitals line up exactly)
    /// and adds only the rest of the suggested name. Just the typed text when the suggestion doesn't continue it.
    /// </summary>
    internal static string GhostCompletion(string typed, string suggestion)
    {
        if (typed == null) typed = "";
        if (suggestion == null) suggestion = "";
        if (suggestion.Length < typed.Length || !suggestion.StartsWith(typed, StringComparison.OrdinalIgnoreCase))
            return typed;
        return typed + suggestion[typed.Length..];
    }
}
