using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectReviewScheduling.Application.Common.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using StackExchange.Redis;

namespace ProjectReviewScheduling.Infrastructure.Messaging
{
    public class RedisMessagePublisher : IMessagePublisher
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly ILogger<RedisMessagePublisher> _logger;

        public RedisMessagePublisher(IConnectionMultiplexer redis, ILogger<RedisMessagePublisher> logger)
        {
            _redis = redis;
            _logger = logger;
        }

        public async Task PublishAsync<T>(string channel, T message)
        {
            var sub = _redis.GetSubscriber();
            var json = JsonSerializer.Serialize(message);
            await sub.PublishAsync(RedisChannel.Literal(channel), json);
            _logger.LogInformation("[Redis:Publish] Channel={Channel} Payload={Payload}", channel, json);
        }
    }

    // CONSUMER
    public class RedisMessageConsumerService : BackgroundService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly ILogger<RedisMessageConsumerService> _logger;

        private static readonly string[] Channels =
        {
        "schedule:generated", "schedule:published",
        "schedule:reminder",  "schedule:completed"
    };

        public RedisMessageConsumerService(IConnectionMultiplexer redis, ILogger<RedisMessageConsumerService> logger)
        {
            _redis = redis;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var sub = _redis.GetSubscriber();

            foreach (var channel in Channels)
            {
                await sub.SubscribeAsync(RedisChannel.Literal(channel), (ch, value) =>
                {
                    _logger.LogInformation("[Redis:Consume] Channel={Channel} Message={Message}",
                        ch.ToString(), value.ToString());
                    HandleMessage(ch.ToString(), value.ToString()!);
                });
                _logger.LogInformation("[Redis:Consumer] Subscribed to {Channel}", channel);
            }

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        private void HandleMessage(string channel, string json)
        {
            switch (channel)
            {
                case "schedule:generated":
                    _logger.LogInformation("[Redis:Handler] Schedule generated — processing notifications...");
                    break;
                case "schedule:published":
                    _logger.LogInformation("[Redis:Handler] Schedule published — notifying participants...");
                    break;
                case "schedule:reminder":
                    _logger.LogInformation("[Redis:Handler] Reminder event received — dispatching...");
                    break;
                case "schedule:completed":
                    _logger.LogInformation("[Redis:Handler] Review completed — updating stats...");
                    break;
            }
        }
    }
}
