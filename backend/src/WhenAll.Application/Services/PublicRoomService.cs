using WhenAll.Application.DTOs;
using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Interfaces.Services;
using WhenAll.Application.Mappers;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Exceptions;

namespace WhenAll.Application.Services;

// Single Responsibility Principle: handles anonymous participant claiming, privacy-safe progress, and edit-key updates.
public sealed class PublicRoomService(
    IRoomRepository roomRepository,
    IRoomCleanupService roomCleanupService,
    ICryptoTokenGenerator tokenGenerator,
    ISecretHasher secretHasher) : IPublicRoomService
{
    public async Task<PublicRoomDto> GetPublicRoomAsync(
        string publicToken,
        CancellationToken cancellationToken = default)
    {
        var room = await GetActiveRoomByTokenAsync(publicToken, cancellationToken);
        return room.ToPublicDto();
    }

    public async Task<ParticipantMeDto> GetMeAsync(
        string publicToken,
        string? editKey,
        CancellationToken cancellationToken = default)
    {
        var room = await GetActiveRoomByTokenAsync(publicToken, cancellationToken);
        var participant = FindParticipantByEditKey(room, editKey);
        return participant.ToParticipantMeDto();
    }

    public async Task<SubmitAvailabilityResponse> SubmitFirstTimeAsync(
        string publicToken,
        int participantId,
        SubmitAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var room = await GetActiveRoomByTokenAsync(publicToken, cancellationToken);
        var participant = room.Participants.FirstOrDefault(p => p.Id == participantId)
            ?? throw new NotFoundException("Participant not found in this room.");

        if (participant.IsHost)
            throw new ForbiddenRoomAccessException("Host availability must be entered from the host dashboard.");

        var rawEditKey = tokenGenerator.GenerateUrlSafeToken(32);
        var editKeyHash = secretHasher.Hash(rawEditKey);

        var blocks = request.Blocks.Select(b => (b.Date, b.StartMinute));
        participant.SubmitFirstTime(editKeyHash, blocks, room, DateTime.UtcNow);

        await roomRepository.SaveChangesAsync(cancellationToken);

        return new SubmitAvailabilityResponse(
            EditKey: rawEditKey,
            Me: participant.ToParticipantMeDto(),
            Room: room.ToPublicDto());
    }

    public async Task<SubmitAvailabilityResponse> JoinOpenRoomAsync(
        string publicToken,
        JoinOpenRoomRequest request,
        CancellationToken cancellationToken = default)
    {
        var room = await GetActiveRoomByTokenAsync(publicToken, cancellationToken);
        var rawEditKey = tokenGenerator.GenerateUrlSafeToken(32);
        var editKeyHash = secretHasher.Hash(rawEditKey);

        var blocks = request.Blocks.Select(b => (b.Date, b.StartMinute));
        var participant = room.JoinOpenRoom(request.DisplayName, editKeyHash, blocks, DateTime.UtcNow);

        await roomRepository.SaveChangesAsync(cancellationToken);

        return new SubmitAvailabilityResponse(
            EditKey: rawEditKey,
            Me: participant.ToParticipantMeDto(),
            Room: room.ToPublicDto());
    }

    public async Task<ParticipantMeDto> UpdateMyAvailabilityAsync(
        string publicToken,
        string? editKey,
        UpdateAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var room = await GetActiveRoomByTokenAsync(publicToken, cancellationToken);
        var participant = FindParticipantByEditKey(room, editKey);

        var blocks = request.Blocks.Select(b => (b.Date, b.StartMinute));
        participant.UpdateAvailability(blocks, room, DateTime.UtcNow);

        await roomRepository.SaveChangesAsync(cancellationToken);
        return participant.ToParticipantMeDto();
    }

    private async Task<Room> GetActiveRoomByTokenAsync(string publicToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(publicToken) || publicToken.Length < 32 || publicToken.Length > 64)
            throw new NotFoundException("Room not found.");

        var room = await roomRepository.GetByPublicTokenWithDetailsAsync(publicToken.Trim(), cancellationToken)
            ?? throw new NotFoundException("Room not found.");

        if (roomCleanupService.IsRoomExpired(room))
        {
            await roomRepository.DeleteAsync(room, cancellationToken);
            throw new NotFoundException("This room has expired and was deleted.");
        }

        return room;
    }

    private Participant FindParticipantByEditKey(Room room, string? editKey)
    {
        if (string.IsNullOrWhiteSpace(editKey))
            throw new InvalidEditKeyException("Missing participant edit key.");

        Participant? matched = null;
        foreach (var participant in room.Participants)
        {
            if (participant.HasSubmitted &&
                !string.IsNullOrEmpty(participant.EditKeyHash) &&
                secretHasher.Verify(editKey.Trim(), participant.EditKeyHash))
            {
                matched = participant;
            }
        }

        return matched ?? throw new InvalidEditKeyException("Invalid participant edit key.");
    }
}
