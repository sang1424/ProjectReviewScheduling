using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.Application.Features.Feedback.Commands;

public class SubmitFeedbackCommandHandler : IRequestHandler<SubmitFeedbackCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public SubmitFeedbackCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(SubmitFeedbackCommand request, CancellationToken ct)
    {
        var schedule = await _uow.Repository<ReviewSchedule>().GetByIdAsync(request.ReviewScheduleId, ct);
        if (schedule is null) return ApiResponse<bool>.Fail("Schedule not found.");

        await _uow.Repository<ReviewFeedback>().AddAsync(new ReviewFeedback
        {
            ReviewScheduleId = request.ReviewScheduleId,
            GroupId = request.GroupId,
            LecturerId = request.LecturerId,
            Comments = request.Comments,
            Recommendations = request.Recommendations,
            EvaluationNotes = request.EvaluationNotes
        }, ct);

        await _uow.SaveChangesAsync(ct);
        return ApiResponse<bool>.Ok(true, "Feedback submitted.");
    }
}
