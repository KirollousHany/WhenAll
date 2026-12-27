using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Services;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Enums;
using WhenAll.Domain.Exceptions;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Tests.Rooms;

public sealed class RoomResultsGateTests
{
    private const string Token = "1234567890123456789012345678901234567890123";

    private static (Room Room, DateOnly Day, HostRoomService Service) CreateFixture(int ownerId = 10)
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var room = Room.Create(
            ownerId: ownerId,
            publicToken: Token,
            title: "Dinner",
            timeZoneId: "Africa/Cairo",
            window: new DailyTimeWindow(18, 22),
            days: [day],
            hostDisplayName: "Sara",
            friendNames: ["Karim", "Mona"],
            createdAtUtc: DateTime.UtcNow);

        var repo = new FakeRoomRepository(room);
        var service = new HostRoomService(repo, new FakeUserRepository(), new FakeTokenGenerator(), new RoomCleanupService(repo));
        return (room, day, service);
    }

    [Fact]
    public async Task GetRoomResults_WhileNotRevealed_ThrowsDomainRuleException()
    {
        var (room, day, service) = CreateFixture();
        room.Participants.First(p => p.IsHost).SaveHostAvailability([(day, 18 * 60)], room, DateTime.UtcNow);

        await Assert.ThrowsAsync<DomainRuleException>(() =>
            service.GetRoomResultsAsync(ownerId: 10, roomId: room.Id));
    }

    [Fact]
    public async Task RevealRoom_WhileCollectingWithoutConfirmEarly_ThrowsDomainRuleException()
    {
        var (room, _, service) = CreateFixture();

        await Assert.ThrowsAsync<DomainRuleException>(() =>
            service.RevealRoomAsync(ownerId: 10, roomId: room.Id, confirmEarly: false));

        Assert.False(room.IsRevealed);
    }

    [Fact]
    public async Task RevealRoom_WithConfirmEarly_UnlocksResultsAndLocksRoom()
    {
        var (room, day, service) = CreateFixture();
        room.Participants.First(p => p.IsHost).SaveHostAvailability([(day, 19 * 60)], room, DateTime.UtcNow);

        var revealed = await service.RevealRoomAsync(ownerId: 10, roomId: room.Id, confirmEarly: true);
        Assert.Equal(RoomStatus.Revealed, revealed.Status);
        Assert.True(revealed.IsRevealed);

        var results = await service.GetRoomResultsAsync(ownerId: 10, roomId: room.Id);
        Assert.True(results.IsEarlyReveal);
        Assert.Equal(MatchTier.FullMatch, results.Tier);
        Assert.Equal(["Karim", "Mona"], results.DidNotSubmitNames);
    }

    [Fact]
    public async Task RevealAndResults_WhenCallerIsNotOwner_ThrowsForbidden()
    {
        var (room, _, service) = CreateFixture(ownerId: 10);

        await Assert.ThrowsAsync<ForbiddenRoomAccessException>(() =>
            service.RevealRoomAsync(ownerId: 99, roomId: room.Id, confirmEarly: true));

        await Assert.ThrowsAsync<ForbiddenRoomAccessException>(() =>
            service.GetRoomResultsAsync(ownerId: 99, roomId: room.Id));
    }

    private sealed class FakeRoomRepository(Room room) : IRoomRepository
    {
        public Task<IReadOnlyList<Room>> GetByOwnerAsync(int ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Room>>([room]);
        public Task<Room?> GetByIdWithDetailsAsync(int roomId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Room?>(room.Id == roomId ? room : null);
        public Task<Room?> GetByPublicTokenWithDetailsAsync(string publicToken, CancellationToken cancellationToken = default) =>
            Task.FromResult<Room?>(room.PublicToken == publicToken ? room : null);
        public Task<int> CountByOwnerAsync(int ownerId, CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task AddAsync(Room newRoom, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Room target, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<int> DeleteExpiredRoomsAsync(DateOnly cutoffDate, CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<User?>(null);
        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) => Task.FromResult<User?>(null);
        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(User user, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(User user, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeTokenGenerator : ICryptoTokenGenerator
    {
        public string GenerateUrlSafeToken(int byteLength = 32) => Token;
    }
}
