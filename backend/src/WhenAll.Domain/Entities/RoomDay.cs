namespace WhenAll.Domain.Entities;

public sealed class RoomDay
{
    private RoomDay() { } // Required by EF Core

    internal RoomDay(DateOnly date)
    {
        Date = date;
    }

    public int Id { get; private set; }
    public int RoomId { get; private set; }
    public DateOnly Date { get; private set; }

    public Room? Room { get; private set; }
}
