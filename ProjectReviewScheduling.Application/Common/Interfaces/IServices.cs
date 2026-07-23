namespace ProjectReviewScheduling.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }
    string? UserName { get; }
    bool IsInRole(string role);
}

public interface IJwtService
{
    string GenerateToken(string userId, string email, string fullName, string role);
    bool ValidateToken(string token);
}

public interface ISchedulingService
{
    Task<bool> GenerateScheduleAsync(Guid reviewRoundId, CancellationToken ct = default);

    // Recipients to notify when a round's schedule is published (lecturers + group
    // leaders), each with their own session date/room. Used to enrich the
    // schedule:published event so NotificationService can email them.
    Task<IReadOnlyList<ScheduleRecipientDto>> GetPublishRecipientsAsync(
        Guid reviewRoundId, CancellationToken ct = default);
}

public record ScheduleRecipientDto(
    string? Email, string? Name, string Role, string Date, string Room, string? GroupName);
