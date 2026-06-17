using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectReviewScheduling.Domain.Entities;

namespace ProjectReviewScheduling.Infrastructure.Data.Configurations;

public class LecturerConfiguration : IEntityTypeConfiguration<Lecturer>
{
    public void Configure(EntityTypeBuilder<Lecturer> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasOne(x => x.User).WithOne(x => x.Lecturer)
            .HasForeignKey<Lecturer>(x => x.UserId);
        builder.Property(x => x.Department).HasMaxLength(200);
    }
}

public class ProjectGroupConfiguration : IEntityTypeConfiguration<ProjectGroup>
{
    public void Configure(EntityTypeBuilder<ProjectGroup> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ProjectTitle).HasMaxLength(500);
        builder.Property(x => x.Semester).HasMaxLength(50).IsRequired();
    }
}

public class ReviewRoundConfiguration : IEntityTypeConfiguration<ReviewRound>
{
    public void Configure(EntityTypeBuilder<ReviewRound> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Semester).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>();
    }
}

public class LecturerPreferenceConfiguration : IEntityTypeConfiguration<LecturerPreference>
{
    public void Configure(EntityTypeBuilder<LecturerPreference> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasOne(x => x.LecturerA).WithMany(x => x.PreferencesAsA)
            .HasForeignKey(x => x.LecturerAId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LecturerB).WithMany(x => x.PreferencesAsB)
            .HasForeignKey(x => x.LecturerBId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ReviewRoundId, x.LecturerAId, x.LecturerBId }).IsUnique();
    }
}

public class LecturerInvitationConfiguration : IEntityTypeConfiguration<LecturerInvitation>
{
    public void Configure(EntityTypeBuilder<LecturerInvitation> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>();
        builder.HasIndex(x => new { x.ReviewRoundId, x.LecturerId }).IsUnique();
    }
}
