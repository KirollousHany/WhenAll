using WhenAll.Domain.Enums;
using WhenAll.Domain.Exceptions;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Domain.Entities;

// Rich Domain Entity + Static Factory pattern: encapsulates room invariants, derived status, and ownership checks.
public sealed class Room
{
    public const int MaxTitleLength = 100;
    public const int MinTitleLength = 2;
    public const int MaxTimeZoneIdLength = 64;
    public const int MinDays = 1;
    public const int MaxDays = 14;
    public const int MinParticipants = 2;
    public const int MaxParticipants = 30;

    private readonly List<RoomDay> _days = [];
    private readonly List<Participant> _participants = [];

    private Room() { } // Required by EF Core

    public int Id { get; private set; }
    public int OwnerId { get; private set; }
    public string PublicToken { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string TimeZoneId { get; private set; } = string.Empty;
    public int DailyStartHour { get; private set; }
    public int DailyEndHour { get; private set; }
    public RoomJoinMode JoinMode { get; private set; } = RoomJoinMode.Roster;
    public int MaxParticipantsCount { get; private set; }
    public bool IsRevealed { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public User? Owner { get; private set; }
    public IReadOnlyCollection<RoomDay> Days => _days.AsReadOnly();
    public IReadOnlyCollection<Participant> Participants => _participants.AsReadOnly();

    public DailyTimeWindow TimeWindow => new(DailyStartHour, DailyEndHour);

    public int ExpectedParticipants =>
        JoinMode == RoomJoinMode.OpenCount && MaxParticipantsCount > 0
            ? MaxParticipantsCount
            : _participants.Count;

    public int SubmittedCount => _participants.Count(p => p.HasSubmitted);

    public static Room Create(
        int ownerId,
        string publicToken,
        string title,
        string timeZoneId,
        DailyTimeWindow window,
        IEnumerable<DateOnly> days,
        string hostDisplayName,
        IEnumerable<string> friendNames,
        DateTime createdAtUtc,
        RoomJoinMode joinMode = RoomJoinMode.Roster,
        int? expectedParticipants = null)
    {
        if (ownerId <= 0)
            throw new DomainRuleException("Valid room owner is required.");

        if (string.IsNullOrWhiteSpace(publicToken) || publicToken.Length < 32 || publicToken.Length > 64)
            throw new DomainRuleException("Invalid room share token.");

        var normalizedTitle = (title ?? string.Empty).Trim();
        if (normalizedTitle.Length < MinTitleLength || normalizedTitle.Length > MaxTitleLength)
            throw new DomainRuleException($"Room title must be between {MinTitleLength} and {MaxTitleLength} characters.");

        var normalizedTz = (timeZoneId ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(normalizedTz) || normalizedTz.Length > MaxTimeZoneIdLength ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(normalizedTz, out _))
        {
            throw new DomainRuleException("Please provide a valid time zone identifier.");
        }

        var distinctDays = days.Distinct().Order().ToList();
        if (distinctDays.Count is < MinDays or > MaxDays)
            throw new DomainRuleException($"Please choose between {MinDays} and {MaxDays} days.");

        var room = new Room
        {
            OwnerId = ownerId,
            PublicToken = publicToken,
            Title = normalizedTitle,
            TimeZoneId = normalizedTz,
            DailyStartHour = window.StartHour,
            DailyEndHour = window.EndHour,
            JoinMode = joinMode,
            IsRevealed = false,
            CreatedAtUtc = createdAtUtc
        };

        foreach (var day in distinctDays)
            room._days.Add(new RoomDay(day));

        var seenNormalized = new HashSet<string>(StringComparer.Ordinal);
        var hostSlot = Participant.CreateRosterSlot(hostDisplayName, isHost: true);
        seenNormalized.Add(hostSlot.NormalizedName);
        room._participants.Add(hostSlot);

        if (joinMode == RoomJoinMode.Roster)
        {
            foreach (var rawName in friendNames)
            {
                var friendSlot = Participant.CreateRosterSlot(rawName, isHost: false);
                if (!seenNormalized.Add(friendSlot.NormalizedName))
                    throw new DomainRuleException($"Duplicate participant name '{friendSlot.DisplayName}'. Add a last initial to tell them apart.");

                room._participants.Add(friendSlot);
            }

            if (room._participants.Count is < MinParticipants or > MaxParticipants)
                throw new DomainRuleException($"A room must have between {MinParticipants} and {MaxParticipants} participants (including the host).");

            room.MaxParticipantsCount = room._participants.Count;
        }
        else
        {
            var targetCount = expectedParticipants ?? 0;
            if (targetCount is < MinParticipants or > MaxParticipants)
                throw new DomainRuleException($"Expected group size must be between {MinParticipants} and {MaxParticipants} people (including the host).");

            room.MaxParticipantsCount = targetCount;
        }

        return room;
    }

    public Participant JoinOpenRoom(
        string displayName,
        string editKeyHash,
        IEnumerable<(DateOnly Date, int StartMinute)> blocks,
        DateTime nowUtc)
    {
        if (JoinMode != RoomJoinMode.OpenCount)
            throw new DomainRuleException("This room uses a fixed participant list. Please select your name.");

        if (IsRevealed)
            throw new DomainRuleException("This room's results have already been revealed and responses are locked.");

        if (SubmittedCount >= ExpectedParticipants)
            throw new ConflictException("This room is already full.");

        // Reserve one open slot for the host if the host has not submitted yet so friends can't lock the host out.
        var hostPending = _participants.Any(p => p.IsHost && !p.HasSubmitted);
        var nonHostSubmitted = _participants.Count(p => !p.IsHost && p.HasSubmitted);
        if (hostPending && nonHostSubmitted >= ExpectedParticipants - 1)
            throw new ConflictException("All friend spots are filled. Waiting for the host to submit.");

        var candidate = Participant.CreateRosterSlot(displayName, isHost: false);
        if (_participants.Any(p => p.NormalizedName == candidate.NormalizedName))
            throw new ConflictException($"Someone named '{candidate.DisplayName}' already joined this room. Add a last initial.");

        candidate.SubmitFirstTime(editKeyHash, blocks, this, nowUtc);
        _participants.Add(candidate);
        return candidate;
    }

    public RoomStatus GetStatus() =>
        IsRevealed ? RoomStatus.Revealed
        : ExpectedParticipants > 0 && SubmittedCount >= ExpectedParticipants ? RoomStatus.Ready
        : RoomStatus.Collecting;

    public void VerifyOwner(int userId)
    {
        if (OwnerId != userId)
            throw new ForbiddenRoomAccessException("You do not have permission to access this room.");
    }

    public void Reveal(bool confirmEarly)
    {
        if (IsRevealed)
            return;

        if (GetStatus() == RoomStatus.Collecting && !confirmEarly)
            throw new DomainRuleException("Not all participants have submitted yet. Confirm early reveal to view results now.");

        IsRevealed = true;
    }

    public bool CanViewResults => GetStatus() is RoomStatus.Ready or RoomStatus.Revealed;

    public bool ContainsDay(DateOnly date) => _days.Any(d => d.Date == date);
}
