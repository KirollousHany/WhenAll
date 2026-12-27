using WhenAll.Application.DTOs;
using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Interfaces.Services;
using WhenAll.Application.Mappers;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Exceptions;
using WhenAll.Domain.Services;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Application.Services;

// Single Responsibility Principle: orchestrates host room management with strict owner authorization.
public sealed class HostRoomService(
    IRoomRepository roomRepository,
    IUserRepository userRepository,
    ICryptoTokenGenerator tokenGenerator,
    IRoomCleanupService roomCleanupService) : IHostRoomService
{
    public const int MaxActiveRoomsPerHost = 50;

    public async Task<IReadOnlyList<RoomSummaryDto>> GetMyRoomsAsync(
        int ownerId,
        CancellationToken cancellationToken = default)
    {
        await roomCleanupService.PurgeExpiredRoomsAsync(cancellationToken);

        var rooms = await roomRepository.GetByOwnerAsync(ownerId, cancellationToken);
        return rooms.Select(r => r.ToSummaryDto()).ToList();
    }

    public async Task<RoomDetailDto> CreateRoomAsync(
        int ownerId,
        CreateRoomRequest request,
        CancellationToken cancellationToken = default)
    {
        await roomCleanupService.PurgeExpiredRoomsAsync(cancellationToken);

        var owner = await userRepository.GetByIdAsync(ownerId, cancellationToken)
            ?? throw new NotFoundException("Account not found.");

        var activeCount = await roomRepository.CountByOwnerAsync(ownerId, cancellationToken);
        if (activeCount >= MaxActiveRoomsPerHost)
            throw new DomainRuleException($"You can have at most {MaxActiveRoomsPerHost} active rooms at a time.");

        var window = new DailyTimeWindow(request.DailyStartHour, request.DailyEndHour);
        var publicToken = tokenGenerator.GenerateUrlSafeToken(32);

        var room = Room.Create(
            ownerId: owner.Id,
            publicToken: publicToken,
            title: request.Title,
            timeZoneId: request.TimeZoneId,
            window: window,
            days: request.Days,
            hostDisplayName: owner.DisplayName,
            friendNames: request.FriendNames ?? [],
            createdAtUtc: DateTime.UtcNow,
            joinMode: request.JoinMode,
            expectedParticipants: request.ExpectedParticipants);

        await roomRepository.AddAsync(room, cancellationToken);
        return room.ToDetailDto();
    }

    public async Task<RoomDetailDto> GetRoomByIdAsync(
        int ownerId,
        int roomId,
        CancellationToken cancellationToken = default)
    {
        var room = await GetOwnedActiveRoomAsync(ownerId, roomId, cancellationToken);
        return room.ToDetailDto();
    }

    public async Task<HostAvailabilityDto> GetHostAvailabilityAsync(
        int ownerId,
        int roomId,
        CancellationToken cancellationToken = default)
    {
        var room = await GetOwnedActiveRoomAsync(ownerId, roomId, cancellationToken);
        var hostSlot = room.Participants.FirstOrDefault(p => p.IsHost)
            ?? throw new NotFoundException("Host participant slot not found.");

        return ToHostAvailabilityDto(room, hostSlot);
    }

    public async Task<HostAvailabilityDto> SaveHostAvailabilityAsync(
        int ownerId,
        int roomId,
        SaveHostAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var room = await GetOwnedActiveRoomAsync(ownerId, roomId, cancellationToken);
        var hostSlot = room.Participants.FirstOrDefault(p => p.IsHost)
            ?? throw new NotFoundException("Host participant slot not found.");

        var blocks = request.Blocks.Select(b => (b.Date, b.StartMinute));
        hostSlot.SaveHostAvailability(blocks, room, DateTime.UtcNow);
        await roomRepository.SaveChangesAsync(cancellationToken);

        return ToHostAvailabilityDto(room, hostSlot);
    }

    private static HostAvailabilityDto ToHostAvailabilityDto(Room room, Participant hostSlot) =>
        new(
            Room: room.ToDetailDto(),
            HasSubmitted: hostSlot.HasSubmitted,
            Blocks: hostSlot.AvailabilityBlocks
                .OrderBy(b => b.Date)
                .ThenBy(b => b.StartMinute)
                .Select(b => new AvailabilityBlockDto(b.Date, b.StartMinute))
                .ToList());

    public async Task<RoomDetailDto> RevealRoomAsync(
        int ownerId,
        int roomId,
        bool confirmEarly,
        CancellationToken cancellationToken = default)
    {
        var room = await GetOwnedActiveRoomAsync(ownerId, roomId, cancellationToken);
        room.Reveal(confirmEarly);
        await roomRepository.SaveChangesAsync(cancellationToken);
        return room.ToDetailDto();
    }

    public async Task<RoomResultsDto> GetRoomResultsAsync(
        int ownerId,
        int roomId,
        CancellationToken cancellationToken = default)
    {
        var room = await GetOwnedActiveRoomAsync(ownerId, roomId, cancellationToken);

        // Enforce expected-size results gate strictly on the server (even if called directly via curl/Postman).
        if (!room.IsRevealed)
            throw new DomainRuleException("Results are locked until you reveal them.");

        var match = AvailabilityMatcher.Match(room);
        return match.ToResultsDto(room);
    }

    public async Task DeleteRoomAsync(
        int ownerId,
        int roomId,
        CancellationToken cancellationToken = default)
    {
        var room = await roomRepository.GetByIdWithDetailsAsync(roomId, cancellationToken)
            ?? throw new NotFoundException("Room not found.");

        room.VerifyOwner(ownerId);
        await roomRepository.DeleteAsync(room, cancellationToken);
    }

    private async Task<Room> GetOwnedActiveRoomAsync(
        int ownerId,
        int roomId,
        CancellationToken cancellationToken)
    {
        var room = await roomRepository.GetByIdWithDetailsAsync(roomId, cancellationToken)
            ?? throw new NotFoundException("Room not found.");

        // Always verify ownership before exposing or acting on expiry state.
        room.VerifyOwner(ownerId);

        if (roomCleanupService.IsRoomExpired(room))
        {
            await roomRepository.DeleteAsync(room, cancellationToken);
            throw new NotFoundException("This room has expired and was deleted.");
        }

        return room;
    }
}
