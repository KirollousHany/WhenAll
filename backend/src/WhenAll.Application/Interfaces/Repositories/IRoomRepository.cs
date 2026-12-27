using WhenAll.Domain.Entities;

namespace WhenAll.Application.Interfaces.Repositories;

// Repository pattern: isolates EF Core queries and cascade deletes behind a testable contract.
public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetByOwnerAsync(int ownerId, CancellationToken cancellationToken = default);
    Task<Room?> GetByIdWithDetailsAsync(int roomId, CancellationToken cancellationToken = default);
    Task<Room?> GetByPublicTokenWithDetailsAsync(string publicToken, CancellationToken cancellationToken = default);
    Task<int> CountByOwnerAsync(int ownerId, CancellationToken cancellationToken = default);
    Task AddAsync(Room room, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(Room room, CancellationToken cancellationToken = default);
    Task<int> DeleteExpiredRoomsAsync(DateOnly cutoffDate, CancellationToken cancellationToken = default);
}
