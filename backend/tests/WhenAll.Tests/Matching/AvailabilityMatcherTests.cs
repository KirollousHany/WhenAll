using WhenAll.Domain.Entities;
using WhenAll.Domain.Enums;
using WhenAll.Domain.Services;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Tests.Matching;

public sealed class AvailabilityMatcherTests
{
    private const string Token = "1234567890123456789012345678901234567890123";
    private static readonly DateOnly Mon = new(2026, 12, 28);
    private static readonly DateOnly Tue = new(2026, 12, 29);

    private static int M(int hour, int minute = 0) => hour * 60 + minute;

    private static int[] Span(DateOnly day, int startMin, int endMin) =>
        Enumerable.Range(0, (endMin - startMin) / 30).Select(i => startMin + i * 30).ToArray();

    private static Room BuildRoom(int startHour, int endHour, DateOnly[] days, params string[] friends) =>
        Room.Create(
            ownerId: 1,
            publicToken: Token,
            title: "Coffee Catch-up",
            timeZoneId: "Africa/Cairo",
            window: new DailyTimeWindow(startHour, endHour),
            days: days,
            hostDisplayName: "Sara",
            friendNames: friends,
            createdAtUtc: DateTime.UtcNow);

    private static void Submit(Room room, string name, params (DateOnly Day, int StartMinute)[] blocks)
    {
        var p = room.Participants.First(x => x.DisplayName == name);
        if (p.IsHost)
            p.SaveHostAvailability(blocks, room, DateTime.UtcNow);
        else
            p.SubmitFirstTime($"hash-{name}", blocks, room, DateTime.UtcNow);
    }

    private static (DateOnly, int)[] Range(DateOnly day, int startHour, int startMin, int endHour, int endMin) =>
        Span(day, M(startHour, startMin), M(endHour, endMin)).Select(m => (day, m)).ToArray();

    [Fact]
    public void WorkedExample_ReturnsFullMatchWindowAndStepDownOptions()
    {
        var room = BuildRoom(17, 21, [Mon, Tue], "Karim", "Mona", "Ahmed");
        Submit(room, "Sara", [.. Range(Mon, 17, 0, 20, 0), .. Range(Tue, 18, 0, 21, 0)]);
        Submit(room, "Karim", [.. Range(Mon, 17, 0, 19, 0), .. Range(Tue, 18, 0, 21, 0)]);
        Submit(room, "Mona", [.. Range(Mon, 18, 0, 21, 0), .. Range(Tue, 18, 0, 20, 0)]);
        Submit(room, "Ahmed", Range(Mon, 17, 0, 19, 0));

        var result = AvailabilityMatcher.Match(room);

        Assert.Equal(MatchTier.FullMatch, result.Tier);
        Assert.True(result.ReachedHalfGroup);
        var best = Assert.Single(result.Windows);
        Assert.Equal(Mon, best.Date);
        Assert.Equal(M(18, 0), best.StartMinute);
        Assert.Equal(M(19, 0), best.EndMinute);
        Assert.Equal(60, best.DurationMinutes);
        Assert.Equal(4, best.FreeCount);
        Assert.Empty(best.UnavailableNames);

        Assert.Contains(result.AdditionalPartialWindows, w =>
            w.FreeCount == 3 && w.Date == Tue && w.StartMinute == M(18, 0) && w.EndMinute == M(20, 0));
        Assert.Contains(result.AdditionalPartialWindows, w => w.FreeCount == 2);
        Assert.All(result.AdditionalPartialWindows, w => Assert.True(w.FreeCount >= 2 && w.FreeCount < 4));
    }

    [Fact]
    public void HalfHourSlots_MatchesExactNinetyMinuteOverlap()
    {
        var room = BuildRoom(17, 20, [Mon], "Karim");
        Submit(room, "Sara", Range(Mon, 17, 0, 18, 30));  // 5:00 - 6:30
        Submit(room, "Karim", Range(Mon, 17, 30, 19, 0)); // 5:30 - 7:00

        var result = AvailabilityMatcher.Match(room);

        Assert.Equal(MatchTier.FullMatch, result.Tier);
        var best = Assert.Single(result.Windows);
        Assert.Equal(M(17, 30), best.StartMinute);
        Assert.Equal(M(18, 30), best.EndMinute);
        Assert.Equal(60, best.DurationMinutes);
    }

    [Fact]
    public void PartialFallback_MergesConsecutiveSameSetAndRanksLongestFirst()
    {
        var room = BuildRoom(17, 21, [Mon, Tue], "Karim", "Mona", "Ahmed");
        Submit(room, "Sara", [.. Range(Mon, 17, 0, 20, 0), .. Range(Tue, 18, 0, 21, 0)]);
        Submit(room, "Karim", [.. Range(Mon, 17, 0, 19, 0), .. Range(Tue, 18, 0, 21, 0)]);
        Submit(room, "Mona", [.. Range(Mon, 18, 0, 21, 0), .. Range(Tue, 18, 0, 20, 0)]);
        Submit(room, "Ahmed", Range(Mon, 17, 0, 18, 0));

        var result = AvailabilityMatcher.Match(room);

        Assert.Equal(MatchTier.PartialMatch, result.Tier);
        Assert.True(result.ReachedHalfGroup);

        var first = result.Windows[0];
        Assert.Equal(Tue, first.Date);
        Assert.Equal(M(18, 0), first.StartMinute);
        Assert.Equal(M(20, 0), first.EndMinute);
        Assert.Equal(120, first.DurationMinutes);
        Assert.Equal(3, first.FreeCount);
        Assert.Equal(["Ahmed"], first.UnavailableNames);

        var second = result.Windows[1];
        Assert.Equal(Mon, second.Date);
        Assert.Equal(M(17, 0), second.StartMinute);
        Assert.Equal(M(18, 0), second.EndMinute);
        Assert.Equal(["Mona"], second.UnavailableNames);
    }

    [Fact]
    public void DisjointHalfHours_BelowHalfThreshold_SetsReachedHalfGroupFalse()
    {
        var room = BuildRoom(17, 20, [Mon], "Karim", "Mona", "Ahmed");
        Submit(room, "Sara", (Mon, M(17, 0)));
        Submit(room, "Karim", (Mon, M(17, 30)));
        Submit(room, "Mona", (Mon, M(18, 0)));
        Submit(room, "Ahmed", (Mon, M(18, 30)));

        var result = AvailabilityMatcher.Match(room);

        Assert.Equal(MatchTier.BelowHalfFallback, result.Tier);
        Assert.False(result.ReachedHalfGroup);
        Assert.Equal(2, result.HalfThreshold);
        Assert.Equal(4, result.Windows.Count);
        Assert.Equal(M(17, 0), result.Windows[0].StartMinute);
    }

    [Fact]
    public void WindowsAtEndOfDay_NeverMergeAcrossMidnightIntoNextDay()
    {
        var room = BuildRoom(22, 24, [Mon, Tue], "Karim");
        Submit(room, "Sara", [.. Range(Mon, 22, 0, 24, 0), .. Range(Tue, 22, 0, 22, 30)]);
        Submit(room, "Karim", [.. Range(Mon, 22, 0, 24, 0), .. Range(Tue, 22, 0, 22, 30)]);

        var result = AvailabilityMatcher.Match(room);

        Assert.Equal(MatchTier.FullMatch, result.Tier);
        Assert.Equal(2, result.Windows.Count);
        Assert.Equal(Mon, result.Windows[0].Date);
        Assert.Equal(M(24, 0), result.Windows[0].EndMinute);
        Assert.Equal(Tue, result.Windows[1].Date);
        Assert.Equal(M(22, 0), result.Windows[1].StartMinute);
    }

    [Fact]
    public void BusyParticipantWithZeroBlocks_AppearsAsUnavailableInPartialMatches()
    {
        var room = BuildRoom(17, 20, [Mon], "Karim", "Ahmed");
        Submit(room, "Sara", Range(Mon, 17, 0, 18, 30));
        Submit(room, "Karim", Range(Mon, 17, 0, 18, 30));
        Submit(room, "Ahmed");

        var result = AvailabilityMatcher.Match(room);

        Assert.Equal(MatchTier.PartialMatch, result.Tier);
        var window = Assert.Single(result.Windows);
        Assert.Equal(2, window.FreeCount);
        Assert.Equal(90, window.DurationMinutes);
        Assert.Equal(["Ahmed"], window.UnavailableNames);
    }

    [Fact]
    public void NoSubmissionsAndAllBusy_ReturnCleanEmptyTiers()
    {
        var emptyRoom = BuildRoom(17, 20, [Mon], "Karim");
        Assert.Equal(MatchTier.NoSubmissions, AvailabilityMatcher.Match(emptyRoom).Tier);

        Submit(emptyRoom, "Sara");
        Submit(emptyRoom, "Karim");
        Assert.Equal(MatchTier.NoAvailability, AvailabilityMatcher.Match(emptyRoom).Tier);
    }

    [Fact]
    public void EarlyReveal_ReportsDidNotSubmitNamesSeparatelyFromUnavailable()
    {
        var room = BuildRoom(17, 20, [Mon], "Karim", "Omar");
        Submit(room, "Sara", (Mon, M(18, 30)));
        Submit(room, "Karim", (Mon, M(18, 30)));

        var result = AvailabilityMatcher.Match(room);

        Assert.Equal(MatchTier.FullMatch, result.Tier);
        Assert.Equal(2, result.TotalSubmitted);
        Assert.Equal(3, result.ExpectedParticipants);
        Assert.Equal(["Omar"], result.DidNotSubmitNames);
    }
}
