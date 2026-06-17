using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProjectReviewScheduling.Domain.Entities;

namespace ProjectReviewScheduling.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Lecturer> Lecturers => Set<Lecturer>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<ProjectGroup> ProjectGroups => Set<ProjectGroup>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<GroupSupervisor> GroupSupervisors => Set<GroupSupervisor>();
    public DbSet<ReviewRound> ReviewRounds => Set<ReviewRound>();
    public DbSet<ReviewSlot> ReviewSlots => Set<ReviewSlot>();
    public DbSet<LecturerInvitation> LecturerInvitations => Set<LecturerInvitation>();
    public DbSet<LecturerAvailability> LecturerAvailabilities => Set<LecturerAvailability>();
    public DbSet<GroupAvailability> GroupAvailabilities => Set<GroupAvailability>();
    public DbSet<LecturerPreference> LecturerPreferences => Set<LecturerPreference>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<ReviewSchedule> ReviewSchedules => Set<ReviewSchedule>();
    public DbSet<ReviewScheduleLecturer> ReviewScheduleLecturers => Set<ReviewScheduleLecturer>();
    public DbSet<ReviewScheduleGroup> ReviewScheduleGroups => Set<ReviewScheduleGroup>();
    public DbSet<ReviewFeedback> ReviewFeedbacks => Set<ReviewFeedback>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
