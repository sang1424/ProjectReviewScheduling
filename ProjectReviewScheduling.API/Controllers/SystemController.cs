using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Application.Common.Interfaces;
using StackExchange.Redis;

namespace ProjectReviewScheduling.API.Controllers;

// Monitoring and operations endpoints for the /monitoring page.
// The browser cannot subscribe to Redis directly, so the API exposes the
// captured event buffer, the background-job status, and a manual job trigger
// over HTTP for the frontend to poll.
[ApiController]
[Route("api/system")]
[Authorize]
public class SystemController : ControllerBase
{
    private readonly ISystemMonitor _monitor;
    private readonly IConnectionMultiplexer _redis;

    public SystemController(ISystemMonitor monitor, IConnectionMultiplexer redis)
    {
        _monitor = monitor;
        _redis = redis;
    }

    // Recent Redis events and background-job log lines, newest first.
    [HttpGet("events")]
    public IActionResult GetEvents([FromQuery] int count = 100)
    {
        var events = _monitor.RecentEvents(count);
        var response = ApiResponse<IReadOnlyList<SystemEvent>>.Ok(events);

        return Ok(response);
    }

    // Redis connection state and the latest background-job run summary.
    [HttpGet("status")]
    public IActionResult GetStatus()
    {
        var recentEvents = _monitor.RecentEvents(int.MaxValue);
        var status = new
        {
            RedisConnected = _redis.IsConnected,
            LastJobRun = _monitor.LastJobRun,
            EventCount = recentEvents.Count
        };

        var response = ApiResponse<object>.Ok(status);

        return Ok(response);
    }

    // Manually run the reminder background job immediately instead of waiting.
    [HttpPost("trigger-job")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> TriggerJob([FromServices] IScheduleReminderJob job, CancellationToken ct)
    {
        var result = await job.RunAsync("manual", ct);
        var response = ApiResponse<JobRunResult>.Ok(result, "Background job executed.");

        return Ok(response);
    }
}
