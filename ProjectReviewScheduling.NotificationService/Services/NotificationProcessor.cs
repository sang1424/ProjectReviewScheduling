using System.Text.Json;
using ProjectReviewScheduling.NotificationService.Data;
using ProjectReviewScheduling.NotificationService.Models;

namespace ProjectReviewScheduling.NotificationService.Services;

// Business logic for one received Redis event: send the emails it implies and
// record every attempt in the NotificationService's own database.
public class NotificationProcessor
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private readonly NotificationDbContext _db;
    private readonly IEmailSender _email;
    private readonly ILogger<NotificationProcessor> _logger;

    public NotificationProcessor(NotificationDbContext db, IEmailSender email, ILogger<NotificationProcessor> logger)
    {
        _db = db;
        _email = email;
        _logger = logger;
    }

    public async Task HandleAsync(string channel, string json, CancellationToken ct = default)
    {
        switch (channel)
        {
            case "schedule:reminder":
                await HandleReminderAsync(json, ct);
                break;

            case "schedule:published":
                await HandlePublishedAsync(json, ct);
                break;

            // Informational events: recorded for the audit trail, no email to send.
            case "schedule:generated":
            case "schedule:completed":
                await LogOnlyAsync(channel, json, ct);
                break;

            default:
                _logger.LogWarning("[Notif] Unknown channel {Channel}", channel);
                break;
        }
    }

    private async Task HandleReminderAsync(string json, CancellationToken ct)
    {
        ReminderPayload? payload;
        try { payload = JsonSerializer.Deserialize<ReminderPayload>(json, JsonOpts); }
        catch (Exception ex)
        {
            await Record("schedule:reminder", json, null, null, "Failed", $"Bad payload: {ex.Message}", ct);
            return;
        }

        if (payload?.Recipients is null || payload.Recipients.Count == 0)
        {
            await Record("schedule:reminder", json, null, null, "Skipped", "No recipients in payload", ct);
            return;
        }

        foreach (var r in payload.Recipients)
        {
            if (string.IsNullOrWhiteSpace(r.Email))
            {
                await Record("schedule:reminder", json, r.Email, null, "Skipped", "Missing email", ct);
                continue;
            }

            var subject = r.Role == "Student"
                ? $"[Reminder] Project Review – {r.GroupName}"
                : $"[Reminder] Review Session on {payload.Date}";

            var body = r.Role == "Student"
                ? $"<p>Dear {r.Name},</p><p>Your group <b>{r.GroupName}</b> has a review on <b>{payload.Date}</b> in room <b>{payload.Room}</b>.</p>"
                : $"<p>Dear {r.Name},</p><p>You have a review on <b>{payload.Date}</b> in room <b>{payload.Room}</b>.</p>";

            try
            {
                await _email.SendAsync(r.Email!, subject, body);
                await Record("schedule:reminder", json, r.Email, subject, "Sent", null, ct);
            }
            catch (Exception ex)
            {
                await Record("schedule:reminder", json, r.Email, subject, "Failed", ex.Message, ct);
            }
        }
    }

    private async Task HandlePublishedAsync(string json, CancellationToken ct)
    {
        PublishedPayload? payload;
        try { payload = JsonSerializer.Deserialize<PublishedPayload>(json, JsonOpts); }
        catch (Exception ex)
        {
            await Record("schedule:published", json, null, null, "Failed", $"Bad payload: {ex.Message}", ct);
            return;
        }

        if (payload?.Recipients is null || payload.Recipients.Count == 0)
        {
            await Record("schedule:published", json, null, null, "Skipped", "No recipients in payload", ct);
            return;
        }

        var roundName = payload.ReviewRoundName;
        foreach (var r in payload.Recipients)
        {
            if (string.IsNullOrWhiteSpace(r.Email))
            {
                await Record("schedule:published", json, r.Email, null, "Skipped", "Missing email", ct);
                continue;
            }

            var subject = $"[Published] Review schedule for {roundName}";
            var session = $"<b>{r.Date}</b> in room <b>{r.Room}</b>";
            var body = r.Role == "Student"
                ? $"<p>Dear {r.Name},</p><p>The review schedule for <b>{roundName}</b> has been published. Your group <b>{r.GroupName}</b> has a review on {session}.</p>"
                : $"<p>Dear {r.Name},</p><p>The review schedule for <b>{roundName}</b> has been published. You have a review on {session}.</p>";

            try
            {
                await _email.SendAsync(r.Email!, subject, body);
                await Record("schedule:published", json, r.Email, subject, "Sent", null, ct);
            }
            catch (Exception ex)
            {
                await Record("schedule:published", json, r.Email, subject, "Failed", ex.Message, ct);
            }
        }
    }

    private Task LogOnlyAsync(string channel, string json, CancellationToken ct)
        => Record(channel, json, null, null, "Skipped", "Informational event — no email", ct);

    private async Task Record(string channel, string json, string? email, string? subject,
        string status, string? error, CancellationToken ct)
    {
        _db.NotificationLogs.Add(new NotificationLog
        {
            Channel = channel,
            EventPayload = json,
            RecipientEmail = email,
            Subject = subject,
            Status = status,
            ErrorMessage = error
        });
        await _db.SaveChangesAsync(ct);
    }

    // ── Payload contract (matches the anonymous objects published by the API) ──
    private sealed class ReminderPayload
    {
        public Guid ScheduleId { get; set; }
        public string Date { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public List<Recipient> Recipients { get; set; } = new();
    }

    private sealed class Recipient
    {
        public string? Email { get; set; }
        public string? Name { get; set; }
        public string? Role { get; set; }
        public string? GroupName { get; set; }
    }

    private sealed class PublishedPayload
    {
        public Guid ReviewRoundId { get; set; }
        public string ReviewRoundName { get; set; } = string.Empty;
        public int PublishedSchedules { get; set; }
        public List<PublishedRecipient> Recipients { get; set; } = new();
    }

    private sealed class PublishedRecipient
    {
        public string? Email { get; set; }
        public string? Name { get; set; }
        public string? Role { get; set; }
        public string Date { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string? GroupName { get; set; }
    }
}
