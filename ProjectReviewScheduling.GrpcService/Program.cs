using Microsoft.EntityFrameworkCore;
using ProjectReviewScheduling.GrpcService.Services;
using ProjectReviewScheduling.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc(o => o.EnableDetailedErrors = builder.Environment.IsDevelopment());
builder.Services.AddDbContext<ApplicationDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();
app.MapGrpcService<ReviewReportGrpcService>();
app.MapGet("/", () => "gRPC service running.");
app.Run();