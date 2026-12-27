using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Services;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Enums;
using WhenAll.Domain.Exceptions;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Tests.Rooms;

public sealed class RoomOwnershipAuthorizationTests
{
    private const string ValidToken = "abcdefghijklmnopqrstuvwxyz1234567890ABCDEFG";

    private static Room CreateSampleRoom(int ownerId = 1, params string[] friends)
    {
        var list = friends.Length > 0 ? friends : ["Sara", "Omar"];
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        return Room.Create(
            ownerId: ownerId,
            publicToken: ValidToken,
            title: "Friday Hangout",
            timeZoneId: "Africa/Cairo",
            window: new DailyTimeWindow(17, 23),
            days: [tomorrow, tomorrow.AddDays(1)],
            hostDisplayName: "Kirollous",
            friendNames: list,
            createdAtUtc: DateTime.UtcNow);
    }

    [Fact]
    public async Task GetRoomById_WhenCallerIsOwner_ReturnsRoomDetail()
    {
        var room = CreateSampleRoom(ownerId: 10);
        var repo = new FakeRoomRepository(room);
        var service = new HostRoomService(repo, new FakeUserRepository(), new FakeTokenGenerator(), new RoomCleanupService(repo));

        var result = await service.GetRoomByIdAsync(ownerId: 10, roomId: room.Id);

        Assert.Equal("Friday Hangout", result.Title);
        Assert.Equal(3, result.ExpectedParticipants);
        Assert.Equal(RoomStatus.Collecting, result.Status);
    }

    [Fact]
    public async Task GetRoomById_WhenCallerIsNotOwner_ThrowsForbidden()
    {
        var room = CreateSampleRoom(ownerId: 10);
        var repo = new FakeRoomRepository(room);
        var service = new HostRoomService(repo, new FakeUserRepository(), new FakeTokenGenerator(), new RoomCleanupService(repo));

        await Assert.ThrowsAsync<ForbiddenRoomAccessException>(() =>
            service.GetRoomByIdAsync(ownerId: 99, roomId: room.Id));
    }

    [Fact]
    public async Task DeleteRoom_WhenCallerIsNotOwner_ThrowsForbiddenAndDoesNotDelete()
    {
        var room = CreateSampleRoom(ownerId: 10);
        var repo = new FakeRoomRepository(room);
        var service = new HostRoomService(repo, new FakeUserRepository(), new FakeTokenGenerator(), new RoomCleanupService(repo));

        await Assert.ThrowsAsync<ForbiddenRoomAccessException>(() =>
            service.DeleteRoomAsync(ownerId: 99, roomId: room.Id));

        Assert.False(repo.WasDeleted);
    }

    [Fact]
    public async Task DeleteRoom_WhenCallerIsOwner_DeletesRoom()
    {
        var room = CreateSampleRoom(ownerId: 10);
        var repo = new FakeRoomRepository(room);
        var service = new HostRoomService(repo, new FakeUserRepository(), new FakeTokenGenerator(), new RoomCleanupService(repo));

        await service.DeleteRoomAsync(ownerId: 10, roomId: room.Id);

        Assert.True(repo.WasDeleted);
    }

    [Fact]
    public void CreateRoom_WithDuplicateParticipantName_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() =>
            CreateSampleRoom(ownerId: 1, friends: ["sara", "Sara"]));
    }

    [Fact]
    public void CreateRoom_WithFriendMatchingHostName_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() =>
            CreateSampleRoom(ownerId: 1, friends: ["kirollous", "Omar"]));
    }

    [Fact]
    public void RoomStatus_TransitionsFromCollectingToReadyToRevealed()
    {
        var room = CreateSampleRoom(ownerId: 1, friends: ["Sara"]);
        Assert.Equal(RoomStatus.Collecting, room.GetStatus());

        var day = room.Days.First().Date;
        foreach (var participant in room.Participants)
        {
            participant.SubmitFirstTime("hash-" + participant.DisplayName, [(day, 17 * 60)], room, DateTime.UtcNow);
        }

        Assert.Equal(RoomStatus.Ready, room.GetStatus());

        room.Reveal(confirmEarly: false);
        Assert.Equal(RoomStatus.Revealed, room.GetStatus());
    }

    [Fact]
    public void DailyTimeWindow_WhenEndNotAfterStart_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() => new DailyTimeWindow(18, 18));
        Assert.Throws<DomainRuleException>(() => new DailyTimeWindow(20, 17));
    }

    private sealed class FakeRoomRepository(Room room) : IRoomRepository
    {
        public bool WasDeleted { get; private set; }
        public Task<IReadOnlyList<Room>> GetByOwnerAsync(int ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Room>>(room.OwnerId == ownerId ? [room] : []);
        public Task<Room?> GetByIdWithDetailsAsync(int roomId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Room?>(room.Id == roomId ? room : null);
        public Task<Room?> GetByPublicTokenWithDetailsAsync(string publicToken, CancellationToken cancellationToken = default) =>
            Task.FromResult<Room?>(room.PublicToken == publicToken ? room : null);
        public Task<int> CountByOwnerAsync(int ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(room.OwnerId == ownerId ? 1 : 0);
        public Task AddAsync(Room newRoom, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Room target, CancellationToken cancellationToken = default)
        {
            WasDeleted = true;
            return Task.CompletedTask;
        }
        public Task<int> DeleteExpiredRoomsAsync(DateOnly cutoffDate, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);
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
        public string GenerateUrlSafeToken(int byteLength = 32) => ValidToken;
    }
}
