using WhenAll.Domain.Entities;

namespace WhenAll.Application.Interfaces.Services;

public interface IRoomCleanupService
{
    DateOnly GetExpiryCutoffDate();
    bool IsRoomExpired(Room room);
    Task<int> PurgeExpiredRoomsAsync(CancellationToken cancellationToken = default);
}
