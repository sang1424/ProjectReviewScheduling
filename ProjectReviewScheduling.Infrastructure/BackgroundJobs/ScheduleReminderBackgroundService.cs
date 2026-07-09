using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectReviewScheduling.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProjectReviewScheduling.Application.Common.Interfaces;

namespace ProjectReviewScheduling.Infrastructure.BackgroundJobs
{
    public class ScheduleReminderBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ScheduleReminderBackgroundService> _logger;
        private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

        public ScheduleReminderBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<ScheduleReminderBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[BackgroundJob] ScheduleReminderBackgroundService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try { await RunJobAsync(stoppingToken); }
                catch (Exception ex) { _logger.LogError(ex, "[BackgroundJob] Error during job execution."); }

                await Task.Delay(Interval, stoppingToken);
            }
        }

        private async Task RunJobAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var publisher = scope.ServiceProvider.GetRequiredService<IMessagePublisher>();

            var now = DateTime.UtcNow;
            var reminderWindow = now.AddHours(24);

            // 1. REMINDER NOTIFICATIONS
            var upcomingSchedules = await db.ReviewSchedules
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

            foreach (var schedule in upcomingSchedules)
            {
                var slot = schedule.ReviewSlot;
                var room = schedule.Room?.Name ?? "TBD";
                var dateStr = $"{slot.Date:dd/MM/yyyy} {slot.StartTime:hh\\:mm}–{slot.EndTime:hh\\:mm}";

                foreach (var sl in schedule.Lecturers)
                {
                    var email = sl.Lecturer.User.Email!;
                    var name = sl.Lecturer.User.FullName;
                    await emailService.SendAsync(email,
                        $"[Reminder] Review Session on {slot.Date:dd/MM/yyyy}",
                        $"<p>Dear {name},</p><p>You have a review on <b>{dateStr}</b> in room <b>{room}</b>.</p>");
                }

                foreach (var sg in schedule.Groups)
                {
                    var leader = sg.Group.Members.FirstOrDefault(m => m.IsLeader);
                    if (leader is null) continue;
                    await emailService.SendAsync(leader.Student.User.Email!,
                        $"[Reminder] Project Review – {sg.Group.Name}",
                        $"<p>Dear {leader.Student.User.FullName},</p><p>Your group <b>{sg.Group.Name}</b> has a review on <b>{dateStr}</b> in room <b>{room}</b>.</p>");
                }

                await publisher.PublishAsync("schedule:reminder", new
                {
                    ScheduleId = schedule.Id,
                    Date = dateStr,
                    Room = room,
                    LecturerCount = schedule.Lecturers.Count,
                    GroupCount = schedule.Groups.Count
                });
            }

            // 2. DATA CLEANUP
            var cutoff = now.AddDays(-30);
            var staleSlotIds = await db.ReviewSlots
                .Where(s => s.Date < cutoff.Date)
                .Select(s => s.Id).ToListAsync(ct);

            if (staleSlotIds.Count > 0)
            {
                var stale = await db.ReviewSchedules
                    .Where(s => staleSlotIds.Contains(s.ReviewSlotId) && !s.IsPublished)
                    .ToListAsync(ct);
                if (stale.Count > 0)
                {
                    db.ReviewSchedules.RemoveRange(stale);
                    await db.SaveChangesAsync(ct);
                    _logger.LogInformation("[BackgroundJob] Cleaned up {Count} stale schedules.", stale.Count);
                }
            }

            _logger.LogInformation("[BackgroundJob] Job cycle completed at {Time}.", now);
        }
    }
}
