using System.Security.Cryptography;
using System.Text;
using WhenAll.Application.DTOs;
using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Services;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Exceptions;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Tests.Participants;

public sealed class ParticipantEditKeyTests
{
    private const string RoomToken = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789abcdefg";

    private static (Room Room, DateOnly Day, PublicRoomService Service, FakeRoomRepository Repo) CreateFixture()
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var room = Room.Create(
            ownerId: 1,
            publicToken: RoomToken,
            title: "Board Games",
            timeZoneId: "Africa/Cairo",
            window: new DailyTimeWindow(17, 23),
            days: [day, day.AddDays(1)],
            hostDisplayName: "Kirollous",
            friendNames: ["Sara", "Omar"],
            createdAtUtc: DateTime.UtcNow);

        // Assign distinct IDs for in-memory testing since EF Core isn't generating identity keys here.
        var idProp = typeof(Participant).GetProperty(nameof(Participant.Id))!;
        var nextId = 1;
        foreach (var p in room.Participants)
            idProp.SetValue(p, nextId++);

        var repo = new FakeRoomRepository(room);
        var service = new PublicRoomService(repo, new RoomCleanupService(repo), new FakeTokenGenerator(), new FakeSecretHasher());
        return (room, day, service, repo);
    }

    [Fact]
    public async Task SubmitFirstTime_RemovesNameFromUnsubmittedListAndStoresHashOnly()
    {
        var (room, day, service, _) = CreateFixture();
        var sara = room.Participants.First(p => p.DisplayName == "Sara");

        var response = await service.SubmitFirstTimeAsync(
            RoomToken,
            sara.Id,
            new SubmitAvailabilityRequest([new AvailabilityBlockDto(day, 1020), new AvailabilityBlockDto(day, 1050)]));

        Assert.False(string.IsNullOrWhiteSpace(response.EditKey));
        Assert.NotEqual(response.EditKey, sara.EditKeyHash);
        Assert.Equal(1, response.Room.SubmittedCount);
        Assert.DoesNotContain(response.Room.UnsubmittedParticipants, p => p.DisplayName == "Sara");
        Assert.Contains(response.Room.UnsubmittedParticipants, p => p.DisplayName == "Omar");
    }

    [Fact]
    public async Task SubmitFirstTime_WhenNameAlreadySubmitted_ThrowsConflict()
    {
        var (room, day, service, _) = CreateFixture();
        var sara = room.Participants.First(p => p.DisplayName == "Sara");

        await service.SubmitFirstTimeAsync(RoomToken, sara.Id, new SubmitAvailabilityRequest([new AvailabilityBlockDto(day, 1020)]));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SubmitFirstTimeAsync(RoomToken, sara.Id, new SubmitAvailabilityRequest([new AvailabilityBlockDto(day, 1140)])));
    }

    [Fact]
    public async Task UpdateMyAvailability_WithValidEditKey_ReplacesBlocks()
    {
        var (room, day, service, _) = CreateFixture();
        var sara = room.Participants.First(p => p.DisplayName == "Sara");

        var submitted = await service.SubmitFirstTimeAsync(
            RoomToken,
            sara.Id,
            new SubmitAvailabilityRequest([new AvailabilityBlockDto(day, 1020)]));

        var updated = await service.UpdateMyAvailabilityAsync(
            RoomToken,
            submitted.EditKey,
            new UpdateAvailabilityRequest([new AvailabilityBlockDto(day, 1140), new AvailabilityBlockDto(day, 1170)]));

        Assert.Equal(2, updated.Blocks.Count);
        Assert.Equal(1140, updated.Blocks[0].StartMinute);
        Assert.Equal(1170, updated.Blocks[1].StartMinute);
    }

    [Fact]
    public async Task UpdateMyAvailability_WithWrongOrMissingKey_ThrowsInvalidEditKey()
    {
        var (room, day, service, _) = CreateFixture();
        var sara = room.Participants.First(p => p.DisplayName == "Sara");

        await service.SubmitFirstTimeAsync(
            RoomToken,
            sara.Id,
            new SubmitAvailabilityRequest([new AvailabilityBlockDto(day, 1020)]));

        await Assert.ThrowsAsync<InvalidEditKeyException>(() =>
            service.UpdateMyAvailabilityAsync(RoomToken, "wrong-key", new UpdateAvailabilityRequest([])));

        await Assert.ThrowsAsync<InvalidEditKeyException>(() =>
            service.UpdateMyAvailabilityAsync(RoomToken, null, new UpdateAvailabilityRequest([])));
    }

    [Fact]
    public async Task UpdateMyAvailability_AfterRoomRevealed_ThrowsDomainRuleException()
    {
        var (room, day, service, _) = CreateFixture();
        var sara = room.Participants.First(p => p.DisplayName == "Sara");

        var submitted = await service.SubmitFirstTimeAsync(
            RoomToken,
            sara.Id,
            new SubmitAvailabilityRequest([new AvailabilityBlockDto(day, 1020)]));

        room.Reveal(confirmEarly: true);

        await Assert.ThrowsAsync<DomainRuleException>(() =>
            service.UpdateMyAvailabilityAsync(
                RoomToken,
                submitted.EditKey,
                new UpdateAvailabilityRequest([new AvailabilityBlockDto(day, 1050)])));
    }

    [Fact]
    public async Task SubmitFirstTime_WithZeroBlocks_IsAllowedSoBusyFriendsCanSubmit()
    {
        var (room, _, service, _) = CreateFixture();
        var omar = room.Participants.First(p => p.DisplayName == "Omar");

        var response = await service.SubmitFirstTimeAsync(RoomToken, omar.Id, new SubmitAvailabilityRequest([]));

        Assert.Empty(response.Me.Blocks);
        Assert.True(omar.HasSubmitted);
        Assert.DoesNotContain(response.Room.UnsubmittedParticipants, p => p.DisplayName == "Omar");
    }

    [Fact]
    public async Task GetPublicRoom_NeverIncludesHostInUnsubmittedList()
    {
        var (_, _, service, _) = CreateFixture();

        var publicRoom = await service.GetPublicRoomAsync(RoomToken);

        Assert.DoesNotContain(publicRoom.UnsubmittedParticipants, p => p.IsHost);
        Assert.DoesNotContain(publicRoom.UnsubmittedParticipants, p => p.DisplayName == "Kirollous");
        Assert.Equal(2, publicRoom.UnsubmittedParticipants.Count);
        Assert.Equal(3, publicRoom.ExpectedParticipants);
    }

    [Fact]
    public async Task SubmitFirstTime_TargetingHostSlot_ThrowsForbidden()
    {
        var (room, day, service, _) = CreateFixture();
        var host = room.Participants.First(p => p.IsHost);

        await Assert.ThrowsAsync<ForbiddenRoomAccessException>(() =>
            service.SubmitFirstTimeAsync(
                RoomToken,
                host.Id,
                new SubmitAvailabilityRequest([new AvailabilityBlockDto(day, 1020)])));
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

    private sealed class FakeTokenGenerator : ICryptoTokenGenerator
    {
        private int _counter;
        public string GenerateUrlSafeToken(int byteLength = 32) =>
            $"edit-key-{++_counter}-123456789012345678901234567890";
    }

    private sealed class FakeSecretHasher : ISecretHasher
    {
        public string Hash(string rawSecret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawSecret)));
        public bool Verify(string rawSecret, string storedHash) =>
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(Hash(rawSecret)),
                Encoding.UTF8.GetBytes(storedHash));
    }
}
