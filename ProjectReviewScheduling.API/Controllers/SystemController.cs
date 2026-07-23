using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Application.Common.Interfaces;
using StackExchange.Redis;

namespace ProjectReviewScheduling.API.Controllers;

// Monitoring & ops endpoints for the /monitoring page. The browser cannot
// subscribe to Redis directly, so the API exposes the captured event buffer,
// the background-job status, and a manual job trigger over HTTP (polled by FE).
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

    // Recent Redis events + background-job log lines, newest first.
    [HttpGet("events")]
    public IActionResult GetEvents([FromQuery] int count = 100)
        => Ok(ApiResponse<IReadOnlyList<SystemEvent>>.Ok(_monitor.RecentEvents(count)));

    // Redis connection state + last background-job run summary.
    [HttpGet("status")]
    public IActionResult GetStatus()
    {
        var status = new
        {
            RedisConnected = _redis.IsConnected,
            LastJobRun = _monitor.LastJobRun,
            EventCount = _monitor.RecentEvents(int.MaxValue).Count
        };
        return Ok(ApiResponse<object>.Ok(status));
    }

    // Manually run the reminder background job now (instead of waiting 1 hour).
    [HttpPost("trigger-job")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> TriggerJob([FromServices] IScheduleReminderJob job, CancellationToken ct)
    {
        var result = await job.RunAsync("manual", ct);
        return Ok(ApiResponse<JobRunResult>.Ok(result, "Background job executed."));
    }
}
