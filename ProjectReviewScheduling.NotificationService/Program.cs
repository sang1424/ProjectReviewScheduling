using Microsoft.EntityFrameworkCore;
using ProjectReviewScheduling.NotificationService.Data;
using ProjectReviewScheduling.NotificationService.Services;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(o => o.AddPolicy("Default",
    p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

// Own database (database-per-service)
builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("NotificationDb")));

// Redis connection (resilient to Redis not being ready at startup)
var redisConn = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
var redisOptions = ConfigurationOptions.Parse(redisConn);
redisOptions.AbortOnConnectFail = false;
redisOptions.ConnectRetry = 5;
redisOptions.ConnectTimeout = 5000;
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisOptions));

builder.Services.AddScoped<IEmailSender, EmailSender>();
builder.Services.AddScoped<NotificationProcessor>();
builder.Services.AddHostedService<RedisSubscriberService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("Default");
app.MapControllers();

// Create the notification database/table on startup (single-table schema, no migrations).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
    db.Database.EnsureCreated();
}

app.Run();
