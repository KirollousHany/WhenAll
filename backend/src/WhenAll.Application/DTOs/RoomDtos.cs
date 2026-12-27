using System.ComponentModel.DataAnnotations;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Enums;

namespace WhenAll.Application.DTOs;

public sealed record CreateRoomRequest(
    [Required, MinLength(Room.MinTitleLength), MaxLength(Room.MaxTitleLength)]
    string Title,
    [Required, MaxLength(Room.MaxTimeZoneIdLength)]
    string TimeZoneId,
    [Range(0, 23)]
    int DailyStartHour,
    [Range(1, 24)]
    int DailyEndHour,
    [Required, MinLength(Room.MinDays), MaxLength(Room.MaxDays)]
    List<DateOnly> Days,
    RoomJoinMode JoinMode = RoomJoinMode.Roster,
    List<string>? FriendNames = null,
    [Range(Room.MinParticipants, Room.MaxParticipants)]
    int? ExpectedParticipants = null);

public sealed record RoomSummaryDto(
    int Id,
    string PublicToken,
    string Title,
    string TimeZoneId,
    int DailyStartHour,
    int DailyEndHour,
    RoomJoinMode JoinMode,
    RoomStatus Status,
    int SubmittedCount,
    int ExpectedParticipants,
    DateOnly FirstDay,
    DateOnly LastDay,
    int DayCount,
    DateTime CreatedAtUtc);

public sealed record RoomParticipantDto(
    int Id,
    string DisplayName,
    bool IsHost,
    bool HasSubmitted,
    DateTime? SubmittedAtUtc);

public sealed record RoomDetailDto(
    int Id,
    string PublicToken,
    string Title,
    string TimeZoneId,
    int DailyStartHour,
    int DailyEndHour,
    RoomJoinMode JoinMode,
    RoomStatus Status,
    bool IsRevealed,
    int SubmittedCount,
    int ExpectedParticipants,
    IReadOnlyList<DateOnly> Days,
    IReadOnlyList<RoomParticipantDto> SubmittedParticipants,
    IReadOnlyList<RoomParticipantDto> PendingParticipants,
    DateTime CreatedAtUtc);

public sealed record HostAvailabilityDto(
    RoomDetailDto Room,
    bool HasSubmitted,
    IReadOnlyList<AvailabilityBlockDto> Blocks);

public sealed record SaveHostAvailabilityRequest(
    [Required, MaxLength(672)]
    List<AvailabilityBlockDto> Blocks);

public sealed record RevealRoomRequest(bool ConfirmEarly);

public sealed record MatchedWindowDto(
    DateOnly Date,
    int StartMinute,
    int EndMinute,
    int DurationMinutes,
    int FreeCount,
    int TotalSubmitted,
    IReadOnlyList<string> AvailableNames,
    IReadOnlyList<string> UnavailableNames);

public sealed record RoomResultsDto(
    int RoomId,
    string Title,
    string TimeZoneId,
    MatchTier Tier,
    bool ReachedHalfGroup,
    int TotalSubmitted,
    int ExpectedParticipants,
    int HalfThreshold,
    bool IsEarlyReveal,
    IReadOnlyList<string> DidNotSubmitNames,
    IReadOnlyList<MatchedWindowDto> Windows,
    IReadOnlyList<MatchedWindowDto> AdditionalPartialWindows);
