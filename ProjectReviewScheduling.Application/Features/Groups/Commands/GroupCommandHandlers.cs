using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.Application.Features.Groups.Commands;

public class RegisterGroupAvailabilityCommandHandler : IRequestHandler<RegisterGroupAvailabilityCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public RegisterGroupAvailabilityCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(RegisterGroupAvailabilityCommand request, CancellationToken ct)
    {
        var group = await _uow.Repository<ProjectGroup>().GetByIdAsync(request.GroupId, ct);
        if (group is null) return ApiResponse<bool>.Fail("Group not found.");

        var slots = await _uow.Repository<ReviewSlot>().FindAsync(
            s => request.SlotIds.Contains(s.Id) && s.ReviewRoundId == request.ReviewRoundId, ct);

        if (slots.Count != request.SlotIds.Count)
            return ApiResponse<bool>.Fail("One or more slots do not belong to this review round.");

        var existing = await _uow.Repository<GroupAvailability>().FindAsync(
            a => a.GroupId == request.GroupId && request.SlotIds.Contains(a.ReviewSlotId), ct);
        var alreadyRegistered = existing.Select(a => a.ReviewSlotId).ToHashSet();

        foreach (var slotId in request.SlotIds.Where(id => !alreadyRegistered.Contains(id)))
        {
            await _uow.Repository<GroupAvailability>().AddAsync(new GroupAvailability
            {
                GroupId = request.GroupId,
                ReviewSlotId = slotId
            }, ct);
        }

        await _uow.SaveChangesAsync(ct);
        return ApiResponse<bool>.Ok(true, "Group availability registered.");
    }
}
