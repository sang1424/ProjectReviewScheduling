using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.Application.Features.ReviewRounds.Commands;

public class CreateReviewRoundCommandHandler : IRequestHandler<CreateReviewRoundCommand, ApiResponse<ReviewRoundDto>>
{
    private readonly IUnitOfWork _uow;

    public CreateReviewRoundCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<ReviewRoundDto>> Handle(CreateReviewRoundCommand request, CancellationToken ct)
    {
        if (request.RegistrationEndDate <= request.RegistrationStartDate)
            return ApiResponse<ReviewRoundDto>.Fail("Registration end date must be after start date.");

        var round = new ReviewRound
        {
            Name = request.Name,
            Semester = request.Semester,
            RegistrationStartDate = request.RegistrationStartDate,
            RegistrationEndDate = request.RegistrationEndDate,
            MaxGroupsPerSlot = request.MaxGroupsPerSlot,
            RequiredLecturersPerSlot = request.RequiredLecturersPerSlot
        };

        await _uow.Repository<ReviewRound>().AddAsync(round, ct);
        await _uow.SaveChangesAsync(ct);

        return ApiResponse<ReviewRoundDto>.Ok(MapToDto(round), "Review round created.");
    }

    public static ReviewRoundDto MapToDto(ReviewRound r) => new(
        r.Id, r.Name, r.Semester, r.RegistrationStartDate, r.RegistrationEndDate,
        r.Status.ToString(), r.MaxGroupsPerSlot, r.RequiredLecturersPerSlot, r.Slots?.Count ?? 0);
}

public class UpdateReviewRoundStatusCommandHandler : IRequestHandler<UpdateReviewRoundStatusCommand, ApiResponse<ReviewRoundDto>>
{
    private readonly IUnitOfWork _uow;

    public UpdateReviewRoundStatusCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<ReviewRoundDto>> Handle(UpdateReviewRoundStatusCommand request, CancellationToken ct)
    {
        var round = await _uow.Repository<ReviewRound>().GetByIdAsync(request.RoundId, ct);
        if (round is null)
            return ApiResponse<ReviewRoundDto>.Fail("Review round not found.");

        round.Status = request.Status;
        _uow.Repository<ReviewRound>().Update(round);
        await _uow.SaveChangesAsync(ct);

        return ApiResponse<ReviewRoundDto>.Ok(CreateReviewRoundCommandHandler.MapToDto(round), "Status updated.");
    }
}

public class CreateReviewSlotCommandHandler : IRequestHandler<CreateReviewSlotCommand, ApiResponse<ReviewSlotDto>>
{
    private readonly IUnitOfWork _uow;

    public CreateReviewSlotCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<ReviewSlotDto>> Handle(CreateReviewSlotCommand request, CancellationToken ct)
    {
        if (request.EndTime <= request.StartTime)
            return ApiResponse<ReviewSlotDto>.Fail("End time must be after start time.");

        var round = await _uow.Repository<ReviewRound>().GetByIdAsync(request.ReviewRoundId, ct);
        if (round is null)
            return ApiResponse<ReviewSlotDto>.Fail("Review round not found.");

        var slot = new ReviewSlot
        {
            ReviewRoundId = request.ReviewRoundId,
            Date = request.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        };

        await _uow.Repository<ReviewSlot>().AddAsync(slot, ct);
        await _uow.SaveChangesAsync(ct);

        return ApiResponse<ReviewSlotDto>.Ok(
            new ReviewSlotDto(slot.Id, slot.ReviewRoundId, slot.Date, slot.StartTime, slot.EndTime),
            "Slot created.");
    }
}
