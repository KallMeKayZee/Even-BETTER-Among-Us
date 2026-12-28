namespace BetterAmongUs.Modules.Logic;

/// <summary>
/// The texts /explain sends, and how a typed role name is matched to a role. Plain .NET only, so it can be unit tested.
/// Keys are the names of the game's RoleTypes values.
/// </summary>
internal static class RoleGuide
{
    internal sealed class Entry
    {
        internal string Key = "";
        internal string Team = "";
        internal string Text = "";
        internal string[] Aliases = [];
    }

    internal static readonly Entry[] Roles =
    [
        new()
        {
            Key = "Crewmate", Team = "Crewmate team",
            Aliases = ["crew", "crewmate", "crewmates", "cm"],
            Text = "Do your tasks and find the Impostors. The crew wins when every task is done or when all Impostors are voted out. " +
                   "Report bodies or press the emergency button to start a meeting, then talk and vote. " +
                   "After dying you can still finish your tasks as a ghost to help the crew.",
        },
        new()
        {
            Key = "Impostor", Team = "Impostor team",
            Aliases = ["imp", "imps", "impostor", "impostors", "imposter", "imposters", "killer"],
            Text = "Blend in and take out the crew. Kill when your cooldown is ready, travel through vents, sabotage systems and close doors. " +
                   "Impostors win when there are as many Impostors as Crewmates left, or when a critical sabotage is not fixed in time. " +
                   "Fake tasks and keep your story straight in meetings.",
        },
        new()
        {
            Key = "Scientist", Team = "Crewmate team",
            Aliases = ["sci", "scientist", "scientists", "vitals"],
            Text = "Carries portable Vitals and can check who is alive or dead from anywhere on the map. " +
                   "The battery drains while Vitals is open and charges up again as you do tasks, and there is a cooldown after use. " +
                   "Use it to notice kills early and back up what you say in meetings.",
        },
        new()
        {
            Key = "Engineer", Team = "Crewmate team",
            Aliases = ["eng", "engi", "engie", "engineer", "engineers"],
            Text = "Can use vents like an Impostor to get around the map quickly and reach sabotages fast. " +
                   "Venting has a cooldown and you can only stay inside a vent for a limited time. " +
                   "Careful: being seen in a vent looks very suspicious, so tell the crew what you are when it matters.",
        },
        new()
        {
            Key = "GuardianAngel", Team = "Crewmate ghost role",
            Aliases = ["ga", "guardian", "guardianangel", "angel"],
            Text = "Given to a Crewmate after they die. Puts a shield on a living player so they can't be killed while it lasts. " +
                   "The shield has a cooldown and a duration, and a setting decides if Impostors can see it. " +
                   "Keep protecting the players you trust the most.",
        },
        new()
        {
            Key = "Shapeshifter", Team = "Impostor team",
            Aliases = ["ss", "shifter", "shape", "shapeshift", "shapeshifter", "shapeshifters"],
            Text = "An Impostor who can turn into any other player for a while and then shift back. " +
                   "Use it to frame someone or to get away after a kill. Shifting plays an animation others can see and has a cooldown. " +
                   "With Leave Shapeshifting Evidence on, every shift leaves a pile of skin behind.",
        },
        new()
        {
            Key = "Noisemaker", Team = "Crewmate team",
            Aliases = ["noise", "noisemaker", "nm"],
            Text = "When a Noisemaker is killed, a loud alert goes off and every living player sees where the body is for a few seconds. " +
                   "A setting decides if the Impostors also see the alert. Quick kills on a Noisemaker get noticed fast.",
        },
        new()
        {
            Key = "Phantom", Team = "Impostor team",
            Aliases = ["phantom", "phan", "invisible"],
            Text = "An Impostor who can turn invisible for a short time. You can't kill while invisible, and you make a small puff when you appear again. " +
                   "Vanishing has a cooldown and a duration. Use it to slip away or to move without being seen.",
        },
        new()
        {
            Key = "Tracker", Team = "Crewmate team",
            Aliases = ["tracker", "track", "tracking"],
            Text = "Can mark a player and follow where they go on the map for a while. " +
                   "Tracking has a cooldown and a duration, and the position on the map updates with a short delay. " +
                   "Great for keeping an eye on a suspect.",
        },
        new()
        {
            Key = "Detective", Team = "Crewmate team",
            Aliases = ["det", "detect", "detective"],
            Text = "Has two abilities. Notes: after a body is reported, write down where it was found and what kind of Impostor you suspect. " +
                   "Interrogate: go up to Crewmates to learn where they were when the murder happened. " +
                   "You only get a few interrogations per case, and the ability goes on cooldown after meetings.",
        },
        new()
        {
            Key = "Viper", Team = "Impostor team",
            Aliases = ["viper", "vipers", "acid"],
            Text = "An Impostor whose kills use acid. The bodies dissolve in stages until nothing is left to report. " +
                   "How fast that happens is set in the role settings. Kill where nobody walks by for a while.",
        },
        new()
        {
            Key = "Judge", Team = "Crewmate team",
            Aliases = ["judge", "judges", "overrule"],
            Text = "Once per game, during a meeting, the Judge can Overrule the vote and eject the player they choose, whatever the votes say. " +
                   "Overrule unlocks after finishing part of your tasks. If the chosen player is not an Impostor, the Judge is ejected instead. " +
                   "If two Judges overrule at the same time, only the first one counts.",
        },
        new()
        {
            Key = "SpiritGuide", Team = "Crewmate ghost role",
            Aliases = ["influencer", "spiritguide", "spirit", "guide"],
            Text = "A Crewmate ghost who can send a message of up to 3 pictures to a living Crewmate, to point at an Impostor, warn them or clear someone. " +
                   "The ability has a cooldown and only a few refreshes. Pictures can be misread, so choose carefully. " +
                   "Ghosts should still finish their tasks.",
        },
    ];

    internal static string Normalize(string? input) =>
        new((input ?? "").Trim().ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>Finds the role a player typed (any case, spaces ignored, short names and the start of a name work). Null if unknown or unclear.</summary>
    internal static Entry? Find(string? input, Func<string, string>? displayName = null)
    {
        string typed = Normalize(input);
        if (typed.Length == 0)
            return null;

        foreach (var role in Roles)
        {
            if (Normalize(role.Key) == typed || role.Aliases.Contains(typed))
                return role;
            if (displayName != null && Normalize(displayName(role.Key)) == typed)
                return role;
        }

        if (typed.Length < 3)
            return null;

        // The start of a name, as long as only one role fits
        var starts = Roles.Where(r =>
            Normalize(r.Key).StartsWith(typed)
            || r.Aliases.Any(a => a.StartsWith(typed))
            || (displayName != null && Normalize(displayName(r.Key)).StartsWith(typed))).ToList();
        return starts.Count == 1 ? starts[0] : null;
    }
}
