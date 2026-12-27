using WhenAll.Domain.Exceptions;

namespace WhenAll.Domain.ValueObjects;

// Value Object pattern: enforces valid [StartHour, EndHour) daily bounds and 30-minute block alignment.
public readonly record struct DailyTimeWindow
{
    public const int BlockStepMinutes = 30;

    public int StartHour { get; }
    public int EndHour { get; }

    public int StartMinute => StartHour * 60;
    public int EndMinute => EndHour * 60;

    public DailyTimeWindow(int startHour, int endHour)
    {
        if (startHour is < 0 or > 23)
            throw new DomainRuleException("Daily start hour must be between 0 and 23.");

        if (endHour is < 1 or > 24)
            throw new DomainRuleException("Daily end hour must be between 1 and 24.");

        if (endHour <= startHour)
            throw new DomainRuleException("Daily end time must be after start time.");

        StartHour = startHour;
        EndHour = endHour;
    }

    public bool ContainsBlock(int blockStartMinute) =>
        blockStartMinute >= StartMinute &&
        blockStartMinute < EndMinute &&
        blockStartMinute % BlockStepMinutes == 0;

    public int HourCount => EndHour - StartHour;
}
