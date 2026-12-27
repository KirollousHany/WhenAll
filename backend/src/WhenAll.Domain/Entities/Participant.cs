using WhenAll.Domain.Exceptions;

namespace WhenAll.Domain.Entities;

// Rich Domain Entity pattern: guards roster slot claiming, uniqueness, and availability edits in one place.
public sealed class Participant
{
    public const int MinNameLength = 1;
    public const int MaxNameLength = 50;
    public const int MaxEditKeyHashLength = 128;

    private readonly List<AvailabilityBlock> _availabilityBlocks = [];

    private Participant() { } // Required by EF Core

    public int Id { get; private set; }
    public int RoomId { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public bool IsHost { get; private set; }
    public bool HasSubmitted { get; private set; }
    public string? EditKeyHash { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    public Room? Room { get; private set; }
    public IReadOnlyCollection<AvailabilityBlock> AvailabilityBlocks => _availabilityBlocks.AsReadOnly();

    internal static Participant CreateRosterSlot(string? displayName, bool isHost)
    {
        var trimmed = (displayName ?? string.Empty).Trim();
        if (trimmed.Length < MinNameLength || trimmed.Length > MaxNameLength)
            throw new DomainRuleException($"Participant name must be between {MinNameLength} and {MaxNameLength} characters.");

        return new Participant
        {
            DisplayName = trimmed,
            NormalizedName = trimmed.ToUpperInvariant(),
            IsHost = isHost,
            HasSubmitted = false
        };
    }

    public void SubmitFirstTime(
        string editKeyHash,
        IEnumerable<(DateOnly Date, int StartMinute)> blocks,
        Room room,
        DateTime nowUtc)
    {
        if (room.IsRevealed)
            throw new DomainRuleException("This room's results have already been revealed and responses are locked.");

        if (HasSubmitted)
            throw new ConflictException($"'{DisplayName}' has already submitted their availability.");

        if (string.IsNullOrWhiteSpace(editKeyHash))
            throw new DomainRuleException("Edit key hash is required.");

        ReplaceBlocks(blocks, room);
        EditKeyHash = editKeyHash;
        HasSubmitted = true;
        SubmittedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public void UpdateAvailability(
        IEnumerable<(DateOnly Date, int StartMinute)> blocks,
        Room room,
        DateTime nowUtc)
    {
        if (room.IsRevealed)
            throw new DomainRuleException("This room's results have already been revealed and responses are locked.");

        if (!HasSubmitted)
            throw new DomainRuleException("Cannot update availability before submitting for the first time.");

        ReplaceBlocks(blocks, room);
        UpdatedAtUtc = nowUtc;
    }

    // Host submits and updates their own slot using JWT ownership (never via the public link or edit key).
    public void SaveHostAvailability(
        IEnumerable<(DateOnly Date, int StartMinute)> blocks,
        Room room,
        DateTime nowUtc)
    {
        if (!IsHost)
            throw new ForbiddenRoomAccessException("Only the host slot can be updated from the host dashboard.");

        if (room.IsRevealed)
            throw new DomainRuleException("This room's results have already been revealed and responses are locked.");

        ReplaceBlocks(blocks, room);
        if (!HasSubmitted)
        {
            HasSubmitted = true;
            SubmittedAtUtc = nowUtc;
        }
        UpdatedAtUtc = nowUtc;
    }

    private void ReplaceBlocks(IEnumerable<(DateOnly Date, int StartMinute)> blocks, Room room)
    {
        var window = room.TimeWindow;
        var distinct = blocks.Distinct().ToList();

        foreach (var (date, startMinute) in distinct)
        {
            if (!room.ContainsDay(date))
                throw new DomainRuleException($"Selected date {date:yyyy-MM-dd} is not part of this room.");

            if (!window.ContainsBlock(startMinute))
                throw new DomainRuleException($"Selected time ({startMinute / 60:00}:{startMinute % 60:00}) is invalid or outside the room's daily window.");
        }

        _availabilityBlocks.Clear();
        foreach (var (date, startMinute) in distinct.OrderBy(b => b.Date).ThenBy(b => b.StartMinute))
            _availabilityBlocks.Add(new AvailabilityBlock(date, startMinute));
    }
}
