using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectReviewScheduling.NotificationService.Data;

namespace ProjectReviewScheduling.NotificationService.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly NotificationDbContext _db;
    public NotificationsController(NotificationDbContext db) => _db = db;

    // History with optional channel/status filters + paging.
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? channel,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var query = _db.NotificationLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(channel)) query = query.Where(x => x.Channel == channel);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    // Aggregated counts by channel + status.
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var byChannel = await _db.NotificationLogs
            .GroupBy(x => x.Channel)
            .Select(g => new { channel = g.Key, count = g.Count() })
            .ToListAsync();

        var byStatus = await _db.NotificationLogs
            .GroupBy(x => x.Status)
            .Select(g => new { status = g.Key, count = g.Count() })
            .ToListAsync();

        return Ok(new { total = await _db.NotificationLogs.CountAsync(), byChannel, byStatus });
    }
}

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "healthy", service = "NotificationService" });
}
