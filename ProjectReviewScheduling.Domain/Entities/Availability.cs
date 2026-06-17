using ProjectReviewScheduling.Domain.Common;
using ProjectReviewScheduling.Domain.Enums;

namespace ProjectReviewScheduling.Domain.Entities;

public class LecturerInvitation : BaseEntity
{
    public Guid ReviewRoundId { get; set; }
    public ReviewRound ReviewRound { get; set; } = null!;

    public Guid LecturerId { get; set; }
    public Lecturer Lecturer { get; set; } = null!;

    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public DateTime InvitedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
}

public class LecturerAvailability : BaseEntity
{
    public Guid LecturerId { get; set; }
    public Lecturer Lecturer { get; set; } = null!;

    public Guid ReviewSlotId { get; set; }
    public ReviewSlot ReviewSlot { get; set; } = null!;
}

public class GroupAvailability : BaseEntity
{
    public Guid GroupId { get; set; }
    public ProjectGroup Group { get; set; } = null!;

    public Guid ReviewSlotId { get; set; }
    public ReviewSlot ReviewSlot { get; set; } = null!;
}

public class LecturerPreference : BaseEntity
{
    public Guid ReviewRoundId { get; set; }
    public ReviewRound ReviewRound { get; set; } = null!;

    public Guid LecturerAId { get; set; }
    public Lecturer LecturerA { get; set; } = null!;

    public Guid LecturerBId { get; set; }
    public Lecturer LecturerB { get; set; } = null!;

    public int CompatibilityScore { get; set; } = 0;
}
