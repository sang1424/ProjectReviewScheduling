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
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Ensure roles exist
        foreach (var role in new[] { "Moderator", "Lecturer", "Student" })
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        // Only seed once
        if (await db.ReviewRounds.AnyAsync()) return;

        // ------------------------------------------------------------------ //
        // 1. USERS
        // ------------------------------------------------------------------ //

        var moderatorUser = await CreateUser(userManager, new ApplicationUser
        {
            UserName = "moderator@university.edu",
            Email = "moderator@university.edu",
            FullName = "Dr. Nguyen Van An",
            Role = UserRole.Moderator,
            EmailConfirmed = true
        }, "Moderator@123", "Moderator");

        // --- Lecturers ---
        var lecturerUsers = new[]
        {
            ("lecturer1@university.edu", "Tran Thi Bich",    "Software Engineering"),
            ("lecturer2@university.edu", "Le Van Cuong",     "Computer Science"),
            ("lecturer3@university.edu", "Pham Minh Duc",    "Information Systems"),
            ("lecturer4@university.edu", "Hoang Thi Lan",    "Data Science"),
            ("lecturer5@university.edu", "Nguyen Quoc Hung", "Cybersecurity"),
        };

        var lecturerEntities = new List<Lecturer>();
        foreach (var (email, name, dept) in lecturerUsers)
        {
            var user = await CreateUser(userManager, new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = name,
                Role = UserRole.Lecturer,
                EmailConfirmed = true
            }, "Lecturer@123", "Lecturer");

            var lecturer = new Lecturer { UserId = user.Id, Department = dept };
            db.Lecturers.Add(lecturer);
            lecturerEntities.Add(lecturer);
        }
        await db.SaveChangesAsync();

        // --- Students (10 students → 5 groups of 2) ---
        var studentInfos = new[]
        {
            ("student01@university.edu", "Vo Thanh An",       "SE001"),
            ("student02@university.edu", "Bui Phuong Anh",    "SE002"),
            ("student03@university.edu", "Dang Minh Chau",    "SE003"),
            ("student04@university.edu", "Nguyen Huu Dung",   "SE004"),
            ("student05@university.edu", "Tran Ngoc Em",      "SE005"),
            ("student06@university.edu", "Le Thanh Giang",    "SE006"),
            ("student07@university.edu", "Pham Quoc Huy",     "SE007"),
            ("student08@university.edu", "Hoang Kim Lien",    "SE008"),
            ("student09@university.edu", "Vu Thi Mai",        "SE009"),
            ("student10@university.edu", "Do Xuan Nam",       "SE010"),
        };

        var studentEntities = new List<Student>();
        foreach (var (email, name, code) in studentInfos)
        {
            var user = await CreateUser(userManager, new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = name,
                Role = UserRole.Student,
                EmailConfirmed = true
            }, "Student@123", "Student");

            var student = new Student { UserId = user.Id, StudentCode = code };
            db.Students.Add(student);
            studentEntities.Add(student);
        }
        await db.SaveChangesAsync();

        // ------------------------------------------------------------------ //
        // 2. ROOMS
        // ------------------------------------------------------------------ //
        var rooms = new[]
        {
            new Room { Name = "A101", Capacity = 30 },
            new Room { Name = "A102", Capacity = 30 },
            new Room { Name = "B201", Capacity = 20 },
        };
        db.Rooms.AddRange(rooms);
        await db.SaveChangesAsync();

        // ------------------------------------------------------------------ //
        // 3. PROJECT GROUPS (5 groups)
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
        for (int i = 0; i < groupInfos.Length; i++)
        {
            var (gName, title) = groupInfos[i];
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

        // Add 2 members per group; first member is leader
        for (int i = 0; i < groups.Count; i++)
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

        // Supervisor assignments (lecturer[i] supervises group[i], no supervisor conflict on others)
        // SC-01: lecturer 0 → group 0, lecturer 1 → group 1, etc.
        for (int i = 0; i < groups.Count; i++)
        {
            db.GroupSupervisors.Add(new GroupSupervisor
            {
                GroupId = groups[i].Id,
                LecturerId = lecturerEntities[i].Id
            });
        }
        await db.SaveChangesAsync();

        // ------------------------------------------------------------------ //
        // 4. REVIEW ROUND 1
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

        // --- Slots: 3 slots on different mornings ---
        var baseDate = DateTime.UtcNow.Date.AddDays(3);
        var slots = new[]
        {
            new ReviewSlot { ReviewRoundId = round1.Id, Date = baseDate,        StartTime = new TimeSpan(8, 0, 0),  EndTime = new TimeSpan(10, 0, 0) },
            new ReviewSlot { ReviewRoundId = round1.Id, Date = baseDate,        StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
            new ReviewSlot { ReviewRoundId = round1.Id, Date = baseDate.AddDays(1), StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(10, 0, 0) },
        };
        db.ReviewSlots.AddRange(slots);
        await db.SaveChangesAsync();

        // --- Lecturer Invitations (all 5 lecturers invited + accepted) ---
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

        // --- Lecturer Availability ---
        // lect[0..3] available slot 0+1, lect[4] available slot 1+2
        var lectAvailability = new (int lIdx, int sIdx)[]
        {
            (0,0),(0,1),
            (1,0),(1,1),
            (2,0),(2,1),
            (3,1),(3,2),
            (4,1),(4,2),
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

        // --- Group Availability ---
        // All 5 groups available for slot 0 and slot 1
        foreach (var g in groups)
        {
            db.GroupAvailabilities.Add(new GroupAvailability { GroupId = g.Id, ReviewSlotId = slots[0].Id });
            db.GroupAvailabilities.Add(new GroupAvailability { GroupId = g.Id, ReviewSlotId = slots[1].Id });
        }
        await db.SaveChangesAsync();

        // --- Lecturer Compatibility Scores (SO-01) ---
        var compatPairs = new (int a, int b, int score)[]
        {
            (0,1,10), (0,2,8), (0,3,6), (0,4,5),
            (1,2,9),  (1,3,7), (1,4,6),
            (2,3,8),  (2,4,7),
            (3,4,9),
        };
        foreach (var (a, b, score) in compatPairs)
        {
            db.LecturerPreferences.Add(new LecturerPreference
            {
                ReviewRoundId = round1.Id,
                LecturerAId = lecturerEntities[a].Id,
                LecturerBId = lecturerEntities[b].Id,
                CompatibilityScore = score
            });
        }
        await db.SaveChangesAsync();

        // ------------------------------------------------------------------ //
        // 5. REVIEW ROUND 2 (Draft — chưa mở đăng ký)
        // ------------------------------------------------------------------ //
        var round2 = new ReviewRound
        {
            Name = "Review Round 2",
            Semester = "HK1_2025",
            RegistrationStartDate = DateTime.UtcNow.AddDays(14),
            RegistrationEndDate = DateTime.UtcNow.AddDays(21),
            Status = ReviewRoundStatus.Draft,
            MaxGroupsPerSlot = 3,
            RequiredLecturersPerSlot = 3
        };
        db.ReviewRounds.Add(round2);
        await db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ //
    // Helper
    // ------------------------------------------------------------------ //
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