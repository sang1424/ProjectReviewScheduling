using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Application.Features.ReviewRounds.Commands;

namespace ProjectReviewScheduling.Application.Features.ReviewRounds.Queries;

public record GetAllReviewRoundsQuery : IRequest<ApiResponse<List<ReviewRoundDto>>>;
public record GetReviewRoundByIdQuery(Guid Id) : IRequest<ApiResponse<ReviewRoundDto>>;
public record GetSlotsByRoundQuery(Guid RoundId) : IRequest<ApiResponse<List<ReviewSlotDto>>>;
