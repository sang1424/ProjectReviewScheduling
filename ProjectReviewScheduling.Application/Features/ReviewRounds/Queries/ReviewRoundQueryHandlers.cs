using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Application.Features.ReviewRounds.Commands;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.Application.Features.ReviewRounds.Queries;

public class GetAllReviewRoundsQueryHandler : IRequestHandler<GetAllReviewRoundsQuery, ApiResponse<List<ReviewRoundDto>>>
{
    private readonly IUnitOfWork _uow;
    public GetAllReviewRoundsQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<List<ReviewRoundDto>>> Handle(GetAllReviewRoundsQuery request, CancellationToken ct)
    {
        var rounds = await _uow.Repository<ReviewRound>().GetAllAsync(ct);
        var dtos = rounds.Select(CreateReviewRoundCommandHandler.MapToDto).ToList();
        return ApiResponse<List<ReviewRoundDto>>.Ok(dtos);
    }
}

public class GetReviewRoundByIdQueryHandler : IRequestHandler<GetReviewRoundByIdQuery, ApiResponse<ReviewRoundDto>>
{
    private readonly IUnitOfWork _uow;
    public GetReviewRoundByIdQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<ReviewRoundDto>> Handle(GetReviewRoundByIdQuery request, CancellationToken ct)
    {
        var round = await _uow.Repository<ReviewRound>().GetByIdAsync(request.Id, ct);
        if (round is null) return ApiResponse<ReviewRoundDto>.Fail("Review round not found.");
        return ApiResponse<ReviewRoundDto>.Ok(CreateReviewRoundCommandHandler.MapToDto(round));
    }
}

public class GetSlotsByRoundQueryHandler : IRequestHandler<GetSlotsByRoundQuery, ApiResponse<List<ReviewSlotDto>>>
{
    private readonly IUnitOfWork _uow;
    public GetSlotsByRoundQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<List<ReviewSlotDto>>> Handle(GetSlotsByRoundQuery request, CancellationToken ct)
    {
        var slots = await _uow.Repository<ReviewSlot>().FindAsync(s => s.ReviewRoundId == request.RoundId, ct);
        var dtos = slots.Select(s => new ReviewSlotDto(s.Id, s.ReviewRoundId, s.Date, s.StartTime, s.EndTime)).ToList();
        return ApiResponse<List<ReviewSlotDto>>.Ok(dtos);
    }
}
