using ProjectReviewScheduling.Domain.Common;
using ProjectReviewScheduling.Domain.Enums;

namespace ProjectReviewScheduling.Domain.Entities;

public class ReviewRound : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public DateTime RegistrationStartDate { get; set; }
    public DateTime RegistrationEndDate { get; set; }
    public ReviewRoundStatus Status { get; set; } = ReviewRoundStatus.Draft;

    public int MaxGroupsPerSlot { get; set; } = 3;
    public int RequiredLecturersPerSlot { get; set; } = 2;

    public ICollection<ReviewSlot> Slots { get; set; } = [];
    public ICollection<LecturerInvitation> Invitations { get; set; } = [];
}

public class ReviewSlot : BaseEntity
{
    public Guid ReviewRoundId { get; set; }
    public ReviewRound ReviewRound { get; set; } = null!;

    public DateTime Date { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }

    public ICollection<LecturerAvailability> LecturerAvailabilities { get; set; } = [];
    public ICollection<GroupAvailability> GroupAvailabilities { get; set; } = [];
    public ICollection<ReviewSchedule> Schedules { get; set; } = [];
}
