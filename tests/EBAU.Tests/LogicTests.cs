using BetterAmongUs.Modules.Logic;
using Xunit;

namespace EBAU.Tests;

public class ChatTextTests
{
    [Fact]
    public void ShortTextIsOneMessage()
    {
        Assert.Equal(["hello there"], ChatText.Split("hello there"));
    }

    [Fact]
    public void LongTextIsSplitBetweenWordsAndKeepsOrder()
    {
        string text = string.Join(" ", Enumerable.Range(1, 60).Select(i => "word" + i));
        var parts = ChatText.Split(text, 50);
        Assert.True(parts.Count > 1);
        Assert.All(parts, p => Assert.True(p.Length <= 50));
        Assert.Equal(text, string.Join(" ", parts));
    }

    [Fact]
    public void EveryLineStartsANewMessageAndEmptyLinesAreDropped()
    {
        var parts = ChatText.Split("first line\n\n  \r\nsecond line");
        Assert.Equal(["first line", "second line"], parts);
    }

    [Fact]
    public void WordLongerThanAMessageIsCut()
    {
        var parts = ChatText.Split(new string('a', 25), 10);
        Assert.Equal(["aaaaaaaaaa", "aaaaaaaaaa", "aaaaa"], parts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NothingToSendGivesNoMessages(string? text)
    {
        Assert.Empty(ChatText.Split(text));
    }

    [Fact]
    public void TagsAreRemoved()
    {
        Assert.Equal("Zee won", ChatText.StripTags("<color=#ff0000>Zee</color> <b>won</b>"));
    }
}

public class RoleGuideTests
{
    private static readonly string[] AllRoleKeys =
        ["Crewmate", "Impostor", "Scientist", "Engineer", "GuardianAngel", "Shapeshifter", "Noisemaker",
         "Phantom", "Tracker", "Detective", "Viper", "Judge", "SpiritGuide"];

    [Fact]
    public void EveryPlayableRoleHasAnExplanation()
    {
        Assert.Equal(AllRoleKeys.OrderBy(k => k), RoleGuide.Roles.Select(r => r.Key).OrderBy(k => k));
        Assert.All(RoleGuide.Roles, r => Assert.False(string.IsNullOrWhiteSpace(r.Text)));
    }

    [Theory]
    [InlineData("engineer", "Engineer")]
    [InlineData("ENGINEER", "Engineer")]
    [InlineData("EnGiNeEr", "Engineer")]
    [InlineData("Guardian Angel", "GuardianAngel")]
    [InlineData("guardian-angel", "GuardianAngel")]
    [InlineData("ga", "GuardianAngel")]
    [InlineData("imp", "Impostor")]
    [InlineData("imposter", "Impostor")]
    [InlineData("ss", "Shapeshifter")]
    [InlineData("influencer", "SpiritGuide")]
    [InlineData("Spirit Guide", "SpiritGuide")]
    [InlineData("shape", "Shapeshifter")]
    [InlineData("detec", "Detective")]
    public void TypedNamesFindTheRole(string typed, string key)
    {
        Assert.Equal(key, RoleGuide.Find(typed)?.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pilot")]
    [InlineData("xx")]
    public void UnknownNamesFindNothing(string typed)
    {
        Assert.Null(RoleGuide.Find(typed));
    }

    [Fact]
    public void TheGamesOwnRoleNameWorksToo()
    {
        var found = RoleGuide.Find("Mystery Ghost", key => key == "SpiritGuide" ? "Mystery Ghost" : key);
        Assert.Equal("SpiritGuide", found?.Key);
    }

    [Fact]
    public void EveryExplanationFitsInChatMessages()
    {
        foreach (var role in RoleGuide.Roles)
        {
            var parts = ChatText.Split($"{role.Key} ({role.Team}): {role.Text}");
            Assert.NotEmpty(parts);
            Assert.All(parts, p => Assert.True(p.Length <= ChatText.MaxMessageLength));
        }
    }
}

public class SmallRulesTests
{
    [Theory]
    [InlineData("10", 5, true, 10)]
    [InlineData("4", 1, true, 4)]
    [InlineData("15", 15, true, 15)]
    [InlineData(" 12 ", 3, true, 12)]
    public void ValidLobbySizes(string typed, int players, bool ok, int value)
    {
        Assert.Equal(ok, SmallRules.ValidateMaxPlayers(typed, players, out int result, out string error));
        Assert.Equal(value, result);
        Assert.Equal("", error);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("ten", 1)]
    [InlineData("3", 1)]
    [InlineData("16", 1)]
    [InlineData("100", 1)]
    [InlineData("-5", 1)]
    [InlineData("8", 9)]
    public void InvalidLobbySizesExplainWhy(string typed, int players)
    {
        Assert.False(SmallRules.ValidateMaxPlayers(typed, players, out _, out string error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData(4, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 2)]
    [InlineData(8, 2)]
    [InlineData(9, 3)]
    [InlineData(15, 3)]
    public void ImpostorLimitFollowsLobbySize(int players, int impostors)
    {
        Assert.Equal(impostors, SmallRules.MaxImpostorsFor(players));
    }

    [Fact]
    public void EmptyPresetsAreRemovedAndTheRestRenumbered()
    {
        var presets = new List<string> { "base", "", "red hat", "", "", "blue skin" };
        int selected = SmallRules.RemoveBlankPresets(presets, string.IsNullOrEmpty, 5);
        Assert.Equal(["base", "red hat", "blue skin"], presets);
        Assert.Equal("blue skin", presets[selected]);
    }

    [Fact]
    public void TheAmongUsPresetAndTheSelectedPresetAreKeptEvenWhenEmpty()
    {
        var presets = new List<string> { "", "", "hat", "" };
        int selected = SmallRules.RemoveBlankPresets(presets, string.IsNullOrEmpty, 3);
        Assert.Equal(["", "hat", ""], presets);
        Assert.Equal(2, selected);
    }

    [Fact]
    public void OnlyEmptyPresetsLeavesTheAmongUsPreset()
    {
        var presets = new List<string> { "", "", "", "", "", "" };
        int selected = SmallRules.RemoveBlankPresets(presets, string.IsNullOrEmpty, 0);
        Assert.Single(presets);
        Assert.Equal(0, selected);
    }

    [Fact]
    public void AfkVotePicksOneOfTheCandidatesOrSkips()
    {
        var candidates = new List<byte> { 3, 7, 9 };
        var seen = new HashSet<byte>();
        for (int roll = -5; roll < 50; roll++)
        {
            byte pick = SmallRules.PickRandom(candidates, (byte)253, roll);
            Assert.Contains(pick, candidates);
            seen.Add(pick);
        }
        Assert.Equal(3, seen.Count);
        Assert.Equal((byte)253, SmallRules.PickRandom(new List<byte>(), (byte)253, 12345));
        Assert.Equal((byte)3, SmallRules.PickRandom(candidates, (byte)253, int.MinValue));
    }

    [Theory]
    [InlineData("AF", "afk", "AFk")]
    [InlineData("afk", "afk", "afk")]
    [InlineData("", "commands", "commands")]
    [InlineData("LeAd", "leaderboard", "LeAderboard")]
    [InlineData("xyz", "afk", "xyz")]
    public void GhostTextKeepsWhatWasTyped(string typed, string suggestion, string ghost)
    {
        Assert.Equal(ghost, SmallRules.GhostCompletion(typed, suggestion));
    }
}

public class SessionLedgerTests
{
    private static SessionLedger.Result R(string key, bool impostor, bool won, int tasks = 0, bool survived = true, bool left = false) =>
        new() { Key = key, Name = key.ToUpperInvariant(), ColorId = 1, Impostor = impostor, Won = won, TasksCompleted = tasks, Survived = survived, Left = left };

    [Fact]
    public void AGameIsOnlyCountedOnce()
    {
        var ledger = new SessionLedger();
        var results = new[] { R("a", true, true), R("b", false, false, 5) };
        Assert.True(ledger.RecordGame(1, results));
        Assert.False(ledger.RecordGame(1, results));
        Assert.True(ledger.TryGet("a", out var a));
        Assert.Equal(1, a.Games);
        Assert.Equal(1, a.Wins);
        Assert.Equal(1, a.TimesImpostor);
        Assert.True(ledger.TryGet("b", out var b));
        Assert.Equal(1, b.Losses);
        Assert.Equal(5, b.TasksCompleted);
        Assert.Equal(1, b.TimesCrewmate);
    }

    [Fact]
    public void PlayersWhoLeftGetNoWinOrLoss()
    {
        var ledger = new SessionLedger();
        ledger.RecordGame(1, [R("a", false, true, 3, left: true)]);
        Assert.True(ledger.TryGet("a", out var a));
        Assert.Equal(0, a.Games);
        Assert.Equal(0, a.Wins + a.Losses);
        Assert.Equal(0, a.TasksCompleted);
    }

    [Fact]
    public void KillsMeetingsAndEjectionsAddUp()
    {
        var ledger = new SessionLedger();
        ledger.AddKill("imp", "Imp", 0, "crew", "Crew", 1);
        ledger.AddKill("imp", "Imp", 0, "crew2", "Crew2", 2);
        ledger.AddMeeting("crew2", "Crew2", 2, bodyReport: true);
        ledger.AddMeeting("crew2", "Crew2", 2, bodyReport: false);
        ledger.AddEjection("imp", "Imp", 0);
        Assert.True(ledger.TryGet("imp", out var imp));
        Assert.Equal(2, imp.Kills);
        Assert.Equal(1, imp.TimesEjected);
        Assert.True(ledger.TryGet("crew2", out var crew2));
        Assert.Equal(1, crew2.TimesKilled);
        Assert.Equal(1, crew2.BodiesReported);
        Assert.Equal(1, crew2.MeetingsCalled);
    }

    [Fact]
    public void LeavingAndComingBackKeepsStatsUnderTheSameKey()
    {
        var ledger = new SessionLedger();
        ledger.RecordGame(1, [R("fc:zee#1", false, true, 4)]);
        ledger.Touch("fc:zee#1", "Zee (new name)", 5);
        ledger.RecordGame(2, [R("fc:zee#1", true, true)]);
        Assert.True(ledger.TryGet("fc:zee#1", out var zee));
        Assert.Equal(2, zee.Games);
        Assert.Equal(2, zee.Wins);
        Assert.Single(ledger.All);
    }

    [Fact]
    public void ResetStartsANewSession()
    {
        var ledger = new SessionLedger();
        ledger.RecordGame(1, [R("a", true, true)]);
        ledger.Reset();
        Assert.Empty(ledger.All);
        Assert.Equal(0, ledger.GamesRecorded);
        Assert.True(ledger.RecordGame(1, [R("a", true, true)]));
    }

    [Fact]
    public void RankingIsByWinsThenWinRateThenKills()
    {
        var ledger = new SessionLedger();
        ledger.RecordGame(1, [R("a", false, true), R("b", false, true), R("c", false, false)]);
        ledger.RecordGame(2, [R("a", false, true), R("b", false, false), R("c", false, false)]);
        ledger.AddKill("c", "C", 0, "x", "X", 0);
        var ranked = ledger.Ranked(["a", "b", "c"]).Select(p => p.Key).ToList();
        Assert.Equal(["a", "b", "c"], ranked);
    }

    [Fact]
    public void OnlyPlayersInTheLobbyAreRanked()
    {
        var ledger = new SessionLedger();
        ledger.RecordGame(1, [R("here", false, true), R("gone", true, false)]);
        Assert.Equal(["here"], ledger.Ranked(["here"]).Select(p => p.Key));
    }

    [Fact]
    public void ChatLineIsPlainAndFits()
    {
        var ledger = new SessionLedger();
        ledger.RecordGame(1, [R("a", true, true)]);
        ledger.TryGet("a", out var a);
        a.Name = "LongPlayerNm";
        string line = SessionLedger.PlainLine(10, a, "Banana");
        Assert.DoesNotContain("<", line);
        Assert.True(line.Length <= ChatText.MaxMessageLength, line);
    }
}

public class GameRecordTests
{
    private static GameRecord Sample()
    {
        var game = new GameRecord { MapName = "Polus", Duration = TimeSpan.FromSeconds(522), WinnerTeam = "Impostors", WinReason = "crew outnumbered", TasksDone = 30, TasksTotal = 40 };
        game.Players.Add(new GameRecord.PlayerEntry { Key = "zee", Name = "Zee", Impostor = true });
        game.Players.Add(new GameRecord.PlayerEntry { Key = "bob", Name = "Bob", Impostor = true, Dead = true, EjectedInMeeting = 1 });
        game.Players.Add(new GameRecord.PlayerEntry { Key = "amy", Name = "Amy", Dead = true, KilledBy = "Zee" });
        game.Players.Add(new GameRecord.PlayerEntry { Key = "tim", Name = "Tim" });
        game.Players.Add(new GameRecord.PlayerEntry { Key = "sam", Name = "Sam", Left = true });
        var meeting = new GameRecord.MeetingEntry { Number = 1, Caller = "Tim", Body = "Amy", Ejected = "Bob", Skips = 1, Finished = true };
        meeting.Votes.Add(new("Bob", 3));
        meeting.Votes.Add(new("Zee", 1));
        game.Meetings.Add(meeting);
        return game;
    }

    [Fact]
    public void SummaryHasTheResultAndTheTeams()
    {
        var lines = Sample().ToChatLines();
        Assert.Equal("Last game summary (Polus, 8:42)", lines[0]);
        Assert.Contains("Winner: Impostors - crew outnumbered", lines);
        Assert.Contains("Impostors: Zee, Bob", lines);
        Assert.Contains("Survivors: Zee, Tim", lines);
        Assert.Contains("Killed: Amy (by Zee)", lines);
        Assert.Contains("Ejected: Bob (meeting 1, Impostor)", lines);
        Assert.Contains("Left the game: Sam", lines);
        Assert.Contains("Tasks: 30/40 done", lines);
        Assert.Contains("Meeting 1: Tim reported Amy - Bob ejected (votes: Bob 3, Zee 1, skip 1)", lines);
    }

    [Fact]
    public void NothingIsMadeUpWhenItDidNotHappen()
    {
        var game = new GameRecord { MapName = "The Skeld", WinnerTeam = "Crewmates", WinReason = "all tasks done" };
        game.Players.Add(new GameRecord.PlayerEntry { Key = "a", Name = "A" });
        var lines = game.ToChatLines();
        Assert.DoesNotContain(lines, l => l.StartsWith("Killed:"));
        Assert.DoesNotContain(lines, l => l.StartsWith("Ejected:"));
        Assert.DoesNotContain(lines, l => l.StartsWith("Tasks:"));
        Assert.Contains("Meetings: none", lines);
        Assert.Contains("Impostors: none", lines);
    }

    [Fact]
    public void MeetingOutcomes()
    {
        Assert.Equal("Meeting 2: Zee called a meeting - tie, no one ejected (votes: Amy 2, Bob 2)",
            GameRecord.MeetingLine(new GameRecord.MeetingEntry { Number = 2, Caller = "Zee", Tie = true, Finished = true, Votes = [new("Amy", 2), new("Bob", 2)] }));
        Assert.Equal("Meeting 3: Zee called a meeting - no one ejected (votes: skip 4)",
            GameRecord.MeetingLine(new GameRecord.MeetingEntry { Number = 3, Caller = "Zee", Skips = 4, Finished = true }));
        Assert.Equal("Meeting 4: Amy called a meeting - Bob ejected by the Judge",
            GameRecord.MeetingLine(new GameRecord.MeetingEntry { Number = 4, Caller = "Amy", Ejected = "Bob", Overruled = true, Finished = true }));
        Assert.Equal("Meeting 5: Amy reported Tim",
            GameRecord.MeetingLine(new GameRecord.MeetingEntry { Number = 5, Caller = "Amy", Body = "Tim" }));
    }
}
