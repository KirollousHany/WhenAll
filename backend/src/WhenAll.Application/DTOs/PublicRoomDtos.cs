using System.ComponentModel.DataAnnotations;
using WhenAll.Domain.Enums;

namespace WhenAll.Application.DTOs;

public sealed record AvailabilityBlockDto(
    [Required] DateOnly Date,
    [Range(0, 1410)] int StartMinute);

public sealed record PendingParticipantDto(
    int Id,
    string DisplayName,
    bool IsHost);

public sealed record PublicRoomDto(
    string Title,
    string TimeZoneId,
    int DailyStartHour,
    int DailyEndHour,
    RoomJoinMode JoinMode,
    IReadOnlyList<DateOnly> Days,
    int SubmittedCount,
    int ExpectedParticipants,
    bool IsRevealed,
    IReadOnlyList<PendingParticipantDto> UnsubmittedParticipants,
    bool IsFull);

public sealed record ParticipantMeDto(
    int ParticipantId,
    string DisplayName,
    bool IsHost,
    IReadOnlyList<AvailabilityBlockDto> Blocks,
    DateTime? UpdatedAtUtc);

public sealed record SubmitAvailabilityRequest(
    [Required, MaxLength(672)]
    List<AvailabilityBlockDto> Blocks);

public sealed record JoinOpenRoomRequest(
    [Required, MinLength(1), MaxLength(50)]
    string DisplayName,
    [Required, MaxLength(672)]
    List<AvailabilityBlockDto> Blocks);

public sealed record UpdateAvailabilityRequest(
    [Required, MaxLength(672)]
    List<AvailabilityBlockDto> Blocks);

public sealed record SubmitAvailabilityResponse(
    string EditKey,
    ParticipantMeDto Me,
    PublicRoomDto Room);
