namespace WhenAll.Domain.Enums;

/// <summary>
/// Derived lifecycle status of a room; never stored in SQL so it cannot go stale.
/// </summary>
public enum RoomStatus
{
    Collecting,
    Ready,
    Revealed
}
