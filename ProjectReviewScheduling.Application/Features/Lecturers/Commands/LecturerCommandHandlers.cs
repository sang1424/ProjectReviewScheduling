using MediatR;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Enums;
using ProjectReviewScheduling.Domain.Interfaces;

namespace ProjectReviewScheduling.Application.Features.Lecturers.Commands;

public class InviteLecturerCommandHandler : IRequestHandler<InviteLecturerCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public InviteLecturerCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(InviteLecturerCommand request, CancellationToken ct)
    {
        var existing = await _uow.Repository<LecturerInvitation>().FirstOrDefaultAsync(
            i => i.ReviewRoundId == request.ReviewRoundId && i.LecturerId == request.LecturerId, ct);

        if (existing is not null)
            return ApiResponse<bool>.Fail("Lecturer already invited to this round.");

        var invitation = new LecturerInvitation
        {
            ReviewRoundId = request.ReviewRoundId,
            LecturerId = request.LecturerId,
            Status = InvitationStatus.Pending
        };

        await _uow.Repository<LecturerInvitation>().AddAsync(invitation, ct);
        await _uow.SaveChangesAsync(ct);

        return ApiResponse<bool>.Ok(true, "Invitation sent.");
    }
}

public class RespondToInvitationCommandHandler : IRequestHandler<RespondToInvitationCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public RespondToInvitationCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(RespondToInvitationCommand request, CancellationToken ct)
    {
        var invitation = await _uow.Repository<LecturerInvitation>().GetByIdAsync(request.InvitationId, ct);
        if (invitation is null) return ApiResponse<bool>.Fail("Invitation not found.");

        invitation.Status = request.Accept ? InvitationStatus.Accepted : InvitationStatus.Declined;
        invitation.RespondedAt = DateTime.UtcNow;

        _uow.Repository<LecturerInvitation>().Update(invitation);
        await _uow.SaveChangesAsync(ct);

        return ApiResponse<bool>.Ok(true, "Response recorded.");
    }
}

public class RegisterLecturerAvailabilityCommandHandler : IRequestHandler<RegisterLecturerAvailabilityCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public RegisterLecturerAvailabilityCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(RegisterLecturerAvailabilityCommand request, CancellationToken ct)
    {
        var invitation = await _uow.Repository<LecturerInvitation>().FirstOrDefaultAsync(
            i => i.ReviewRoundId == request.ReviewRoundId && i.LecturerId == request.LecturerId, ct);

        if (invitation is null || invitation.Status != InvitationStatus.Accepted)
            return ApiResponse<bool>.Fail("Lecturer must be invited and have accepted before registering availability.");

        var slots = await _uow.Repository<ReviewSlot>().FindAsync(
            s => request.SlotIds.Contains(s.Id) && s.ReviewRoundId == request.ReviewRoundId, ct);

        if (slots.Count != request.SlotIds.Count)
            return ApiResponse<bool>.Fail("One or more slots do not belong to this review round.");

        var existingAvailability = await _uow.Repository<LecturerAvailability>().FindAsync(
            a => a.LecturerId == request.LecturerId && request.SlotIds.Contains(a.ReviewSlotId), ct);
        var alreadyRegistered = existingAvailability.Select(a => a.ReviewSlotId).ToHashSet();

        foreach (var slotId in request.SlotIds.Where(id => !alreadyRegistered.Contains(id)))
        {
            await _uow.Repository<LecturerAvailability>().AddAsync(new LecturerAvailability
            {
                LecturerId = request.LecturerId,
                ReviewSlotId = slotId
            }, ct);
        }

        await _uow.SaveChangesAsync(ct);
        return ApiResponse<bool>.Ok(true, "Availability registered.");
    }
}

public class SetCompatibilityScoreCommandHandler : IRequestHandler<SetCompatibilityScoreCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _uow;
    public SetCompatibilityScoreCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ApiResponse<bool>> Handle(SetCompatibilityScoreCommand request, CancellationToken ct)
    {
        if (request.LecturerAId == request.LecturerBId)
            return ApiResponse<bool>.Fail("Lecturer A and B must be different.");

        var existing = await _uow.Repository<LecturerPreference>().FirstOrDefaultAsync(
            p => p.ReviewRoundId == request.ReviewRoundId &&
                 ((p.LecturerAId == request.LecturerAId && p.LecturerBId == request.LecturerBId) ||
                  (p.LecturerAId == request.LecturerBId && p.LecturerBId == request.LecturerAId)), ct);

        if (existing is not null)
        {
            existing.CompatibilityScore = request.Score;
            _uow.Repository<LecturerPreference>().Update(existing);
        }
        else
        {
            await _uow.Repository<LecturerPreference>().AddAsync(new LecturerPreference
            {
                ReviewRoundId = request.ReviewRoundId,
                LecturerAId = request.LecturerAId,
                LecturerBId = request.LecturerBId,
                CompatibilityScore = request.Score
            }, ct);
        }

        await _uow.SaveChangesAsync(ct);
        return ApiResponse<bool>.Ok(true, "Compatibility score saved.");
    }
}
