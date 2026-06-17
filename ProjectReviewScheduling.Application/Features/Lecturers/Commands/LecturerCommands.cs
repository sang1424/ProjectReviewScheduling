using MediatR;
using ProjectReviewScheduling.Application.Common;

namespace ProjectReviewScheduling.Application.Features.Lecturers.Commands;

public record InviteLecturerCommand(Guid ReviewRoundId, Guid LecturerId) : IRequest<ApiResponse<bool>>;
public record RespondToInvitationCommand(Guid InvitationId, bool Accept) : IRequest<ApiResponse<bool>>;
public record RegisterLecturerAvailabilityCommand(Guid LecturerId, Guid ReviewRoundId, List<Guid> SlotIds) : IRequest<ApiResponse<bool>>;
public record SetCompatibilityScoreCommand(Guid ReviewRoundId, Guid LecturerAId, Guid LecturerBId, int Score) : IRequest<ApiResponse<bool>>;

public record LecturerDto(Guid Id, string UserId, string FullName, string Email, string Department);
public record InvitationDto(Guid Id, Guid ReviewRoundId, string ReviewRoundName, string Status, DateTime InvitedAt);
