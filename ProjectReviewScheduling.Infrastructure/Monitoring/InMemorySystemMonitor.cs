using System.Collections.Concurrent;
using ProjectReviewScheduling.Application.Common.Interfaces;

namespace ProjectReviewScheduling.Infrastructure.Monitoring;

// Bounded in-memory event buffer shared across the app (singleton). Keeps the
// most recent events so the /monitoring page can poll them over HTTP.
public class InMemorySystemMonitor : ISystemMonitor
{
    private const int Capacity = 200;
    private readonly ConcurrentQueue<SystemEvent> _events = new();

    public JobRunResult? LastJobRun { get; set; }

    public void Record(string source, string channel, string message)
    {
        _events.Enqueue(new SystemEvent(DateTime.UtcNow, source, channel, message));
        while (_events.Count > Capacity && _events.TryDequeue(out _)) { }
    }

    public IReadOnlyList<SystemEvent> RecentEvents(int count = 100)
        => _events.Reverse().Take(count).ToList();
}
