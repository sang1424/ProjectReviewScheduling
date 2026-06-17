using MediatR;
using ProjectReviewScheduling.Application.Common;

namespace ProjectReviewScheduling.Application.Features.Groups.Commands;

public record RegisterGroupAvailabilityCommand(Guid GroupId, Guid ReviewRoundId, List<Guid> SlotIds) : IRequest<ApiResponse<bool>>;

public record GroupDto(Guid Id, string Name, string ProjectTitle, string Semester, int MemberCount);
