using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WhenAll.Application.DTOs;
using WhenAll.Application.Interfaces.Services;

namespace WhenAll.Api.Controllers;

[ApiController]
[Route("api/public/rooms/{token}")]
public sealed class PublicRoomsController(IPublicRoomService publicRoomService) : ControllerBase
{
    public const string EditKeyHeaderName = "X-Participant-Edit-Key";

    [HttpGet]
    [EnableRateLimiting("public-read")]
    [ProducesResponseType<PublicRoomDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicRoomDto>> GetPublicRoom(
        string token,
        CancellationToken cancellationToken)
    {
        var room = await publicRoomService.GetPublicRoomAsync(token, cancellationToken);
        return Ok(room);
    }

    [HttpGet("me")]
    [EnableRateLimiting("public-read")]
    [ProducesResponseType<ParticipantMeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ParticipantMeDto>> GetMe(
        string token,
        [FromHeader(Name = EditKeyHeaderName)] string? editKey,
        CancellationToken cancellationToken)
    {
        var me = await publicRoomService.GetMeAsync(token, editKey, cancellationToken);
        return Ok(me);
    }

    [HttpPost("participants/{participantId:int}/submit")]
    [EnableRateLimiting("participant-write")]
    [ProducesResponseType<SubmitAvailabilityResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmitAvailabilityResponse>> SubmitAvailability(
        string token,
        int participantId,
        [FromBody] SubmitAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var response = await publicRoomService.SubmitFirstTimeAsync(token, participantId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("join")]
    [EnableRateLimiting("participant-write")]
    [ProducesResponseType<SubmitAvailabilityResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmitAvailabilityResponse>> JoinOpenRoom(
        string token,
        [FromBody] JoinOpenRoomRequest request,
        CancellationToken cancellationToken)
    {
        var response = await publicRoomService.JoinOpenRoomAsync(token, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPut("participants/me")]
    [EnableRateLimiting("participant-write")]
    [ProducesResponseType<ParticipantMeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ParticipantMeDto>> UpdateMyAvailability(
        string token,
        [FromHeader(Name = EditKeyHeaderName)] string? editKey,
        [FromBody] UpdateAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await publicRoomService.UpdateMyAvailabilityAsync(token, editKey, request, cancellationToken);
        return Ok(updated);
    }
}
