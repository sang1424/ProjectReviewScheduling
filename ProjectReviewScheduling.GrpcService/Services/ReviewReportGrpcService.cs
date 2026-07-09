using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using ProjectReviewScheduling.Infrastructure.Data;

namespace ProjectReviewScheduling.GrpcService.Services;

public class ReviewReportGrpcService : ReviewReportService.ReviewReportServiceBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<ReviewReportGrpcService> _logger;

    public ReviewReportGrpcService(ApplicationDbContext db, ILogger<ReviewReportGrpcService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public override async Task<RoundReportReply> GetRoundReport(
        GetRoundReportRequest request, ServerCallContext context)
    {
        _logger.LogInformation("[gRPC] GetRoundReport RoundId={Id}", request.ReviewRoundId);

        if (!Guid.TryParse(request.ReviewRoundId, out var roundId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid ReviewRoundId."));

        var round = await _db.ReviewRounds.FirstOrDefaultAsync(r => r.Id == roundId)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "Review round not found."));

        var slotIds = await _db.ReviewSlots
            .Where(s => s.ReviewRoundId == roundId).Select(s => s.Id).ToListAsync();

        var totalGroups = await _db.GroupAvailabilities
            .Where(g => slotIds.Contains(g.ReviewSlotId)).Select(g => g.GroupId).Distinct().CountAsync();

        var totalLecturers = await _db.LecturerInvitations
            .Where(i => i.ReviewRoundId == roundId).Select(i => i.LecturerId).Distinct().CountAsync();

        var schedules = await _db.ReviewSchedules
            .Include(s => s.Groups).Where(s => slotIds.Contains(s.ReviewSlotId)).ToListAsync();

        var scheduledGroups = schedules.SelectMany(s => s.Groups).Select(g => g.GroupId).Distinct().Count();
        var slotsUsed = schedules.Select(s => s.ReviewSlotId).Distinct().Count();

        return new RoundReportReply
        {
            ReviewRoundId = round.Id.ToString(),
            ReviewRoundName = round.Name,
            TotalGroups = totalGroups,
            TotalLecturers = totalLecturers,
            TotalSlots = slotIds.Count,
            ScheduledGroups = scheduledGroups,
            SchedulingSuccessRate = totalGroups == 0 ? 0 : Math.Round((double)scheduledGroups / totalGroups * 100, 2),
            SlotUtilizationRate = slotIds.Count == 0 ? 0 : Math.Round((double)slotsUsed / slotIds.Count * 100, 2)
        };
    }

    public override async Task<LecturerWorkloadReply> GetLecturerWorkload(
        GetLecturerWorkloadRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.ReviewRoundId, out var roundId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid ReviewRoundId."));

        var slotIds = await _db.ReviewSlots
            .Where(s => s.ReviewRoundId == roundId).Select(s => s.Id).ToListAsync();

        var workloads = await _db.ReviewScheduleLecturers
            .Include(sl => sl.Lecturer).ThenInclude(l => l.User)
            .Include(sl => sl.ReviewSchedule)
            .Where(sl => slotIds.Contains(sl.ReviewSchedule.ReviewSlotId))
            .GroupBy(sl => new { sl.LecturerId, sl.Lecturer.User.FullName, sl.Lecturer.Department })
            .Select(g => new LecturerWorkloadItem
            {
                LecturerId = g.Key.LecturerId.ToString(),
                LecturerName = g.Key.FullName,
                Department = g.Key.Department,
                AssignedReviews = g.Count()
            })
            .OrderByDescending(w => w.AssignedReviews)
            .ToListAsync();

        var reply = new LecturerWorkloadReply();
        reply.Items.AddRange(workloads);
        return reply;
    }

    public override async Task<SchedulingStatusReply> GetSchedulingStatus(
        GetSchedulingStatusRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.ReviewRoundId, out var roundId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid ReviewRoundId."));

        var round = await _db.ReviewRounds.FirstOrDefaultAsync(r => r.Id == roundId)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "Review round not found."));

        var slotIds = await _db.ReviewSlots
            .Where(s => s.ReviewRoundId == roundId).Select(s => s.Id).ToListAsync();

        var schedules = await _db.ReviewSchedules
            .Where(s => slotIds.Contains(s.ReviewSlotId)).ToListAsync();

        return new SchedulingStatusReply
        {
            Status = round.Status.ToString(),
            TotalSchedules = schedules.Count,
            PublishedSchedules = schedules.Count(s => s.IsPublished),
            CompletedSchedules = schedules.Count(s => s.IsCompleted)
        };
    }
}