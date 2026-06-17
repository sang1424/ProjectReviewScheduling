using MediatR;
using ProjectReviewScheduling.Application.Common;

namespace ProjectReviewScheduling.Application.Features.Feedback.Commands;

public record SubmitFeedbackCommand(
    Guid ReviewScheduleId,
    Guid GroupId,
    Guid LecturerId,
    string Comments,
    string Recommendations,
    string EvaluationNotes
) : IRequest<ApiResponse<bool>>;
