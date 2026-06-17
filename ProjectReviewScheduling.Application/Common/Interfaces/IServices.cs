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
}
