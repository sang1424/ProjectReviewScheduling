using ProjectReviewScheduling.Domain.Common;

namespace ProjectReviewScheduling.Domain.Entities;

public class Room : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public int? Capacity { get; set; }

    public ICollection<ReviewSchedule> Schedules { get; set; } = [];
}

public class ReviewSchedule : BaseEntity
{
    public Guid ReviewSlotId { get; set; }
    public ReviewSlot ReviewSlot { get; set; } = null!;

    public Guid? RoomId { get; set; }
    public Room? Room { get; set; }

    public bool IsPublished { get; set; } = false;
    public bool IsCompleted { get; set; } = false;

    public ICollection<ReviewScheduleLecturer> Lecturers { get; set; } = [];
    public ICollection<ReviewScheduleGroup> Groups { get; set; } = [];
    public ICollection<ReviewFeedback> Feedbacks { get; set; } = [];
}

public class ReviewScheduleLecturer : BaseEntity
{
    public Guid ReviewScheduleId { get; set; }
    public ReviewSchedule ReviewSchedule { get; set; } = null!;

    public Guid LecturerId { get; set; }
    public Lecturer Lecturer { get; set; } = null!;
}

public class ReviewScheduleGroup : BaseEntity
{
    public Guid ReviewScheduleId { get; set; }
    public ReviewSchedule ReviewSchedule { get; set; } = null!;

    public Guid GroupId { get; set; }
    public ProjectGroup Group { get; set; } = null!;
}

public class ReviewFeedback : BaseEntity
{
    public Guid ReviewScheduleId { get; set; }
    public ReviewSchedule ReviewSchedule { get; set; } = null!;

    public Guid GroupId { get; set; }
    public ProjectGroup Group { get; set; } = null!;

    public Guid LecturerId { get; set; }
    public Lecturer Lecturer { get; set; } = null!;

    public string Comments { get; set; } = string.Empty;
    public string Recommendations { get; set; } = string.Empty;
    public string EvaluationNotes { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
