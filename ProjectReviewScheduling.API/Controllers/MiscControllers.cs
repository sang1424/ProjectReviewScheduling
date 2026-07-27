using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectReviewScheduling.Application.Features.Feedback.Commands;
using ProjectReviewScheduling.Application.Features.Reports.Queries;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoomsController : ControllerBase
{
    private readonly IUnitOfWork _uow;

    public RoomsController(IUnitOfWork uow)
    {
        _uow = uow;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var rooms = await _uow.Repository<Room>().GetAllAsync();

        return Ok(rooms);
    }

    [HttpPost]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Create([FromBody] CreateRoomRequest request)
    {
        var room = new Room
        {
            Name = request.Name,
            Capacity = request.Capacity
        };

        await _uow.Repository<Room>().AddAsync(room);
        await _uow.SaveChangesAsync();

        return Ok(room);
    }
}

public record CreateRoomRequest(string Name, int? Capacity);

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FeedbackController : ControllerBase
{
    private readonly IMediator _mediator;

    public FeedbackController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> Submit(SubmitFeedbackCommand command)
    {
        var result = await _mediator.Send(command);

        return result.Success ? Ok(result) : BadRequest(result);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Moderator")]
public class ReportsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReportsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{reviewRoundId:guid}")]
    public async Task<IActionResult> GetReport(Guid reviewRoundId)
    {
        var result = await _mediator.Send(new GetReportByRoundQuery(reviewRoundId));

        return result.Success ? Ok(result) : NotFound(result);
    }
}
