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
    public ReviewRoundsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _mediator.Send(new GetAllReviewRoundsQuery());
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetReviewRoundByIdQuery(id));
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Create(CreateReviewRoundCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] ReviewRoundStatus status)
    {
        var result = await _mediator.Send(new UpdateReviewRoundStatusCommand(id, status));
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{id:guid}/slots")]
    public async Task<IActionResult> GetSlots(Guid id)
    {
        var result = await _mediator.Send(new GetSlotsByRoundQuery(id));
        return Ok(result);
    }

    [HttpPost("{id:guid}/slots")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> CreateSlot(Guid id, [FromBody] CreateSlotRequest request)
    {
        var result = await _mediator.Send(new CreateReviewSlotCommand(id, request.Date, request.StartTime, request.EndTime));
        return result.Success ? Ok(result) : BadRequest(result);
    }
}

public record CreateSlotRequest(DateTime Date, TimeSpan StartTime, TimeSpan EndTime);
