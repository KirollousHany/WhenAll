using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WhenAll.Api.Extensions;
using WhenAll.Application.DTOs;
using WhenAll.Application.Interfaces.Services;

namespace WhenAll.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/rooms")]
public sealed class HostRoomsController(IHostRoomService hostRoomService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoomSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoomSummaryDto>>> GetMyRooms(CancellationToken cancellationToken)
    {
        var rooms = await hostRoomService.GetMyRoomsAsync(User.GetUserId(), cancellationToken);
        return Ok(rooms);
    }

    [HttpPost]
    [EnableRateLimiting("room-create")]
    [ProducesResponseType<RoomDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RoomDetailDto>> CreateRoom(
        [FromBody] CreateRoomRequest request,
        CancellationToken cancellationToken)
    {
        var created = await hostRoomService.CreateRoomAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetRoomById), new { roomId = created.Id }, created);
    }

    [HttpGet("{roomId:int}")]
    [ProducesResponseType<RoomDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailDto>> GetRoomById(int roomId, CancellationToken cancellationToken)
    {
        var room = await hostRoomService.GetRoomByIdAsync(User.GetUserId(), roomId, cancellationToken);
        return Ok(room);
    }

    [HttpGet("{roomId:int}/my-availability")]
    [ProducesResponseType<HostAvailabilityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HostAvailabilityDto>> GetMyAvailability(int roomId, CancellationToken cancellationToken)
    {
        var dto = await hostRoomService.GetHostAvailabilityAsync(User.GetUserId(), roomId, cancellationToken);
        return Ok(dto);
    }

    [HttpPut("{roomId:int}/my-availability")]
    [ProducesResponseType<HostAvailabilityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HostAvailabilityDto>> SaveMyAvailability(
        int roomId,
        [FromBody] SaveHostAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var dto = await hostRoomService.SaveHostAvailabilityAsync(User.GetUserId(), roomId, request, cancellationToken);
        return Ok(dto);
    }

    [HttpPost("{roomId:int}/reveal")]
    [ProducesResponseType<RoomDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailDto>> RevealRoom(
        int roomId,
        [FromBody] RevealRoomRequest request,
        CancellationToken cancellationToken)
    {
        var dto = await hostRoomService.RevealRoomAsync(User.GetUserId(), roomId, request.ConfirmEarly, cancellationToken);
        return Ok(dto);
    }

    [HttpGet("{roomId:int}/results")]
    [ProducesResponseType<RoomResultsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomResultsDto>> GetResults(int roomId, CancellationToken cancellationToken)
    {
        var results = await hostRoomService.GetRoomResultsAsync(User.GetUserId(), roomId, cancellationToken);
        return Ok(results);
    }

    [HttpDelete("{roomId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRoom(int roomId, CancellationToken cancellationToken)
    {
        await hostRoomService.DeleteRoomAsync(User.GetUserId(), roomId, cancellationToken);
        return NoContent();
    }
}
