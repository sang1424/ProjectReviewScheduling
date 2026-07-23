namespace ProjectReviewScheduling.NotificationService.Models;

// One row per email the service attempted to send (or deliberately skipped),
// driven by a Redis event. This is the NotificationService's own data.
public class NotificationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Channel { get; set; } = string.Empty;       // e.g. "schedule:reminder"
    public string EventPayload { get; set; } = string.Empty;  // raw JSON received from Redis
    public string? RecipientEmail { get; set; }
    public string? Subject { get; set; }
    public string Status { get; set; } = string.Empty;        // Sent / Failed / Skipped
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
