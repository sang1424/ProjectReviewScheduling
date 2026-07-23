using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Application.Common.Interfaces;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Enums;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.Application.Features.Schedules.Commands;

public class GenerateScheduleCommandHandler : IRequestHandler<GenerateScheduleCommand, ApiResponse<ScheduleSummaryDto>>
{
    private readonly ISchedulingService _schedulingService;
    private readonly IUnitOfWork _uow;
    private readonly IMessagePublisher _publisher;

    public GenerateScheduleCommandHandler(ISchedulingService schedulingService, IUnitOfWork uow, IMessagePublisher publisher)
    {
        _schedulingService = schedulingService;
        _uow = uow;
        _publisher = publisher;
    }

    public async Task<ApiResponse<ScheduleSummaryDto>> Handle(GenerateScheduleCommand request, CancellationToken ct)
    {
        var ok = await _schedulingService.GenerateScheduleAsync(request.ReviewRoundId, ct);
        if (!ok) return ApiResponse<ScheduleSummaryDto>.Fail("Review round not found or scheduling failed.");

        var slots = await _uow.Repository<ReviewSlot>().FindAsync(s => s.ReviewRoundId == request.ReviewRoundId, ct);
        var slotIds = slots.Select(s => s.Id).ToHashSet();

        var schedules = await _uow.Repository<ReviewSchedule>().FindAsync(s => slotIds.Contains(s.ReviewSlotId), ct);
        var groupAvail = await _uow.Repository<GroupAvailability>().FindAsync(g => slotIds.Contains(g.ReviewSlotId), ct);

        var totalGroups = groupAvail.Select(g => g.GroupId).Distinct().Count();
        var scheduledGroups = schedules.SelectMany(s => s.Groups).Select(g => g.GroupId).Distinct().Count();

        await _publisher.PublishAsync("schedule:generated", new
        {
            ReviewRoundId = request.ReviewRoundId,
            TotalScheduled = schedules.Count,
            TotalGroups = totalGroups,
            UnscheduledGroups = totalGroups - scheduledGroups
        });

        return ApiResponse<ScheduleSummaryDto>.Ok(
            new ScheduleSummaryDto(schedules.Count, totalGroups, totalGroups - scheduledGroups),
            "Schedule generated.");
    }
}

public class PublishScheduleCommandHandler : IRequestHandler<PublishScheduleCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    private readonly IMessagePublisher _publisher;
    private readonly ISchedulingService _schedulingService;
    public PublishScheduleCommandHandler(IUnitOfWork uow, IMessagePublisher publisher, ISchedulingService schedulingService)
    {
        _uow = uow;
        _publisher = publisher;
        _schedulingService = schedulingService;
    }

    public async Task<ApiResponse<bool>> Handle(PublishScheduleCommand request, CancellationToken ct)
    {
        var round = await _uow.Repository<ReviewRound>().GetByIdAsync(request.ReviewRoundId, ct);
        if (round is null) return ApiResponse<bool>.Fail("Review round not found.");

        var slots = await _uow.Repository<ReviewSlot>().FindAsync(s => s.ReviewRoundId == request.ReviewRoundId, ct);
        var slotIds = slots.Select(s => s.Id).ToHashSet();

        var schedules = await _uow.Repository<ReviewSchedule>().FindAsync(s => slotIds.Contains(s.ReviewSlotId), ct);
        foreach (var s in schedules)
        {
            s.IsPublished = true;
            _uow.Repository<ReviewSchedule>().Update(s);
        }

        round.Status = ReviewRoundStatus.Published;
        _uow.Repository<ReviewRound>().Update(round);

        await _uow.SaveChangesAsync(ct);

        var recipients = await _schedulingService.GetPublishRecipientsAsync(request.ReviewRoundId, ct);

        await _publisher.PublishAsync("schedule:published", new
        {
            ReviewRoundId = request.ReviewRoundId,
            ReviewRoundName = round.Name,
            PublishedSchedules = schedules.Count,
            Recipients = recipients
        });

        return ApiResponse<bool>.Ok(true, "Schedule published.");
    }
}

public class AssignRoomCommandHandler : IRequestHandler<AssignRoomCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public AssignRoomCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(AssignRoomCommand request, CancellationToken ct)
    {
        var schedule = await _uow.Repository<ReviewSchedule>().GetByIdAsync(request.ReviewScheduleId, ct);
        if (schedule is null) return ApiResponse<bool>.Fail("Schedule not found.");

        var room = await _uow.Repository<Room>().GetByIdAsync(request.RoomId, ct);
        if (room is null) return ApiResponse<bool>.Fail("Room not found.");

        schedule.RoomId = request.RoomId;
        _uow.Repository<ReviewSchedule>().Update(schedule);
        await _uow.SaveChangesAsync(ct);

        return ApiResponse<bool>.Ok(true, "Room assigned.");
    }
}

public class ReassignGroupCommandHandler : IRequestHandler<ReassignGroupCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public ReassignGroupCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(ReassignGroupCommand request, CancellationToken ct)
    {
        var newSchedule = await _uow.Repository<ReviewSchedule>().GetByIdAsync(request.NewScheduleId, ct);
        if (newSchedule is null) return ApiResponse<bool>.Fail("Target schedule not found.");

        var hasAvailability = await _uow.Repository<GroupAvailability>().FirstOrDefaultAsync(
            a => a.GroupId == request.GroupId && a.ReviewSlotId == newSchedule.ReviewSlotId, ct);
        if (hasAvailability is null)
            return ApiResponse<bool>.Fail("Group has not registered availability for the target slot.");

        var existingLink = await _uow.Repository<ReviewScheduleGroup>().FirstOrDefaultAsync(
            g => g.ReviewScheduleId == request.ReviewScheduleId && g.GroupId == request.GroupId, ct);
        if (existingLink is null) return ApiResponse<bool>.Fail("Group is not currently assigned to the source schedule.");

        _uow.Repository<ReviewScheduleGroup>().Remove(existingLink);
        await _uow.Repository<ReviewScheduleGroup>().AddAsync(new ReviewScheduleGroup
        {
            ReviewScheduleId = request.NewScheduleId,
            GroupId = request.GroupId
        }, ct);

        await _uow.SaveChangesAsync(ct);
        return ApiResponse<bool>.Ok(true, "Group reassigned.");
    }
}

public class ReassignLecturerCommandHandler : IRequestHandler<ReassignLecturerCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public ReassignLecturerCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(ReassignLecturerCommand request, CancellationToken ct)
    {
        var newSchedule = await _uow.Repository<ReviewSchedule>().GetByIdAsync(request.NewScheduleId, ct);
        if (newSchedule is null) return ApiResponse<bool>.Fail("Target schedule not found.");

        var hasAvailability = await _uow.Repository<LecturerAvailability>().FirstOrDefaultAsync(
            a => a.LecturerId == request.LecturerId && a.ReviewSlotId == newSchedule.ReviewSlotId, ct);
        if (hasAvailability is null)
            return ApiResponse<bool>.Fail("Lecturer has not registered availability for the target slot.");

        var targetGroups = await _uow.Repository<ReviewScheduleGroup>().FindAsync(
            g => g.ReviewScheduleId == request.NewScheduleId, ct);
        var targetGroupIds = targetGroups.Select(g => g.GroupId).ToList();

        var supervised = await _uow.Repository<GroupSupervisor>().FindAsync(
            s => s.LecturerId == request.LecturerId && targetGroupIds.Contains(s.GroupId), ct);
        if (supervised.Count > 0)
            return ApiResponse<bool>.Fail("Lecturer supervises a group already assigned to the target schedule.");

        var existingLink = await _uow.Repository<ReviewScheduleLecturer>().FirstOrDefaultAsync(
            l => l.ReviewScheduleId == request.ReviewScheduleId && l.LecturerId == request.LecturerId, ct);
        if (existingLink is null) return ApiResponse<bool>.Fail("Lecturer is not currently assigned to the source schedule.");

        _uow.Repository<ReviewScheduleLecturer>().Remove(existingLink);
        await _uow.Repository<ReviewScheduleLecturer>().AddAsync(new ReviewScheduleLecturer
        {
            ReviewScheduleId = request.NewScheduleId,
            LecturerId = request.LecturerId
        }, ct);

        await _uow.SaveChangesAsync(ct);
        return ApiResponse<bool>.Ok(true, "Lecturer reassigned.");
    }
}

public class MarkReviewCompletedCommandHandler : IRequestHandler<MarkReviewCompletedCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    private readonly IMessagePublisher _publisher;
    public MarkReviewCompletedCommandHandler(IUnitOfWork uow, IMessagePublisher publisher)
    {
        _uow = uow;
        _publisher = publisher;
    }

    public async Task<ApiResponse<bool>> Handle(MarkReviewCompletedCommand request, CancellationToken ct)
    {
        var schedule = await _uow.Repository<ReviewSchedule>().GetByIdAsync(request.ReviewScheduleId, ct);
        if (schedule is null) return ApiResponse<bool>.Fail("Schedule not found.");

        schedule.IsCompleted = true;
        _uow.Repository<ReviewSchedule>().Update(schedule);
        await _uow.SaveChangesAsync(ct);

        await _publisher.PublishAsync("schedule:completed", new
        {
            ReviewScheduleId = schedule.Id
        });

        return ApiResponse<bool>.Ok(true, "Review marked as completed.");
    }
}
