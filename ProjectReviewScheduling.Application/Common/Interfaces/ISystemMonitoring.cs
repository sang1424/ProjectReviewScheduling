namespace ProjectReviewScheduling.Application.Common.Interfaces;

// A single monitoring event captured in-memory so the API can surface it to the
// monitoring UI (browsers cannot subscribe to Redis directly).
public record SystemEvent(DateTime Timestamp, string Source, string Channel, string Message);

// Result of one background-job cycle, returned by a manual trigger and kept as
// the "last run" status.
public record JobRunResult(int SchedulesProcessed, int RemindersSent, int StaleCleaned, DateTime RanAt);

// In-memory ring buffer of recent events + last background-job status.
// Registered as a singleton so the Redis consumer, the background job and the
// controllers all share the same instance.
public interface ISystemMonitor
{
    void Record(string source, string channel, string message);
    IReadOnlyList<SystemEvent> RecentEvents(int count = 100);
    JobRunResult? LastJobRun { get; set; }
}

// The reminder job logic, runnable on demand (manual trigger) as well as on the
// scheduled interval.
public interface IScheduleReminderJob
{
    Task<JobRunResult> RunAsync(string trigger, CancellationToken ct = default);
}
