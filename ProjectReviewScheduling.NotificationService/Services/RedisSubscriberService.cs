using StackExchange.Redis;

namespace ProjectReviewScheduling.NotificationService.Services;

// Subscribes to the schedule:* channels on Redis and dispatches each message to a
// scoped NotificationProcessor. This is the consumer half of the message broker.
public class RedisSubscriberService : BackgroundService
{
    private static readonly string[] Channels =
    {
        "schedule:generated", "schedule:published",
        "schedule:reminder",  "schedule:completed"
    };

    private readonly IConnectionMultiplexer _redis;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RedisSubscriberService> _logger;

    public RedisSubscriberService(
        IConnectionMultiplexer redis,
        IServiceScopeFactory scopeFactory,
        ILogger<RedisSubscriberService> logger)
    {
        _redis = redis;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var sub = _redis.GetSubscriber();

        foreach (var channel in Channels)
        {
            await sub.SubscribeAsync(RedisChannel.Literal(channel), (ch, value) =>
            {
                // Fire-and-forget per message; each gets its own DI scope.
                _ = DispatchAsync(ch.ToString(), value.ToString() ?? string.Empty);
            });
            _logger.LogInformation("[Notif] Subscribed to {Channel}", channel);
        }

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task DispatchAsync(string channel, string json)
    {
        try
        {
            _logger.LogInformation("[Notif] Received {Channel}: {Payload}", channel, json);
            using var scope = _scopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<NotificationProcessor>();
            await processor.HandleAsync(channel, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Notif] Error handling {Channel}", channel);
        }
    }
}
