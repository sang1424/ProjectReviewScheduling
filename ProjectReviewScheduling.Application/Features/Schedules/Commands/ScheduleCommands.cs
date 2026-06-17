using MediatR;
using ProjectReviewScheduling.Application.Common;

namespace ProjectReviewScheduling.Application.Features.Schedules.Commands;

public record GenerateScheduleCommand(Guid ReviewRoundId) : IRequest<ApiResponse<ScheduleSummaryDto>>;
public record PublishScheduleCommand(Guid ReviewRoundId) : IRequest<ApiResponse<bool>>;
public record AssignRoomCommand(Guid ReviewScheduleId, Guid RoomId) : IRequest<ApiResponse<bool>>;
public record ReassignGroupCommand(Guid ReviewScheduleId, Guid GroupId, Guid NewScheduleId) : IRequest<ApiResponse<bool>>;
public record ReassignLecturerCommand(Guid ReviewScheduleId, Guid LecturerId, Guid NewScheduleId) : IRequest<ApiResponse<bool>>;
public record MarkReviewCompletedCommand(Guid ReviewScheduleId) : IRequest<ApiResponse<bool>>;

public record ScheduleSummaryDto(int TotalScheduled, int TotalGroups, int UnscheduledGroups);

public record ScheduleDetailDto(
    Guid Id,
    DateTime Date,
    TimeSpan StartTime,
    TimeSpan EndTime,
    string? RoomName,
    bool IsPublished,
    bool IsCompleted,
    List<string> Lecturers,
    List<string> Groups
);
