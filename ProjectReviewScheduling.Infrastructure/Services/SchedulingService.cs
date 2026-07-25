using Microsoft.EntityFrameworkCore;
using ProjectReviewScheduling.Application.Common.Interfaces;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Infrastructure.Data;

namespace ProjectReviewScheduling.Infrastructure.Services;

/// <summary>
/// Implements FR-06 Automatic Scheduling.
/// Enforces SC-01..SC-07 hard constraints and optimizes for SO-01..SO-03.
/// </summary>
public class SchedulingService : ISchedulingService
{
    private readonly ApplicationDbContext _context;

    public SchedulingService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> GenerateScheduleAsync(Guid reviewRoundId, CancellationToken ct = default)
    {
        var round = await _context.ReviewRounds
            .Include(r => r.Slots)
            .FirstOrDefaultAsync(r => r.Id == reviewRoundId, ct);

        if (round is null) return false;

        var slotIds = round.Slots.Select(s => s.Id).ToList();
        var existing = await _context.ReviewSchedules
            .Where(s => slotIds.Contains(s.ReviewSlotId) && !s.IsPublished)
            .ToListAsync(ct);
        _context.ReviewSchedules.RemoveRange(existing);

        var lecturerAvailability = await _context.LecturerAvailabilities
            .Where(la => slotIds.Contains(la.ReviewSlotId))
            .ToListAsync(ct);

        var groupAvailability = await _context.GroupAvailabilities
            .Where(ga => slotIds.Contains(ga.ReviewSlotId))
            .ToListAsync(ct);

        var supervisors = await _context.GroupSupervisors.ToListAsync(ct);
        var supervisorMap = supervisors
            .GroupBy(s => s.GroupId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.LecturerId).ToHashSet());

        var preferences = await _context.LecturerPreferences
            .Where(p => p.ReviewRoundId == reviewRoundId)
            .ToListAsync(ct);
        var compatScore = new Dictionary<(Guid, Guid), int>();
        foreach (var p in preferences)
        {
            compatScore[(p.LecturerAId, p.LecturerBId)] = p.CompatibilityScore;
            compatScore[(p.LecturerBId, p.LecturerAId)] = p.CompatibilityScore;
        }

        var lecturersBySlot = lecturerAvailability
            .GroupBy(la => la.ReviewSlotId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.LecturerId).ToList());

        var groupsBySlot = groupAvailability
            .GroupBy(ga => ga.ReviewSlotId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.GroupId).ToList());

        var lecturerBusySlots = new Dictionary<Guid, HashSet<Guid>>();
        var lecturerWorkload = new Dictionary<Guid, int>();
        var scheduledGroupIds = new HashSet<Guid>();

        var slotsById = round.Slots.ToDictionary(s => s.Id);
        var orderedSlots = round.Slots.OrderBy(s => s.Date).ThenBy(s => s.StartTime).ToList();

        var createdSchedules = new List<ReviewSchedule>();

        foreach (var slot in orderedSlots)
        {
            if (!groupsBySlot.TryGetValue(slot.Id, out var candidateGroups)) continue;
            if (!lecturersBySlot.TryGetValue(slot.Id, out var candidateLecturers)) continue;

            var availableGroups = candidateGroups.Where(g => !scheduledGroupIds.Contains(g)).ToList();
            if (availableGroups.Count == 0) continue;

            var availableLecturers = candidateLecturers
                .Where(lid => !IsLecturerTimeConflicted(lid, slot, lecturerBusySlots, slotsById))
                .ToList();

            if (availableLecturers.Count < round.RequiredLecturersPerSlot) continue;

            var groupsForSlot = availableGroups.Take(round.MaxGroupsPerSlot).ToList();

            var panel = SelectLecturerPanel(
                availableLecturers,
                groupsForSlot,
                supervisorMap,
                compatScore,
                lecturerWorkload,
                round.RequiredLecturersPerSlot);

            if (panel.Count < round.RequiredLecturersPerSlot) continue;

            var schedule = new ReviewSchedule
            {
                ReviewSlotId = slot.Id,
                IsPublished = false,
                IsCompleted = false
            };

            foreach (var lid in panel)
            {
                schedule.Lecturers.Add(new ReviewScheduleLecturer { LecturerId = lid, ReviewScheduleId = schedule.Id });
                lecturerWorkload[lid] = lecturerWorkload.GetValueOrDefault(lid) + 1;

                if (!lecturerBusySlots.TryGetValue(lid, out var busy))
                {
                    busy = new HashSet<Guid>();
                    lecturerBusySlots[lid] = busy;
                }
                busy.Add(slot.Id);
            }

            foreach (var gid in groupsForSlot)
            {
                schedule.Groups.Add(new ReviewScheduleGroup { GroupId = gid, ReviewScheduleId = schedule.Id });
                scheduledGroupIds.Add(gid);
            }

            createdSchedules.Add(schedule);
        }

        await _context.ReviewSchedules.AddRangeAsync(createdSchedules, ct);
        round.Status = Domain.Enums.ReviewRoundStatus.Scheduling;
        await _context.SaveChangesAsync(ct);

        return true;
    }

    private static bool IsLecturerTimeConflicted(
        Guid lecturerId,
        ReviewSlot slot,
        Dictionary<Guid, HashSet<Guid>> lecturerBusySlots,
        Dictionary<Guid, ReviewSlot> slotsById)
    {
        if (!lecturerBusySlots.TryGetValue(lecturerId, out var busySlotIds)) return false;

        foreach (var busySlotId in busySlotIds)
        {
            var busySlot = slotsById[busySlotId];
            if (busySlot.Date == slot.Date &&
                TimeRangesOverlap(busySlot.StartTime, busySlot.EndTime, slot.StartTime, slot.EndTime))
            {
                return true;
            }
        }
        return false;
    }

    private static bool TimeRangesOverlap(TimeSpan startA, TimeSpan endA, TimeSpan startB, TimeSpan endB) =>
        startA < endB && startB < endA;

    private static List<Guid> SelectLecturerPanel(
        List<Guid> availableLecturers,
        List<Guid> groupsForSlot,
        Dictionary<Guid, HashSet<Guid>> supervisorMap,
        Dictionary<(Guid, Guid), int> compatScore,
        Dictionary<Guid, int> lecturerWorkload,
        int requiredCount)
    {
        var eligible = availableLecturers.Where(lid =>
            !groupsForSlot.Any(gid =>
                supervisorMap.TryGetValue(gid, out var sup) && sup.Contains(lid))
        ).ToList();

        if (eligible.Count < requiredCount) return new List<Guid>();

        var ranked = eligible.OrderBy(lid => lecturerWorkload.GetValueOrDefault(lid)).ToList();

        var panel = new List<Guid> { ranked[0] };
        ranked.RemoveAt(0);

        while (panel.Count < requiredCount && ranked.Count > 0)
        {
            var best = ranked
                .OrderByDescending(c => panel.Sum(p => compatScore.GetValueOrDefault((p, c))))
                .ThenBy(c => lecturerWorkload.GetValueOrDefault(c))
                .First();

            panel.Add(best);
            ranked.Remove(best);
        }

        return panel;
    }

    public async Task<IReadOnlyList<ScheduleRecipientDto>> GetPublishRecipientsAsync(
        Guid reviewRoundId, CancellationToken ct = default)
    {
        var slotIds = await _context.ReviewSlots
            .Where(s => s.ReviewRoundId == reviewRoundId)
            .Select(s => s.Id).ToListAsync(ct);

        var schedules = await _context.ReviewSchedules
            .Include(s => s.ReviewSlot)
            .Include(s => s.Room)
            .Include(s => s.Lecturers).ThenInclude(l => l.Lecturer).ThenInclude(l => l.User)
            .Include(s => s.Groups).ThenInclude(g => g.Group).ThenInclude(g => g.Members)
                .ThenInclude(m => m.Student).ThenInclude(s => s.User)
            .Where(s => s.IsPublished && slotIds.Contains(s.ReviewSlotId))
            .ToListAsync(ct);

        var recipients = new List<ScheduleRecipientDto>();
        foreach (var schedule in schedules)
        {
            var slot = schedule.ReviewSlot;
            var room = schedule.Room?.Name ?? "TBD";
            var dateStr = $"{slot.Date:dd/MM/yyyy} {slot.StartTime:hh\\:mm}–{slot.EndTime:hh\\:mm}";

            foreach (var sl in schedule.Lecturers)
                recipients.Add(new ScheduleRecipientDto(
                    sl.Lecturer.User.Email, sl.Lecturer.User.FullName, "Lecturer", dateStr, room, null));

            foreach (var sg in schedule.Groups)
            {
                var leader = sg.Group.Members.FirstOrDefault(m => m.IsLeader);
                if (leader is null) continue;
                recipients.Add(new ScheduleRecipientDto(
                    leader.Student.User.Email, leader.Student.User.FullName, "Student", dateStr, room, sg.Group.Name));
            }
        }

        return recipients;
    }
}
