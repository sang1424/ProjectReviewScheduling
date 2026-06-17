namespace ProjectReviewScheduling.Domain.Enums;

public enum ReviewRoundStatus
{
    Draft,
    RegistrationOpen,
    Scheduling,
    Published,
    Completed
}

public enum InvitationStatus
{
    Pending,
    Accepted,
    Declined
}

public enum UserRole
{
    Moderator,
    Lecturer,
    Student
}
