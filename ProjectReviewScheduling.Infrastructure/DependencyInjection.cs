using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectReviewScheduling.Application.Common.Interfaces;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Interfaces;
using ProjectReviewScheduling.Infrastructure.BackgroundJobs;
using ProjectReviewScheduling.Infrastructure.Data;
using ProjectReviewScheduling.Infrastructure.Email;
using ProjectReviewScheduling.Infrastructure.Messaging;
using ProjectReviewScheduling.Infrastructure.Monitoring;
using ProjectReviewScheduling.Infrastructure.Repositories;
using ProjectReviewScheduling.Infrastructure.Services;
using StackExchange.Redis;

namespace ProjectReviewScheduling.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 6;
            options.User.RequireUniqueEmail = true;
        })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<ISchedulingService, SchedulingService>();
        services.AddScoped<IEmailService, EmailService>();

        // Redis Message Broker
        var redisConn = configuration.GetConnectionString("Redis") ?? "localhost:6379";

        var redisOptions = ConfigurationOptions.Parse(redisConn);
        redisOptions.AbortOnConnectFail = false;   // kh�ng crash app n?u Redis ch?a s?n s�ng l�c startup
        redisOptions.ConnectRetry = 5;             // t? retry k?t n?i
        redisOptions.ConnectTimeout = 5000;

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger("Redis");
            try
            {
                return ConnectionMultiplexer.Connect(redisOptions);
            }
            catch (RedisConnectionException ex)
            {
                logger.LogWarning(ex, "Could not connect to Redis at startup. Will retry in background.");
                return ConnectionMultiplexer.Connect(redisOptions);
            }
        });

        services.AddScoped<IMessagePublisher, RedisMessagePublisher>();
        services.AddHostedService<RedisMessageConsumerService>();

        // System monitoring (in-memory event buffer + last job status), shared singleton
        services.AddSingleton<ISystemMonitor, InMemorySystemMonitor>();

        // Background Job + on-demand runnable job
        services.AddScoped<IScheduleReminderJob, ScheduleReminderJob>();
        services.AddHostedService<ScheduleReminderBackgroundService>();

        return services;
    }
}