using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.Application.Features.Reports.Queries;

public class GetReportByRoundQueryHandler : IRequestHandler<GetReportByRoundQuery, ApiResponse<ReviewReportDto>>
{
    private readonly IUnitOfWork _uow;
    public GetReportByRoundQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<ReviewReportDto>> Handle(GetReportByRoundQuery request, CancellationToken ct)
    {
        var round = await _uow.Repository<ReviewRound>().GetByIdAsync(request.ReviewRoundId, ct);
        if (round is null) return ApiResponse<ReviewReportDto>.Fail("Review round not found.");

        var slots = await _uow.Repository<ReviewSlot>().FindAsync(s => s.ReviewRoundId == request.ReviewRoundId, ct);
        var slotIds = slots.Select(s => s.Id).ToHashSet();

        var groupAvailability = await _uow.Repository<GroupAvailability>().FindAsync(g => slotIds.Contains(g.ReviewSlotId), ct);
        var totalGroups = groupAvailability.Select(g => g.GroupId).Distinct().Count();

        var invitations = await _uow.Repository<LecturerInvitation>().FindAsync(i => i.ReviewRoundId == request.ReviewRoundId, ct);
        var totalLecturers = invitations.Select(i => i.LecturerId).Distinct().Count();

        var totalSlots = slots.Count;

        var schedules = await _uow.Repository<ReviewSchedule>().FindAsync(s => slotIds.Contains(s.ReviewSlotId), ct);
        var scheduledGroups = schedules.SelectMany(s => s.Groups).Select(g => g.GroupId).Distinct().Count();

        var schedulingSuccessRate = totalGroups == 0 ? 0 : Math.Round((double)scheduledGroups / totalGroups * 100, 2);
        var slotsUsed = schedules.Select(s => s.ReviewSlotId).Distinct().Count();
        var slotUtilizationRate = totalSlots == 0 ? 0 : Math.Round((double)slotsUsed / totalSlots * 100, 2);

        var lecturers = await _uow.Repository<Lecturer>().GetAllAsync(ct);
        var lecturerLookup = lecturers.ToDictionary(l => l.Id, l => l);

        var workloads = schedules.SelectMany(s => s.Lecturers)
            .GroupBy(l => l.LecturerId)
            .Select(g => new LecturerWorkloadDto(
                lecturerLookup.TryGetValue(g.Key, out var lect) ? lect.Department : g.Key.ToString(),
                g.Count()))
            .OrderByDescending(w => w.AssignedReviews)
            .ToList();

        var dto = new ReviewReportDto(
            round.Id, round.Name, totalGroups, totalLecturers, totalSlots,
            scheduledGroups, schedulingSuccessRate, slotUtilizationRate, workloads);

        return ApiResponse<ReviewReportDto>.Ok(dto);
    }
}
