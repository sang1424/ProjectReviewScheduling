using ProjectReviewScheduling.Domain.Common;

namespace ProjectReviewScheduling.Domain.Entities;

public class Lecturer : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string Department { get; set; } = string.Empty;

    public ICollection<LecturerInvitation> Invitations { get; set; } = [];
    public ICollection<LecturerAvailability> Availabilities { get; set; } = [];
    public ICollection<ReviewScheduleLecturer> ScheduleAssignments { get; set; } = [];
    public ICollection<GroupSupervisor> SupervisedGroups { get; set; } = [];
    public ICollection<LecturerPreference> PreferencesAsA { get; set; } = [];
    public ICollection<LecturerPreference> PreferencesAsB { get; set; } = [];
}
