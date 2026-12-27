using WhenAll.Application.DTOs;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Services;

namespace WhenAll.Application.Mappers;

// Explicit Static Mapper pattern: derives status/counts and ensures EditKeyHash never leaves the server.
public static class RoomMappings
{
    public static RoomSummaryDto ToSummaryDto(this Room room)
    {
        var orderedDays = room.Days.Select(d => d.Date).Order().ToList();
        return new RoomSummaryDto(
            Id: room.Id,
            PublicToken: room.PublicToken,
            Title: room.Title,
            TimeZoneId: room.TimeZoneId,
            DailyStartHour: room.DailyStartHour,
            DailyEndHour: room.DailyEndHour,
            JoinMode: room.JoinMode,
            Status: room.GetStatus(),
            SubmittedCount: room.SubmittedCount,
            ExpectedParticipants: room.ExpectedParticipants,
            FirstDay: orderedDays[0],
            LastDay: orderedDays[^1],
            DayCount: orderedDays.Count,
            CreatedAtUtc: room.CreatedAtUtc);
    }

    public static RoomDetailDto ToDetailDto(this Room room)
    {
        var orderedDays = room.Days.Select(d => d.Date).Order().ToList();
        var mapped = room.Participants
            .OrderByDescending(p => p.IsHost)
            .ThenBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(p => new RoomParticipantDto(p.Id, p.DisplayName, p.IsHost, p.HasSubmitted, p.SubmittedAtUtc))
            .ToList();

        return new RoomDetailDto(
            Id: room.Id,
            PublicToken: room.PublicToken,
            Title: room.Title,
            TimeZoneId: room.TimeZoneId,
            DailyStartHour: room.DailyStartHour,
            DailyEndHour: room.DailyEndHour,
            JoinMode: room.JoinMode,
            Status: room.GetStatus(),
            IsRevealed: room.IsRevealed,
            SubmittedCount: room.SubmittedCount,
            ExpectedParticipants: room.ExpectedParticipants,
            Days: orderedDays,
            SubmittedParticipants: mapped.Where(p => p.HasSubmitted).ToList(),
            PendingParticipants: mapped.Where(p => !p.HasSubmitted).ToList(),
            CreatedAtUtc: room.CreatedAtUtc);
    }

    // Privacy-preserving public projection: exposes only unsubmitted non-host names and never any availability slots.
    public static PublicRoomDto ToPublicDto(this Room room)
    {
        var orderedDays = room.Days.Select(d => d.Date).Order().ToList();
        var pending = room.Participants
            .Where(p => !p.HasSubmitted && !p.IsHost)
            .OrderBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(p => new PendingParticipantDto(p.Id, p.DisplayName, p.IsHost))
            .ToList();

        var hostPending = room.Participants.Any(p => p.IsHost && !p.HasSubmitted);
        var nonHostSubmitted = room.Participants.Count(p => !p.IsHost && p.HasSubmitted);
        var isFull = room.JoinMode == WhenAll.Domain.Enums.RoomJoinMode.OpenCount
            ? room.SubmittedCount >= room.ExpectedParticipants || (hostPending && nonHostSubmitted >= room.ExpectedParticipants - 1)
            : pending.Count == 0;

        return new PublicRoomDto(
            Title: room.Title,
            TimeZoneId: room.TimeZoneId,
            DailyStartHour: room.DailyStartHour,
            DailyEndHour: room.DailyEndHour,
            JoinMode: room.JoinMode,
            Days: orderedDays,
            SubmittedCount: room.SubmittedCount,
            ExpectedParticipants: room.ExpectedParticipants,
            IsRevealed: room.IsRevealed,
            UnsubmittedParticipants: pending,
            IsFull: isFull);
    }

    public static ParticipantMeDto ToParticipantMeDto(this Participant participant) =>
        new(
            ParticipantId: participant.Id,
            DisplayName: participant.DisplayName,
            IsHost: participant.IsHost,
            Blocks: participant.AvailabilityBlocks
                .OrderBy(b => b.Date)
                .ThenBy(b => b.StartMinute)
                .Select(b => new AvailabilityBlockDto(b.Date, b.StartMinute))
                .ToList(),
            UpdatedAtUtc: participant.UpdatedAtUtc);

    public static RoomResultsDto ToResultsDto(this AvailabilityMatchResult result, Room room) =>
        new(
            RoomId: room.Id,
            Title: room.Title,
            TimeZoneId: room.TimeZoneId,
            Tier: result.Tier,
            ReachedHalfGroup: result.ReachedHalfGroup,
            TotalSubmitted: result.TotalSubmitted,
            ExpectedParticipants: result.ExpectedParticipants,
            HalfThreshold: result.HalfThreshold,
            IsEarlyReveal: result.TotalSubmitted < result.ExpectedParticipants,
            DidNotSubmitNames: result.DidNotSubmitNames,
            Windows: result.Windows
                .Select(w => new MatchedWindowDto(
                    w.Date,
                    w.StartMinute,
                    w.EndMinute,
                    w.DurationMinutes,
                    w.FreeCount,
                    w.TotalSubmitted,
                    w.AvailableNames,
                    w.UnavailableNames))
                .ToList(),
            AdditionalPartialWindows: result.AdditionalPartialWindows
                .Select(w => new MatchedWindowDto(
                    w.Date,
                    w.StartMinute,
                    w.EndMinute,
                    w.DurationMinutes,
                    w.FreeCount,
                    w.TotalSubmitted,
                    w.AvailableNames,
                    w.UnavailableNames))
                .ToList());
}
