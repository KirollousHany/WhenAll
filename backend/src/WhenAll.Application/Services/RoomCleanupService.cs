using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Interfaces.Services;
using WhenAll.Domain.Entities;

namespace WhenAll.Application.Services;

// Single Responsibility Principle: handles lazy retention cleanup without requiring a background worker.
public sealed class RoomCleanupService(
    IRoomRepository roomRepository,
    int retentionDaysAfterLastDay = 7) : IRoomCleanupService
{
    public DateOnly GetExpiryCutoffDate()
    {
        // Use UTC-14 so no time zone on Earth loses a room before its retention window completes.
        var conservativeToday = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-14));
        return conservativeToday.AddDays(-retentionDaysAfterLastDay);
    }

    public bool IsRoomExpired(Room room)
    {
        if (room.Days.Count == 0)
            return false;

        var lastDay = room.Days.Max(d => d.Date);
        return lastDay < GetExpiryCutoffDate();
    }

    public Task<int> PurgeExpiredRoomsAsync(CancellationToken cancellationToken = default) =>
        roomRepository.DeleteExpiredRoomsAsync(GetExpiryCutoffDate(), cancellationToken);
}
