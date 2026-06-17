using ProjectReviewScheduling.Domain.Common;

namespace ProjectReviewScheduling.Domain.Entities;

public class Student : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string StudentCode { get; set; } = string.Empty;

    public ICollection<GroupMember> GroupMemberships { get; set; } = [];
}

public class ProjectGroup : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string ProjectTitle { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;

    public ICollection<GroupMember> Members { get; set; } = [];
    public ICollection<GroupSupervisor> Supervisors { get; set; } = [];
    public ICollection<GroupAvailability> Availabilities { get; set; } = [];
    public ICollection<ReviewScheduleGroup> ScheduleAssignments { get; set; } = [];
}

public class GroupMember : BaseEntity
{
    public Guid GroupId { get; set; }
    public ProjectGroup Group { get; set; } = null!;

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public bool IsLeader { get; set; } = false;
}

public class GroupSupervisor : BaseEntity
{
    public Guid GroupId { get; set; }
    public ProjectGroup Group { get; set; } = null!;

    public Guid LecturerId { get; set; }
    public Lecturer Lecturer { get; set; } = null!;
}
