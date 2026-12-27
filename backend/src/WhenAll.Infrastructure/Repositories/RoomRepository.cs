using Microsoft.EntityFrameworkCore;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Domain.Entities;
using WhenAll.Infrastructure.Persistence;

namespace WhenAll.Infrastructure.Repositories;

// Repository pattern: encapsulates EF Core room graphs and set-based lazy cleanup deletes.
public sealed class RoomRepository(WhenAllDbContext dbContext) : IRoomRepository
{
    public async Task<IReadOnlyList<Room>> GetByOwnerAsync(int ownerId, CancellationToken cancellationToken = default) =>
        await dbContext.Rooms
            .AsNoTracking()
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.Days)
            .Include(r => r.Participants)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public Task<Room?> GetByIdWithDetailsAsync(int roomId, CancellationToken cancellationToken = default) =>
        dbContext.Rooms
            .Include(r => r.Days)
            .Include(r => r.Participants)
                .ThenInclude(p => p.AvailabilityBlocks)
            .FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken);

    public Task<Room?> GetByPublicTokenWithDetailsAsync(string publicToken, CancellationToken cancellationToken = default) =>
        dbContext.Rooms
            .Include(r => r.Days)
            .Include(r => r.Participants)
                .ThenInclude(p => p.AvailabilityBlocks)
            .FirstOrDefaultAsync(r => r.PublicToken == publicToken, cancellationToken);

    public Task<int> CountByOwnerAsync(int ownerId, CancellationToken cancellationToken = default) =>
        dbContext.Rooms.CountAsync(r => r.OwnerId == ownerId, cancellationToken);

    public async Task AddAsync(Room room, CancellationToken cancellationToken = default)
    {
        dbContext.Rooms.Add(room);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(Room room, CancellationToken cancellationToken = default)
    {
        dbContext.Rooms.Remove(room);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<int> DeleteExpiredRoomsAsync(DateOnly cutoffDate, CancellationToken cancellationToken = default) =>
        dbContext.Rooms
            .Where(r => r.Days.Any() && r.Days.Max(d => d.Date) < cutoffDate)
            .ExecuteDeleteAsync(cancellationToken);
}
