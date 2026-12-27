using WhenAll.Application.DTOs;

namespace WhenAll.Application.Interfaces.Services;

public interface IPublicRoomService
{
    Task<PublicRoomDto> GetPublicRoomAsync(string publicToken, CancellationToken cancellationToken = default);
    Task<ParticipantMeDto> GetMeAsync(string publicToken, string? editKey, CancellationToken cancellationToken = default);
    Task<SubmitAvailabilityResponse> SubmitFirstTimeAsync(
        string publicToken,
        int participantId,
        SubmitAvailabilityRequest request,
        CancellationToken cancellationToken = default);
    Task<SubmitAvailabilityResponse> JoinOpenRoomAsync(
        string publicToken,
        JoinOpenRoomRequest request,
        CancellationToken cancellationToken = default);
    Task<ParticipantMeDto> UpdateMyAvailabilityAsync(
        string publicToken,
        string? editKey,
        UpdateAvailabilityRequest request,
        CancellationToken cancellationToken = default);
}
