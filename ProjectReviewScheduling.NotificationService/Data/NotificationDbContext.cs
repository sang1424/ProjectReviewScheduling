using Microsoft.EntityFrameworkCore;
using ProjectReviewScheduling.NotificationService.Models;

namespace ProjectReviewScheduling.NotificationService.Data;

public class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options) { }

    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotificationLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Channel).HasMaxLength(100);
            e.Property(x => x.RecipientEmail).HasMaxLength(200);
            e.Property(x => x.Subject).HasMaxLength(500);
            e.Property(x => x.Status).HasMaxLength(50);
            e.HasIndex(x => x.Channel);
            e.HasIndex(x => x.CreatedAt);
        });
    }
}
