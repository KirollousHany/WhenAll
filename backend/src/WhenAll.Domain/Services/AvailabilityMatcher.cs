using WhenAll.Domain.Entities;
using WhenAll.Domain.Enums;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Domain.Services;

public sealed record MatchedWindow(
    DateOnly Date,
    int StartMinute,
    int EndMinute,
    int FreeCount,
    int TotalSubmitted,
    IReadOnlyList<string> AvailableNames,
    IReadOnlyList<string> UnavailableNames)
{
    public int DurationMinutes => EndMinute - StartMinute;
}

public sealed record AvailabilityMatchResult(
    MatchTier Tier,
    bool ReachedHalfGroup,
    int TotalSubmitted,
    int ExpectedParticipants,
    int HalfThreshold,
    IReadOnlyList<string> DidNotSubmitNames,
    IReadOnlyList<MatchedWindow> Windows,
    IReadOnlyList<MatchedWindow> AdditionalPartialWindows);

// Pure Domain Service (Single Responsibility): computes overlapping 30-minute hangout windows with zero DB/HTTP deps.
public static class AvailabilityMatcher
{
    public static AvailabilityMatchResult Match(Room room)
    {
        var submitted = room.Participants
            .Where(p => p.HasSubmitted)
            .OrderBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var didNotSubmitNames = room.Participants
            .Where(p => !p.HasSubmitted)
            .OrderBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(p => p.DisplayName)
            .ToList();

        var expected = room.ExpectedParticipants;
        var totalSubmitted = submitted.Count;
        var halfThreshold = totalSubmitted == 0 ? 0 : (totalSubmitted + 1) / 2; // ceil(M / 2)

        if (totalSubmitted == 0)
        {
            return new AvailabilityMatchResult(
                MatchTier.NoSubmissions,
                ReachedHalfGroup: false,
                TotalSubmitted: 0,
                ExpectedParticipants: expected,
                HalfThreshold: 0,
                DidNotSubmitNames: didNotSubmitNames,
                Windows: [],
                AdditionalPartialWindows: []);
        }

        // Index submitted participants by position so unsaved entities (Id == 0) still work deterministically.
        var participantBlockSets = submitted
            .Select(p => p.AvailabilityBlocks.Select(b => (b.Date, b.StartMinute)).ToHashSet())
            .ToList();

        var orderedDays = room.Days.Select(d => d.Date).Order().ToList();
        var mergedWindows = new List<MatchedWindow>();
        var window = room.TimeWindow;

        foreach (var day in orderedDays)
        {
            int? openStart = null;
            int openEnd = 0;
            int[] openIndices = [];

            for (var minute = window.StartMinute; minute < window.EndMinute; minute += DailyTimeWindow.BlockStepMinutes)
            {
                var freeIndices = new List<int>(totalSubmitted);
                for (var i = 0; i < totalSubmitted; i++)
                {
                    if (participantBlockSets[i].Contains((day, minute)))
                        freeIndices.Add(i);
                }

                if (freeIndices.Count == 0)
                {
                    FlushOpenWindow(mergedWindows, day, ref openStart, openEnd, openIndices, submitted);
                    continue;
                }

                if (openStart.HasValue && openIndices.AsSpan().SequenceEqual(freeIndices.ToArray()))
                {
                    openEnd = minute + DailyTimeWindow.BlockStepMinutes;
                }
                else
                {
                    FlushOpenWindow(mergedWindows, day, ref openStart, openEnd, openIndices, submitted);
                    openStart = minute;
                    openEnd = minute + DailyTimeWindow.BlockStepMinutes;
                    openIndices = freeIndices.ToArray();
                }
            }

            // Close window at day boundary so windows never merge across separate days.
            FlushOpenWindow(mergedWindows, day, ref openStart, openEnd, openIndices, submitted);
        }

        if (mergedWindows.Count == 0)
        {
            return new AvailabilityMatchResult(
                MatchTier.NoAvailability,
                ReachedHalfGroup: false,
                TotalSubmitted: totalSubmitted,
                ExpectedParticipants: expected,
                HalfThreshold: halfThreshold,
                DidNotSubmitNames: didNotSubmitNames,
                Windows: [],
                AdditionalPartialWindows: []);
        }

        var ranked = mergedWindows
            .OrderByDescending(w => w.FreeCount)
            .ThenByDescending(w => w.DurationMinutes)
            .ThenBy(w => w.Date)
            .ThenBy(w => w.StartMinute)
            .ToList();

        if (ranked.Any(w => w.FreeCount == totalSubmitted))
        {
            var fullMatches = ranked.Where(w => w.FreeCount == totalSubmitted).ToList();
            var lowerPartials = ranked
                .Where(w => w.FreeCount >= halfThreshold && w.FreeCount < totalSubmitted)
                .ToList();

            return new AvailabilityMatchResult(
                MatchTier.FullMatch,
                ReachedHalfGroup: true,
                TotalSubmitted: totalSubmitted,
                ExpectedParticipants: expected,
                HalfThreshold: halfThreshold,
                DidNotSubmitNames: didNotSubmitNames,
                Windows: fullMatches,
                AdditionalPartialWindows: lowerPartials);
        }

        if (ranked.Any(w => w.FreeCount >= halfThreshold))
        {
            var highestPartial = ranked.First(w => w.FreeCount >= halfThreshold).FreeCount;
            var topPartials = ranked.Where(w => w.FreeCount == highestPartial).ToList();
            var lowerPartials = ranked
                .Where(w => w.FreeCount >= halfThreshold && w.FreeCount < highestPartial)
                .ToList();

            return new AvailabilityMatchResult(
                MatchTier.PartialMatch,
                ReachedHalfGroup: true,
                TotalSubmitted: totalSubmitted,
                ExpectedParticipants: expected,
                HalfThreshold: halfThreshold,
                DidNotSubmitNames: didNotSubmitNames,
                Windows: topPartials,
                AdditionalPartialWindows: lowerPartials);
        }

        return new AvailabilityMatchResult(
            MatchTier.BelowHalfFallback,
            ReachedHalfGroup: false,
            TotalSubmitted: totalSubmitted,
            ExpectedParticipants: expected,
            HalfThreshold: halfThreshold,
            DidNotSubmitNames: didNotSubmitNames,
            Windows: ranked,
            AdditionalPartialWindows: []);
    }

    private static void FlushOpenWindow(
        List<MatchedWindow> target,
        DateOnly day,
        ref int? openStart,
        int openEnd,
        int[] openIndices,
        List<Participant> submitted)
    {
        if (!openStart.HasValue || openIndices.Length == 0)
            return;

        var freeSet = openIndices.ToHashSet();
        var available = new List<string>(openIndices.Length);
        var unavailable = new List<string>(submitted.Count - openIndices.Length);

        for (var i = 0; i < submitted.Count; i++)
        {
            if (freeSet.Contains(i))
                available.Add(submitted[i].DisplayName);
            else
                unavailable.Add(submitted[i].DisplayName);
        }

        target.Add(new MatchedWindow(
            Date: day,
            StartMinute: openStart.Value,
            EndMinute: openEnd,
            FreeCount: available.Count,
            TotalSubmitted: submitted.Count,
            AvailableNames: available,
            UnavailableNames: unavailable));

        openStart = null;
    }
}
