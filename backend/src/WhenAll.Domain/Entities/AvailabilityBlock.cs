namespace WhenAll.Domain.Entities;

public sealed class AvailabilityBlock
{
    public const int DurationMinutes = 30;

    private AvailabilityBlock() { } // Required by EF Core

    internal AvailabilityBlock(DateOnly date, int startMinute)
    {
        Date = date;
        StartMinute = startMinute;
    }

    public int Id { get; private set; }
    public int ParticipantId { get; private set; }
    public DateOnly Date { get; private set; }
    // Minutes from midnight in 30-minute increments (e.g., 1020 = 5:00 PM, 1050 = 5:30 PM).
    public int StartMinute { get; private set; }

    public Participant? Participant { get; private set; }
}
