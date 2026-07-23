using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProjectReviewScheduling.Application.Common.Interfaces;
using ProjectReviewScheduling.Infrastructure.Data;

namespace ProjectReviewScheduling.Infrastructure.BackgroundJobs;

// The reminder job body, extracted from the hosted service so it can be invoked
// both on the scheduled interval and on demand (POST /api/system/trigger-job).
//
// This job is a pure event producer: it detects upcoming published reviews and
// publishes an enriched schedule:reminder event (with the recipient list). Email
// delivery is owned by the separate NotificationService, which subscribes to the
// event — the API no longer sends email itself.
public class ScheduleReminderJob : IScheduleReminderJob
{
    private readonly ApplicationDbContext _db;
    private readonly IMessagePublisher _publisher;
    private readonly ISystemMonitor _monitor;
    private readonly ILogger<ScheduleReminderJob> _logger;

    public ScheduleReminderJob(
        ApplicationDbContext db,
        IMessagePublisher publisher,
        ISystemMonitor monitor,
        ILogger<ScheduleReminderJob> logger)
    {
        _db = db;
        _publisher = publisher;
        _monitor = monitor;
        _logger = logger;
    }

    public async Task<JobRunResult> RunAsync(string trigger, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        _logger.LogInformation("[BackgroundJob] Reminder job started ({Trigger}).", trigger);
        _monitor.Record("Job", "background", $"Reminder job started ({trigger}).");

        var reminderWindow = now.AddHours(24);
        var remindersSent = 0;

        // 1. REMINDER NOTIFICATIONS
        var upcomingSchedules = await _db.ReviewSchedules
            .Include(s => s.ReviewSlot)
            .Include(s => s.Lecturers).ThenInclude(l => l.Lecturer).ThenInclude(l => l.User)
            .Include(s => s.Groups).ThenInclude(g => g.Group).ThenInclude(g => g.Members)
                .ThenInclude(m => m.Student).ThenInclude(s => s.User)
            .Include(s => s.Room)
            .Where(s => s.IsPublished
                     && !s.IsCompleted
                     && s.ReviewSlot.Date >= now.Date
                     && s.ReviewSlot.Date <= reminderWindow.Date)
            .ToListAsync(ct);

        _logger.LogInformation("[BackgroundJob] Found {Count} upcoming schedules to remind.", upcomingSchedules.Count);
        _monitor.Record("Job", "background", $"Found {upcomingSchedules.Count} upcoming schedule(s) to remind.");

        foreach (var schedule in upcomingSchedules)
        {
            var slot = schedule.ReviewSlot;
            var room = schedule.Room?.Name ?? "TBD";
            var dateStr = $"{slot.Date:dd/MM/yyyy} {slot.StartTime:hh\\:mm}–{slot.EndTime:hh\\:mm}";

            // Build the recipient list; NotificationService turns each into an email.
            var recipients = new List<object>();

            foreach (var sl in schedule.Lecturers)
            {
                recipients.Add(new
                {
                    Email = sl.Lecturer.User.Email,
                    Name = sl.Lecturer.User.FullName,
                    Role = "Lecturer"
                });
                remindersSent++;
            }

            foreach (var sg in schedule.Groups)
            {
                var leader = sg.Group.Members.FirstOrDefault(m => m.IsLeader);
                if (leader is null) continue;
                recipients.Add(new
                {
                    Email = leader.Student.User.Email,
                    Name = leader.Student.User.FullName,
                    Role = "Student",
                    GroupName = sg.Group.Name
                });
                remindersSent++;
            }

            await _publisher.PublishAsync("schedule:reminder", new
            {
                ScheduleId = schedule.Id,
                Date = dateStr,
                Room = room,
                Recipients = recipients
            });
        }

        // 2. DATA CLEANUP
        var staleCleaned = 0;
        var cutoff = now.AddDays(-30);
        var staleSlotIds = await _db.ReviewSlots
            .Where(s => s.Date < cutoff.Date)
            .Select(s => s.Id).ToListAsync(ct);

        if (staleSlotIds.Count > 0)
        {
            var stale = await _db.ReviewSchedules
                .Where(s => staleSlotIds.Contains(s.ReviewSlotId) && !s.IsPublished)
                .ToListAsync(ct);
            if (stale.Count > 0)
            {
                _db.ReviewSchedules.RemoveRange(stale);
                await _db.SaveChangesAsync(ct);
                staleCleaned = stale.Count;
                _logger.LogInformation("[BackgroundJob] Cleaned up {Count} stale schedules.", stale.Count);
                _monitor.Record("Job", "background", $"Cleaned up {stale.Count} stale schedule(s).");
            }
        }

        var result = new JobRunResult(upcomingSchedules.Count, remindersSent, staleCleaned, now);
        _monitor.LastJobRun = result;
        _logger.LogInformation("[BackgroundJob] Job cycle completed at {Time}.", now);
        _monitor.Record("Job", "background",
            $"Job cycle completed — {upcomingSchedules.Count} schedule(s), {remindersSent} reminder(s), {staleCleaned} cleaned.");

        return result;
    }
}
