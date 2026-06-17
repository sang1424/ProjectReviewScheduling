using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Domain.Enums;

namespace ProjectReviewScheduling.Application.Features.ReviewRounds.Commands;

public record CreateReviewRoundCommand(
    string Name,
    string Semester,
    DateTime RegistrationStartDate,
    DateTime RegistrationEndDate,
    int MaxGroupsPerSlot,
    int RequiredLecturersPerSlot
) : IRequest<ApiResponse<ReviewRoundDto>>;

public record UpdateReviewRoundStatusCommand(
    Guid RoundId,
    ReviewRoundStatus Status
) : IRequest<ApiResponse<ReviewRoundDto>>;

public record CreateReviewSlotCommand(
    Guid ReviewRoundId,
    DateTime Date,
    TimeSpan StartTime,
    TimeSpan EndTime
) : IRequest<ApiResponse<ReviewSlotDto>>;

public record ReviewRoundDto(
    Guid Id,
    string Name,
    string Semester,
    DateTime RegistrationStartDate,
    DateTime RegistrationEndDate,
    string Status,
    int MaxGroupsPerSlot,
    int RequiredLecturersPerSlot,
    int TotalSlots
);

public record ReviewSlotDto(
    Guid Id,
    Guid ReviewRoundId,
    DateTime Date,
    TimeSpan StartTime,
    TimeSpan EndTime
);
