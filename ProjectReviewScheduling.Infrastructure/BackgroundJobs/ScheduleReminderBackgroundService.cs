using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var job = scope.ServiceProvider.GetRequiredService<IScheduleReminderJob>();
                    await job.RunAsync("scheduled", stoppingToken);
                }
                catch (Exception ex) { _logger.LogError(ex, "[BackgroundJob] Error during job execution."); }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
