using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectReviewScheduling.Application.Features.Lecturers.Commands;

namespace ProjectReviewScheduling.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LecturersController : ControllerBase
{
    private readonly IMediator _mediator;
    public LecturersController(IMediator mediator) => _mediator = mediator;

    [HttpPost("invite")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Invite(InviteLecturerCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("invitations/respond")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> RespondToInvitation(RespondToInvitationCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("availability")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> RegisterAvailability(RegisterLecturerAvailabilityCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("compatibility-score")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> SetCompatibilityScore(SetCompatibilityScoreCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
