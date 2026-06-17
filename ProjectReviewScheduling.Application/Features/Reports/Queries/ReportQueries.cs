using MediatR;
using ProjectReviewScheduling.Application.Common;

namespace ProjectReviewScheduling.Application.Features.Reports.Queries;

public record GetReportByRoundQuery(Guid ReviewRoundId) : IRequest<ApiResponse<ReviewReportDto>>;

public record ReviewReportDto(
    Guid ReviewRoundId,
    string ReviewRoundName,
    int TotalGroups,
    int TotalLecturers,
    int TotalSlots,
    int ScheduledGroups,
    double SchedulingSuccessRate,
    double SlotUtilizationRate,
    List<LecturerWorkloadDto> LecturerWorkloads
);

public record LecturerWorkloadDto(string LecturerName, int AssignedReviews);
