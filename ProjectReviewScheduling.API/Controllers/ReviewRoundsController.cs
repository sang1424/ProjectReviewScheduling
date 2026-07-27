using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectReviewScheduling.Application.Features.ReviewRounds.Commands;
using ProjectReviewScheduling.Application.Features.ReviewRounds.Queries;
using ProjectReviewScheduling.Domain.Enums;

namespace ProjectReviewScheduling.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReviewRoundsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReviewRoundsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _mediator.Send(new GetAllReviewRoundsQuery());
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetReviewRoundByIdQuery(Id: id);
        var result = await _mediator.Send(query);

        if (result.Success)
        {
            return Ok(result);
        }

        return NotFound(result);
    }

    [HttpPost]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Create([FromBody] CreateReviewRoundCommand command)
    {
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] ReviewRoundStatus status)
    {
        var command = new UpdateReviewRoundStatusCommand(RoundId: id, Status: status);
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    [HttpGet("{id:guid}/slots")]
    public async Task<IActionResult> GetSlots(Guid id)
    {
        var query = new GetSlotsByRoundQuery(RoundId: id);
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpPost("{id:guid}/slots")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> CreateSlot(Guid id, [FromBody] CreateSlotRequest request)
    {
        var command = new CreateReviewSlotCommand(
            ReviewRoundId: id,
            Date: request.Date,
            StartTime: request.StartTime,
            EndTime: request.EndTime);

        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }
}

public record CreateSlotRequest(
    DateTime Date,
    TimeSpan StartTime,
    TimeSpan EndTime);
