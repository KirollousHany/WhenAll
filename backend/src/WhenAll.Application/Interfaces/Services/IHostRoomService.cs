using WhenAll.Application.DTOs;

namespace WhenAll.Application.Interfaces.Services;

public interface IHostRoomService
{
    Task<IReadOnlyList<RoomSummaryDto>> GetMyRoomsAsync(int ownerId, CancellationToken cancellationToken = default);
    Task<RoomDetailDto> CreateRoomAsync(int ownerId, CreateRoomRequest request, CancellationToken cancellationToken = default);
    Task<RoomDetailDto> GetRoomByIdAsync(int ownerId, int roomId, CancellationToken cancellationToken = default);
    Task<HostAvailabilityDto> GetHostAvailabilityAsync(int ownerId, int roomId, CancellationToken cancellationToken = default);
    Task<HostAvailabilityDto> SaveHostAvailabilityAsync(
        int ownerId,
        int roomId,
        SaveHostAvailabilityRequest request,
        CancellationToken cancellationToken = default);
    Task<RoomDetailDto> RevealRoomAsync(
        int ownerId,
        int roomId,
        bool confirmEarly,
        CancellationToken cancellationToken = default);
    Task<RoomResultsDto> GetRoomResultsAsync(
        int ownerId,
        int roomId,
        CancellationToken cancellationToken = default);
    Task DeleteRoomAsync(int ownerId, int roomId, CancellationToken cancellationToken = default);
}
