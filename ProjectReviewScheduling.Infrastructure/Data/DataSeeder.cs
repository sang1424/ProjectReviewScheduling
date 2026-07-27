using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Enums;

namespace ProjectReviewScheduling.Infrastructure.Data;

/// <summary>
/// Seeds sample data for development/testing.
/// Call DataSeeder.SeedAsync(scope) in Program.cs after db.Database.Migrate().
/// </summary>
public static class DataSeeder
{
    private const string DefaultPasswordModerator = "Moderator@123";
    private const string DefaultPasswordLecturer = "Lecturer@123";
    private const string DefaultPasswordStudent = "Student@123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in new[] { "Moderator", "Lecturer", "Student" })
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var lecturerEntities = await SeedUsersAsync(db, userManager);

        // Sample rounds/groups only on a fresh database
        if (await db.ReviewRounds.AnyAsync()) return;

        await SeedSampleDataAsync(db, lecturerEntities);
    }

    private static async Task<List<Lecturer>> SeedUsersAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        // --- 10 Moderators ---
        var moderatorInfos = new[]
        {
            ("moderator@university.edu",  "Dr. Nguyen Van An"),
            ("moderator02@university.edu", "Dr. Tran Thi Binh"),
            ("moderator03@university.edu", "Dr. Le Van Cuong"),
            ("moderator04@university.edu", "Dr. Pham Thi Dung"),
            ("moderator05@university.edu", "Dr. Hoang Van Em"),
            ("moderator06@university.edu", "Dr. Vo Thi Phuong"),
            ("moderator07@university.edu", "Dr. Dang Van Giang"),
            ("moderator08@university.edu", "Dr. Bui Thi Hoa"),
            ("moderator09@university.edu", "Dr. Nguyen Van Khoa"),
            ("moderator10@university.edu", "Dr. Tran Thi Lan"),
        };

        foreach (var (email, name) in moderatorInfos)
        {
            await CreateUser(userManager, new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = name,
                Role = UserRole.Moderator,
                EmailConfirmed = true
            }, DefaultPasswordModerator, "Moderator");
        }

        // --- 10 Lecturers ---
        var departments = new[]
        {
            "Software Engineering", "Computer Science", "Information Systems",
            "Data Science", "Cybersecurity", "Artificial Intelligence",
            "Network Engineering", "Game Development", "Business IT", "Multimedia"
        };

        var lecturerNames = new[]
        {
            "Tran Thi Bich", "Le Van Cuong", "Pham Minh Duc", "Hoang Thi Lan",
            "Nguyen Quoc Hung", "Vo Thanh Kiet", "Bui Phuong Linh", "Dang Minh Long",
            "Nguyen Thi My", "Tran Van Phuc"
        };

        var lecturerEntities = new List<Lecturer>();
        for (var i = 0; i < 10; i++)
        {
            var email = $"lecturer{i + 1}@university.edu";
            var user = await CreateUser(userManager, new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = lecturerNames[i],
                Role = UserRole.Lecturer,
                EmailConfirmed = true
            }, DefaultPasswordLecturer, "Lecturer");

            var existing = await db.Lecturers.FirstOrDefaultAsync(l => l.UserId == user.Id);
            if (existing is not null)
            {
                lecturerEntities.Add(existing);
                continue;
            }

            var lecturer = new Lecturer { UserId = user.Id, Department = departments[i] };
            db.Lecturers.Add(lecturer);
            lecturerEntities.Add(lecturer);
        }
        await db.SaveChangesAsync();

        // --- 10 Students ---
        var studentNames = new[]
        {
            "Vo Thanh An", "Bui Phuong Anh", "Dang Minh Chau", "Nguyen Huu Dung",
            "Tran Ngoc Em", "Le Thanh Giang", "Pham Quoc Huy", "Hoang Kim Lien",
            "Vu Thi Mai", "Do Xuan Nam"
        };

        var studentEntities = new List<Student>();
        for (var i = 0; i < 10; i++)
        {
            var email = $"student{i + 1:D2}@university.edu";
            var user = await CreateUser(userManager, new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = studentNames[i],
                Role = UserRole.Student,
                EmailConfirmed = true
            }, DefaultPasswordStudent, "Student");

            var existing = await db.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (existing is not null)
            {
                studentEntities.Add(existing);
                continue;
            }

            var student = new Student { UserId = user.Id, StudentCode = $"SE{i + 1:D3}" };
            db.Students.Add(student);
            studentEntities.Add(student);
        }
        await db.SaveChangesAsync();

        return lecturerEntities;
    }

    private static async Task SeedSampleDataAsync(
        ApplicationDbContext db,
        List<Lecturer> lecturerEntities)
    {
        var studentEntities = await db.Students.OrderBy(s => s.StudentCode).ToListAsync();

        // ------------------------------------------------------------------ //
        // ROOMS
        // ------------------------------------------------------------------ //
        db.Rooms.AddRange(
            new Room { Name = "A101", Capacity = 30 },
            new Room { Name = "A102", Capacity = 30 },
            new Room { Name = "B201", Capacity = 20 });
        await db.SaveChangesAsync();

        // ------------------------------------------------------------------ //
        // PROJECT GROUPS (5 groups, 2 students each)
        // ------------------------------------------------------------------ //
        var groupInfos = new[]
        {
            ("Group 01", "Smart Campus Management System"),
            ("Group 02", "AI-based Exam Proctoring"),
            ("Group 03", "E-Learning Recommendation Engine"),
            ("Group 04", "Hospital Appointment Booking"),
            ("Group 05", "Food Delivery Tracking App"),
        };

        var groups = new List<ProjectGroup>();
        foreach (var (gName, title) in groupInfos)
        {
            var g = new ProjectGroup
            {
                Name = gName,
                ProjectTitle = title,
                Semester = "HK1_2025"
            };
            db.ProjectGroups.Add(g);
            groups.Add(g);
        }
        await db.SaveChangesAsync();

        for (var i = 0; i < groups.Count; i++)
        {
            db.GroupMembers.Add(new GroupMember
            {
                GroupId = groups[i].Id,
                StudentId = studentEntities[i * 2].Id,
                IsLeader = true
            });
            db.GroupMembers.Add(new GroupMember
            {
                GroupId = groups[i].Id,
                StudentId = studentEntities[i * 2 + 1].Id,
                IsLeader = false
            });
        }
        await db.SaveChangesAsync();

        // SC-01: lecturer[i] supervises group[i]
        for (var i = 0; i < groups.Count; i++)
        {
            db.GroupSupervisors.Add(new GroupSupervisor
            {
                GroupId = groups[i].Id,
                LecturerId = lecturerEntities[i].Id
            });
        }
        await db.SaveChangesAsync();

        // ------------------------------------------------------------------ //
        // REVIEW ROUND 1
        // ------------------------------------------------------------------ //
        var round1 = new ReviewRound
        {
            Name = "Review Round 1",
            Semester = "HK1_2025",
            RegistrationStartDate = DateTime.UtcNow.AddDays(-7),
            RegistrationEndDate = DateTime.UtcNow.AddDays(7),
            Status = ReviewRoundStatus.RegistrationOpen,
            MaxGroupsPerSlot = 3,
            RequiredLecturersPerSlot = 2
        };
        db.ReviewRounds.Add(round1);
        await db.SaveChangesAsync();

        var baseDate = DateTime.UtcNow.Date.AddDays(3);
        var slots = new[]
        {
            new ReviewSlot { ReviewRoundId = round1.Id, Date = baseDate, StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(10, 0, 0) },
            new ReviewSlot { ReviewRoundId = round1.Id, Date = baseDate, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
            new ReviewSlot { ReviewRoundId = round1.Id, Date = baseDate.AddDays(1), StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(10, 0, 0) },
        };
        db.ReviewSlots.AddRange(slots);
        await db.SaveChangesAsync();

        // All 10 lecturers invited + accepted
        foreach (var lect in lecturerEntities)
        {
            db.LecturerInvitations.Add(new LecturerInvitation
            {
                ReviewRoundId = round1.Id,
                LecturerId = lect.Id,
                Status = InvitationStatus.Accepted,
                RespondedAt = DateTime.UtcNow.AddDays(-3)
            });
        }
        await db.SaveChangesAsync();

        // Lecturer availability — spread across 10 lecturers / 3 slots
        var lectAvailability = new (int lIdx, int sIdx)[]
        {
            (0, 0), (0, 1),
            (1, 0), (1, 1),
            (2, 0), (2, 1),
            (3, 1), (3, 2),
            (4, 1), (4, 2),
            (5, 0), (5, 2),
            (6, 0), (6, 1),
            (7, 1), (7, 2),
            (8, 0), (8, 2),
            (9, 1), (9, 2),
        };
        foreach (var (li, si) in lectAvailability)
        {
            db.LecturerAvailabilities.Add(new LecturerAvailability
            {
                LecturerId = lecturerEntities[li].Id,
                ReviewSlotId = slots[si].Id
            });
        }
        await db.SaveChangesAsync();

        foreach (var g in groups)
        {
            db.GroupAvailabilities.Add(new GroupAvailability { GroupId = g.Id, ReviewSlotId = slots[0].Id });
            db.GroupAvailabilities.Add(new GroupAvailability { GroupId = g.Id, ReviewSlotId = slots[1].Id });
        }
        await db.SaveChangesAsync();

        // Compatibility scores for all lecturer pairs (SO-01)
        for (var a = 0; a < lecturerEntities.Count; a++)
        {
            for (var b = a + 1; b < lecturerEntities.Count; b++)
            {
                var score = 10 - (b - a) / 2;
                if (score < 5) score = 5;

                db.LecturerPreferences.Add(new LecturerPreference
                {
                    ReviewRoundId = round1.Id,
                    LecturerAId = lecturerEntities[a].Id,
                    LecturerBId = lecturerEntities[b].Id,
                    CompatibilityScore = score
                });
            }
        }
        await db.SaveChangesAsync();

        // ------------------------------------------------------------------ //
        // REVIEW ROUND 2 (Draft)
        // ------------------------------------------------------------------ //
        db.ReviewRounds.Add(new ReviewRound
        {
            Name = "Review Round 2",
            Semester = "HK1_2025",
            RegistrationStartDate = DateTime.UtcNow.AddDays(14),
            RegistrationEndDate = DateTime.UtcNow.AddDays(21),
            Status = ReviewRoundStatus.Draft,
            MaxGroupsPerSlot = 3,
            RequiredLecturersPerSlot = 3
        });
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> CreateUser(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string password,
        string role)
    {
        var existing = await userManager.FindByEmailAsync(user.Email!);
        if (existing is not null) return existing;

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new Exception($"Failed to create user {user.Email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");

        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
