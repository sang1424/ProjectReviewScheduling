using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectReviewScheduling.Application.Features.Schedules.Commands;

namespace ProjectReviewScheduling.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SchedulesController : ControllerBase
{
    private readonly IMediator _mediator;
    public SchedulesController(IMediator mediator) => _mediator = mediator;

    [HttpPost("generate")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Generate(GenerateScheduleCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("publish")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Publish(PublishScheduleCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("assign-room")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> AssignRoom(AssignRoomCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reassign-group")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> ReassignGroup(ReassignGroupCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reassign-lecturer")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> ReassignLecturer(ReassignLecturerCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("complete")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> Complete(MarkReviewCompletedCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
